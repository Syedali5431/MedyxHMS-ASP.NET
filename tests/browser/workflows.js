// Two work flows from the first to the last desk: outpatient (registration to paid bill) and surgery (booking to paid bill).
const { base, open, signIn, attempt, check, finish, visit, send, message, has, local, sql } = require('./common');
(async () => {
  const browser = await open(), stamp = String(Date.now()).slice(-6), last = 'Flow' + stamp; let patient, bill, operation;
  const [reception, doctor, admin, accountant, nurse] = [await signIn(browser, 'receptionist'), await signIn(browser, 'doctor'), await signIn(browser, 'admin'), await signIn(browser, 'accountant'), await signIn(browser, 'nurse')];
  const pay = async (id, amount) => { await visit(accountant, '/Billing/Pay/' + id); await send(accountant, 'main', { Amount: amount, PaymentMethod: { index: 1 } }); return sql(`SELECT CONCAT(Status, '|', CAST(PendingAmount AS int)) FROM Bills WHERE Id = ${id}`).trim(); };
  const fillForm = async (page, scope) => { for (const f of await page.locator(`${scope} [required]`).all()) { const kind = await f.evaluate(e => e.type); if (kind === 'select-one') { if (!await f.inputValue()) await f.selectOption({ index: 1 }); } else if (kind === 'checkbox') await f.check(); else if (kind === 'radio') { if (!await f.evaluate(e => [...e.form.elements].some(x => x.name === e.name && x.checked))) await f.check(); } else if (!await f.inputValue()) await f.fill(kind === 'datetime-local' ? local(new Date()) : kind === 'date' ? local(new Date()).slice(0, 10) : kind === 'time' ? '10:00' : kind === 'number' ? await f.evaluate(e => e.min || '1') : 'Synthetic'); } };

  // ── Outpatient ──
  await attempt('1. reception registers the patient', async () => {
    await visit(reception, '/Patient/Create'); const values = { FirstName: 'Synthetic', LastName: last, Phone: '03001' + stamp, Email: `flow${stamp}@example.com`, Address: 'Test street 1', DateOfBirth: '1975-03-02', EmergencyContact: 'Test Contact', EmergencyPhone: '03002' + stamp };
    for (const [k, v] of Object.entries(values)) { const f = reception.locator(`main [name$="${k}"]`).first(); if (await f.count()) await f.fill(v); } for (const s of await reception.locator('main form select').all()) if (!await s.inputValue()) await s.selectOption({ index: 1 });
    await Promise.all([reception.waitForNavigation(), reception.locator('main form button[type=submit]').last().click()]); patient = sql(`SELECT Id FROM Patients WHERE LastName = '${last}'`).trim(); if (!patient) throw new Error(await message(reception));
  });
  await attempt('2. reception books the appointment; the same time cannot be given twice', async () => {
    const day = local(new Date(Date.now() + 864e5 * (1 + Number(stamp.slice(-2))))).slice(0, 10), time = `${String(8 + Number(stamp[3]) % 9).padStart(2, '0')}:${String(Number(stamp[2]) % 6 * 10).padStart(2, '0')}`;
    const book = async () => { await visit(reception, '/Appointment/Create?patientId=' + patient); return send(reception, 'main', { 'Appointment.PatientId': patient, 'Appointment.DoctorId': { index: 1 }, 'Appointment.AppointmentDate': day, 'Appointment.AppointmentTime': time, 'Appointment.AppointmentType': { index: 1 }, 'Appointment.Symptoms': 'Synthetic' }); };
    await book(); const count = () => sql(`SELECT COUNT(*) FROM Appointments WHERE PatientId = ${patient}`).trim(); if (count() !== '1') throw new Error('not booked: ' + await message(reception)); await book(); if (count() !== '1') throw new Error('booked twice');
  });
  await attempt('3. the appointment is in the list and in the search', async () => { await visit(reception, '/Appointment?searchTerm=' + last); has(await reception.locator('main table').innerText(), last); });
  await attempt('4. the visit starts and ends', async () => { const id = sql(`SELECT Id FROM Appointments WHERE PatientId = ${patient}`).trim(); for (const status of ['Confirmed', 'Completed']) { await visit(reception, '/Appointment/UpdateStatus/' + id); await send(reception, 'main', { NewStatus: status }); const now = sql(`SELECT Status FROM Appointments WHERE Id = ${id}`).trim(); if (now !== status) throw new Error(now + ' ' + await message(reception)); } });
  await attempt('5. the doctor writes the consultation and the bill is made', async () => {
    await visit(doctor, '/OPD/Create?patientId=' + patient); const m = await send(doctor, 'main', { 'Visit.PatientId': patient, 'Visit.DoctorId': { index: 1 }, 'Visit.VisitDate': local(new Date()), 'Visit.Symptoms': 'Synthetic', 'Visit.Diagnosis': 'Synthetic', 'Visit.ConsultationFee': 1500, 'Visit.PaymentStatus': 'Pending' }); has(m, 'Bill');
    bill = sql(`SELECT Id FROM Bills WHERE PatientId = ${patient} AND TotalAmount = 1500 AND Status = 'Unpaid'`).trim(); if (!bill) throw new Error('no bill');
  });
  await attempt('6. the bill is paid in two parts, and not more than is owed', async () => { has(await pay(bill, 500), 'Part'); if (!/\|1000$/.test(sql(`SELECT CONCAT(Status, '|', CAST(PendingAmount AS int)) FROM Bills WHERE Id = ${bill}`).trim())) throw new Error('wrong rest'); await pay(bill, 5000).catch(() => ''); if (sql(`SELECT CAST(PaidAmount AS int) FROM Bills WHERE Id = ${bill}`).trim() !== '500') throw new Error('more than owed was taken'); if (await pay(bill, 1000) !== 'Paid|0') throw new Error('not paid'); });
  await attempt('6a. the paid bill shows on the visit; a visit marked as paid books the money', async () => {
    const state = sql(`SELECT PaymentStatus FROM OPDVisits WHERE PatientId = ${patient}`); if (state !== 'Paid') throw new Error('visit: ' + state);
    await visit(doctor, '/OPD/Create?patientId=' + patient); await send(doctor, 'main', { 'Visit.PatientId': patient, 'Visit.DoctorId': { index: 1 }, 'Visit.VisitDate': local(new Date()), 'Visit.Symptoms': 'Synthetic', 'Visit.Diagnosis': 'Synthetic', 'Visit.ConsultationFee': 700, 'Visit.PaymentStatus': 'Paid' });
    const row = sql(`SELECT CONCAT(b.Status, '|', CAST(b.PaidAmount AS int), '|', CAST(b.PendingAmount AS int), '|', (SELECT CAST(SUM(p.Amount) AS int) FROM Payments p WHERE p.BillId = b.Id)) FROM Bills b WHERE b.PatientId = ${patient} AND b.TotalAmount = 700`); if (row !== 'Paid|700|0|700') throw new Error(row);
    await visit(doctor, '/OPD/Create?patientId=' + patient); await send(doctor, 'main', { 'Visit.PatientId': patient, 'Visit.DoctorId': { index: 1 }, 'Visit.VisitDate': local(new Date()), 'Visit.Symptoms': 'Synthetic', 'Visit.Diagnosis': 'Synthetic', 'Visit.ConsultationFee': 650, 'Visit.PaymentStatus': 'Pending' });
    const open = sql(`SELECT Id FROM OPDVisits WHERE PatientId = ${patient} AND ConsultationFee = 650`); await visit(doctor, '/OPD/Edit/' + open); has(await send(doctor, 'main', { 'Visit.PaymentStatus': 'Paid' }), 'still open');
    if (sql(`SELECT PaymentStatus FROM OPDVisits WHERE Id = ${open}`) !== 'Pending') throw new Error('paid without a payment');
  });
  await attempt('6b. two cashiers at the same moment cannot take the money twice', async () => {
    const twin = sql(`INSERT INTO Bills (BillNumber, PatientId, BillDate, DueDate, TotalAmount, PaidAmount, PendingAmount, Status, BillType, Notes, CreatedDate, CreatedBy, HospitalId) SELECT 'SYN-${stamp}', PatientId, BillDate, DueDate, 900, 0, 900, 'Unpaid', BillType, 'Synthetic', GETDATE(), 'test', HospitalId FROM Bills WHERE Id = ${bill}; SELECT SCOPE_IDENTITY()`).trim();
    await visit(accountant, '/Billing/Pay/' + twin); const token = await accountant.locator('main form [name=__RequestVerificationToken]').first().inputValue(); await Promise.all([1, 2, 3, 4].map(() => accountant.request.post(base + '/Billing/Pay', { form: { __RequestVerificationToken: token, BillId: twin, Amount: '900', PaymentMethod: 'Cash' } })));
    const now = sql(`SELECT CONCAT(CAST(PaidAmount AS int), '|', (SELECT COUNT(*) FROM Payments WHERE BillId = ${twin})) FROM Bills WHERE Id = ${twin}`).trim(); if (now !== '900|1') throw new Error(now);
  });
  await attempt('7. the invoice can be printed', async () => { const r = await accountant.request.get(base + '/Billing/DownloadReceipt/' + bill); if (r.status() !== 200 || !(await r.body()).subarray(0, 4).equals(Buffer.from('%PDF'))) throw new Error(r.status()); });

  await attempt('7b. taking money, booking and deleting a visit leave a trace in the audit log', async () => {
    if (sql(`SELECT COUNT(*) FROM AuditLogs WHERE Action='PAYMENT' AND EntityName='Bill' AND EntityId='${bill}'`).trim() !== '2') throw new Error('payment'); // only the two that were accepted
    const visitId = sql(`SELECT TOP 1 Id FROM OPDVisits WHERE PatientId=${patient} ORDER BY Id DESC`).trim(); await visit(admin, '/OPD/Details/' + visitId); const token = await admin.locator('[name=__RequestVerificationToken]').first().inputValue();
    if (sql(`SELECT COUNT(*) FROM AuditLogs WHERE EntityName='OPDVisit' AND EntityId='${visitId}' AND NewValues LIKE '%OPD/Create%'`).trim() === '0') throw new Error('new visit: no entry');
    await admin.request.post(base + '/OPD/Delete/' + visitId, { form: { __RequestVerificationToken: token } }); if (sql(`SELECT COUNT(*) FROM AuditLogs WHERE Action='DELETE' AND EntityName='OPDVisit' AND EntityId='${visitId}'`).trim() !== '1') throw new Error('deletion: no entry');
  });

  // ── Surgery ──
  await attempt('8. an operation is booked in a free theatre', async () => {
    // Today, in a theatre that is free now: an operation can only start on its day.
    await visit(admin, '/OperationTheatre/Create'); const theatres = await admin.locator('main form [name=OperationTheatreId] option').evaluateAll(o => o.map(x => x.value).filter(Boolean)), doctors = await admin.locator('main form [name=SurgeonDoctorId] option').evaluateAll(o => o.map(x => x.value).filter(Boolean));
    let why = ''; for (let i = 0; i < theatres.length * 3 && !operation; i++) { await visit(admin, '/OperationTheatre/Create'); const sel = admin.locator('main select[name=PatientId]'); if (await sel.count()) await sel.selectOption(patient);
      why = await send(admin, 'main', { ProcedureName: 'Synthetic flow ' + stamp, SurgeonDoctorId: doctors[i % doctors.length], OperationTheatreId: theatres[i % theatres.length], ScheduledDate: local(new Date(Date.now() + 6e4 * 3)), IsEmergency: true }); operation = sql(`SELECT Id FROM OTSchedules WHERE ProcedureName = 'Synthetic flow ${stamp}'`).trim(); }
    if (!operation) throw new Error(why);
  });
  await attempt('9. the team is recorded', async () => { await visit(doctor, '/TheatreRecords/Operation/' + operation); for (const role of [0, 1]) has(await send(doctor, 'AddMember', { teamRole: { index: role }, name: `Synthetic member ${role} ${stamp}` }), 'Team member added'); });
  for (const [key, name] of [['ot-preop', 'preparation'], ['ot-checklist', 'safety checklist'], ['ot-anaesthesia', 'anaesthesia'], ['ot-procedure', 'operation report'], ['ot-recovery', 'recovery room']])
    await attempt(`10. ${name} form is written`, async () => { await visit(doctor, '/TheatreRecords/Operation/' + operation); const link = await doctor.locator(`a[href*="${key}"]`).first().getAttribute('href'); await visit(doctor, link); await fillForm(doctor, 'form[action*="SaveForm"]'); await Promise.all([doctor.waitForNavigation(), doctor.locator('form[action*="SaveForm"] button[type=submit]').first().click()]); if (sql(`SELECT COUNT(*) FROM ClinicalFormEntries WHERE PatientId = ${patient} AND FormKey = '${key}'`).trim() === '0') throw new Error(await message(doctor) + ' ' + (await doctor.locator('.alert-danger').allInnerTexts()).join(' ')); });
  await attempt('11. the operation starts and is completed', async () => { for (const [text, status] of [['Start operation', 'In Progress'], ['Complete operation', 'Completed']]) { await visit(admin, '/OperationTheatre/Details/' + operation); await Promise.all([admin.waitForNavigation(), admin.getByRole('button', { name: text }).click()]); const now = sql(`SELECT Status FROM OTSchedules WHERE Id = ${operation}`).trim(); if (now !== status) throw new Error(now + ' ' + await message(admin)); } });
  await attempt('12. the operation is on a bill, and the bill is paid', async () => { const id = sql(`SELECT TOP 1 b.Id FROM Bills b WHERE b.PatientId = ${patient} AND b.Id <> ${bill} ORDER BY b.Id DESC`).trim(); if (!id) throw new Error('no bill for the operation'); const owed = sql(`SELECT CAST(PendingAmount AS decimal(18,2)) FROM Bills WHERE Id = ${id}`).trim(); if (!(+owed > 0)) throw new Error('nothing charged'); if (await pay(id, owed) !== 'Paid|0') throw new Error('not paid'); });
  await attempt('13. everything is in the chart of the patient', async () => { await visit(doctor, '/ClinicalChart/Chart/' + patient); const t = await doctor.locator('main').innerText(); has(t, last); });
  for (const [n, p] of Object.entries({ reception, doctor, admin, accountant, nurse })) check('no server errors for ' + n, !p.problems.filter(x => /HTTP 5|script error/.test(x)).length, p.problems.join('; ').slice(0, 300));
  await browser.close(); finish('workflows');
})().catch(e => { console.error(e); process.exit(1); });
