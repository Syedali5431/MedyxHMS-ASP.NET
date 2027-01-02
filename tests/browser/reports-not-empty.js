// Opens all 44 reports without a date in every demo hospital: none may be empty. Reads only.
// Needs a database made with Create-Database.ps1 -DemoData (or SeedDemoData-Reports.sql run in it).
// Accounts "name:password", separated by commas, in MEDYX_ACCOUNTS; the default is the published demo accounts.
const { chromium } = require('playwright'), base = process.env.MEDYX_URL || 'http://localhost:5600';
const accounts = (process.env.MEDYX_ACCOUNTS || 'tester:Tester@123!,admin.isb:Hospital@123!,admin.khi:Hospital@123!').split(',').map(a => a.split(':'));
let passed = 0, failed = 0;
const keys = [...Array(51).keys()].slice(1).filter(k => k !== 37 && !(k > 44 && k < 50)).map(k => 'R' + k);
(async () => { const b = await chromium.launch({ channel: 'chrome' });
  for (const [u, pw] of accounts) { const p = await (await b.newContext()).newPage(); await p.goto(base + '/Account/Login'); await p.fill('#emailInput', u); await p.fill('#passwordInput', pw); await p.click('#checkRolesBtn');
    await p.waitForFunction(() => !location.pathname.includes('/Account/Login') || !document.getElementById('hospitalStep')?.classList.contains('d-none'), null, { timeout: 20000 }).catch(() => {});
    if (p.url().includes('/Account/Login')) { await p.locator('#hospitalStep input[type=radio]').first().check(); await p.locator('#hospitalStep button:visible').last().click(); await p.waitForURL(x => !x.pathname.startsWith('/Account/Login')); }
    const out = []; for (const k of keys) { await p.goto(base + '/Report?reportKey=' + k); const r = await p.evaluate(() => { const a = document.getElementById('reportPaper'); if (!a) return null; return [...a.querySelectorAll('.rpt-table')].map(t => { const rows = [...t.querySelectorAll('tbody tr')]; return rows.length === 1 && rows[0].querySelector('td[colspan]') ? 0 : rows.length; }).concat(/No [a-z ]+(period|recorded|yet|month|day|date)\./i.test(a.innerText) ? [0] : []); });
      if (!r) out.push(k + '?'); else if (!r.length || r.includes(0)) out.push(k + '[' + r + ']'); }
    const ok = !out.length; ok ? passed++ : failed++; console.log(ok ? 'PASS ' : 'FAIL ', `${keys.length} reports have records for ${u}`, ok ? '' : '-> ' + out.join(' ')); await p.context().close(); }
  await b.close(); console.log(`\nreports-not-empty: ${passed} passed, ${failed} failed`); process.exit(failed ? 1 : 0); })().catch(e => { console.error(e.message); process.exit(1); });
