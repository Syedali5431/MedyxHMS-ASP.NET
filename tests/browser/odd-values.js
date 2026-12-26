// Asks for every page and every saving action with values nobody would type: nothing at all, numbers that do not exist, below zero or
// too large, words for numbers, dates at the end of the calendar, very long text, signs of SQL and HTML. A refusal is right, a server error is a fault.
// Sends real requests with the token of a form, so settings of the copy are overwritten: use a copy made for this test and nothing else.
//   MEDYX_INVENTORY=... dotnet test --filter PageInventory writes the list of addresses     ONLY=Billing     some addresses
const fs = require('fs'), path = require('path');
const { base, resultsDir, open, signIn, check, finish, visit } = require('./common');
const only = process.env.ONLY, all = JSON.parse(fs.readFileSync(path.join(resultsDir, 'inventory.json'), 'utf8'));
// Never sent: it ends the session, locks the account of the test, changes the licence, the modules or the hospital, or makes and restores backups.
const never = /Logout|MFA|RecoveryCodes|ForgotPassword|ForceChange|ChangePassword|ResetPassword|DisableTwoFactor|\/Backup|\/License|ModuleManagement|\/Hospital\/Switch|\/Account\/Sso|\/Account\/Login|DeleteAll|MarkUserInactive|SessionTimeout|SecuritySettings|\/MyDevices/i;
const ROLES = { superadmin: 'SuperAdmin', admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', pharmacist: 'Pharmacist', lab: 'LabTechnician', pathologist: 'Pathologist', radiologist: 'Radiologist', accountant: 'Accountant', receptionist: 'Receptionist', patient: 'Patient' };
const list = all.filter(e => !never.test(e.Route) && !/\/api\/|\/fhir/i.test(e.Route) && (!only || e.Route.includes(only)));
const who = e => e.Area ? 'patient' : Object.keys(ROLES).find(r => r !== 'patient' && e.Roles.every(l => l.includes(ROLES[r]))) || 'admin';
const long = 'Synthetic '.repeat(500), SETS = {
  nothing: () => undefined, 'zero': () => '0', 'below zero': () => '-1', 'largest number': () => '2147483647', 'too large': () => '99999999999999999999',
  // The right kind, but at the end of what fits: these pass the first check and reach the database.
  'highest of its kind': (n, k) => ({ text: long, whole: '2147483647', number: '999999999999999', date: '9999-12-31T23:59:59', time: '23:59:59', bool: 'true' })[k],
  'lowest of its kind': (n, k) => ({ text: "'<b>", whole: '-2147483648', number: '-999999999999999', date: '0001-01-01', time: '-23:59:59', bool: 'false' })[k],
  'short text and a real number': (n, k) => ({ text: 'Synthetic', whole: '1', number: '1', date: new Date().toISOString().slice(0, 10), time: '10:00', bool: 'true' })[k],
  'words': n => /date|from|to$|^at$|until|month/i.test(n) ? '9999-12-31' : "x' OR 1=1 --<b>", 'first day': n => /date|from|to$|^at$|until|month/i.test(n) ? '0001-01-01' : '٣', 'long': () => long
};
(async () => {
  const browser = await open(), bad = new Map(), count = { sent: 0, answered: {} };
  const byRole = {}; for (const e of list) (byRole[who(e)] ??= []).push(e);
  const pages = {}; for (const r of Object.keys(byRole)) pages[r] = await signIn(browser, r);
  await Promise.all(Object.entries(byRole).map(async ([role, entries]) => {
    const page = pages[role], start = role === 'patient' ? '/PatientPortal/Settings' : '/Account/Profile'; await visit(page, start);
    const token = await page.locator('[name=__RequestVerificationToken]').first().inputValue();
    for (const e of entries) for (const [name, value] of Object.entries(SETS)) {
      const names = e.Fields.map(f => f.split(':')[0]), fields = {}; for (const f of e.Fields) { const [n, k] = f.split(':'), v = k === 'file' ? undefined : value(n, k); if (v !== undefined) fields[n] = v; }
      if (e.Method === 'GET' && name !== 'nothing' && !names.length) continue;
      let url = e.Route.replace(/\{(\w+)[^}]*\}/g, (_, n) => encodeURIComponent((value(n, 'whole') ?? '0').slice(0, 200)));
      if (fields.id !== undefined && !/\{id/.test(e.Route)) url += '/' + encodeURIComponent(fields.id.slice(0, 200));
      const ask = () => e.Method === 'GET' ? page.request.get(base + url, { params: Object.fromEntries(Object.entries(fields).filter(([k]) => k !== 'id').map(([k, v]) => [k, v.slice(0, 600)])), maxRedirects: 0, timeout: 60000 })
        : page.request.post(base + url, { form: { __RequestVerificationToken: token, ...fields }, maxRedirects: 0, timeout: 60000 });
      let r; for (let i = 0; i < 40; i++) { r = await ask().catch(x => ({ status: () => 599, text: async () => x.message, headers: () => ({}) })); if (r.status() !== 429) break; await page.waitForTimeout(3000); }
      count.sent++; const s = r.status(); count.answered[s] = (count.answered[s] || 0) + 1;
      if (/Account\/Login/.test(r.headers().location || '') && e.SignedIn && (await page.request.get(base + start, { maxRedirects: 0 })).status() !== 200) { bad.set(`${e.Method} ${url} (${role}): the session ended`, name); return; }
      if (s >= 500 || s === 429) { const text = (await r.text()).replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' '); const key = `${e.Method} ${e.Route} (${role})`; if (!bad.has(key)) bad.set(key, `${name}: ${s} ${text.slice(0, 260)}`); }
    }
  }));
  await browser.close(); fs.writeFileSync(path.join(resultsDir, 'odd-values-faults.json'), JSON.stringify([...bad], null, 1));
  console.log(`${list.length} addresses, ${count.sent} requests`, JSON.stringify(count.answered));
  for (const [k, v] of bad) check(k, false, v);
  if (!count.sent) check('at least one address was asked for', false);
  check(`${list.length} addresses with ${Object.keys(SETS).length} kinds of odd values (${count.sent} requests): no server error`, !bad.size, bad.size + ' addresses'); finish('odd-values');
})().catch(e => { console.error(e); process.exit(2); });
