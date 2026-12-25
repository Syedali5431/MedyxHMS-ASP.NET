// What happens when something breaks: the database goes away and comes back, the program is killed while it saves, a browser hangs up.
// Starts the program itself, with the settings of a real installation (no developer error pages):
//   MEDYX_BUILD=<folder with MedyxHMS.dll> MEDYX_DB=<test copy> node reliability.js        nothing else may use this copy
const { spawn } = require('child_process'), path = require('path'), fs = require('fs');
const port = 5620; process.env.MEDYX_URL = `http://localhost:${port}`;
const { base, open, signIn, attempt, finish, visit, sql, root } = require('./common');
const db = process.env.MEDYX_DB, build = process.env.MEDYX_BUILD, log = [];
if (!db || !build || /^medyxhms$/i.test(db)) throw new Error('Set MEDYX_BUILD and MEDYX_DB (a test copy).');
const wait = ms => new Promise(r => setTimeout(r, ms)), get = (u, o) => fetch(base + u, { redirect: 'manual', ...o }).catch(() => null);
const master = q => require('child_process').execFileSync('sqlcmd', ['-S', process.env.MEDYX_SQL || '.\\SQLEXPRESS', '-E', '-C', '-b', '-d', 'master', '-Q', q], { encoding: 'utf8' });
let program;
const start = async () => {
  const c = `Server=${process.env.MEDYX_SQL || '.\\SQLEXPRESS'};Database=${db};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true`;
  program = spawn('dotnet', [path.join(build, 'MedyxHMS.dll'), '--contentRoot', root, '--urls', base], { env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Production', Security__AllowPublishedPasswords: 'true', // the accounts of the tests
     ConnectionStrings__DefaultConnection: c, ConnectionStrings__MedyxHMSConnection: c }, stdio: ['ignore', 'pipe', 'pipe'] });
  program.stdout.on('data', d => log.push(String(d))); program.stderr.on('data', d => log.push(String(d))); program.on('exit', c => { program.ended = true; });
  const t = Date.now(); while (Date.now() - t < 90000) { const r = await get('/health'); if (r && r.status === 200) return Date.now() - t; if (program.ended) throw new Error('the program ended: ' + log.slice(-3).join(' ').slice(0, 400)); await wait(500); } throw new Error('the program did not start');
};
const kill = async () => { program.kill('SIGKILL'); while (!program.ended) await wait(100); };
const leak = /SqlException|StackTrace|stack trace|   at Medyx|\.cs:line|Microsoft\.Data|SQLEXPRESS|Trusted_Connection/i;
(async () => {
  let browser, page; const bills = [];
  try {
    await attempt('the program starts with the settings of an installation', async () => { const ms = await start(); console.log('      ' + ms + ' ms'); });
    browser = await open(); page = await signIn(browser, 'accountant');
    await attempt('the person is signed in', async () => { await visit(page, '/Billing'); if (/Login/.test(page.url())) throw new Error(page.url()); });
    await attempt('the database is away: a plain error page, no technical details, the program keeps running', async () => {
      master(`ALTER DATABASE [${db}] SET OFFLINE WITH ROLLBACK IMMEDIATE`);
      try {
        for (const u of ['/Billing', '/Patient', '/Account/Login', '/Site']) { const r = await page.goto(base + u, { timeout: 60000 }), text = await page.content(); if (leak.test(text)) throw new Error(u + ' shows technical details: ' + text.match(leak)[0]); if (r.status() === 200 && u !== '/Account/Login' && u !== '/Site') throw new Error(u + ' answers 200'); if ((await page.locator('body').innerText()).trim().length < 20) throw new Error(u + ' is empty'); }
        const h = await get('/health'); if (h.status === 200) throw new Error('the health address says all is well'); if (program.ended) throw new Error('the program ended');
      } finally { master(`ALTER DATABASE [${db}] SET ONLINE`); }
    });
    await attempt('the database is back: work goes on without a restart, the person is still signed in', async () => { const t = Date.now(); let ok = false; while (!ok && Date.now() - t < 60000) { const r = await page.goto(base + '/Billing', { timeout: 60000 }).catch(() => null); ok = !!r && r.status() === 200 && !/Login/.test(page.url()); if (!ok) await wait(1000); } if (!ok) throw new Error('not after 60 seconds: ' + page.url()); console.log('      after ' + (Date.now() - t) + ' ms'); });
    await attempt('the program is killed while it takes payments: every bill still adds up', async () => {
      for (let i = 0; i < 24; i++) bills.push(sql(`INSERT INTO Bills (BillNumber, PatientId, BillDate, DueDate, TotalAmount, PaidAmount, PendingAmount, Status, BillType, Notes, CreatedDate, CreatedBy, HospitalId) SELECT TOP 1 'REL-${Date.now()}-${i}', PatientId, GETDATE(), GETDATE(), 100, 0, 100, 'Unpaid', 'OPD', 'Synthetic', GETDATE(), 'test', 1 FROM Bills ORDER BY Id; SELECT CAST(SCOPE_IDENTITY() AS int)`));
      await visit(page, '/Billing/Pay/' + bills[0]); const token = await page.locator('main form [name=__RequestVerificationToken]').first().inputValue();
      const sent = bills.map((b, i) => wait(i * 15).then(() => page.request.post(base + '/Billing/Pay', { form: { __RequestVerificationToken: token, BillId: b, Amount: '100', PaymentMethod: 'Cash' }, timeout: 20000 }).then(r => r.status(), () => 0)));
      const paid = () => Number(sql(`SELECT COUNT(*) FROM Payments WHERE BillId IN (${bills})`)); const t = Date.now(); while (paid() < 3 && Date.now() - t < 15000) await wait(10); await kill(); await Promise.all(sent);
      const n = paid(), broken = sql(`SELECT COUNT(*) FROM Bills b WHERE b.Id IN (${bills}) AND (b.PaidAmount <> (SELECT ISNULL(SUM(Amount), 0) FROM Payments WHERE BillId = b.Id) OR b.PendingAmount <> b.TotalAmount - b.PaidAmount OR (b.PaidAmount = 100 AND b.Status <> 'Paid'))`);
      console.log(`      ${n} of ${bills.length} payments were saved before the program was killed`); if (broken !== '0') throw new Error(broken + ' bills do not add up'); if (!n || n === bills.length) throw new Error('the program was not killed in the middle: ' + n);
    });
    await attempt('after the restart the person is still signed in and the rest can be paid', async () => {
      await start(); const r = await visit(page, '/Billing'); if (r.status() !== 200 || /Login/.test(page.url())) throw new Error(page.url());
      const open = sql(`SELECT TOP 1 Id FROM Bills WHERE Id IN (${bills}) AND Status = 'Unpaid'`); await visit(page, '/Billing/Pay/' + open); const form = await page.locator('main form[method=post]').first().evaluate(f => Object.fromEntries(new FormData(f)));
      await page.request.post(base + '/Billing/Pay', { form: { ...form, Amount: '100', PaymentMethod: 'Cash' } }); if (sql(`SELECT Status FROM Bills WHERE Id = ${open}`) !== 'Paid') throw new Error('not paid');
    });
    await attempt('the browser hangs up while it sends: a patient is saved once or not at all', async () => {
      const desk = await signIn(browser, 'receptionist'), name = 'Hangup' + Date.now(); await visit(desk, '/Patient/Create'); const form = await desk.locator('main form[method=post]').first().evaluate(f => Object.fromEntries(new FormData(f)));
      const send = ms => desk.request.post(base + '/Patient/Create', { timeout: ms, form: { ...form, 'Patient.FirstName': 'Synthetic', 'Patient.LastName': name, 'Patient.Email': name + '@example.com', 'Patient.Phone': '03008887777', 'Patient.DateOfBirth': '1980-01-01', 'Patient.Gender': 'Male' } }).catch(() => null);
      await send(5); await send(15000); await wait(1000); const n = sql(`SELECT COUNT(*) FROM Patients WHERE LastName = '${name}'`); if (n !== '1') throw new Error(n + ' patients after hanging up once and sending again');
    });
    await attempt('two copies of a page out of date: a form without a valid token is refused with a message', async () => { const r = await page.request.post(base + '/Billing/Pay', { form: { BillId: bills[0], Amount: '1', PaymentMethod: 'Cash' }, maxRedirects: 0 }); if (r.status() === 200 || r.status() >= 500 || r.status() === 302 && !/Login|Error/.test(r.headers().location)) throw new Error(String(r.status())); });
    await attempt('nothing technical is shown for an address that does not exist or a number that makes no sense', async () => { for (const u of ['/NoSuchPage', '/Patient/Details/999999999', '/Patient/Details/abc', '/Billing/Details/-1', "/Report?reportKey=R1&startDate=x'"]) { const r = await page.goto(base + u), text = await page.content(); if (r.status() >= 500 || leak.test(text)) throw new Error(`${u}: ${r.status()}`); } });
  } finally {
    try { master(`IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '${db}' AND state_desc = 'OFFLINE') ALTER DATABASE [${db}] SET ONLINE`); } catch { /* already there */ }
    if (browser) await browser.close(); if (program && !program.ended) await kill();
    if (process.env.MEDYX_RESULTS) fs.writeFileSync(path.join(process.env.MEDYX_RESULTS, 'reliability.log'), log.join(''));
  }
  finish('reliability');
})().catch(e => { console.error(e); process.exit(2); });
