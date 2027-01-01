// Every report shows all records until a date is chosen: on the page, as PDF and as Excel. Needs a database with demo data.
const { open, signIn, attempt, finish, visit, sql, base } = require('./common');
(async () => {
  const browser = await open(), page = await signIn(browser, 'admin'), same = (what, a, b) => { if (a !== b) throw new Error(`${what}: ${a} instead of ${b}`); };
  const read = async q => { await visit(page, '/Report?' + q); if (!await page.locator('#reportPaper').count()) throw new Error('no report: ' + (await page.locator('main').innerText()).slice(0, 200));
    return { period: (await page.locator('.rpt-period').innerText()).trim(), kpis: (await page.locator('.rpt-kpi').allInnerTexts()).join('|').replace(/\s+/g, ' '), rows: await page.locator('.rpt-table tbody tr').count() }; };
  await visit(page, '/Report');
  const keys = [...new Set((await page.content()).match(/reportKey=R\d+/g).map(k => k.slice(10)))].filter(k => !/^R(37|45|46|47|48|49|51)$/.test(k)); /* the others are tools, such as the report builder */ same('reports', keys.length, 44);
  const wide = { R1: null, R28: null, R43: null, R11: 'endDate=2099-12-31' }, rows = {};
  await attempt('44 reports open without a date and match the widest period', async () => { const bad = [];
    for (const k of keys) try {
      const all = await read('reportKey=' + k); rows[k] = all.rows;
      if (k === 'R43') { if (!all.period.startsWith('Date:')) throw new Error(all.period); continue; }
      if (all.period.startsWith('As of')) continue;
      if (!/^All /.test(all.period)) throw new Error(all.period);
      if (await page.locator('.rpt-filters input[type=date], .rpt-filters input[type=month]').evaluateAll(i => i.some(x => x.value))) throw new Error('a date is filled in');
      const w = k in wide ? wide[k] : 'startDate=2000-01-01&endDate=2099-12-31';
      if (w) { const b = await read(`reportKey=${k}&${w}`); same('figures', all.kpis, b.kpis); if (k !== 'R42') same('rows', all.rows, b.rows); // R42 also lists the empty months of a chosen period
      }
    } catch (e) { bad.push(k + ' ' + e.message.split('\n')[0]); } if (bad.length) throw new Error(bad.join(' ; ')); });
  await attempt('the bills are all there', async () => { const shown = (await read('reportKey=R39')).kpis.match(/\d+/)[0]; const own = [sql('SELECT COUNT(*) FROM Bills').trim(), ...sql('SELECT COUNT(*) FROM Bills GROUP BY HospitalId').trim().split(/\s+/)]; if (!own.includes(shown)) throw new Error(shown + ' of ' + own); });
  await attempt('every report without a date as PDF and Excel', async () => { const bad = []; for (const k of keys) for (const f of ['pdf', 'excel']) { const get = () => page.request.get(`${base}/Report/Export?reportKey=${k}&format=${f}`, { timeout: 60000 }); let r = await get(); for (let i = 0; i < 7 && r.status() === 429; i++) { await page.waitForTimeout(10000); r = await get(); } /* the program limits exports per minute */ if (r.status() !== 200 || /html/.test(r.headers()['content-type'])) bad.push(k + f + r.status()); } if (bad.length) throw new Error(bad.join(' ')); });
  await attempt('a chosen date narrows, one date is enough, and All dates goes back', async () => {
    const all = await read('reportKey=R39'); await page.fill('#rptStart', '2026-12-01'); await page.click('.rpt-filters button[type=submit]'); await page.waitForLoadState('load');
    same('period', (await page.locator('.rpt-period').innerText()).trim(), 'From 01-Dec-2026'); if (await page.locator('.rpt-table tbody tr').count() >= all.rows) throw new Error('not narrowed');
    await page.click('[data-range=all]'); await page.waitForLoadState('load'); same('back', await page.locator('.rpt-table tbody tr').count(), all.rows);
    await read('reportKey=R1&reportDate=2026-12-20'); await page.locator('.rpt-filters a', { hasText: 'All dates' }).click(); await page.waitForLoadState('load'); same('R1', (await page.locator('.rpt-period').innerText()).trim(), 'All dates'); });
  await attempt('emergency, consumption, indicators and download pages', async () => {
    for (const u of ['/Emergency/Report', '/Inventory/Consumption', '/InfectionControl/Indicators']) { await visit(page, u); for (const n of ['from', 'to']) same(u, await page.locator(`main [name=${n}]`).first().inputValue(), ''); await visit(page, u + '?from=2026-12-01&to=2026-12-31'); same(u, await page.locator('main [name=from]').first().inputValue(), '2026-12-01'); }
    await visit(page, '/Emergency/Report'); const own = sql('SELECT COUNT(*) FROM EmergencyVisits GROUP BY HospitalId').trim().split(/\s+/); if (!own.includes(String(await page.locator('main tbody a[href*=Details]').count()))) throw new Error('visits ' + own);
    await visit(page, '/InfectionControl/Indicators'); const t = await page.locator('main').innerText(); if (/NaN|∞|-\d+ %/.test(t)) throw new Error(t.slice(0, 200));
    await visit(page, '/SystemManagement/DownloadReport'); same('download', await page.locator('#StartDate').inputValue(), ''); });
  await attempt('no page errors', async () => { if (page.problems.length) throw new Error(page.problems.slice(0, 5).join(' ; ')); });
  console.log('rows: ' + Object.entries(rows).map(([k, n]) => k + '=' + n).join(' '));
  await browser.close(); finish('reports-all-dates');
})().catch(e => { console.error(e); process.exit(1); });
