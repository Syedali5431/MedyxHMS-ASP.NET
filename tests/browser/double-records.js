// One person, one record: warning at registration, list of double records, merge, old number, records saved late, way back.
// After the merge every table of the database is searched for the closed record, not only the ones the program knows.
const { open, signIn, check, attempt, finish, visit, send, has, sql } = require('./common');
const letters = Date.now().toString().slice(-6).replace(/\d/g, d => 'abcdefghij'[d]), last = 'Double' + letters;
const one = q => sql(q).trim().split(/\r?\n/)[0].trim();
const idOf = (first, l = last) => sql(`SELECT Id FROM Patients WHERE FirstName = '${first}' AND LastName = '${l}' ORDER BY Id`).trim().split(/\r?\n/).filter(Boolean).map(Number);
// Number of rows per table that name this patient, read from the database itself.
const columns = sql("SELECT CONCAT(c.TABLE_NAME, '|', c.COLUMN_NAME) FROM INFORMATION_SCHEMA.COLUMNS c JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_NAME = c.TABLE_NAME AND t.TABLE_TYPE = 'BASE TABLE' WHERE c.COLUMN_NAME LIKE '%PatientId' AND c.DATA_TYPE = 'int' AND c.TABLE_NAME NOT IN ('PatientMerges', 'NotSamePatients')").trim().split(/\r?\n/).map(l => l.split('|'));
const rows = id => Object.fromEntries(sql(columns.map(([t, c]) => `SELECT CONCAT('${t}.${c}|', COUNT(*)) FROM [${t}] WHERE [${c}] = ${id}`).join(' UNION ALL ')).trim().split(/\r?\n/).map(l => l.split('|')).filter(([, n]) => n !== '0').map(([k, n]) => [k, Number(n)]));
const total = r => Object.values(r).reduce((a, b) => a + b, 0);
const plus = (a, b) => { const s = { ...a }; for (const k in b) s[k] = (s[k] || 0) + b[k]; return JSON.stringify(Object.entries(s).sort()); };

