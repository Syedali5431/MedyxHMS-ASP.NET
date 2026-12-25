// Several people at the same moment: the same bed, the same patient, the same doctor's time, the last stock, one open record.
// Each case sends real forms side by side and then looks into the database. Only for a test copy.
const { base, open, signIn, attempt, finish, visit, sql } = require('./common');
const stamp = String(Date.now()).slice(-7), one = q => sql(q).trim();
(async () => {
  const browser = await open();
  const people = {}; for (const r of ['receptionist', 'doctor', 'nurse', 'admin', 'pharmacist']) people[r] = await signIn(browser, r);
  // Loads the form like a person does and returns what the browser would send, with some fields changed.
  const form = async (page, url, change, part = '') => {
    const r = await visit(page, url); if (r.status() !== 200 || /AccessDenied/.test(page.url())) throw new Error(`${url}: ${r.status()} ${page.url()}`);
    const found = await page.evaluate(part => { const f = [...document.querySelectorAll('main form')].find(f => form_method(f) === 'post' && form_action(f).includes(part)); return f && { to: form_action(f), data: Object.fromEntries([...new FormData(f)].filter(([, v]) => typeof v === 'string')) }; }, part);
    if (!found) throw new Error('no form on ' + url); return { page, to: found.to, data: { ...found.data, ...change } };
  };
  const post = f => f.page.request.post(f.to, { form: f.data, timeout: 45000 });
  // All at once; no answer may be an error page. Returns the texts.
  const together = async list => { const all = await Promise.all(list.map(post)); const codes = all.map(r => r.status()); if (codes.some(c => c >= 500)) throw new Error('error page: ' + codes); return Promise.all(all.map(r => r.text())); };
  // A copy of an existing row with some columns changed: needs no list of the columns here.
  const clone = (table, change, where = '1 = 1') => { const cols = sql(`SELECT STRING_AGG(CAST(name AS nvarchar(max)), ',') FROM sys.columns WHERE object_id = OBJECT_ID('${table}') AND is_identity = 0 AND is_computed = 0`, true).split(','); return one(`INSERT ${table} (${cols.map(c => `[${c}]`)}) SELECT TOP 1 ${cols.map(c => c in change ? change[c] : `[${c}]`)} FROM ${table} WHERE ${where} ORDER BY Id; SELECT CAST(SCOPE_IDENTITY() AS int)`); };
  const newPatient = tag => clone('Patients', { PatientId: `'T${stamp}${tag}'`, LastName: `'Together${stamp}${tag}'`, FirstName: "'Synthetic'", UserId: 'NULL', IsActive: '1', Email: `'t${stamp}${tag}@example.com'` });
  const newBed = tag => clone('Beds', { BedNumber: `'Synthetic T${stamp}${tag}'`, Status: "'Available'", IsActive: '1', PatientId: 'NULL', RequiresAdminApproval: '0', IsIsolation: '0' }, 'WardId IN (SELECT Id FROM Wards WHERE HospitalId = 1)');
  const doctor = one('SELECT TOP 1 Id FROM Doctors WHERE IsActive = 1 ORDER BY Id'), crowd = [people.receptionist, people.doctor, people.nurse, people.admin];
  const usable = async (url, pages) => { const ok = []; for (const p of pages) { const r = await visit(p, url); if (r.status() === 200 && !/AccessDenied/.test(p.url())) ok.push(p); } if (!ok.length) throw new Error('nobody may open ' + url); return [...ok, ...ok, ...ok, ...ok].slice(0, 4); };

  await attempt('one bed: four admissions at the same moment, one patient gets it', async () => {
    const bed = newBed('a'), pages = await usable('/IPD/Create', crowd), list = [];
    for (const [i, p] of pages.entries()) list.push(await form(p, '/IPD/Create', { 'Admission.PatientId': newPatient('b' + i), 'Admission.DoctorId': doctor, 'Admission.BedId': bed, 'Admission.AdmissionType': 'Emergency', 'Admission.Diagnosis': 'Synthetic', 'Admission.DailyCharges': '100' }));
    await together(list); const n = one(`SELECT COUNT(*) FROM IPDAdmissions WHERE BedId = ${bed} AND Status = 'Admitted'`); if (n !== '1') throw new Error(n + ' patients in the bed');
  });
  await attempt('one patient: four admissions at the same moment, admitted once', async () => {
    const patient = newPatient('c'), pages = await usable('/IPD/Create', crowd), list = [];
    for (const [i, p] of pages.entries()) list.push(await form(p, '/IPD/Create', { 'Admission.PatientId': patient, 'Admission.DoctorId': doctor, 'Admission.BedId': newBed('d' + i), 'Admission.AdmissionType': 'Emergency', 'Admission.Diagnosis': 'Synthetic', 'Admission.DailyCharges': '100' }));
    await together(list); const n = one(`SELECT CONCAT((SELECT COUNT(*) FROM IPDAdmissions WHERE PatientId = ${patient} AND Status = 'Admitted'), '|', (SELECT COUNT(*) FROM Beds WHERE PatientId = ${patient}))`); if (n !== '1|1') throw new Error('admissions|beds ' + n);
  });
  await attempt('one time of a doctor: four bookings at the same moment, one is kept', async () => {
    const pages = await usable('/Appointment/Create', crowd), list = [], day = new Date(Date.now() + 864e5 * (40 + Number(stamp) % 300)).toISOString().slice(0, 10);
    for (const [i, p] of pages.entries()) list.push(await form(p, '/Appointment/Create', { 'Appointment.PatientId': newPatient('e' + i), 'Appointment.DoctorId': doctor, 'Appointment.AppointmentDate': day, 'Appointment.AppointmentTime': '11:00', 'Appointment.AppointmentType': 'Consultation', 'Appointment.Symptoms': 'Synthetic' }));
    await together(list); const n = one(`SELECT COUNT(*) FROM Appointments WHERE DoctorId = ${doctor} AND CAST(AppointmentDate AS date) = '${day}' AND AppointmentTime = '11:00' AND Status <> 'Cancelled'`); if (n !== '1') throw new Error(n + ' appointments');
  });
  await attempt('medicine: six prescriptions at the same moment, the stock is right afterwards', async () => {
    const medicine = one('SELECT TOP 1 Id FROM Medicines WHERE IsActive = 1 AND ISNULL(HospitalId, 1) = 1 ORDER BY Id'), before = Number(one(`UPDATE Medicines SET StockQuantity = 25 WHERE Id = ${medicine}; SELECT StockQuantity FROM Medicines WHERE Id = ${medicine}`)), pages = await usable('/Prescription/Create', [people.pharmacist, people.doctor, people.admin]), list = [], since = one('SELECT ISNULL(MAX(Id), 0) FROM Prescriptions');
    for (const [i, p] of [...pages, ...pages].slice(0, 6).entries()) list.push(await form(p, '/Prescription/Create', { 'Prescription.PatientId': newPatient('f' + i), 'Prescription.PharmacyBillId': '0', 'Prescription.MedicineId': medicine, 'Prescription.Quantity': '10', 'Prescription.UnitPrice': '1', 'Prescription.Dosage': '1', 'Prescription.Frequency': 'Daily', 'Prescription.Duration': '10', 'Prescription.Instructions': 'Synthetic' }));
    await together(list); const [stock, given] = one(`SELECT CONCAT((SELECT StockQuantity FROM Medicines WHERE Id = ${medicine}), '|', (SELECT ISNULL(SUM(Quantity), 0) FROM Prescriptions WHERE MedicineId = ${medicine} AND Id > ${since}))`).split('|').map(Number);
    if (!given || stock !== before - given || stock < 0) throw new Error(`stock ${before} -> ${stock}, given out ${given}`);
  });
  await attempt('a pharmacy bill: paid by four people at the same moment, the money is recorded once', async () => {
    const rx = one("SELECT TOP 1 p.Id FROM Prescriptions p JOIN PharmacyBills b ON b.Id = p.PharmacyBillId WHERE b.HospitalId = 1 AND b.TotalAmount > 1 AND b.Status <> 'Cancelled' ORDER BY p.Id DESC"), bill = one(`SELECT PharmacyBillId FROM Prescriptions WHERE Id = ${rx}; UPDATE PharmacyBills SET PaidAmount = 0, Status = 'Pending' WHERE Id = (SELECT PharmacyBillId FROM Prescriptions WHERE Id = ${rx})`);
    const pages = await usable('/Prescription/Details/' + rx, [people.pharmacist, people.admin]), list = []; for (const [i, p] of pages.entries()) list.push(await form(p, '/Prescription/Details/' + rx, { method: ['Cash', 'Card', 'Bank transfer', 'Mobile wallet'][i] }, 'PayBill'));
    await together(list); const n = one(`SELECT CONCAT(b.Status, '|', CAST(b.TotalAmount - b.PaidAmount AS int), '|', (SELECT COUNT(*) FROM AuditLogs WHERE Action = 'PAYMENT' AND EntityName = 'PharmacyBill' AND EntityId = '${bill}' AND [Timestamp] > DATEADD(minute, -1, GETDATE()))) FROM PharmacyBills b WHERE b.Id = ${bill}`); if (n !== 'Paid|0|1') throw new Error(n);
    await visit(people.nurse, '/Prescription/Details/' + rx); if (await people.nurse.locator('#rx-pay-amount').count()) throw new Error('a nurse is offered the payment');
  });
  await attempt('supplies: six uses at the same moment, the stock is right afterwards', async () => {
    const item = one('SELECT TOP 1 Id FROM InventoryItems WHERE IsActive = 1 AND ISNULL(HospitalId, 1) = 1 ORDER BY Id'), before = Number(one(`UPDATE InventoryItems SET CurrentStock = 25 WHERE Id = ${item}; SELECT CAST(CurrentStock AS int) FROM InventoryItems WHERE Id = ${item}`)), pages = await usable('/Inventory/Consume', [people.nurse, people.admin, people.pharmacist]), list = [], since = one('SELECT ISNULL(MAX(Id), 0) FROM InventoryTransactions');
    for (const p of [...pages, ...pages].slice(0, 6)) list.push(await form(p, '/Inventory/Consume', { InventoryItemId: item, Quantity: '10', Department: 'Synthetic ward', PatientId: '' }));
    await together(list); const [stock, used] = one(`SELECT CONCAT((SELECT CAST(CurrentStock AS int) FROM InventoryItems WHERE Id = ${item}), '|', (SELECT CAST(ISNULL(SUM(Quantity), 0) AS int) FROM InventoryTransactions WHERE InventoryItemId = ${item} AND TransactionType = 'OUT' AND Id > ${since}))`).split('|').map(Number);
    if (!used || stock !== before - used || stock < 0) throw new Error(`stock ${before} -> ${stock}, used ${used}`);
  });
  await attempt('one ambulance: four calls at the same moment, it leaves once', async () => {
    const car = clone('AmbulanceVehicles', { VehicleNumber: `'T${stamp}'`, Status: "'Available'" }, 'ISNULL(HospitalId, 1) = 1');
    const pages = await usable('/Ambulance/Dispatch', crowd), list = []; for (const p of pages) list.push(await form(p, '/Ambulance/Dispatch', { AmbulanceVehicleId: car, PatientName: 'Synthetic', PickupAddress: 'Synthetic', Purpose: 'Emergency', ContactNumber: '03000000000', Charges: '1', PatientId: '' }));
    await together(list); const n = one(`SELECT COUNT(*) FROM AmbulanceDispatches WHERE AmbulanceVehicleId = ${car}`); if (n !== '1') throw new Error(n + ' trips');
  });
  await attempt('one theatre and time: four bookings at the same moment, one is kept', async () => {
    const theatre = one('SELECT TOP 1 Id FROM OperationTheatres WHERE IsActive = 1 AND HospitalId = 1 ORDER BY Id'), pages = await usable('/OperationTheatre/Create', crowd), list = [], day = new Date(Date.now() + 864e5 * (40 + Number(stamp) % 300)).toISOString().slice(0, 10) + 'T09:00';
    for (const [i, p] of pages.entries()) list.push(await form(p, '/OperationTheatre/Create', { PatientId: newPatient('g' + i), ProcedureName: 'Synthetic', OperationTheatreId: theatre, SurgeonDoctorId: doctor, SurgeonName: 'Synthetic', ScheduledDate: day, EstimatedDurationMinutes: '60', Notes: 'Synthetic' }));
    await together(list); const n = one(`SELECT COUNT(*) FROM OTSchedules WHERE OperationTheatreId = ${theatre} AND ScheduledDate = '${day}:00' AND Status <> 'Cancelled'`); if (n !== '1') throw new Error(n + ' operations');
  });
  await attempt('two people open the same patient: the second one cannot wipe out what the first one saved', async () => {
    const patient = newPatient('h'), pages = [people.receptionist, people.admin], url = '/Patient/Edit/' + patient, first = await form(pages[0], url, { 'Patient.Allergies': 'Penicillin ' + stamp }), second = await form(pages[1], url, { 'Patient.City': 'Synthetic City' });
    if ((await post(first)).status() >= 400) throw new Error('first save failed'); const saved = one(`SELECT Allergies FROM Patients WHERE Id = ${patient}`); if (!saved.includes(stamp)) throw new Error('first save: ' + saved);
    const text = await (await post(second)).text(), now = one(`SELECT ISNULL(Allergies, '') FROM Patients WHERE Id = ${patient}`); if (!now.includes(stamp)) throw new Error('the allergy was lost: "' + now + '"');
    if (!/changed (it|this)|meantime|someone else|another person/i.test(text)) throw new Error('no message for the second person');
    const again = await form(pages[1], url, { 'Patient.City': 'Synthetic City' }); await post(again); if (one(`SELECT CONCAT(City, '|', Allergies) FROM Patients WHERE Id = ${patient}`) !== `Synthetic City|Penicillin ${stamp}`) throw new Error('after opening again it cannot be saved');
  });
  await attempt('one patient is registered once when the button is pressed four times', async () => {
    const f = await form(people.receptionist, '/Patient/Create', { 'Patient.FirstName': 'Synthetic', 'Patient.LastName': 'Again' + stamp, 'Patient.Email': `again${stamp}@example.com`, 'Patient.Phone': '03009990000', 'Patient.DateOfBirth': '1980-01-01', 'Patient.Gender': 'Male' });
    await together([f, f, f, f]); const n = one(`SELECT COUNT(*) FROM Patients WHERE LastName = 'Again${stamp}'`); if (n !== '1') throw new Error(n + ' patients');
  });
  await browser.close(); finish('concurrency');
})().catch(e => { console.error(e); process.exit(2); });
