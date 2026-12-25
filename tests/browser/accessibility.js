// Every page with axe-core (WCAG 2.0 to 2.2, A and AA) and on a narrow screen (320 px: no sideways scrolling of the page).
//   node accessibility.js            all roles      ROLES=admin SHARD=1/3   a part      ONLY=/Billing  some pages
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, finish, check, sql, visit } = require('./common');
const axe = fs.readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8');
const pages = JSON.parse(fs.readFileSync(path.join(__dirname, '../../Help/pages.json'), 'utf8')).map(p => p.url);
const roles = (process.env.ROLES || 'admin,patient,doctor').split(','), [part, parts] = (process.env.SHARD || '1/1').split('/').map(Number), only = process.env.ONLY;
// THEMES=1/2: the pages in LOOK with every colour theme (the theme of the test administrator is put back afterwards).
const themes = fs.readdirSync(path.join(__dirname, '../../wwwroot/css/themes')).filter(f => !f.startsWith('_')).map(f => f.replace('.css', ''));
const LOOK = ['/Home/Index', '/Appointment', '/Billing', '/Lab/Results', '/BedFlow', '/Emergency', '/Emar', '/Inventory', '/Audit', '/Patient/Create', '/Integrations', '/Quality/Incidents'];
const routeOf = u => new URL(u, base).pathname.replace(/\/\d+$/, '').replace(/\/Index$/, '');
(async () => {
  let browser = await open(); const found = new Map(), wide = [], seen = []; const add = (rule, impact, url, node) => { const k = rule; if (!found.has(k)) found.set(k, { rule, impact, pages: new Set(), examples: [] }); const f = found.get(k); f.pages.add(url); if (f.examples.length < 6 && !f.examples.some(e => e.html === node.html)) f.examples.push({ url, ...node }); };
  const scan = async (page, url) => {
      await page.evaluate(axe + ';0').catch(async () => { await page.waitForLoadState('load'); await page.evaluate(axe + ';0'); });
      const result = await page.evaluate(() => axe.run(document, { runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'], resultTypes: ['violations'] }));
      for (const v of result.violations) for (const node of v.nodes) add(v.id, v.impact, url, { html: node.html.slice(0, 230), target: node.target.join(' ').slice(0, 160), why: (node.failureSummary || '').split('\n').slice(1, 3).join(' ').trim().slice(0, 220) });
  };
  if (process.env.RECORDS) {
    // Pages that need a record, or the super administrator.
    const id = (table, where = '1=1') => sql(`SELECT TOP 1 Id FROM ${table} WHERE ${where} ORDER BY Id DESC`).trim() || '0', p = id('Patients', "Id IN (SELECT PatientId FROM IPDAdmissions WHERE Status = 'Admitted') AND Id NOT IN (SELECT PatientId FROM PatientRestrictions WHERE IsActive = 1)"), adm = id('IPDAdmissions', "Status = 'Admitted' AND PatientId = " + p), forms = ['nursing-admission', 'nursing-daily', 'ot-anaesthesia', 'ot-checklist', 'ot-preop', 'ot-procedure', 'ot-recovery', 'wound-care'];
    const user = sql("SELECT Id FROM AspNetUsers WHERE Email = 'nurse.uat@hospital.com'").trim();
    const list = {
      superadmin: ['/SecuritySettings', '/SecuritySettings/Backups', '/ModuleManagement', '/ModuleManagement/Users', '/ModuleManagement/UserAccess?userId=' + user, '/License', '/Hospital/UserAccess?userId=' + user, '/AccountsApproval/ResetPassword/' + user, '/Report/Design/' + id('ReportTemplates'), '/Report/Preview/' + id('ReportTemplates')],
      admin: ['/BedManagement/EditWard/' + id('Wards'), '/BirthDeath/DeathDetails/' + id('DeathRecords'), '/Cms/EditNotice/' + id('CmsNotices'), '/DecisionSupport/Rule/' + id('ClinicalRules'), '/Emar/Labels/' + adm, '/Equipment/Edit/' + id('Equipment'), '/Lab/EditResult/' + id('LabResults', "Status <> 'Completed'"), '/Lab/ResultDetails/' + id('LabResults'), '/LabDevices/Message/' + id('LabDeviceMessages'), '/OperationTheatre/Edit/' + id('OTSchedules'), '/OperationTheatre/TheatreDetails/' + id('OperationTheatres'), '/OperationTheatre/TheatreEdit/' + id('OperationTheatres'), '/Patient/InsuranceCreate?patientId=' + p, '/Patient/InsuranceList?patientId=1', '/Patient/InsuranceEdit/' + id('PatientInsurances'), '/PatientRecords?patientId=' + p, '/PatientRecords/Index/' + p, '/Prescription/EditMedicine/' + id('Medicines'), '/Prescription/MedicineDetails/' + id('Medicines'), '/Radiology/EditResult/' + id('RadiologyResults', "Status <> 'Completed'"), '/Radiology/ResultDetails/' + id('RadiologyResults'), '/Staff/ChangePassword', '/Vendors/Edit/' + id('Vendors'), '/ChatbotAdmin'],
      doctor: ['/ClinicalChart/Chart/' + p, '/ClinicalChart/Note/' + id('ClinicalNotes', 'PatientId = ' + p), '/ClinicalChart/FormEntry/' + id('ClinicalFormEntries', 'PatientId = ' + p), '/Orders/Create?patientId=' + p, '/Specialty/Case/' + id('SpecialtyCases'), ...forms.map(k => `/ClinicalChart/Form?key=${k}&patientId=${p}`)],
      patient: ['/PatientPortal/Appointments/Reschedule/' + id('Appointments', "PatientId = (SELECT TOP 1 p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient.uat@hospital.com') AND AppointmentDate > GETDATE()")]
    };
    for (const [role, urls] of Object.entries(list)) { const page = await signIn(browser, role); await page.emulateMedia({ reducedMotion: 'reduce' }); for (const url of urls) { const r = await page.goto(base + url, { waitUntil: 'load' }).catch(() => null); if (!r || r.status() !== 200 || /AccessDenied|EmergencyAccess/.test(page.url())) { console.log('  not opened', role, url, r && r.status(), page.url().replace(base, '')); continue; } seen.push(role + ' ' + url); await scan(page, url); } await page.context().close(); }
    roles.length = 0; roles.push('records');
  }
  else if (process.env.THEMES) {
    // Each part has its own person, so the parts can run side by side.
    const [a, b] = process.env.THEMES.split('/').map(Number), role = ['admin', 'doctor', 'nurse', 'receptionist'][a - 1], page = await signIn(browser, role); await page.emulateMedia({ reducedMotion: 'reduce' });
    const row = "UserId = (SELECT Id FROM AspNetUsers WHERE Email = '" + role + ".uat@hospital.com')", before = sql('SELECT ThemeId FROM UserThemePreferences WHERE ' + row).trim();
    if (!before) sql(`INSERT INTO UserThemePreferences (UserId, ThemeId, PreferenceSince, IsDefault) SELECT Id, 'default', GETDATE(), 0 FROM AspNetUsers WHERE Email = '${role}.uat@hospital.com'`);
    try { for (const theme of themes.filter((t, i) => i % b === a - 1)) { sql(`UPDATE UserThemePreferences SET ThemeId = '${theme}' WHERE ${row}`); for (const url of LOOK) { const r = await page.goto(base + url, { waitUntil: 'load' }).catch(() => page.goto(base + url, { waitUntil: 'load' })); if (r.status() !== 200 || /AccessDenied/.test(page.url())) continue; seen.push(theme + ' ' + url); await page.waitForTimeout(100); await scan(page, url + ' [' + theme + ']'); } } }
    finally { sql(before ? `UPDATE UserThemePreferences SET ThemeId = '${before}' WHERE ${row}` : `DELETE FROM UserThemePreferences WHERE ${row}`); }
    roles.length = 0; roles.push('themes' + a); 
  }
  else {
   // LANGUAGE=ar: the same pages in another language. The offer and the choice are put back at the end.
   const other = process.env.LANGUAGE, enabled = other && sql("SELECT Value FROM Settings WHERE [Key] = 'Languages:Enabled'").trim(), boss = other && await signIn(browser, 'admin');
   const offer = async codes => { await visit(boss, '/Languages'); for (const c of ['es', 'fr', 'ar']) await boss.locator(`[name=enabled][value=${c}]`).setChecked(codes.includes(c)); await Promise.all([boss.waitForNavigation(), boss.locator('form[action="/Languages/Save"] button').click()]); };
   const choose = (p, code) => Promise.all([p.waitForNavigation(), p.locator('#languageForm select').selectOption(code)]);
   if (other) await offer([other]);
   for (const role of roles) {
    const page = role === 'guest' ? await (await browser.newContext()).newPage() : await signIn(browser, role);
    const wanted = role === 'guest' ? ['/Account/Login', '/Account/ForgotPassword', '/Site', '/Site/Doctors', '/Site/ContactUs', '/Site/BookAppointment', '/Site/Notices'] : pages.filter(u => u.startsWith('/PatientPortal') === (role === 'patient')).filter((u, i) => i % parts === part - 1);
    await page.emulateMedia({ reducedMotion: 'reduce' }); const links = new Map(); if (other) await choose(page, other);
    for (const url of wanted.filter(u => !only || u.startsWith(only))) {
      let target = url; const parent = '/' + url.split('/').filter(Boolean).slice(0, url.startsWith('/PatientPortal') ? 2 : 1).join('/');
      let r = await page.goto(base + target, { waitUntil: 'load' }).catch(() => null);
      if (!r || r.status() !== 200 || routeOf(page.url()).toLowerCase() !== routeOf(url).toLowerCase()) {
        // The page needs a record: take the first one the list links to.
        if (!links.has(parent)) { await page.goto(base + parent, { waitUntil: 'networkidle' }).catch(() => null); links.set(parent, await page.$$eval('main a[href], .content-wrapper a[href]', a => a.map(x => x.getAttribute('href'))).catch(() => [])); }
        const link = links.get(parent).find(h => h && h.startsWith('/') && routeOf(h).toLowerCase() === routeOf(url).toLowerCase() && !/Export|Download|Pdf/i.test(h)); if (!link) continue;
        r = await page.goto(base + link, { waitUntil: 'load' }).catch(() => null); if (!r || r.status() !== 200) continue;
      }
      if (!(r.headers()['content-type'] || '').includes('html')) continue;
      seen.push(role + ' ' + url); await page.waitForTimeout(150); await scan(page, url);
      await page.setViewportSize({ width: 320, height: 640 }); await page.waitForTimeout(80);
      const over = await page.evaluate(() => { const w = document.documentElement.clientWidth, n = document.documentElement.scrollWidth - w; if (n <= 2) return null; const bad = [...document.querySelectorAll('main *, .content-wrapper *, header *, body > *')].filter(e => { const b = e.getBoundingClientRect(); if (b.right <= w + 2 || !b.width) return false; for (let p = e.parentElement; p; p = p.parentElement) if (/auto|scroll|hidden/.test(getComputedStyle(p).overflowX)) return false; return true; }); return n + ' px: ' + bad.slice(0, 2).map(e => e.outerHTML.slice(0, 110)).join(' || '); });
      if (over) wide.push(url + ' ' + over); await page.setViewportSize({ width: 1280, height: 800 });
    }
    if (other) { await page.goto(base + (role === 'patient' ? '/PatientPortal/Dashboard' : '/Dashboard')); await choose(page, 'en'); }
    await page.context().close();
   }
   if (other) { await offer(enabled.split(',')); roles.length = 0; roles.push('language-' + other); }
  }
  await browser.close();
  const list = [...found.values()].map(f => ({ ...f, pages: [...f.pages] })).sort((a, b) => b.pages.length - a.pages.length);
  fs.writeFileSync(path.join(resultsDir, `accessibility-${roles.join('_')}-${part}.json`), JSON.stringify({ seen, list, wide }, null, 1));
  console.log(`${seen.length} pages`); for (const f of list) console.log(`${f.rule} (${f.impact}): ${f.pages.length} pages`);
  check('there were pages to look at', seen.length > 0, 'THEMES needs a part such as 1/2');
  check(`no WCAG A/AA violation on ${seen.length} pages`, !list.length, list.map(f => f.rule).join(', ')); check('no page scrolls sideways at 320 px', !wide.length, `${wide.length} pages`); finish('accessibility-' + roles[0] + part);
})().catch(e => { console.error(e); process.exit(1); });
