// Which texts of the interface are translated? Compares pages in English with the word list and prints what is missing.
//   node tests/browser/translation-coverage.js [portal|staff]      (only fixed texts: headings, labels, buttons, links, column names)
const fs = require('fs'), path = require('path'), { base, open, signIn, visit } = require('./common');
const known = new Set(fs.readFileSync(path.join(__dirname, '../../Resources/Languages/strings.txt'), 'utf8').replace(/\r/g, '').split('\n').filter(l => l && l[0] !== '#').map(l => l.split('|')[0]));
const sets = {
  portal: ['patient', ['Dashboard', 'Dashboard/Profile', 'Dashboard/ChangePassword', 'Appointments', 'Appointments/Book', 'MedicalRecords', 'Documents', 'Bills', 'Bills/PaymentHistory', 'DischargeReports', 'VideoVisits', 'Settings'].map(p => '/PatientPortal/' + p).concat('/Notifications', '/MyDevices')],
  staff: ['admin', ['/Dashboard', '/Patient', '/Patient/Create', '/Appointment', '/Appointment/Create', '/Appointment/Calendar', '/Billing', '/Billing/Create', '/OPD', '/IPD', '/BedManagement', '/Staff', '/Staff/Create', '/Inventory', '/Report', '/Messaging', '/Notifications', '/Account/Profile', '/Account/ChangePassword', '/FrontOffice', '/Languages']]
};
(async () => {
  const browser = await open(), totals = {};
  for (const name of process.argv[2] ? [process.argv[2]] : Object.keys(sets)) {
    const page = await signIn(browser, sets[name][0]), all = {}; let right = 0, n = 0;
    await visit(page, sets[name][1][0]); const list = page.locator('#languageForm select'); if (await list.count() && await list.inputValue() !== 'en') await Promise.all([page.waitForNavigation(), list.selectOption('en')]);
    for (const url of sets[name][1]) {
      const r = await visit(page, url).catch(() => null);
      const texts = await page.evaluate(() => [...document.querySelectorAll('h1,h2,h3,h4,h5,h6,label,button,th,legend,option,a,p,dt,.badge,.alert,.card-title,small')].filter(e => !e.closest('#languageForm,#hospitalSwitchForm,.ma-window,[translate=no],td,tbody') && !/^\/(Patient|Billing)\/Details/.test(e.getAttribute('href') || '')).flatMap(e => [...e.childNodes].filter(c => c.nodeType === 3).map(c => c.textContent.replace(/\s+/g, ' ').trim())).filter(t => /[A-Za-z]{2}/.test(t) && !/\d{2}|@/.test(t)));
      for (const t of texts) { const k = known.has(t) ? t : t.replace(/\s*(\*|:|\.\.\.)$/, ''); n++; if (known.has(k)) right++; else all[k] = (all[k] || 0) + 1; }
    }
    totals[name] = `${right} of ${n} (${(100 * right / n).toFixed(0)}%)`;
    console.log(`#${name}: ${totals[name]}`); console.log(Object.entries(all).sort((a, b) => b[1] - a[1]).map(x => x[0]).join(' | '));
  }
  await browser.close();
})();
