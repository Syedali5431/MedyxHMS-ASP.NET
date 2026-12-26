// A new hospital: every page, file and list while there are no patients, doctors, medicines, bills or tests at all. Nothing may end in a server error.
// Use a copy whose tables were emptied after the program had started (it adds examples at its start) except accounts, roles, staff, hospitals, settings and licence.
//   MEDYX_INVENTORY=... dotnet test --filter PageInventory writes the list of addresses
const fs = require('fs'), path = require('path');
const { base, resultsDir, open, signIn, check, finish, sql } = require('./common');
const ROLES = { superadmin: 'SuperAdmin', admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', pharmacist: 'Pharmacist', lab: 'LabTechnician', pathologist: 'Pathologist', radiologist: 'Radiologist', accountant: 'Accountant', receptionist: 'Receptionist', patient: 'Patient' };
const list = JSON.parse(fs.readFileSync(path.join(resultsDir, 'inventory.json'), 'utf8')).filter(e => e.Method === 'GET' && !/Logout|MFA|RecoveryCodes|\/Sso|Callback/i.test(e.Route));
(async () => {
  const left = sql('SELECT (SELECT COUNT(*) FROM Patients) + (SELECT COUNT(*) FROM Doctors) + (SELECT COUNT(*) FROM Bills) + (SELECT COUNT(*) FROM LabTests)').trim(); check('the copy holds no records of patients', left === '0', left);
  const browser = await open(), bad = []; let asked = 0, opened = 0;
  for (const [who, role] of Object.entries(ROLES)) {
    const page = await signIn(browser, who); const mine = list.filter(e => e.Roles.every(l => l.includes(role)) && (e.Area ? who === 'patient' : who !== 'patient'));
    const reports = who === 'admin' ? await page.request.get(base + '/Report').then(r => r.text()).then(t => [...new Set([...t.matchAll(/href="(\/Report\/[^"#]+)"/g)].map(m => m[1].replace(/&amp;/g, '&')))]) : [];
    const urls = [...mine.map(e => e.Route.replace(/\{(\w+)[^}]*\}/g, '1')), ...reports]; await Promise.all([0, 1, 2, 3].map(async lane => { for (const url of urls.filter((_, i) => i % 4 === lane)) for (let i = 0; i < 40; i++) {
      const r = await page.request.get(base + url, { timeout: 60000 }).catch(e => ({ status: () => 'no answer: ' + e.message.split('\n')[0], text: async () => '' })); if (r.status() === 429) { await page.waitForTimeout(2000); continue; }
      asked++; if (r.status() === 200) opened++; const said = r.status() === 200 ? '' : await r.text(); if (typeof r.status() === 'string' || (r.status() >= 500 && !(url.startsWith('/api/mobile') && /not switched on the mobile app|disabled/i.test(said)))) bad.push(`${url} (${who}): ${r.status()} ${said.replace(/\s+/g, ' ').slice(0, 260)}`); break; } }));
    await page.context().close();
  }
  await browser.close(); for (const b of new Set(bad)) console.log('  ' + b);
  check(`every page, file and list without any data (${asked} requests, ${opened} opened): no server error`, !bad.length && opened > 500, bad.length + ' errors'); finish('empty');
})().catch(e => { console.error(e); process.exit(2); });
