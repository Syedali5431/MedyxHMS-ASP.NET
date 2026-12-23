// A change of rights must work at once, not after the next sign-in. Runs alone: it changes a test account and puts it back.
const { base, open, signIn, attempt, check, finish, visit, sql } = require('./common');
(async () => {
  const browser = await open(), user = "(SELECT Id FROM AspNetUsers WHERE Email = 'receptionist.uat@hospital.com')";
  const page = await signIn(browser, 'receptionist'), stamp = sql(`SELECT SecurityStamp FROM AspNetUsers WHERE Id = ${user}`).trim();
  const opens = async url => { const r = await page.goto(base + url).catch(() => null); return !!r && r.status() === 200 && !/AccessDenied|Login/.test(page.url()); };
  await attempt('the page is open before the change', async () => { if (!await opens('/Patient')) throw new Error(page.url()); });
  await attempt('an account that is switched off loses its open session within the minute', async () => {
    // The same two columns the user page writes when an administrator switches an account off.
    sql(`UPDATE AspNetUsers SET IsActive = 0, SecurityStamp = NEWID() WHERE Id = ${user}`);
    try { const until = Date.now() + 75000; let closed = false; while (Date.now() < until && !(closed = !await opens('/Patient'))) await page.waitForTimeout(5000); if (!closed) throw new Error('still open after 75 s'); }
    finally { sql(`UPDATE AspNetUsers SET IsActive = 1, SecurityStamp = '${stamp}' WHERE Id = ${user}`); }
  });
  await attempt('the account works again afterwards', async () => { const again = await signIn(browser, 'receptionist'); const r = await again.goto(base + '/Patient'); if (r.status() !== 200) throw new Error(r.status()); });
  await browser.close(); finish('permissions');
})().catch(e => { console.error(e); process.exit(1); });
