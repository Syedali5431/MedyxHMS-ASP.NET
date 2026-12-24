// Asks for every page (GET) of the program with every role and without signing in, and compares the answer with the roles
// written at the page. The list comes from the program itself: MEDYX_INVENTORY=... dotnet test --filter PageInventory
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, finish, sql } = require('./common');
const ROLES = { superadmin: 'SuperAdmin', admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', receptionist: 'Receptionist', accountant: 'Accountant', pharmacist: 'Pharmacist', lab: 'LabTechnician', pathologist: 'Pathologist', radiologist: 'Radiologist', patient: 'Patient' };
const skip = /Logout|Export|\/Download|Center\/Download|\/Backup|\/api\/|\/fhir|Gateway|VideoRoom|ThemeStylesheet|\/App\/|Backups\/|ForceChange|MFA|\/Notifications\/Open|SyncNow/i;
const listed = /^\/DownloadCenter\/(Index|Upload)$/, inventory = JSON.parse(fs.readFileSync(path.join(resultsDir, 'inventory.json'), 'utf8')).filter(e => e.Method === 'GET' && !/[{]/.test(e.Route) && (listed.test(e.Route) || !skip.test(e.Route)));
// Saving actions are sent without the token of a form. So nothing is saved: whoever may use the action gets "400", all others are sent away.
const posts = JSON.parse(fs.readFileSync(path.join(resultsDir, 'inventory.json'), 'utf8')).filter(e => e.Method === 'POST' && !/[{]/.test(e.Route) && !/\/api\/|\/fhir|Gateway|\/App\/|Logout/i.test(e.Route));
const table = { Patient: 'Patients', IPD: 'IPDAdmissions', OPD: 'OPDVisits', Billing: 'Bills', Appointment: 'Appointments', Lab: 'LabResults', Radiology: 'RadiologyResults', Staff: 'Staff', Inventory: 'InventoryItems', BloodBank: 'BloodIssues', OperationTheatre: 'OTSchedules', Referral: 'Referrals', Claims: 'TpaClaims', Emergency: 'EmergencyVisits', Equipment: 'Equipment', Vendors: 'Vendors', Ambulance: 'AmbulanceVehicles', Discharge: 'IPDAdmissions', Emar: 'IPDAdmissions', Nursing: 'IPDAdmissions', ClinicalChart: 'Patients', Orders: 'ClinicalOrders' };
(async () => {
  const browser = await open(), result = {}, wrong = [], errors = [];
  const id = {}; for (const [c, t] of Object.entries(table)) { try { id[c] = sql(`SELECT TOP 1 Id FROM ${t} ORDER BY Id`).trim() || '1'; } catch { id[c] = '1'; } }
  const names = [...Object.keys(ROLES), 'guest'].filter(r => !process.env.ROLES || process.env.ROLES.split(',').includes(r));
  // Everybody signs in first: the visitor without an account uses up the limit of the sign-in page.
  const pages = {}; for (const name of names) pages[name] = name === 'guest' ? await (await browser.newContext()).newPage() : await signIn(browser, name);
  await Promise.all(names.map(async name => {
    const page = pages[name], answers = result[name] = {};
    for (const e of inventory) {
      const url = e.Route + (e.Parameters.some(p => /^id\??$/.test(p)) ? '/' + (id[e.Controller] || 1) : '') ;
      const r = await page.request.get(base + url, { maxRedirects: 6, timeout: 30000 }).catch(x => null); if (!r) { errors.push(`${name} ${url}: no answer`); continue; }
      const at = r.url().replace(base, ''), refused = [401, 403].includes(r.status()) || /AccessDenied|FeatureLocked|Account\/Login|\/ForceChange/.test(at);
      const state = r.status() >= 500 ? 'error' : refused ? 'closed' : r.status() === 404 || r.status() === 400 ? 'nothing' : r.status() === 429 ? 'busy' : 'open'; answers[e.Route] = state;
      const allowed = name === 'guest' ? e.Anonymous || !e.SignedIn && false : e.Roles.every(list => list.includes(ROLES[name])) || e.Anonymous;
      if (state === 'error') errors.push(`${name} ${url}: ${r.status()}`); if (state === 'busy') errors.push(`${name} ${url}: limit`);
      if (state === 'open' && !allowed) wrong.push(`${name} opens ${url} (${e.Roles.map(x => x.join('/')).join(' and ') || 'signed in'}) -> ${at}`);
      if (name === 'patient' && state === 'open' && e.SignedIn && !e.Area && !e.Roles.length && !e.Anonymous) (result.patientOpen ??= []).push(e.Route);
    }
    for (const e of posts) {
      const r = await page.request.post(base + e.Route, { maxRedirects: 0, form: { id: '0' }, timeout: 30000 }).catch(() => null); if (!r) { errors.push(`${name} POST ${e.Route}: no answer`); continue; }
      const to = r.headers().location || '', refused = [401, 403].includes(r.status()) || /AccessDenied|FeatureLocked|Account\/Login/.test(to), state = r.status() >= 500 ? 'error' : refused ? 'closed' : r.status() === 400 ? 'open' : r.status() === 429 ? 'busy' : 'SAVED?' + r.status(); (result[name + ' saving'] ??= {})[e.Route] = state;
      const allowed = e.Anonymous || (name !== 'guest' && e.Roles.every(list => list.includes(ROLES[name])));
      if (state === 'open' && !allowed) wrong.push(`${name} may send ${e.Route}`); if (/SAVED/.test(state)) wrong.push(`${name} ${e.Route} answers ${r.status()} ${to} without the token of a form`); if (/error/.test(state) || (state === 'busy' && name !== 'guest')) errors.push(`${name} POST ${e.Route}: ${r.status()}`);
      if (name === 'patient' && state === 'open' && !e.Area && !e.Roles.length && !e.Anonymous) (result.patientMaySend ??= []).push(e.Route);
    }
    if (name === 'patient') {
      // Actions without roles check the right themselves, after the token. With a valid token and the number 0 they must still send a patient away.
      await page.goto(base + '/PatientPortal/Settings'); const token = await page.locator('[name=__RequestVerificationToken]').first().inputValue();
      for (const route of (result.patientMaySend || []).filter(u => !/^\/(Account|Chatbot|Notifications|App|MyDevices)\//.test(u))) { const r = await page.request.post(base + route, { maxRedirects: 0, form: { __RequestVerificationToken: token, id: '0' } }); const to = r.headers().location || ''; if (![401, 403, 404].includes(r.status()) && !/AccessDenied|Login/.test(to)) wrong.push(`patient may use ${route}: ${r.status()} ${to}`); }
    }
    await page.context().close();
  }));
  await browser.close(); fs.writeFileSync(path.join(resultsDir, 'roles-matrix.json'), JSON.stringify(result, null, 1));
  console.log('pages without a role that a patient can open:', (result.patientOpen || []).join(' '));
  console.log('saving actions without a role that a patient can send:', (result.patientMaySend || []).join(' '));
  for (const x of wrong) console.log('  ' + x); for (const x of errors) console.log('  ' + x);
  check(`${inventory.length} pages and ${posts.length} saving actions with ${names.length} roles: nobody opens a page that is closed to them`, !wrong.length, wrong.length + ' open'); check('no server error', !errors.length, errors.length + ' errors'); finish('roles');
})().catch(e => { console.error(e); process.exit(1); });
