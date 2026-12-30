// Medicines at home and in the hospital: list, admission, move to another ward, order, medicines for home, discharge report.
const { open, signIn, check, attempt, finish, visit, send, has, sql, base } = require('./common');
const stamp = String(Date.now()).slice(-7), one = q => sql(q).trim().split(/\r?\n/)[0].trim(), main = p => p.locator('main').innerText();
const guard = "IF DB_NAME() = 'MedyxHMS' THROW 50000, 'live', 1; ";
(async () => {
  const browser = await open(), p = {};
  for (const r of ['doctor', 'nurse', 'pharmacist', 'receptionist', 'admin']) p[r] = await signIn(browser, r);
  const { doctor, nurse, pharmacist, receptionist, admin } = p;
  // An invented patient in an invented bed of its own.
  const patient = one(`${guard}INSERT Patients (PatientId, FirstName, LastName, Email, Phone, DateOfBirth, Gender, Address, City, State, Country, PostalCode, BloodGroup, EmergencyContactName, EmergencyContactPhone, EmergencyContactRelation, MedicalHistory, Allergies, GuardianName, GuardianPhone, MaritalStatus, Occupation, ProfileImagePath, IsActive, CreatedDate, HasInsurance) VALUES ('MC${stamp}', 'Synthetic', 'Medlist${stamp}', 'mc${stamp}@test.local', '0400', '1950-01-01', 'Female', '', '', '', '', '', '', '', '', '', '', 'Penicillin', '', '', '', '', '', 1, GETDATE(), 0); SELECT SCOPE_IDENTITY()`);
  const [wardA, wardB] = sql('SELECT TOP 2 Id FROM Wards WHERE HospitalId = 1 AND IsActive = 1 ORDER BY Id').trim().split(/\r?\n/).map(s => s.trim());
  const bed = (ward, n) => one(`${guard}INSERT Beds (WardId, BedNumber, Block, Floor, RoomNumber, BedType, DailyCharges, Status, IsActive, IsIsolation, RequiresAdminApproval, CreatedDate) VALUES (${ward}, 'Synthetic-MC${stamp}${n}', '', '', '', 'General', 100, 'Available', 1, 0, 0, GETDATE()); SELECT SCOPE_IDENTITY()`);
  const bedA = bed(wardA, 'a'), bedB = bed(wardB, 'b'), doctorId = one("SELECT TOP 1 Id FROM Doctors WHERE IsActive = 1 ORDER BY CASE WHEN Email LIKE '%uat%' THEN 0 ELSE 1 END, Id");
  await visit(doctor, '/IPD/Create');
  const token = await doctor.locator('[name=__RequestVerificationToken]').first().inputValue();
  await doctor.request.post(base + '/IPD/Create', { form: { __RequestVerificationToken: token, 'Admission.PatientId': patient, 'Admission.DoctorId': doctorId, 'Admission.BedId': bedA, 'Admission.AdmissionType': 'Emergency', 'Admission.AdmissionDate': new Date(Date.now() - 6e5 - new Date().getTimezoneOffset() * 6e4).toISOString().slice(0, 16), 'Admission.Diagnosis': 'Synthetic', 'Admission.DailyCharges': '100' } });
  const stay = one(`SELECT Id FROM IPDAdmissions WHERE PatientId = ${patient}`); if (!(await check('the patient is admitted', /^\d+$/.test(stay)), /^\d+$/.test(stay))) throw new Error('no admission: ' + stay);
  const medicine = one("SELECT TOP 1 CONCAT(Id, '|', Name, ' ', Strength) FROM Medicines WHERE IsActive = 1 AND GenericName LIKE '%metformin%' ORDER BY Id").split('|');
  const list = '/MedicineReconciliation/Patient/' + patient, compare = s => `/MedicineReconciliation/Compare?admissionId=${stay}&stage=${s}`;
  const add = async (who, fields) => { await visit(who, list); return send(who, '/MedicineReconciliation/Add', { source: 'Patient', ...fields }); };
  const row = (page, name) => page.locator('main tbody tr', { hasText: name }).first();
  const decide = async (page, name, value, more = {}) => { const r = row(page, name); await r.locator('select').first().selectOption(value); for (const [k, v] of Object.entries(more)) await r.locator(`[name$=".${k}"]`).fill(v); };
  const save = page => send(page, 'main', {}, 'button:has-text("Save decisions")');

  // ── List ──
  await attempt('the stay reminds that nothing was compared', async () => { await visit(nurse, '/IPD/Details/' + stay); has(await nurse.locator('#medicineCheck').innerText(), 'Not compared since the admission'); return true; });
  await attempt('the patient is in the to-do list', async () => { await visit(pharmacist, '/MedicineReconciliation'); has(await row(pharmacist, 'Medlist' + stamp).innerText(), 'Not compared since the admission'); return true; });
  await attempt('nurse and pharmacist write the home list', async () => {
    has(await add(nurse, { name: medicine[1], dose: '500 mg', frequency: 'Twice daily', takenFor: 'Diabetes' }), 'is on the list');
    has(await add(pharmacist, { name: 'Synthopril 5 mg', dose: '5 mg', frequency: 'Once daily', source: 'Pharmacy' }), 'is on the list');
    has(await add(nurse, { name: 'Synthostatin', dose: '20 mg', frequency: 'At night' }), 'is on the list');
    return one(`SELECT COUNT(*) FROM HomeMedicines WHERE PatientId = ${patient} AND MedicineId = ${medicine[0]} AND GenericName LIKE '%etformin%'`) === '1' && one(`SELECT COUNT(*) FROM HomeMedicines WHERE PatientId = ${patient}`) === '3';
  });
  await attempt('the same medicine twice is refused', async () => { has(await add(nurse, { name: 'metformin 850 mg' }), 'on the list already'); return one(`SELECT COUNT(*) FROM HomeMedicines WHERE PatientId = ${patient}`) === '3'; });
  await attempt('an allergy is shown at once', async () => { await add(nurse, { name: 'Penicillin V' }); has(await main(nurse), 'Recorded allergy to Penicillin'); has(await (async () => { const r = row(nurse, 'Penicillin V'); await r.locator('summary').click(); await r.locator('form[action*="End"] [name=reason]').fill('Synthetic: wrong pack'); await r.locator('form[action*="End"] [name=inError]').selectOption('true'); await Promise.all([nurse.waitForNavigation(), r.locator('form[action*="End"] button').click()]); return main(nurse); })(), 'The entry was closed'); return true; });
  await attempt('the reception cannot open the list', async () => { const r = await visit(receptionist, list); return r.status() === 403 || /AccessDenied/.test(receptionist.url()); });

  // ── Admission ──
  await attempt('a nurse sees the comparison but cannot decide', async () => { await visit(nurse, compare('Admission')); return await nurse.locator('button:has-text("Save decisions")').count() === 0 && await row(nurse, 'Synthopril').locator('select').first().isDisabled(); });
  await attempt('a decision without a reason is refused and what was chosen stays', async () => {
    await visit(doctor, compare('Admission')); await decide(doctor, medicine[1], 'Continue'); await decide(doctor, 'Synthopril', 'Pause'); await decide(doctor, 'Synthostatin', 'Continue'); await doctor.selectOption('#cw', 'Family or carer');
    await save(doctor); has(await doctor.locator('#compareProblem').innerText(), 'Enter a reason');
    return await row(doctor, 'Synthopril').locator('select').first().inputValue() === 'Pause' && await doctor.inputValue('#cw') === 'Family or carer' && one(`SELECT COUNT(*) FROM MedicineReconciliations WHERE PatientId = ${patient}`) === '0';
  });
  await attempt('the new dose appears for a change only', async () => { const dose = row(doctor, 'Synthostatin').locator('[name$=".Dose"]'), before = await dose.isVisible(); await decide(doctor, 'Synthostatin', 'Change'); const after = await dose.isVisible(); await decide(doctor, 'Synthostatin', 'Continue'); return !before && after; });
  await attempt('with a reason it is saved, and what is not ordered is marked', async () => { await decide(doctor, 'Synthopril', 'Pause', { Reason: 'Synthetic: low pressure' }); await save(doctor); has(await main(doctor), 'The medicines were compared'); has(await row(doctor, medicine[1]).innerText(), 'Not ordered'); return true; });
  await attempt('the order form is filled from the decision', async () => {
    await Promise.all([doctor.waitForNavigation(), row(doctor, medicine[1]).locator('a:has-text("Order now")').click()]);
    if (await doctor.inputValue('#mi') !== medicine[0] || await doctor.inputValue('#do') !== '500 mg' || await doctor.inputValue('#fr') !== 'Twice daily') throw new Error('not filled'); has(await send(doctor, 'main', { ScheduleTimes: '08:00, 20:00' }), 'was placed');
    await visit(doctor, '/MedicineReconciliation/Details/' + one(`SELECT Id FROM MedicineReconciliations WHERE PatientId = ${patient}`)); return !(await row(doctor, medicine[1]).innerText()).includes('Not ordered');
  });
  await attempt('the reminder is gone', async () => { await visit(nurse, '/IPD/Details/' + stay); has(await nurse.locator('#medicineCheck').innerText(), 'Compared'); return true; });

  // ── Another ward ──
  await attempt('after a move the comparison is due again', async () => {
    await visit(admin, '/BedManagement'); const t = await admin.locator('[name=__RequestVerificationToken]').first().inputValue(); await admin.request.post(base + '/BedManagement/Transfer', { form: { __RequestVerificationToken: t, fromBedId: bedA, toBedId: bedB } });
    await visit(nurse, '/IPD/Details/' + stay); has(await nurse.locator('#medicineCheck').innerText(), 'Moved to another ward'); return true;
  });
  await attempt('Stop ends the hospital order', async () => {
    await visit(doctor, compare('Transfer')); await decide(doctor, medicine[1], 'Pause', { Reason: 'Synthetic: contrast medium' }); await decide(doctor, 'Synthopril', 'Continue'); await decide(doctor, 'Synthostatin', 'Continue'); await save(doctor);
    return one(`SELECT CONCAT(Status, '|', StopReason) FROM MedicationOrders WHERE PatientId = ${patient}`).startsWith('Stopped|Paused when the medicines were compared: Synthetic: contrast medium');
  });
  await attempt('two doctors at the same moment: one comparison is saved', async () => {
    await visit(doctor, compare('Transfer')); for (const n of [medicine[1], 'Synthopril', 'Synthostatin']) await decide(doctor, n, 'Continue');
    const form = await doctor.locator('main form[method=post]').first().evaluate(f => Object.fromEntries(new FormData(f))), before = Number(one(`SELECT COUNT(*) FROM MedicineReconciliations WHERE IPDAdmissionId = ${stay}`));
    await Promise.all([1, 2, 3].map(() => doctor.request.post(base + '/MedicineReconciliation/Compare', { form })));
    return Number(one(`SELECT COUNT(*) FROM MedicineReconciliations WHERE IPDAdmissionId = ${stay}`)) === before + 1;
  });

  // ── Going home ──
  const extra = one(`${guard}INSERT MedicationOrders (HospitalId, PatientId, EncounterType, EncounterId, MedicineName, GenericName, Dose, Route, Frequency, ScheduleTimes, IsPrn, StartAt, Instructions, Status, PrescriberUserId, PrescriberName, OrderedAt, PharmacistName, StoppedBy, StopReason) VALUES (1, ${patient}, 'IPD', ${stay}, 'Synthocillin 250', '', '250 mg', 'Oral', 'Three times daily', '08:00,14:00,20:00', 0, GETDATE(), '', 'Active', '', 'Synthetic', GETDATE(), '', '', ''); SELECT SCOPE_IDENTITY()`);
  await attempt('the discharge page says that the medicines are open', async () => { await visit(doctor, '/Discharge/Patient?admissionId=' + stay); has(await doctor.locator('#medicineCheck').innerText(), 'have not been decided yet'); return true; });
  await attempt('the medicines for home are decided', async () => {
    await Promise.all([doctor.waitForNavigation(), doctor.locator('#medicineCheck a').click()]);
    await decide(doctor, medicine[1], 'Change', { Dose: '1000 mg', Frequency: 'Twice daily', Reason: 'Synthetic: sugar high' }); await decide(doctor, 'Synthopril', 'Continue'); await decide(doctor, 'Synthostatin', 'Stop', { Reason: 'Synthetic: muscle pain' }); await decide(doctor, 'Synthocillin', 'Continue'); await save(doctor);
    has(await main(doctor), 'The medicines were compared'); return one(`SELECT Status FROM MedicationOrders WHERE Id = ${extra}`) === 'Active' && one(`SELECT COUNT(*) FROM HomeMedicines WHERE PatientId = ${patient} AND Status = 'Taken'`) === '3';
  });
  await attempt('the patient is discharged and the report lists the medicines', async () => {
    await visit(doctor, '/Discharge/Patient?admissionId=' + stay); has(await doctor.locator('#medicineCheck').innerText(), 'are decided'); doctor.once('dialog', d => d.accept());
    await doctor.locator('button:has-text("Discharge and complete report")').click(); const yes = doctor.locator('.modal.show button.btn-primary, .modal.show button.btn-danger, .modal.show [data-confirm-yes]').first(); await yes.waitFor({ timeout: 2500 }).then(() => yes.click()).catch(() => { });
    await doctor.waitForURL(/Discharge\/Details/, { timeout: 15000 }); const text = await main(doctor);
    for (const part of ['MEDICINES AT HOME FROM NOW ON', 'CHANGED', 'NEW', 'STOPPED', 'Before: 500 mg, oral, Twice daily', '1000 mg', 'Synthocillin 250', 'Synthetic: muscle pain']) has(text.toUpperCase(), part.toUpperCase()); return true;
  });
  await attempt('the PDF of the report can be loaded', async () => { const id = one(`SELECT Id FROM DischargeSummaries WHERE IPDAdmissionId = ${stay}`), r = await doctor.request.get(`${base}/Discharge/Download/${id}`); const b = await r.body(); require('fs').writeFileSync(require('path').join(require('./common').resultsDir, 'discharge-medicines.pdf'), b); return r.status() === 200 && b.subarray(0, 4).toString() === '%PDF'; });
  await attempt('the home list is what was decided', async () => sql(`SELECT CONCAT(LEFT(MedicineName, 9), '|', Dose, '|', Source) FROM HomeMedicines WHERE PatientId = ${patient} AND Status = 'Taken' ORDER BY MedicineName`).trim().split(/\r?\n/).length === 3 && one(`SELECT CONCAT(Dose, Source) FROM HomeMedicines WHERE PatientId = ${patient} AND Status = 'Taken' AND MedicineId = ${medicine[0]}`) === '1000 mgDischarge');
  await attempt('no hospital order is left, and the medicine round is free of the patient', async () => { await visit(nurse, '/Emar'); return one(`SELECT COUNT(*) FROM MedicationOrders WHERE PatientId = ${patient} AND Status IN ('Active', 'Awaiting authorisation')`) === '0' && !(await main(nurse)).includes('Medlist' + stamp); });
  await attempt('the chart shows the home medicines', async () => { await visit(doctor, '/ClinicalChart/Chart/' + patient); return (await doctor.locator('#medicines').textContent()).includes('Synthocillin 250'); });
  await attempt('everything is in the audit', async () => Number(one(`SELECT COUNT(*) FROM AuditLogs WHERE EntityName IN ('MedicineReconciliation', 'HomeMedicine') AND Timestamp > DATEADD(minute, -10, GETDATE())`)) >= 8);
  await browser.close(); finish('medicine-comparison');
})().catch(e => { console.error(e); process.exit(1); });