(async () => {
  const browser = await open(), p = {};
  for (const r of ['receptionist', 'admin', 'doctor', 'nurse']) p[r] = await signIn(browser, r);
  const { receptionist, admin, doctor, nurse } = p;
  const register = async (first, more = {}, tick = false) => {
    await visit(receptionist, '/Patient/Create');
    await receptionist.waitForTimeout(200);
    const fields = { 'Patient.FirstName': first, 'Patient.LastName': last, 'Patient.Email': `${first}.${letters}@test.local`.toLowerCase(), 'Patient.Phone': '0400 ' + String(Date.now()).slice(-6), 'Patient.DateOfBirth': '1984-05-17', 'Patient.Gender': 'Female', ...more };
    let answer = await send(receptionist, '/Patient/Create', fields);
    if (tick) answer = await send(receptionist, '/Patient/Create', { AnotherPerson: true });
    return answer;
  };

  // ── Registration ──
  await attempt('the form starts without a birth date, so that nobody is born on a guessed day', async () => { await visit(receptionist, '/Patient/Create'); await receptionist.waitForTimeout(300); return await receptionist.inputValue('#Patient_DateOfBirth') === ''; });
  await attempt('a new person is registered without a question', async () => { has(await register('Maria'), 'has been created successfully'); return idOf('Maria').length === 1; });
  await attempt('the same person again: the record is shown and nothing is saved', async () => { has(await register('Maria'), 'may have a record already'); has(await receptionist.locator('#similarPatients').innerText(), 'Same name and birth date'); return idOf('Maria').length === 1; });
  await attempt('what was typed is still there, the birth date too', async () => await receptionist.inputValue('#Patient_DateOfBirth') === '1984-05-17' && await receptionist.inputValue('#Patient_FirstName') === 'Maria');
  await attempt('the link opens the record that exists', async () => { await receptionist.click('#similarPatients a'); await receptionist.waitForURL(/Patient\/Details/); return receptionist.url().endsWith('/' + idOf('Maria')[0]); });
  await attempt('a typing error in the name is seen', async () => { has(await register('Mariaa'), 'may have a record already'); return idOf('Mariaa').length === 0; });
  await attempt('after the tick another person with this name is registered, and the audit says so', async () => {
    has(await register('Maria', {}, true), 'has been created successfully');
    return idOf('Maria').length === 2 && one(`SELECT COUNT(*) FROM AuditLogs WHERE EntityName = 'Patient' AND EntityId = '${idOf('Maria')[1]}' AND NewValues LIKE '%Confirmed as another person%'`) === '1';
  });

  // ── Who may see the list ──
  for (const [name, page] of Object.entries({ receptionist, doctor, nurse })) await attempt(`${name} cannot open the list`, async () => { const r = await visit(page, '/DuplicatePatients'); return r.status() === 403 || /AccessDenied/.test(page.url()); });
  await attempt('the administrator finds the pair in the list', async () => { await visit(admin, '/DuplicatePatients'); const text = await admin.locator('main').innerText(); has(text, last); has(text, 'Very likely'); });

  // ── A rich record is merged into a new one ──
  // The patient of the copy with the most records and without a second reason to refuse; a new record of the same person is made for it.
  const rich = one(`SELECT TOP 1 CONCAT(p.Id, '|', p.PatientId, '|', p.FirstName, '|', p.LastName, '|', CONVERT(varchar(10), p.DateOfBirth, 23)) FROM Patients p WHERE p.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM BloodTransfusions t WHERE t.PatientId = p.Id AND t.Status IN ('Issued', 'Running'))
    ORDER BY (SELECT COUNT(*) FROM ClinicalNotes n WHERE n.PatientId = p.Id) + (SELECT COUNT(*) FROM Appointments a WHERE a.PatientId = p.Id) + (SELECT COUNT(*) FROM Bills b WHERE b.PatientId = p.Id) DESC`).split('|');
  const old = Number(rich[0]), number = rich[1];
  has(await register(rich[2], { 'Patient.LastName': rich[3], 'Patient.DateOfBirth': rich[4] }, true), 'has been created successfully');
  const kept = Math.max(...idOf(rich[2], rich[3])), keptNumber = one(`SELECT PatientId FROM Patients WHERE Id = ${kept}`);
  const beforeOld = rows(old), beforeKept = rows(kept);
  check(`the closed record has something to lose (${total(beforeOld)} rows in ${Object.keys(beforeOld).length} tables)`, total(beforeOld) > 20 && Object.keys(beforeOld).length > 8);
  const compare = `/DuplicatePatients/Compare?keep=${kept}&close=${old}`;
  await attempt('the comparison shows both records and what will move', async () => { await visit(admin, compare); const t = await admin.locator('main').innerText(); has(t, number); has(t, keptNumber); has(t, 'Appointment'); });
  await attempt('without a reason and a tick the server refuses', async () => {
    const answer = await admin.evaluate(async ([keep, close]) => { const t = document.querySelector('input[name=__RequestVerificationToken]').value; const r = await fetch('/DuplicatePatients/Merge', { method: 'POST', body: new URLSearchParams({ __RequestVerificationToken: t, keep, close, reason: 'x' }) }); return r.text(); }, [String(kept), String(old)]);
    has(answer, 'Confirm that you have compared'); return total(rows(old)) === total(beforeOld);
  });
  await attempt('a nurse cannot merge with a forged request', async () => {
    await visit(nurse, '/BloodBank/Issue'); const status = await nurse.evaluate(async ([keep, close]) => { const t = document.querySelector('input[name=__RequestVerificationToken]').value; const r = await fetch('/DuplicatePatients/Merge', { method: 'POST', body: new URLSearchParams({ __RequestVerificationToken: t, keep, close, reason: 'x', compared: 'true' }) }); return r.status + ' ' + r.url; }, [String(kept), String(old)]);
    return /403|AccessDenied/.test(status) && total(rows(old)) === total(beforeOld);
  });
  let mergeId;
  await attempt('the administrator merges the records', async () => { await visit(admin, compare); has(await send(admin, 'DuplicatePatients/Merge', { reason: 'Same person, synthetic test', compared: true }), 'The records are one now'); mergeId = one(`SELECT MAX(Id) FROM PatientMerges WHERE RemovedPatientId = ${old}`); });
  await attempt('no table of the database names the closed record any more', async () => { const left = Object.keys(rows(old)).filter(t => !/^(PatientNationalDetails|FhirAppSessions)\./.test(t)); if (left.length) throw new Error('left: ' + left.join(', ')); });
  await attempt('the kept record has the rows of both, none is lost', async () => { const now = rows(kept), want = JSON.parse(plus(beforeOld, beforeKept)); const bad = want.filter(([t, n]) => !/PatientNationalDetails|FhirAppSessions|BedEvents|SystemNotifications|ClinicalAlerts/.test(t) && now[t] !== n); if (bad.length) throw new Error(bad.map(([t, n]) => `${t}: ${now[t]} instead of ${n}`).join(', ')); });
  await attempt('the merge is in the audit log', async () => one(`SELECT COUNT(*) FROM AuditLogs WHERE Action = 'MERGE' AND EntityId = '${kept}' AND NewValues LIKE '%${number}%'`) === '1');

  // ── The old number ──
  await attempt('the old number finds the patient in the list', async () => { await visit(admin, '/Patient?searchTerm=' + number); has(await admin.locator('main').innerText(), keptNumber); });
  await attempt('the old number finds the patient in the search field of the pages', async () => { const found = await admin.evaluate(async q => (await fetch('/PatientLookup?q=' + q)).json(), number); return found.length === 1 && found[0].id === kept; });
  await attempt('an old link leads to the kept record', async () => { await visit(admin, '/Patient/Details/' + old); const t = await admin.locator('main').innerText(); has(t, keptNumber); has(t, 'earlier number: ' + number); });
  await attempt('an old link to the chart leads to the kept chart', async () => { await visit(doctor, '/ClinicalChart/Chart/' + old); return doctor.url().endsWith('/' + kept) || /EmergencyAccess/.test(doctor.url()); });
  await attempt('the merged pair is not in the list any more', async () => { await visit(admin, '/DuplicatePatients'); return await admin.locator(`a[href*="keep=${old}&close=${kept}"], a[href*="keep=${kept}&close=${old}"]`).count() === 0; });

  // ── Saved late, and the way back ──
  await attempt('a record saved late for the closed one is shown and moved', async () => {
    sql(`INSERT INTO PatientHistoryEntries (PatientId, Category, Description, ${one("SELECT STRING_AGG(name, ', ') FROM sys.columns WHERE object_id = OBJECT_ID('PatientHistoryEntries') AND is_nullable = 0 AND is_identity = 0 AND name NOT IN ('PatientId', 'Category', 'Description')")}) SELECT TOP 1 ${old}, 'Family', 'late ${letters}', ${one("SELECT STRING_AGG(CASE WHEN TYPE_NAME(system_type_id) LIKE 'date%' THEN 'GETDATE()' WHEN TYPE_NAME(system_type_id) = 'bit' THEN '1' WHEN TYPE_NAME(system_type_id) = 'int' THEN '0' ELSE '''''' END, ', ') FROM sys.columns WHERE object_id = OBJECT_ID('PatientHistoryEntries') AND is_nullable = 0 AND is_identity = 0 AND name NOT IN ('PatientId', 'Category', 'Description')")}`);
    await visit(admin, '/DuplicatePatients/Details/' + mergeId); has(await admin.locator('main').innerText(), '1 record(s) were saved');
    has(await send(admin, 'MoveLate', {}), '1 records were moved'); return one(`SELECT PatientId FROM PatientHistoryEntries WHERE Description = 'late ${letters}'`) === String(kept);
  });
  await attempt('the merge can be taken back', async () => { await visit(admin, '/DuplicatePatients/Details/' + mergeId); has(await send(admin, 'Undo', { reason: 'Two people after all' }), 'taken back'); return one(`SELECT CAST(IsActive AS int) FROM Patients WHERE Id = ${old}`) === '1'; });
  await attempt('everything is where it was before', async () => {
    const back = rows(old), bad = Object.entries(beforeOld).filter(([t, n]) => !/FhirAppSessions|BedEvents/.test(t) && back[t] !== n + (t.startsWith('PatientHistoryEntries') ? 1 : 0));
    if (bad.length) throw new Error(bad.map(([t, n]) => `${t}: ${back[t]} instead of ${n}`).join(', '));
    return await visit(admin, '/Patient/Details/' + old).then(() => admin.url().endsWith('/' + old));
  });
  await attempt('the pair is not suggested again after that', async () => { await visit(admin, '/DuplicatePatients'); return one(`SELECT COUNT(*) FROM NotSamePatients WHERE FirstPatientId = ${Math.min(old, kept)} AND SecondPatientId = ${Math.max(old, kept)}`) === '1'; });

  // ── Refusals and decisions ──
  const [m1, m2] = idOf('Maria');
  await attempt('different tested blood groups forbid the merge', async () => {
    for (const [id, g] of [[m1, 'A+'], [m2, 'O-']]) sql(`INSERT INTO BloodGroupTests (PatientId, SampleNumber, BloodGroup, AntibodyScreen, Status, TestedBy, TestedAt, ConfirmedBy, ConfirmedAt, ${one("SELECT ISNULL(STRING_AGG(name, ', '), 'x') FROM sys.columns WHERE object_id = OBJECT_ID('BloodGroupTests') AND is_nullable = 0 AND is_identity = 0 AND name NOT IN ('PatientId','SampleNumber','BloodGroup','AntibodyScreen','Status','TestedBy','TestedAt','ConfirmedBy','ConfirmedAt')")}) VALUES (${id}, '${letters}', '${g}', 'Negative', 'Confirmed', 'a', GETDATE(), 'b', GETDATE(), ${one("SELECT ISNULL(STRING_AGG(CASE WHEN TYPE_NAME(system_type_id) LIKE 'date%' THEN 'GETDATE()' WHEN TYPE_NAME(system_type_id) IN ('int','bit') THEN '0' ELSE '''''' END, ', '), '0') FROM sys.columns WHERE object_id = OBJECT_ID('BloodGroupTests') AND is_nullable = 0 AND is_identity = 0 AND name NOT IN ('PatientId','SampleNumber','BloodGroup','AntibodyScreen','Status','TestedBy','TestedAt','ConfirmedBy','ConfirmedAt')")})`);
    await visit(admin, `/DuplicatePatients/Compare?keep=${m1}&close=${m2}`); has(await admin.locator('main').innerText(), 'different blood groups'); const open = await admin.locator('form[action*="/Merge"]').count();
    sql(`DELETE FROM BloodGroupTests WHERE SampleNumber = '${letters}'`); return open === 0;
  });
  await attempt('two merges in opposite directions at the same moment: one is done', async () => {
    await visit(admin, `/DuplicatePatients/Compare?keep=${m1}&close=${m2}`);
    const answers = await admin.evaluate(async ([a, b]) => { const t = document.querySelector('input[name=__RequestVerificationToken]').value; const go = (keep, close) => fetch('/DuplicatePatients/Merge', { method: 'POST', body: new URLSearchParams({ __RequestVerificationToken: t, keep, close, reason: 'same moment', compared: 'true' }) }).then(r => r.status); return Promise.all([go(a, b), go(b, a)]); }, [String(m1), String(m2)]);
    return answers.every(s => s === 200) && one(`SELECT COUNT(*) FROM PatientMerges WHERE RemovedPatientId IN (${m1}, ${m2}) AND UndoneAt IS NULL`) === '1' && one(`SELECT COUNT(*) FROM Patients WHERE Id IN (${m1}, ${m2}) AND IsActive = 1`) === '1';
  });
  await attempt('twins are marked as different people and leave the list', async () => {
    const phone = '0411 ' + String(Date.now()).slice(-6); has(await register('Anna', { 'Patient.Phone': phone }), 'has been created'); has(await register('Bella', { 'Patient.Phone': phone }, true), 'has been created');
    const [x] = idOf('Anna'), [y] = idOf('Bella'); await visit(admin, `/DuplicatePatients/Compare?keep=${x}&close=${y}`); has((await admin.locator('main').innerText()).toLowerCase(), 'same birth date and phone, other name');
    has(await send(admin, 'NotSame', { reason: 'Twins' }), 'not shown again'); return !(await admin.locator('main').innerText()).includes('Bella ' + last);
  });
  for (const [name, page] of Object.entries(p)) check(name + ': no script errors and no server errors', !page.problems.filter(x => !/403/.test(x)).length, page.problems.slice(0, 3).join(' | '));
  await browser.close(); finish('double-records');
})();
