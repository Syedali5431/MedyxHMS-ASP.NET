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
  await attempt('no button leads to a closed page: confidential chart, booking for nurses, deleted appointment', async () => {
    const desk = await signIn(browser, 'receptionist'), nurse = await signIn(browser, 'nurse'), id = sql("SELECT TOP 1 Id FROM Patients p WHERE IsActive = 1 AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id AND r.IsActive = 1) ORDER BY CreatedDate DESC").trim();
    const link = `main a[href$="/Patient/Details/${id}"]`, number = sql('SELECT PatientId FROM Patients WHERE Id = ' + id).trim(), look = async p => { await p.goto(base + '/Patient?searchTerm=' + number); return p.locator(link).count(); };
    if (!await look(desk)) throw new Error('no link before');
    sql(`INSERT INTO PatientRestrictions (PatientId, Reason, IsActive, SetBy, SetAt, RemovedBy) VALUES (${id}, 'Synthetic test of links', 1, 'somebody', GETDATE(), '')`);
    try { if (await look(desk) || !/Confidential/.test(await desk.locator('main table').innerText())) throw new Error('the front desk is offered a closed page'); if (!await look(nurse)) throw new Error('a nurse cannot ask for emergency access any more'); }
    finally { sql("DELETE FROM PatientRestrictions WHERE Reason = 'Synthetic test of links'"); }
    const kase = sql("SELECT TOP 1 Id FROM SpecialtyCases WHERE PatientId NOT IN (SELECT PatientId FROM PatientRestrictions WHERE IsActive = 1) ORDER BY Id DESC").trim(); await nurse.goto(base + '/Specialty/Case/' + kase); if (!/Specialty\/Case/.test(nurse.url()) || await nurse.locator('a[href^="/Appointment/Create"]').count()) throw new Error('nurse is offered booking');
    sql(`INSERT INTO SystemNotifications (UserId, Title, Message, Type, RelatedEntityType, RelatedEntityId, IsRead, CreatedAtUtc) VALUES (${user}, 'Synthetic link test', 'x', 'Info', 'Appointment', '99999999', 0, GETUTCDATE())`);
    try { await desk.goto(base + '/Notifications'); if (!/Synthetic link test/.test(await desk.locator('main').innerText())) throw new Error('notice missing'); if (await desk.locator('a[href*="99999999"]').count()) throw new Error('link to a deleted appointment'); } finally { sql("DELETE FROM SystemNotifications WHERE Title = 'Synthetic link test'"); }
  });
  await browser.close(); finish('permissions');
})().catch(e => { console.error(e); process.exit(1); });
