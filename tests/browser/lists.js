// Every list of the staff program: does the search find what is there and nothing else, is a column really sorted, does the
// next page show other rows, does every export give a real file? ROLES=admin SHARD=1/2 for a part, ONLY=/Patient for one page.
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, finish, visit, resultsDir } = require('./common');
const role = process.env.ROLES || 'admin', [part, parts] = (process.env.SHARD || '1/1').split('/').map(Number);
const urls = JSON.parse(fs.readFileSync(path.join(__dirname, '../../Help/pages.json'), 'utf8')).map(p => p.url).filter(u => !/\{|Logout|Create|Edit|Delete|PatientPortal|\/Site/.test(u) && (!process.env.ONLY || process.env.ONLY.split(',').includes(u)));
// The rows of the list: the largest table at first, afterwards the one with the same headings.
const rowsOf = (page, again) => page.evaluate(again => { const head = t => t.tHead ? t.tHead.textContent.replace(/\s+/g, ' ') : '', all = [...document.querySelectorAll('main table')].filter(t => t.offsetParent); const t = again ? all.find(t => head(t) === window.name) : all.sort((a, b) => b.rows.length - a.rows.length)[0]; if (t && !again) window.name = head(t); return t ? [...t.tBodies].flatMap(b => [...b.rows]).filter(r => r.offsetParent && r.cells.length > 2).map(r => [...r.cells].map(c => c.innerText.replace(/\s+/g, ' ').trim())) : []; }, again);
const norm = s => s.toLowerCase().replace(/\s+/g, ' ');
(async () => {
  const browser = await open(), page = await signIn(browser, role), table = [], n = { search: 0, sort: 0, paging: 0, export: 0 };
  for (const url of urls.filter((u, i) => i % parts === part - 1)) {
    const wrong = [], did = []; let r; try { r = await visit(page, url); } catch (e) { check(url, false, e.message.split('\n')[0]); continue; }
    if (!r || r.status() !== 200 || !(r.headers()['content-type'] || '').includes('html')) continue;
    await page.waitForTimeout(250); const rows = await rowsOf(page);
    // Search
    const live = page.locator('main .dt-search input, main .dataTables_filter input').first(), form = page.locator('main form').filter({ has: page.locator('input[name=searchTerm], input[name=search], input[name=q], input[name=term], input[name=query], input[name=keyword], input[name=Search], input[name=SearchTerm]') }).first();
    for (const kind of ['live', 'form']) {
      const box = kind === 'live' ? live : form.locator('input[name=searchTerm], input[name=search], input[name=q], input[name=term], input[name=query], input[name=keyword], input[name=Search], input[name=SearchTerm]').first();
      if (!rows.length || !await box.count() || !await box.isVisible()) continue;
      const word = rows[0].flatMap(c => c.split(/\s+/)).find(w => /^[A-Za-z]{4,}$/.test(w) && !/view|edit|details|active|delete|open|status/i.test(w)); if (!word) continue;
      const search = async text => { if (kind === 'live') { await box.fill(text); await page.waitForTimeout(250); } else { await visit(page, url); await box.fill(text); await Promise.all([page.waitForLoadState('load'), box.press('Enter')]); await page.waitForTimeout(400); } return rowsOf(page, true); }; page.problems.length = 0;
      const found = await search(word), none = await search('zzqxqzz'); n.search++; did.push('search');
      if (!found.length) wrong.push(`${kind} search: "${word}" is on the page but is not found`);
      const other = kind === 'live' ? found.filter(f => !norm(f.join(' ')).includes(norm(word))) : []; if (other.length) wrong.push(`${kind} search "${word}" shows ${other[0].slice(0, 3)}`);
      if (none.length) wrong.push(`${kind} search: nonsense finds ${none.length} rows`);
      if (page.problems.length) wrong.push(page.problems.splice(0).join(' ').slice(0, 120)); await visit(page, url);
    }
    // Sort: once up, once down. The program may sort numbers, dates or words; the two orders must be each other's mirror.
    const heads = page.locator('main th.dt-orderable-asc, main th.sorting'); let sorted = false;
    for (let i = 0; i < Math.min(await heads.count(), 3) && rows.length > 2; i++) {
      const head = heads.nth(i); if (!await head.isVisible()) continue; const at = await head.evaluate(e => e.cellIndex), pages = await page.locator('main .dt-paging-button, main .paginate_button').count(); if (pages > 6) break; // the mirror needs all rows on one page
      await head.click(); await page.waitForTimeout(120); const up = (await rowsOf(page)).map(r => r[at]); await head.click(); await page.waitForTimeout(120); const down = (await rowsOf(page)).map(r => r[at]);
      if (up.length === down.length && up.length && new Set(up).size > 1) { sorted = true; if (up.join('|') !== [...down].reverse().join('|')) wrong.push(`sort by column ${at + 1} is not turned round: ${up.slice(0, 2)} / ${down.slice(0, 2)}`); }
    }
    if (sorted) { n.sort++; did.push('sort'); await visit(page, url); }
    // Paging
    const next = page.locator('main .dt-paging-button.next:not(.disabled), main .paginate_button.next:not(.disabled), main .page-item:not(.disabled) > a.page-link').filter({ hasText: /next|›|»/i }).first();
    if (rows.length && await next.count() && await next.isVisible()) { const before = JSON.stringify(await rowsOf(page)); await next.click(); await page.waitForTimeout(500); await page.waitForLoadState('load'); const after = JSON.stringify(await rowsOf(page)); n.paging++; did.push('paging'); if (after === '[]' || after === before) wrong.push('the next page shows ' + (after === '[]' ? 'nothing' : 'the same rows')); await visit(page, url); }
    // Exports
    const links = await page.locator('main a[href]').evaluateAll(a => [...new Set(a.filter(e => /export|\/print|format=|download(pdf|excel|csv)/i.test(e.getAttribute('href')) && e.origin === location.origin).map(e => e.href))].slice(0, 6));
    for (const link of links) { const f = await page.request.get(link, { timeout: 60000 }), body = await f.body(), type = f.headers()['content-type'] || '', first = body.subarray(0, 4).toString('latin1'); n.export++; did.push('export');
      if (f.status() !== 200 || body.length < 20) wrong.push(`${link.replace(base, '')}: ${f.status()}, ${body.length} bytes`); else if (/pdf/.test(type) ? first !== '%PDF' : /spreadsheet|excel/.test(type) ? first.slice(0, 2) !== 'PK' : /format=|export/i.test(link) && /html/.test(type)) wrong.push(`${link.replace(base, '')}: ${type} does not hold what it says`); }
    if (did.length) { table.push({ url, rows: rows.length, did: [...new Set(did)], wrong }); check(`${url}: ${[...new Set(did)].join(', ')}`, !wrong.length, wrong.join(' | ')); }
  }
  console.log('      ' + JSON.stringify(n)); const name = 'lists' + (parts > 1 ? '-' + part : ''); fs.writeFileSync(path.join(resultsDir, name + '-table.json'), JSON.stringify(table)); await browser.close(); finish(name);
})().catch(e => { console.error(e); process.exit(2); });
