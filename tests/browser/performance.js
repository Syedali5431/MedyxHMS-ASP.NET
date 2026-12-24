// Answer times of the server on a large synthetic database (never on the live system).
//   MEDYX_URL=http://localhost:5601 node performance.js scan        every page once; the slow ones are listed
//   ... node performance.js                                        the main pages ten times, then many people at the same time
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, finish, check, attempt, sql, password } = require('./common');
const MAIN = { admin: { dashboard: '/Home/Index', 'patient list': '/Patient', 'patient search': '/Patient?searchTerm=Lena', 'patient search in forms': '/PatientLookup?q=PF123', appointments: '/Appointment', calendar: '/Appointment/Calendar', 'bills': '/Billing', 'laboratory results': '/Lab/Results', 'audit log': '/Audit', 'audit file': '/Audit?export=csv', 'reports': '/Report', inventory: '/Inventory' }, patient: { 'patient portal': '/PatientPortal/Dashboard' } };
const LIMIT = 1000, mode = process.argv[2] || 'main', quantile = (a, q) => a.sort((x, y) => x - y)[Math.min(a.length - 1, Math.floor(a.length * q))];
(async () => {
  const browser = await open(), out = { at: new Date().toISOString(), mode, rows: [] };
  const time = async (page, url) => { const t = performance.now(); const r = await page.request.get(base + url, { timeout: 60000, maxRedirects: 5 }).catch(e => ({ status: () => 0, url: () => '', body: async () => Buffer.alloc(0) })); const size = (await r.body()).length;
    // A refusal answers quickly: it must not count as a fast page.
    const elsewhere = /LicenseExpired|AccessDenied|Account\/Login/.exec(r.url()); return { ms: performance.now() - t, status: elsewhere ? elsewhere[0] : r.status(), size }; };
  if (mode === 'scan') {
    const pages = JSON.parse(fs.readFileSync(path.join(__dirname, '../../Help/pages.json'), 'utf8')).map(p => p.url);
    for (const role of ['admin', 'patient']) { const page = await signIn(browser, role); for (const url of pages.filter(u => u.startsWith('/PatientPortal') === (role === 'patient'))) { const r = await time(page, url); if (r.status === 404 || r.status === 400) continue; if (r.status === 'LicenseExpired' || r.status === 429) throw new Error(url + ': ' + r.status); out.rows.push({ url, ...r }); } }
    for (const r of out.rows.sort((a, b) => b.ms - a.ms).filter(r => r.ms > 400 || r.size > 1.5e6 || r.status >= 500 || !r.status)) console.log(`${Math.round(r.ms)} ms  ${(r.size / 1024).toFixed(0)} KB  ${r.status}  ${r.url}`);
    check(`none of ${out.rows.length} pages needs more than ${LIMIT} ms`, out.rows.every(r => r.ms < LIMIT), `${out.rows.filter(r => r.ms >= LIMIT).length} pages`);
  } else {
    const login = [], admin = await signIn(browser, 'admin');
    // The time a person waits after pressing the button, for somebody without a second step.
    for (let i = 0; i < 5; i++) { const page = await (await browser.newContext()).newPage(); await page.goto(base + '/Account/Login'); await page.fill('#emailInput', 'receptionist.uat@hospital.com'); await page.fill('#passwordInput', password); const t = performance.now(); await page.click('#checkRolesBtn'); await page.waitForURL(u => !/Account\/Login/.test(u.href), { waitUntil: 'load' }); login.push(performance.now() - t); await page.context().close(); }
    out.login = Math.round(quantile(login, .5)); console.log(`sign-in until the first page is shown: ${out.login} ms`);
    for (const [role, list] of Object.entries(MAIN)) { const page = role === 'admin' ? admin : await signIn(browser, role); for (const [name, url] of Object.entries(list)) { const all = []; let last; for (let i = 0; i < 11; i++) { last = await time(page, url); if (i) all.push(last.ms); } const row = { name, url, status: last.status, median: Math.round(quantile(all, .5)), p95: Math.round(quantile(all, .95)), kb: Math.round(last.size / 1024) }; out.rows.push(row); console.log(`${name.padEnd(28)} ${String(row.median).padStart(6)} ms  p95 ${String(row.p95).padStart(6)} ms  ${row.kb} KB  ${row.status}`); } }
    const team = []; for (const role of ['admin', 'superadmin', 'doctor', 'nurse', 'receptionist', 'accountant', 'pharmacist', 'lab', 'radiologist']) { const page = role === 'admin' ? admin : await signIn(browser, role), urls = []; for (const u of [...Object.values(MAIN.admin).filter(u => !/export/.test(u)), '/OPD', '/IPD', '/Prescription', '/BedFlow', '/Pharmacy', '/Radiology/Results', '/Emar', '/Messaging']) if ((await time(page, u)).status === 200) urls.push(u); team.push([page, urls]); }
    // Load of the computer during a step: processor time of the program and of SQL Server, memory, statements.
    const { execFileSync } = require('child_process'), port = new URL(base).port, cores = require('os').cpus().length;
    const load = () => { const [cpu, mb] = execFileSync('powershell', ['-NoProfile', '-Command', `$p = Get-Process -Id (Get-NetTCPConnection -LocalPort ${port} -State Listen)[0].OwningProcess; [string][int64]($p.TotalProcessorTime.TotalMilliseconds) + ' ' + [string][int64]($p.WorkingSet64 / 1MB)`]).toString().trim().split(' ').map(Number); const [sqlCpu, sqlMb, batches] = sql("SELECT CONCAT(process_kernel_time_ms + process_user_time_ms, ' ', (SELECT physical_memory_in_use_kb / 1024 FROM sys.dm_os_process_memory), ' ', (SELECT cntr_value FROM sys.dm_os_performance_counters WHERE counter_name = 'Batch Requests/sec')) FROM sys.dm_os_sys_info").trim().split(' ').map(Number); return { at: performance.now(), cpu, mb, sqlCpu, sqlMb, batches }; };
    for (const people of (process.env.PEOPLE || '10,25,50').split(',').map(Number)) { const before = load();
      // Everybody opens one page after the other without a pause: far more than people at desks do. Several accounts, because
      // each person may ask for the same page only 100 times a minute.
      const all = []; let bad = 0; const end = performance.now() + 12000;
      await Promise.all(Array.from({ length: people }, async (_, i) => { const [page, urls] = team[i % team.length]; for (let n = i; performance.now() < end; n++) { const r = await time(page, urls[n % urls.length]); all.push(r.ms); if (r.status !== 200) { bad++; out.bad = r.status; } } }));
      const after = load(), share = (a, b) => Math.round((b - a) / (after.at - before.at) / cores * 100);
      const row = { people, requests: all.length, perSecond: Math.round(all.length / 12), median: Math.round(quantile(all, .5)), p95: Math.round(quantile(all, .95)), p99: Math.round(quantile(all, .99)), bad, appCpu: share(before.cpu, after.cpu), sqlCpu: share(before.sqlCpu, after.sqlCpu), appMb: after.mb, sqlMb: after.sqlMb, statementsPerSecond: Math.round((after.batches - before.batches) / (after.at - before.at) * 1000) }; console.log(JSON.stringify(row)); out.rows.push(row); console.log(`${people} at the same time: ${row.perSecond} pages a second, median ${row.median} ms, p95 ${row.p95} ms, ${bad} refused${bad ? ' (' + out.bad + ')' : ''}`);
    }
    await attempt('a form finds any of the many patients', async () => {
      await admin.goto(base + '/Lab/OrderTest'); const list = admin.locator('select[name=PatientId]'); const before = await list.locator('option').count(); if (before > 110) throw new Error(before + ' patients in the page');
      const [id, number] = sql("SELECT TOP 1 CONCAT(Id, ' ', PatientId) FROM Patients WHERE PatientId LIKE 'PF%' ORDER BY Id").trim().split(' '); if (await list.locator(`option[value="${id}"]`).count()) throw new Error('already offered');
      await admin.getByLabel('Search all patients by name').fill(number); await list.locator(`option[value="${id}"]`).waitFor({ state: 'attached' }); await list.selectOption(id);
    });
    await attempt('every row can be reached with the pager and the filter is kept', async () => {
      await admin.goto(base + '/Billing?filter=Paid'); const first = await admin.locator('main table tbody tr').first().innerText(); await admin.getByRole('link', { name: 'Next' }).click(); await admin.waitForLoadState();
      if (!/filter=Paid/.test(admin.url()) || !/page=2/.test(admin.url())) throw new Error(admin.url()); if (await admin.locator('main table tbody tr').first().innerText() === first) throw new Error('same rows');
      for (const url of ['/IPD', '/Prescription', '/Patient', '/Appointment', '/Audit', '/OPD', '/Lab/Results', '/Radiology/Results']) { await admin.goto(base + url + '?page=2'); if (await admin.locator('.page-item.active').first().innerText() !== '2') throw new Error(url); }
    });
    const slow = out.rows.filter(r => r.name && r.median >= LIMIT); check(`the main pages answer within ${LIMIT} ms`, !slow.length, slow.map(r => r.name).join(', '));
  }
  fs.writeFileSync(path.join(resultsDir, `performance-${mode}${process.env.TAG || ''}.json`), JSON.stringify(out, null, 1)); await browser.close(); finish('performance');
})().catch(e => { console.error(e); process.exit(1); });
