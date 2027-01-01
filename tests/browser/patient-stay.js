// One patient from registration to the paid bill, through every department: registration, admission to a bed, observations, doctor's notes, medicine,
// laboratory, imaging, treatment, review, discharge report, all invoices paid, and the reports that must show the stay. Every step is checked in the database.
// MEDYX_SHOTS=<folder> keeps a picture of each step.
const { base, open, signIn, attempt, finish, message, visit, send, has, local, sql, password } = require('./common');
const path = require('path'), stamp = Date.now().toString().slice(-6), surname = 'Stay' + stamp, one = q => sql(q).trim();
let n = 0;
const shot = async (page, name) => { if (process.env.MEDYX_SHOTS) await page.waitForTimeout(900).then(() => page.screenshot({ path: path.join(process.env.MEDYX_SHOTS, String(++n).padStart(2, '0') + '-' + name + '.png'), fullPage: true })); };
const press = async (page, text) => { const what = `button:has-text("${text}"), a:has-text("${text}")`, row = page.locator('tr', { hasText: surname }).filter({ has: page.locator(what) }).first(); await Promise.all([page.waitForNavigation(), row.locator(what).first().click()]); };
(async () => {
  const browser = await open(), p = {};
  for (const r of ['receptionist', 'nurse', 'doctor', 'lab', 'pathologist', 'radiologist', 'pharmacist', 'accountant', 'admin']) p[r] = await signIn(browser, r);
  let id, stay, bed, labId, imaging;
  await attempt('reception registers the patient', async () => {
    await visit(p.receptionist, '/Patient/Create');
    await send(p.receptionist, 'main', { 'Patient.FirstName': 'Bilal', 'Patient.LastName': surname, 'Patient.Email': `stay${stamp}@example.com`, 'Patient.Phone': '03002' + stamp, 'Patient.DateOfBirth': '1984-03-12', 'Patient.Gender': 'Male', 'Patient.BloodGroup': 'B+', 'Patient.Address': '4 Test Road', 'Patient.City': 'Lahore', 'Patient.EmergencyContactName': 'Sara Stay', 'Patient.EmergencyContactPhone': '03003' + stamp }, 'button:has-text("Create Patient")');
    id = one(`SELECT Id FROM Patients WHERE LastName='${surname}'`); if (!id) throw new Error('not saved: ' + await message(p.receptionist)); await shot(p.receptionist, 'registered');
  });
  await attempt('doctor admits the patient to a free bed', async () => {
    const d = p.doctor; await visit(d, '/IPD/Create?patientId=' + id);
    await d.locator('[name="Admission.PatientId"]').evaluate((e, v) => { if (e.tagName === 'SELECT' && ![...e.options].some(o => o.value === v)) e.add(new Option('x', v)); e.value = v; }, id);
    const ward = one("SELECT TOP 1 w.Id FROM Wards w JOIN Beds b ON b.WardId=w.Id WHERE w.HospitalId=1 AND b.Status='Available' AND w.Name LIKE '%Male%' AND w.Name NOT LIKE '%Female%'"); await d.locator('select:has(option:text-matches("Available:"))').selectOption(ward); await d.waitForFunction(() => document.getElementById('bedSelect').options.length > 1);
    bed = await d.locator('[name="Admission.BedId"]').evaluate(s => [...s.options].find(o => o.value && !o.disabled)?.value); if (!bed) throw new Error('no free bed');
    await send(d, 'main', { 'Admission.DoctorId': { index: 1 }, 'Admission.BedId': bed, 'Admission.DailyCharges': '2500', 'Admission.AdmissionType': { index: 1 }, 'Admission.Diagnosis': 'Community-acquired pneumonia', 'Admission.Treatment': 'Antibiotics, fluids and oxygen if needed' });
    stay = one(`SELECT Id FROM IPDAdmissions WHERE PatientId=${id} AND Status='Admitted'`); if (!stay) throw new Error('not admitted: ' + await message(d) + (await d.locator('.field-validation-error, .validation-summary-errors').allInnerTexts()).join(' '));
    if (one(`SELECT Status FROM Beds WHERE Id=${bed}`) !== 'Occupied') throw new Error('bed is ' + one(`SELECT Status FROM Beds WHERE Id=${bed}`)); await shot(d, 'admitted');
  });
  await attempt('nurse records the observations', async () => { await visit(p.nurse, '/Nursing/Patient/' + stay); has(await send(p.nurse, 'AddVitals', { Temperature: 38.6, Pulse: 102, SystolicBp: 118, DiastolicBp: 74, OxygenSaturation: 95 }), 'bservations saved'); await shot(p.nurse, 'observations'); });
  await attempt("doctor writes the admission note", async () => { await visit(p.doctor, '/Nursing/Patient/' + stay); await send(p.doctor, 'AddNote', { title: 'Admission note', body: 'Fever and cough for four days. Crackles at the right base. Plan: antibiotics, blood count, chest X-ray.' }); if (one(`SELECT COUNT(*) FROM ClinicalNotes WHERE PatientId=${id}`) !== '1') throw new Error(await message(p.doctor)); });
  const order = async (type, fields) => { await visit(p.doctor, `/Orders/Create?patientId=${id}&encounterType=IPD&encounterId=${stay}&orderType=${type}`); has(await send(p.doctor, 'main', { ...fields, ClinicalReason: 'Pneumonia' }, 'text=Place order'), 'was placed'); };
  const option = (sel, match) => p.doctor.locator(sel).evaluate((s, m) => [...s.options].find(o => o.value && new RegExp(m, 'i').test(o.text))?.value, match);
  await attempt('doctor orders a medicine, a blood count and an X-ray', async () => {
    const at = new Date(Date.now() + 5 * 60000), hh = String(at.getHours()).padStart(2, '0') + ':' + String(at.getMinutes()).padStart(2, '0');
    await visit(p.doctor, `/Orders/Create?patientId=${id}&encounterType=IPD&encounterId=${stay}&orderType=Medication`); const med = await option('#mi', 'azithromycin|amoxicillin|cef|paracetamol');
    await order('Medication', { MedicineId: med, Dose: '1 tablet', Route: 'Oral', Frequency: 'Once daily', ScheduleTimes: hh, StartAt: local(new Date()) }); await shot(p.doctor, 'medicine-ordered');
    await visit(p.doctor, `/Orders/Create?patientId=${id}&orderType=Laboratory`); const cbc = await option('[name=LabTestId]', 'complete blood count'); await order('Laboratory', { LabTestId: cbc }); labId = one(`SELECT MAX(Id) FROM LabResults WHERE PatientId=${id}`);
    await visit(p.doctor, `/Orders/Create?patientId=${id}&orderType=Imaging`); const xray = await option('[name=RadiologyTestId]', 'chest') || await option('[name=RadiologyTestId]', '.'); await order('Imaging', { RadiologyTestId: xray }); imaging = one(`SELECT MAX(Id) FROM RadiologyResults WHERE PatientId=${id}`);
  });
  await attempt('pharmacist checks the medicine, nurse gives it', async () => {
    await visit(p.pharmacist, '/Emar'); await press(p.pharmacist, 'Checked'); await visit(p.nurse, '/Emar'); await press(p.nurse, 'Open chart');
    const m = await send(p.nurse, 'Record', { ManualCheck: true }); if (!/record|saved|given/i.test(m)) throw new Error(m); await shot(p.nurse, 'medicine-given');
  });
  await attempt('laboratory enters the result, pathologist signs it', async () => {
    const l = p.lab; await visit(l, '/Lab/Samples'); await press(l, 'Collected'); for (const [tab, what] of [['Collected – to receive', 'Receive'], ['In lab – awaiting result', 'Enter result']]) { await l.click('text=' + tab); await l.waitForLoadState('load'); await press(l, what); }
    await l.fill('[name=ResultValue]', '14.8'); await l.selectOption('[name=Status]', { label: 'Completed' }); await l.fill('[name=Interpretation]', 'White cells raised'); await Promise.all([l.waitForNavigation(), l.click('main button:has-text("Save")')]);
    const s = p.pathologist; await visit(s, '/Lab/Samples'); await s.click('text=Awaiting sign-off'); await s.waitForLoadState('load'); await press(s, 'Review & sign off'); await s.check('#confirmSign'); await s.fill('form[action*=SignOff] [name=password]', password); await Promise.all([s.waitForNavigation(), s.click('button:has-text("Sign off result")')]);
    if (!one(`SELECT ISNULL(SignedOffBy,'') FROM LabResults WHERE Id=${labId}`)) throw new Error('not signed: ' + await message(s)); await shot(s, 'laboratory-result');
  });
  await attempt('radiologist takes the X-ray and authorises the report', async () => {
    const r = p.radiologist; await visit(r, '/Imaging'); const study = await r.locator('tr', { hasText: surname }).first().locator('a').first().getAttribute('href'); await visit(r, study); has(await send(r, 'Schedule', { room: 'Room 1' }), 'scheduled');
    for (const s of ['Arrived', 'In progress', 'Images acquired']) await Promise.all([r.waitForNavigation(), r.locator(`button[value="${s}"]`).click()]);
    await visit(r, '/Radiology/EditResult/' + imaging); await send(r, 'main', { Findings: 'Consolidation in the right lower zone.', Impression: 'Right lower lobe pneumonia.', Status: 'Completed' }, 'button[type=submit]'); await visit(r, study); has(await send(r, 'Imaging/Authorise', {}), 'authorised'); await shot(r, 'imaging-report');
  });
  await attempt('doctor reviews the results and writes a progress note', async () => {
    const d = p.doctor; await visit(d, '/Results'); for (let i = 0; i < 4; i++) { const row = d.locator('tr, .card, li', { hasText: surname }).filter({ has: d.locator('button:has-text("Reviewed")') }).last(); if (!await row.count()) break; await row.locator('input:not([type=hidden]), textarea').first().fill('Seen, treatment continues'); await Promise.all([d.waitForNavigation(), row.locator('button:has-text("Reviewed")').click()]); }
    await visit(d, '/Nursing/Patient/' + stay); await send(d, 'AddNote', { title: 'Progress note', body: 'Afebrile. X-ray and blood count seen. Improving, fit for discharge.' }); if (one(`SELECT COUNT(*) FROM ClinicalNotes WHERE PatientId=${id}`) !== '2') throw new Error(await message(d)); await visit(d, '/ClinicalChart/Chart/' + id); await d.locator('main [data-bs-toggle=tab], main .nav-link').filter({ hasText: /^\s*Notes/ }).first().click(); await d.waitForTimeout(400); { const t = await d.locator('main').innerText(); has(t, 'Progress note'); has(t, 'Admission note'); } await shot(d, 'chart-with-notes');
  });
  await attempt('doctor discharges with a completed report and the bed is released', async () => {
    const d = p.doctor; await visit(d, '/Discharge/Patient?admissionId=' + stay); await d.selectOption('[name=ConditionAtDischarge]', { index: 1 }); for (const [k, v] of Object.entries({ FinalDiagnosis: 'Right lower lobe pneumonia', HospitalCourse: 'Antibiotics by mouth, fever settled.', DischargeMedications: 'Antibiotic once daily for five days', AdviceOnDischarge: 'Rest and fluids. Return if the fever comes back.' })) await d.fill(`[name=${k}]`, v);
    d.once('dialog', x => x.accept()); await Promise.all([d.waitForNavigation(), d.click('button:has-text("Discharge and complete report")')]);
    if (one(`SELECT Status FROM IPDAdmissions WHERE Id=${stay}`) !== 'Discharged') throw new Error(await message(d)); if (one(`SELECT Status FROM DischargeSummaries WHERE IPDAdmissionId=${stay}`) !== 'Completed') throw new Error('report not completed');
    const b = one(`SELECT Status FROM Beds WHERE Id=${bed}`); if (b === 'Occupied') throw new Error('the bed is still occupied'); await visit(d, '/Discharge/ForAdmission?admissionId=' + stay); await shot(d, 'discharge-report');
  });
  await attempt('doctor prescribes the discharge medicine, the pharmacy bill is paid and the stock goes down', async () => {
    const d = p.doctor; await visit(d, '/Prescription/Create'); const med = await d.locator('[name="Prescription.MedicineId"]').evaluate(s => [...s.options].find(o => /amox|azithro|cef/i.test(o.text))?.value), before = +one(`SELECT StockQuantity FROM Medicines WHERE Id=${med}`);
    await d.locator('[name="Prescription.PatientId"]').evaluate((e, v) => { if (![...e.options].some(o => o.value === v)) e.add(new Option('x', v)); }, id);
    await send(d, 'main', { 'Prescription.PatientId': id, 'Prescription.MedicineId': med, 'Prescription.Dosage': '1 tablet', 'Prescription.Frequency': { index: 1 }, 'Prescription.Duration': 5, 'Prescription.Quantity': 5 }).catch(async () => { throw new Error(await message(d) + (await d.locator('main form').innerText()).slice(0, 200)); });
    const rx = one(`SELECT TOP 1 CONCAT(r.Id,' ',b.TotalAmount) FROM Prescriptions r JOIN PharmacyBills b ON b.Id=r.PharmacyBillId WHERE b.PatientId=${id}`).split(' '); if (!rx[0]) throw new Error('no prescription: ' + await message(d)); if (+one(`SELECT StockQuantity FROM Medicines WHERE Id=${med}`) !== before - 5) throw new Error('stock not reduced');
    await visit(p.pharmacist, '/Prescription/Details/' + rx[0]); await send(p.pharmacist, 'PayBill', { amount: rx[1] }); if (one(`SELECT CONCAT(Status,' ',CAST((TotalAmount-PaidAmount)*100 AS int)) FROM PharmacyBills WHERE PatientId=${id}`) !== 'Paid 0') throw new Error('not paid: ' + await message(p.pharmacist)); await shot(p.pharmacist, 'pharmacy-bill');
  });
  await attempt('invoices for the stay, the blood count and the X-ray exist', async () => { const types = one(`SELECT STRING_AGG(BillType, ',') WITHIN GROUP (ORDER BY BillType) FROM Bills WHERE PatientId=${id} AND TotalAmount > 0`); console.log('  bills: ' + one(`SELECT STRING_AGG(CONCAT(BillNumber,' ',BillType,' ',TotalAmount), ' | ') FROM Bills WHERE PatientId=${id}`)); for (const t of ['IPD', 'Lab', 'Radiology']) has(types, t); });
  await attempt('accounts takes the payments and every invoice is paid', async () => {
    const a = p.accountant; for (const bill of one(`SELECT STRING_AGG(Id, ',') FROM Bills WHERE PatientId=${id} AND PendingAmount > 0`).split(',')) { const rest = one(`SELECT PendingAmount FROM Bills WHERE Id=${bill}`); await visit(a, '/Billing/Pay/' + bill); await a.fill('main input:not([readonly])[name$=Amount]', rest); await Promise.all([a.waitForNavigation(), a.click('main button:has-text("Pay Now")')]); await visit(a, '/Billing/Details/' + bill); await shot(a, 'invoice-' + bill); }
    const open = one(`SELECT COUNT(*) FROM Bills WHERE PatientId=${id} AND (PendingAmount <> 0 OR Status <> 'Paid')`), sum = one(`SELECT CONCAT((SELECT SUM(TotalAmount) FROM Bills WHERE PatientId=${id}),' ',(SELECT SUM(p.Amount) FROM Payments p JOIN Bills b ON b.Id=p.BillId WHERE b.PatientId=${id} AND p.Status='Completed'))`).split(' '); if (open !== '0' || sum[0] !== sum[1]) throw new Error(open + ' open, ' + sum);
  });
  await attempt('invoice and discharge report can be downloaded', async () => { const pdf = async (page, url) => { const r = await page.request.get(base + url); if (r.status() !== 200 || (await r.body()).subarray(0, 4).toString() !== '%PDF') throw new Error(url + ' ' + r.status()); }; await pdf(p.accountant, '/Billing/DownloadReceipt/' + one(`SELECT MAX(Id) FROM Bills WHERE PatientId=${id}`)); const d = p.doctor; await visit(d, '/Discharge/ForAdmission?admissionId=' + stay); await pdf(d, new URL(await d.locator('a:has-text("Download PDF")').getAttribute('href'), base).pathname); });
  for (const [key, what] of [['R9', 'in-patients discharged'], ['R12', 'laboratory'], ['R13', 'imaging'], ['R50', 'discharge reports']])
    await attempt(`report ${key} (${what}) shows the patient`, async () => { await visit(p.admin, '/Report?reportKey=' + key); has(await p.admin.locator('#reportPaper').innerText().then(t => t.includes(surname) ? surname : 'not in the report'), surname); });
  await attempt('no page of the stay had a script or server error', async () => { const all = Object.entries(p).flatMap(([r, x]) => x.problems.map(y => r + ': ' + y)); if (all.length) throw new Error(all.slice(0, 4).join(' ; ')); });
  console.log(`  patient ${id}, stay ${stay}`); await browser.close(); finish('patient-stay');
})().catch(e => { console.error(e); process.exit(1); });
