// Medicine safety: reference data, links, allergy verification, and people acting at the same moment. Runs after clinical.js.
// The reference is invented and is taken out of use at the end.
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, attempt, finish, message, visit, send, has, local, sql } = require('./common');
const stamp = Date.now().toString().slice(-6);
const { patientId } = JSON.parse(fs.readFileSync(path.join(resultsDir, 'journey.json')));
const reference = version => ({ name: 'reference.json', mimeType: 'application/json', buffer: Buffer.from(fs.readFileSync(path.join(__dirname, 'fixtures', 'reference-synthetic.json'), 'utf8').replace('VERSION', version)) });
(async () => {
  const browser = await open();
  const people = [];
  for (const r of ['doctor', 'doctor2', 'nurse', 'nurse2', 'pharmacist', 'admin', 'receptionist']) people.push(await signIn(browser, r));
  const [doctor, doctor2, nurse, nurse2, pharmacist, admin, reception] = people;
  // Sends a form of the open page without leaving it: two people can do this at the same instant.
  const post = (page, url, fields) => page.evaluate(async ([u, f]) => {
    const token = document.querySelector('input[name=__RequestVerificationToken]').value;
    const r = await fetch(u, { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: new URLSearchParams({ ...f, __RequestVerificationToken: token }) });
    const d = new DOMParser().parseFromString(await r.text(), 'text/html'); return [r.status, [...d.querySelectorAll('.alert')].map(a => a.textContent.trim().replace(/\s+/g, ' ')).join(' | ')];
  }, [url, fields]);
  const [first, second] = sql(`SELECT TOP 2 Id FROM Medicines WHERE IsActive = 1 AND Name NOT LIKE '%paracetamol%' AND Id NOT IN (SELECT MedicineId FROM ControlledMedicines WHERE EndedAt IS NULL) AND HospitalId = (SELECT TOP 1 HospitalId FROM MedicationOrders WHERE PatientId = ${patientId}) ORDER BY Id DESC`).split(/\s+/);
  const importFile = async (page, file) => { await visit(page, '/MedicineReference'); await page.setInputFiles('input[name=file]', file); return send(page, 'Import', { licenceConfirmed: true }); };
  const row = page => page.locator('tr', { hasText: 'Synthetic reference (test only) ' + stamp });
  const press = async (page, action, fields = {}) => { const f = row(page).locator(`form[action*="${action}"]`); for (const [k, v] of Object.entries(fields)) await f.locator(`[name=${k}]`).fill(v); await Promise.all([page.waitForNavigation(), f.locator('button').click()]); return message(page); };

  // ── Reference data ──
  await attempt('a file that is no reference is refused', async () => has(await importFile(pharmacist, { name: 'x.json', mimeType: 'application/json', buffer: Buffer.from('{"name":"x"') }), 'not valid JSON'));
  await attempt('pharmacist imports an edition, which has no effect yet', async () => { has(await importFile(pharmacist, reference(stamp)), 'no effect until'); has(await row(pharmacist).innerText(), 'Imported'); });
  await attempt('the same edition is not imported twice', async () => has(await importFile(pharmacist, reference(stamp)), 'already been imported'));
  await attempt('the importer cannot approve it', async () => has(await press(pharmacist, 'Approve', { authority: 'Test', note: 'Test' }), 'A different person'));
  await attempt('an administrator cannot approve it', async () => { await visit(admin, '/MedicineReference'); if (await row(admin).locator('form').count()) throw new Error('form offered'); const [status, text] = await post(admin, '/MedicineReference/Activate', { id: sql(`SELECT Id FROM MedicineReferenceSets WHERE Version = '${stamp}'`) }); if (/now in use/.test(text)) throw new Error(status + text); });
  await attempt('a doctor approves it and puts it in use', async () => { await visit(doctor, '/MedicineReference'); has(await press(doctor, 'Approve', { authority: 'Automated test', note: 'Synthetic' }), 'approved'); has(await press(doctor, 'Activate'), 'now in use'); });
  await attempt('its content can be searched', async () => { await row(doctor).locator('a').first().click(); await doctor.waitForLoadState(); await doctor.fill('main input[name=q]', 'synthetictwo'); await Promise.all([doctor.waitForNavigation(), doctor.locator('main form button').first().click()]); has(await doctor.locator('main').innerText(), 'Synthetic medicine two'); });
  await attempt('a code that is not in the reference is refused', async () => { await visit(pharmacist, '/MedicineReference/Links'); has((await post(pharmacist, '/MedicineReference/Link', { medicineId: first, codeSystem: 'SYNTHETIC', code: 'S-404' }))[1], 'No reference in use'); });
  await attempt('typing a name offers the entries of the reference', async () => {
    await visit(pharmacist, '/MedicineReference/Links'); await pharmacist.locator('[data-reference-code]').first().pressSequentially('synthetic medicine', { delay: 20 });
    await pharmacist.waitForFunction(() => document.querySelectorAll('#referenceItems option').length === 2).catch(() => {}); return await pharmacist.locator('#referenceItems option').count() === 2;
  });
  await attempt('pharmacist links two medicines', async () => { for (const [id, code] of [[first, 'S-1'], [second, 'S-2']]) has((await post(pharmacist, '/MedicineReference/Link', { medicineId: id, codeSystem: 'SYNTHETIC', code }))[1], 'linked'); });
  await attempt('a doctor cannot link medicines', async () => { const [status, text] = await post(doctor, '/MedicineReference/Link', { medicineId: first, codeSystem: 'SYNTHETIC', code: 'S-2' }); return !/Medicine linked/.test(text); });

  // ── Orders ──
  sql(`UPDATE MedicationOrders SET Status = 'Completed' WHERE PatientId = ${patientId} AND Status IN ('Active','Awaiting authorisation') AND MedicineId IN (${first},${second})`);
  const order = async (medicine, extra = {}) => {
    await visit(doctor, `/Orders/Create?patientId=${patientId}&orderType=Medication`);
    const t = new Date(Date.now() + 5 * 60000), at = String(t.getHours()).padStart(2, '0') + ':' + String(t.getMinutes()).padStart(2, '0');
    return send(doctor, 'main', { MedicineId: medicine, Dose: '1 test unit', Route: 'Oral', Frequency: 'Once daily', ScheduleTimes: at, StartAt: local(new Date()), ClinicalReason: 'Synthetic', ...extra }, 'text=Place order');
  };
  let orderId;
  await attempt('the first medicine is ordered', async () => { const m = await order(first, { OverrideReason: 'Synthetic' }).catch(() => order(first)); has(m, 'was placed'); orderId = sql(`SELECT MAX(Id) FROM MedicationOrders WHERE PatientId = ${patientId}`); });
  await attempt('the interaction of the reference stops the second one', async () => { const m = await order(second); if (/was placed/.test(m)) throw new Error('placed'); has(await doctor.locator('main').innerText(), 'Synthetic interaction, not clinical.'); });

  // ── The same moment ──
  await attempt('two nurses record the same dose at once: one is kept', async () => {
    // The first dose after the start of the order. Shortly before midnight that is tomorrow.
    const due = sql(`SELECT CONVERT(varchar(16), DATEADD(day, CASE WHEN d < DATEADD(minute, -1, StartAt) THEN 1 ELSE 0 END, d), 126) FROM (SELECT StartAt, CAST(CAST(StartAt AS date) AS datetime) + CAST(ScheduleTimes AS datetime) d FROM MedicationOrders WHERE Id = ${orderId}) x`);
    await Promise.all([nurse, nurse2].map(n => visit(n, '/Emar/Chart/' + patientId)));
    const dose = { OrderId: orderId, ScheduledAt: due, Outcome: 'Given', ManualCheck: 'true' };
    const replies = (await Promise.all([nurse, nurse2, nurse, nurse2].map(n => post(n, '/Emar/Record', dose)))).map(r => r[1]);
    const count = sql(`SELECT COUNT(*) FROM MedicationAdministrations WHERE MedicationOrderId = ${orderId}`);
    if (count !== '1') throw new Error(`${count} records: ${replies.join(' / ')}`);
    // The same form sent again shows the result of the first one, so one nurse may read "Dose recorded." twice; the other one is refused both times.
    const kept = [[0, 2], [1, 3]].map(own => own.some(i => /^Dose recorded/.test(replies[i]))), refused = r => /recorded by someone else|already been recorded/.test(r);
    if (kept[0] === kept[1] || !(kept[0] ? [1, 3] : [0, 2]).every(i => refused(replies[i])) || replies.some(r => !refused(r) && !/^Dose recorded/.test(r))) throw new Error(replies.join(' / '));
  });
  // V66: the ward list counts open doses of the last 24 hours, so today's chart shows them too, with their date.
  await attempt('a late dose of yesterday is on today\'s chart and can be recorded', async () => {
    const due = new Date(Date.now() - 23 * 3600e3); due.setSeconds(0, 0);
    if (due.getDate() === new Date().getDate()) { console.log('      (between 23:00 and midnight there is no such dose: not checked)'); return; }
    const before = sql(`SELECT CONCAT(ScheduleTimes, '|', CONVERT(varchar(19), StartAt, 126)) FROM MedicationOrders WHERE Id = ${orderId}`).split('|'), at = local(due);
    sql(`UPDATE MedicationOrders SET ScheduleTimes = '${at.slice(11)}', StartAt = '${at}:00' WHERE Id = ${orderId}`);
    try {
      await visit(nurse, '/Emar/Chart/' + patientId); const row = nurse.locator('tr.dose-row.Overdue', { hasText: at.slice(11) }).filter({ hasText: at.slice(8, 10) + '-' }); await row.first().waitFor();
      const reply = await post(nurse, '/Emar/Record', { OrderId: orderId, ScheduledAt: at, Outcome: 'Withheld', Reason: 'Synthetic' }); has(reply[1], 'Dose recorded');
      await visit(nurse, '/Emar/Chart/' + patientId); if (await row.count()) throw new Error('the recorded dose is still shown as late');
    } finally { sql(`DELETE FROM MedicationAdministrations WHERE MedicationOrderId = ${orderId} AND ScheduledAt = '${at}:00'; UPDATE MedicationOrders SET ScheduleTimes = '${before[0]}', StartAt = '${before[1]}' WHERE Id = ${orderId}`); }
  });
  await attempt('two nurses record the same as-needed dose at once: one is kept', async () => {
    sql(`UPDATE MedicationOrders SET IsPrn = 1, ScheduleTimes = '' WHERE Id = ${orderId}`);
    const replies = (await Promise.all([nurse, nurse2, nurse, nurse2].map(n => post(n, '/Emar/Record', { OrderId: orderId, Outcome: 'Given', ManualCheck: 'true' })))).map(r => r[1]);
    const count = sql(`SELECT COUNT(*) FROM MedicationAdministrations WHERE MedicationOrderId = ${orderId} AND ScheduledAt IS NULL`);
    if (count !== '1') throw new Error(`${count} records: ${replies.join(' / ')}`);
  });
  const substance = 'Synthetol ' + stamp;
  await attempt('a doctor and a nurse record the same allergy at once: one is kept', async () => {
    await Promise.all([doctor, nurse].map(n => visit(n, '/ClinicalChart/Chart/' + patientId)));
    const replies = (await Promise.all([[doctor, substance], [nurse, substance.toLowerCase() + '.'], [doctor, substance]].map(([n, s]) => post(n, '/ClinicalChart/AddAllergy', { patientId, substance: s, allergyType: 'Medication', severity: 'Mild', reaction: 'Synthetic' })))).map(r => r[1]);
    const count = sql(`SELECT COUNT(*) FROM PatientAllergyReviews WHERE PatientId = ${patientId} AND IsActive = 1 AND SubstanceKey = '${substance.toLowerCase()}'`);
    if (count !== '1') throw new Error(`${count} records: ${replies.join(' / ')}`);
  });

  // ── Verification ──
  const allergy = page => page.locator('#overview tr', { hasText: substance }).first();
  const inRow = async (page, action, fields) => { await visit(page, '/ClinicalChart/Chart/' + patientId); await allergy(page).locator('summary').click(); const f = allergy(page).locator(`form[action*="${action}"]`); for (const [k, v] of Object.entries(fields)) { const e = f.locator(`[name=${k}]`); if (await e.evaluate(x => x.tagName) === 'SELECT') await e.selectOption(v); else await e.fill(v); } await Promise.all([page.waitForNavigation(), f.locator('button').click()]); return message(page); };
  await attempt('a new allergy is unverified; a nurse cannot verify it', async () => { await visit(nurse, '/ClinicalChart/Chart/' + patientId); has(await allergy(nurse).innerText(), 'Unverified'); return await allergy(nurse).locator('form[action*="VerifyAllergy"]').count() === 0; });
  await attempt('a pharmacist verifies it', async () => { has(await inRow(pharmacist, 'VerifyAllergy', { status: 'Verified', basis: 'Synthetic letter' }), 'Verification saved'); has(await allergy(pharmacist).innerText(), 'Verified by'); });
  await attempt('a changed reaction must be verified again and the history shows it', async () => { has(await inRow(doctor, 'UpdateAllergy', { reaction: 'Other', severity: 'Severe' }), 'verified again'); await allergy(doctor).locator('summary').click(); has(await allergy(doctor).innerText(), 'Before: Mild, Synthetic'); });
  await attempt('the allergy is closed again', async () => has(await inRow(doctor, 'AllergyStatus', { status: 'Entered in error', reason: 'Test finished' }), 'updated'));

  // ── Rights, clean-up ──
  await attempt('reception has no access to the reference', async () => { const r = await visit(reception, '/MedicineReference'); return /AccessDenied/.test(reception.url()) || r.status() === 403; });
  await attempt('the reference is taken out of use', async () => {
    for (const id of [first, second]) await post(pharmacist, '/MedicineReference/Unlink', { medicineId: id });
    await visit(doctor, '/MedicineReference'); has(await press(doctor, 'Retire', { reason: 'Test finished' }), 'no longer in use');
    sql(`UPDATE MedicationOrders SET Status = 'Completed' WHERE Id = ${orderId}`);
  });
  const problems = [doctor, doctor2, nurse, nurse2, pharmacist, admin, reception].flatMap(p => p.problems);
  check('no script or server errors', problems.length === 0, problems.join(' ; '));
  await browser.close(); finish('medication-safety');
})();
