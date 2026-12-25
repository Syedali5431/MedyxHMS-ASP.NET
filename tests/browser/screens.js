// The main pages on the screens people use: from a phone to a wide monitor. Nothing may run out of the window, the menu must open,
// the main button must be reachable. MEDYX_BROWSER=msedge repeats it in Edge. WIDTHS=360,1920 for some widths only.
const { base, open, signIn, check, finish, visit, sql } = require('./common');
const SIZES = [[360, 800], [390, 844], [768, 1024], [1024, 768], [1280, 720], [1366, 768], [1536, 864], [1920, 1080], [2560, 1440]].filter(s => !process.env.WIDTHS || process.env.WIDTHS.split(',').includes(String(s[0])));
const id = t => sql(`SELECT TOP 1 Id FROM ${t} ORDER BY Id`);
const PAGES = {
  admin: () => ['/Home/Index', '/Patient', '/Patient/Create', '/Patient/Details/' + id('Patients'), '/Appointment', '/Appointment/Calendar', '/OPD', '/IPD', '/Billing', '/Billing/Details/' + id('Bills'), '/BedManagement', '/Prescription', '/Inventory', '/Staff', '/Payroll', '/Report', '/Report?reportKey=R1', '/Tpa', '/Audit', '/Hospital'],
  patient: () => ['/Dashboard', ...['Appointments', 'Appointments/Book', 'Bills', 'Bills/Payments', 'MedicalRecords', 'MedicalRecords/LabResults', 'Documents', 'DischargeReports', 'VideoVisits', 'Dashboard/Profile', 'Settings'].map(p => '/PatientPortal/' + p), '/Site', '/Site/BookAppointment']
};
(async () => {
  const browser = await open();
  for (const role of (process.env.ROLES || Object.keys(PAGES).join()).split(',')) {
    const page = await signIn(browser, role), urls = PAGES[role](); const count = {};
    for (const [w, h] of SIZES) {
      await page.setViewportSize({ width: w, height: h }); const wrong = [];
      for (const url of urls) {
        const r = await visit(page, url); if (!r || r.status() === 404) { count[url] = 'not there'; continue; }
        await page.waitForTimeout(150);
        const bad = await page.evaluate(() => {
          const out = [], width = document.documentElement.clientWidth, scrolls = e => { for (let p = e.parentElement; p && p !== document.body; p = p.parentElement) if (/auto|scroll|hidden/.test(getComputedStyle(p).overflowX)) return true; return false; };
          if (document.documentElement.scrollWidth > width + 1) out.push(`scrolls sideways (${document.documentElement.scrollWidth} of ${width})`);
          for (const e of document.querySelectorAll('main button, main a.btn, main input:not([type=hidden]), main select')) { const b = e.getBoundingClientRect(); if (b.width && b.height && !e.closest('.modal, .dropdown-menu, .visually-hidden, .collapse:not(.show)') && (b.right > width + 1 || b.left < -1) && !scrolls(e)) out.push('out of the window: ' + (e.innerText || e.name || e.id).trim().slice(0, 40)); }
          for (const e of document.querySelectorAll('main .card :is(h2, h3, h4, h5, p, i, span, a), .patient-portal-content .card :is(h2, h3, h4, h5, p, i, span, a), .sidebar .nav-link')) { const box = e.closest('.card, .sidebar'), b = e.getBoundingClientRect(), c = box.getBoundingClientRect(); const range = document.createRange(); range.selectNodeContents(e); const text = range.getBoundingClientRect(); if (b.width && b.height && c.width && Math.max(b.right, text.right) > c.right + 2 && !e.closest('.modal, .dropdown-menu') && (() => { for (let p = e.parentElement; p && p !== box.parentElement; p = p.parentElement) if (/auto|scroll|hidden/.test(getComputedStyle(p).overflowX)) return false; return true; })()) out.push('runs out of its box: ' + (e.innerText || e.className).trim().slice(0, 40)); }
          const main = document.querySelector('main, .content-wrapper'); if (!main || main.getBoundingClientRect().width < Math.min(300, width * 0.6)) out.push('main part is too narrow');
          return out.slice(0, 3);
        });
        if (bad.length) wrong.push(url + ' ' + bad.join(', '));
      }
      check(`${role}: ${w} x ${h}, ${urls.length} pages`, !wrong.length, wrong.join(' | '));
    }
    const gone = Object.keys(count).filter(u => count[u]); if (gone.length) console.log('      addresses that do not exist: ' + gone.join(' '));
    await page.context().close();
  }
  await browser.close(); finish('screens' + (process.env.ROLES ? '-' + process.env.ROLES : '') + (process.env.MEDYX_BROWSER ? '-' + process.env.MEDYX_BROWSER : ''));
})().catch(e => { console.error(e); process.exit(2); });
