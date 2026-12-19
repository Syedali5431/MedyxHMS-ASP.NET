// Opens every menu link of every role and reports pages that fail, scripts that throw and requests that end in an error.
const { base, open, signIn, check, finish } = require('./common');
const roles = (process.env.ROLES || 'admin,doctor,nurse,receptionist,accountant,pharmacist,lab,pathologist,radiologist').split(',');
(async () => {
  const browser = await open();
  for (const role of roles) {
    let page;
    try { page = await signIn(browser, role); } catch (e) { check(`${role}: sign in`, false, e.message); continue; }
    const links = await page.evaluate(() => [...new Set([...document.querySelectorAll('.staff-sidebar-link, .staff-sidebar-sublink')].map(a => a.getAttribute('href')).filter(h => h && h.startsWith('/') && !/Logout|Download|Export|Pdf|Excel/i.test(h)))]);
    let bad = 0;
    for (const link of links) {
      page.problems.length = 0;
      let status = 0, text = '';
      try {
        const r = await page.goto(base + link, { waitUntil: 'load', timeout: 45000 }); status = r.status();
        text = await page.evaluate(() => document.title + ' ' + (document.querySelector('main')?.innerText || '').slice(0, 300));
      } catch (e) { page.problems.push(e.message.split('\n')[0]); }
      const denied = /AccessDenied|FeatureLocked|Account\/Login/.test(page.url()) || /An unhandled exception|SqlException/.test(text);
      if (status !== 200 || page.problems.length || denied) { bad++; check(`${role}: ${link}`, false, `${status} ${page.url().replace(base, '')} ${page.problems.join('; ')}`); }
    }
    if (!bad) check(`${role}: all ${links.length} menu pages open without errors`, true);
    else console.log(`      ${role}: ${links.length - bad} of ${links.length} pages fine`);
    await page.context().close();
  }
  await browser.close();
  finish('pages');
})();
