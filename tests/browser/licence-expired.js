// What stays open when the licence has expired. Start it only against a test copy whose licence was set to expired, e.g.
//   UPDATE LicenseRecords SET ExpiresAtUtc = DATEADD(day, -1, GETUTCDATE()) WHERE IsActive = 1
// and set the date back afterwards.
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { open, signIn, check, attempt, finish, visit } = require('./common');
const journey = path.join(resultsDir, 'journey.json');
const patientId = fs.existsSync(journey) ? JSON.parse(fs.readFileSync(journey)).patientId : null;

const care = {
  doctor: ['/ClinicalChart', patientId && `/ClinicalChart/Chart/${patientId}`, '/Patient', '/Orders', '/Results', '/Emergency', '/IPD', '/OPD', '/Discharge', '/Prescription', '/Notifications'],
  nurse: ['/Nursing', '/Emar', '/Emergency', '/BedManagement', patientId && `/ClinicalChart/Chart/${patientId}`],
  pharmacist: ['/Prescription/Medicines', '/Emar'],
  lab: ['/Lab/Samples', '/LabQuality'],
  receptionist: ['/Patient/Create', '/Appointment/Create', '/Emergency/Register'],
};
const closed = { doctor: ['/Report', '/Staff', '/Quality'], receptionist: ['/Billing', '/Claims', '/Report'], nurse: ['/Roster', '/Inventory'] };
const isClosed = page => /License\/Expired|FeatureLocked|AccessDenied|Account\/Login/.test(page.url());

(async () => {
  const browser = await open();
  for (const [role, pages] of Object.entries(care)) {
    let page;
    await attempt(`${role} can sign in`, async () => { page = await signIn(browser, role); if (/Account\/Login/.test(page.url())) return false; });
    if (!page) continue;
    for (const url of pages.filter(Boolean)) await attempt(`${role} opens ${url.replace(/\d+$/, '{id}')}`, async () => {
      const r = await visit(page, url);
      if (r.status() !== 200 || isClosed(page)) throw new Error(r.status() + ' ' + page.url());
      if (!(await page.locator('body').innerText()).includes('licence has expired')) throw new Error('the notice is missing');
      if (await page.locator('#medyxAssistantOpen').count()) throw new Error('offers the assistant, which is closed now');
    });
    for (const url of closed[role] || []) await attempt(`${role}: ${url} is closed`, async () => { await visit(page, url); if (!isClosed(page)) throw new Error(page.url()); });
    check(`no script or server errors for ${role}`, !page.problems.length, [...new Set(page.problems)].join('; '));
  }
  for (const role of ['accountant', 'patient']) await attempt(`${role} has no access`, async () => {
    let page; try { page = await signIn(browser, role); } catch { return; }
    await visit(page, role === 'patient' ? '/PatientPortal/Dashboard' : '/Billing'); if (!isClosed(page)) throw new Error(page.url());
  });
  await browser.close(); finish('licence-expired');
})().catch(e => { console.error(e); process.exit(2); });
