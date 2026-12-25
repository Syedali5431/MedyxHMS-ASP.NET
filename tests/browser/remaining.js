// The addresses that were left over when the request log of all other suites was compared with the list of all addresses.
const { base, open, signIn, attempt, finish, visit, sql, password } = require('./common');
const stamp = String(Date.now()).slice(-7), one = q => sql(q).split('\n')[0].trim(), same = (is, want, what) => { if (String(is) !== String(want)) throw new Error(`${what}: ${is} instead of ${want}`); };
(async () => {
  const browser = await open(), admin = await signIn(browser, 'admin'), nurse = await signIn(browser, 'nurse');
  const setting = async (key, value, work) => { const id = one(`SELECT Id FROM Settings WHERE [Key] = '${key}'`), before = one(`SELECT [Value] FROM Settings WHERE [Key] = '${key}'`); sql(`UPDATE Settings SET [Value] = '${value}' WHERE [Key] = '${key}'`); try { await work(); } finally { if (id) sql(`UPDATE Settings SET [Value] = '${before}' WHERE Id = ${id}`); } };

  await attempt('list of beds for other programs: the beds of the own hospital, none for a visitor', async () => {
    const r = await nurse.request.get(base + '/api/beds'), beds = await r.json(); same(r.status(), 200, 'answer');
    same(beds.length, one("SELECT COUNT(*) FROM Beds b JOIN Wards w ON w.Id = b.WardId WHERE b.IsActive = 1 AND w.HospitalId = 1"), 'beds');
    same(beds.filter(b => b.status === 'Occupied').length, one("SELECT COUNT(*) FROM Beds b JOIN Wards w ON w.Id = b.WardId WHERE b.IsActive = 1 AND w.HospitalId = 1 AND b.Status = 'Occupied'"), 'occupied');
    const guest = await fetch(base + '/api/beds', { redirect: 'manual' }); if (guest.status === 200) throw new Error('open for visitors');
  });
  await attempt('settings for apps of the old kind: closed when switched off, no secrets when switched on', async () => {
    const ask = () => Promise.all([fetch(base + '/App/Index', { method: 'POST' }), fetch(base + '/api/v2/app/config', { headers: { Authorization: 'Bearer none' } })]);
    for (const p of ['/api/v2/app/config', '/api/v1/app']) same((await fetch(base + p, { method: 'POST' })).status, 401, p + ' without a header');
    await setting('MobileAPI', 'false', async () => { for (const r of await ask()) same(r.status, 503, r.url); });
    await setting('MobileAPI', 'true', async () => { for (const r of await ask()) { same(r.status, 200, r.url); const t = await r.text(); if (/secret|password|connection|webhook/i.test(t) || !/http/.test(t)) throw new Error(t.slice(0, 200)); } });
  });
  await attempt('payment provider: a message without a valid signature changes nothing', async () => {
    const count = () => one("SELECT CONCAT((SELECT COUNT(*) FROM Payments), '|', (SELECT SUM(PaidAmount) FROM Bills))"), before = count();
    for (const g of ['stripe', 'razorpay', 'nobody', '']) for (const method of ['GET', 'POST']) same((await fetch(`${base}/Billing/GatewayCallback?gateway=${g}&id=1&status=paid`, { method })).status, 400, method + ' ' + g);
    same(count(), before, 'payments');
  });
  await attempt('payment provider settings: saved, the secret is not shown and stays when the field is left empty', async () => {
    const rows = JSON.parse(sql("SELECT Id, [Key] AS k, [Value] AS v FROM Settings WHERE [Key] LIKE 'Payment:%' FOR JSON PATH", true) || '[]'), key = 'synthetic_public_' + stamp, secret = 'synthetic_secret_' + stamp;
    const value = k => one(`SELECT [Value] FROM Settings WHERE [Key] = '${k}'`);
    const save = async fields => { await visit(admin, '/Billing/GatewaySettings'); for (const [n, v] of Object.entries(fields)) { const f = admin.locator(`[name="${n}"]`).first(); await f.evaluate((e, v) => { e.value = v; }, v); } const [r] = await Promise.all([admin.waitForNavigation(), admin.locator('main form[method=post] button[type=submit]').last().click()]); same(r.status(), 200, 'answer'); };
    try {
      await save({ StripePublishableKey: key, StripeSecretKey: secret }); same(value('Payment:Stripe:PublishableKey'), key, 'key'); const kept = value('Payment:Stripe:SecretKey'); if (!kept) throw new Error('secret not saved');
      if (kept.includes(secret)) throw new Error('the secret is readable in the database'); if ((await admin.content()).includes(secret)) throw new Error('the secret is on the page');
      await save({ StripeSecretKey: '' }); if (!value('Payment:Stripe:SecretKey')) throw new Error('the secret is gone');
      const r = await nurse.request.get(base + '/Billing/GatewaySettings'); if (/StripePublishableKey/.test(await r.text())) throw new Error('open for nurses');
    } finally { sql("DELETE FROM Settings WHERE [Key] LIKE 'Payment:%'" + (rows.length ? ` AND Id NOT IN (${rows.map(r => r.Id)})` : '')); for (const r of rows) sql(`UPDATE Settings SET [Value] = N'${(r.v || '').replace(/'/g, "''")}' WHERE Id = ${r.Id}`); }
  });
  await attempt('mobile interface: own notices and the appointments of today, nothing without a key', async () => {
    await setting('Mobile:Enabled', 'true', async () => {
      const api = base + '/api/mobile/v1', s = await (await fetch(api + '/sign-in', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ user: 'nurse.uat@hospital.com', password, device: 'Rest' + stamp, platform: 'Android' }) })).json(), get = (p, key) => fetch(api + p, { headers: key ? { Authorization: 'Bearer ' + key } : {} });
      try {
        const notes = await (await get('/notifications', s.accessToken)).json(), mine = "FROM SystemNotifications WHERE UserId = (SELECT Id FROM AspNetUsers WHERE Email = 'nurse.uat@hospital.com')";
        same(notes.length, Math.min(50, +one('SELECT COUNT(*) ' + mine)), 'notices'); if (notes.length) same(one(`SELECT COUNT(*) ${mine} AND Id IN (${notes.map(n => n.id)})`), notes.length, 'own notices');
        const day = one("SELECT TOP 1 CONVERT(char(10), AppointmentDate, 23) FROM Appointments WHERE HospitalId = 1 GROUP BY AppointmentDate ORDER BY COUNT(*) DESC"), r = await get('/staff/appointments?day=' + day, s.accessToken); same(r.status, 200, 'appointments'); const list = await r.json();
        same(list.length, Math.min(200, +one(`SELECT COUNT(*) FROM Appointments WHERE HospitalId = 1 AND CAST(AppointmentDate AS date) = '${day}'`)), 'appointments of ' + day);
        for (const p of ['/notifications', '/staff/appointments']) same((await get(p)).status, 401, p);
      } finally { sql(`DELETE FROM MobileSessions WHERE DeviceName = 'Rest${stamp}'`); }
    });
  });
  await attempt('sign-in page of the portal: wrong password refused, patient in, staff sent away, sign-out ends the session', async () => {
    const page = await (await browser.newContext()).newPage(), enter = async (mail, secret) => { await visit(page, '/PatientPortal/Account/Login'); const t = await page.locator('[name=__RequestVerificationToken]').first().inputValue(); return page.request.post(base + '/PatientPortal/Account/Login', { form: { __RequestVerificationToken: t, Email: mail, Password: secret } }); };
    const inside = async () => { const r = await visit(page, '/PatientPortal/Dashboard'); return r.status() === 200 && !/Login/.test(page.url()); };
    if (!/Invalid email or password/.test(await (await enter('nobody' + stamp + '@example.com', 'x')).text())) throw new Error('wrong password'); if (await inside()) throw new Error('open');
    if (!/for patients only/.test(await (await enter('receptionist.uat@hospital.com', password)).text()) || await inside()) throw new Error('staff in the portal');
    await enter('patient.uat@hospital.com', password); if (!await inside()) throw new Error('the patient is not signed in: ' + page.url());
    const copy = await page.context().cookies(), t = await page.locator('[name=__RequestVerificationToken]').first().inputValue(); await page.request.post(base + '/PatientPortal/Account/Logout', { form: { __RequestVerificationToken: t } }); if (await inside()) throw new Error('still signed in');
    await page.context().addCookies(copy); if (await inside()) throw new Error('a copied cookie still works');
  });
  await attempt('forgotten portal password: the same words with and without an account, a wrong link changes nothing', async () => {
    const page = await (await browser.newContext()).newPage(), before = one("SELECT PasswordHash FROM AspNetUsers WHERE Email = 'patient.uat@hospital.com'"), secret = 'Synthetic-' + stamp + 'x';
    const say = async (url, fields) => { await visit(page, url); for (const [n, v] of Object.entries(fields)) await page.locator(`main [name="${n}"], form [name="${n}"]`).first().evaluate((e, v) => { e.value = v; }, v); await Promise.all([page.waitForNavigation(), page.locator('form[method=post] button[type=submit]').last().click()]); return (await page.locator('body').innerText()).replace(/\S+@\S+/g, '').replace(/\s+/g, ' '); };
    for (const [url, extra, want] of [['/PatientPortal/Account/ForgotPassword', {}, 'If an account exists'], ['/PatientPortal/Account/ResetPassword?token=wrong&email=x@example.com', { Token: 'wrong', NewPassword: secret, ConfirmPassword: secret }, 'not valid or has expired']]) {
      const a = await say(url, { Email: 'patient.uat@hospital.com', ...extra }), b = await say(url, { Email: `nobody${stamp}@example.com`, ...extra }); if (!a.includes(want)) throw new Error(a.slice(0, 300)); same(a, b, 'words');
    }
    same(one("SELECT PasswordHash FROM AspNetUsers WHERE Email = 'patient.uat@hospital.com'"), before, 'password');
  });
  await attempt('own report: columns added with the button are saved in the chosen order', async () => {
    const name = 'Synthetic report ' + stamp; await visit(admin, '/SystemManagement/CreateReport'); await admin.locator('[name=ReportName]').fill(name); await admin.locator('[name=ReportType]').evaluate(e => { if (e.tagName === 'SELECT') e.selectedIndex = Math.max(1, [...e.options].findIndex(o => o.value === 'Patient')); else e.value = 'Patient'; });
    const add = admin.locator('[data-call=addField]'), tab = await add.evaluate(e => e.closest('.tab-pane')?.id); if (tab && !await add.isVisible()) await admin.locator(`[data-bs-target="#${tab}"], [href="#${tab}"]`).first().click();
    const rows = admin.locator('#fieldRows tr'); while (await rows.count()) await rows.first().locator('[title=Remove]').click();
    for (const [i, f] of ['fullname', 'city'].entries()) { await add.click(); await rows.nth(i).locator('[id^=fn_]').fill('Synthetic ' + f); await rows.nth(i).locator('[id^=cn_]').fill(f); }
    await rows.nth(1).locator('[title="Move up"]').click(); await Promise.all([admin.waitForNavigation(), admin.locator('button[type=submit][data-call=serializeFields]:visible').first().click()]);
    const got = sql(`SELECT ColumnName FROM ReportFields WHERE TemplateId = (SELECT Id FROM ReportTemplates WHERE Name = '${name}') ORDER BY SortOrder`).trim().split(/\s+/).join(); sql(`UPDATE ReportTemplates SET IsActive = 0 WHERE Name = '${name}'`); same(got, 'city,fullname', 'columns');
  });
  await browser.close(); finish('remaining');
})().catch(e => { console.error(e); process.exit(2); });
