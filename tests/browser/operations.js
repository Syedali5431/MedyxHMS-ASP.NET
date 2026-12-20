// Operations and specialist modules: laboratory to result review, imaging, theatre, beds, roster, purchasing, claims,
// infection control and specialist cases. Needs the patient created by clinical.js.
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, attempt, finish, message, visit, send, pick, has, local, sql } = require('./common');
const stamp = Date.now().toString().slice(-6);
const day = n => local(new Date(Date.now() + n * 864e5)).slice(0, 10);
const { patientId } = JSON.parse(fs.readFileSync(path.join(__dirname, 'results', 'journey.json')));

(async () => {
  const browser = await open();
  const people = {}; for (const r of ['doctor', 'doctor2', 'nurse', 'lab', 'pathologist', 'radiologist', 'admin', 'accountant', 'receptionist']) people[r] = await signIn(browser, r);
  const { doctor, doctor2, nurse, lab, pathologist, radiologist, admin, accountant, receptionist } = people;
  const name = await doctor.evaluate(async () => 0) || await (async () => { await visit(doctor, `/ClinicalChart/Chart/${patientId}`); return (await doctor.locator('.patient-banner .fs-5').innerText()).trim(); })();

  // ── Laboratory: order, sample, quality control, analyser import, critical result, review ──
  let resultId, accession, testId;
  await attempt('doctor orders a laboratory test', async () => {
    await visit(doctor, `/Orders/Create?patientId=${patientId}&orderType=Laboratory`);
    testId = await doctor.locator('#lt').evaluate(s => s.options[2].value);
    has(await send(doctor, 'main', { LabTestId: testId, ClinicalReason: 'Synthetic' }, 'text=Place order'), 'was placed');
  });
  await attempt('laboratory collects and receives the sample', async () => {
    await visit(lab, '/Lab/Results');
    const row = lab.locator('tr', { hasText: name }).first(); const href = await row.locator('a[href*="ResultDetails"], a[href*="EditResult"]').first().getAttribute('href'); resultId = href.match(/(\d+)/)[1];
    const state = async () => { await visit(lab, '/Lab/ResultDetails/' + resultId); return lab.locator('main').innerText(); };
    let text = await state();
    const act = async word => { const f = lab.locator(`form[action*="${word}"]`).first(); await Promise.all([lab.waitForNavigation(), f.locator('button').first().click()]); };
    if (await lab.locator('form[action*="CollectSample"]').count() === 0) { await visit(lab, '/Lab/Results'); }
    await act('CollectSample'); text = await state();
    if (await lab.locator('form[action*="ReceiveSample"]').count() === 0) await visit(lab, '/Lab/Results');
    await act('ReceiveSample'); text = await state();
    accession = text.match(/L\d{10}/)[0];
  });
  await attempt('a rejected control needs a corrective action', async () => { await visit(lab, '/LabQuality'); has(await send(lab, 'AddRun', { LabTestId: testId, ControlLevel: 'Normal', LotNumber: 'T' + stamp, TargetMean: 10, StandardDeviation: 1, MeasuredValue: 15 }), 'corrective action'); });
  await attempt('a rejected control blocks the analyser import', async () => {
    has(await send(lab, 'AddRun', { LabTestId: testId, ControlLevel: 'Normal', LotNumber: 'T' + stamp, TargetMean: 10, StandardDeviation: 1, MeasuredValue: 15, CorrectiveAction: 'Recalibrated' }), 'rejected');
    await lab.setInputFiles('input[name=file]', { name: 'a.csv', mimeType: 'text/csv', buffer: Buffer.from(`accession,value,comment\n${accession},987,Synthetic`) }); await send(lab, 'Import', {});
    has(await lab.locator('main').innerText(), 'control of this test was rejected');
  });
  await attempt('after a good control the result is imported', async () => {
    await visit(lab, '/LabQuality'); has(await send(lab, 'AddRun', { LabTestId: testId, ControlLevel: 'Normal', LotNumber: 'T' + stamp, TargetMean: 10, StandardDeviation: 1, MeasuredValue: 10.2 }), 'in control');
    await lab.setInputFiles('input[name=file]', { name: 'a.csv', mimeType: 'text/csv', buffer: Buffer.from(`accession,value,comment\n${accession},987,Synthetic\nL0000000000,1,none`) }); await send(lab, 'Import', {});
    const t = await lab.locator('main').innerText(); has(t, '1 imported, 1 not imported');
  });
  const ruleRow = p => p.locator('tr', { hasText: 'Lab limit ' + stamp });
  await attempt('a critical limit is entered by one doctor and validated by another', async () => {
    await visit(doctor, '/DecisionSupport/Rules'); await doctor.selectOption('#rtp', 'Critical laboratory limit');
    await send(doctor, 'AddRule', { Name: 'Lab limit ' + stamp, Severity: 'Critical', LabTestId: testId, HighLimit: 900, Message: 'Synthetic', SourceReference: 'Automated test, not clinical' });
    await visit(doctor2, '/DecisionSupport/Rules'); await Promise.all([doctor2.waitForNavigation(), ruleRow(doctor2).locator('button').click()]); has(await message(doctor2), 'in force');
  });
  await attempt('laboratory completes the result', async () => { await visit(lab, '/Lab/EditResult/' + resultId); await send(lab, 'main', { Status: 'Completed' }, 'button[type=submit]'); await visit(lab, '/Lab/ResultDetails/' + resultId); has(await lab.locator('main').innerText(), 'Completed'); });
  await attempt('the critical result reaches the doctor and cannot be closed without an action', async () => {
    await visit(doctor, `/Results?show=critical&patientId=${patientId}`); has(await doctor.locator('main').innerText(), '987');
    return await doctor.locator('input[name=actionTaken]').first().getAttribute('required') !== null;
  });
  await attempt('a nurse cannot sign off a result', async () => { await visit(nurse, `/Results?patientId=${patientId}`); return await nurse.locator('form[action*="Acknowledge"]').count() === 0; });
  await attempt('doctor reviews the result', async () => has(await send(doctor, 'Acknowledge', { actionTaken: 'Synthetic action' }), 'Result reviewed'));
  await attempt('the limit is switched off again', async () => { await visit(doctor2, '/DecisionSupport/Rules'); await Promise.all([doctor2.waitForNavigation(), ruleRow(doctor2).locator('button').click()]); has(await message(doctor2), 'switched off'); });

  // ── Imaging ──
  let study;
  await attempt('imaging order appears on the worklist', async () => {
    await visit(doctor, `/Orders/Create?patientId=${patientId}&orderType=Imaging`); has(await send(doctor, 'main', { RadiologyTestId: { index: 1 }, ClinicalReason: 'Synthetic' }, 'text=Place order'), 'was placed');
    await visit(radiologist, '/Imaging'); study = (await radiologist.locator('tr', { hasText: name }).first().locator('a').getAttribute('href')); return !!study;
  });
  await attempt('examination is planned and progresses in order', async () => {
    await visit(radiologist, study); has(await send(radiologist, 'Schedule', { room: 'Room 1' }), 'scheduled');
    for (const step of ['Arrived', 'In progress', 'Images acquired']) { await Promise.all([radiologist.waitForNavigation(), radiologist.locator(`button[value="${step}"]`).click()]); has(await message(radiologist), 'Progress saved'); }
  });
  await attempt('an invalid DICOM number is refused', async () => { const m = await send(radiologist, 'Imaging/Link', { studyUid: 'not-a-uid' }); if (/Images linked/.test(m)) throw new Error('accepted'); });
  await attempt('without a PACS the page says so instead of failing', async () => { const m = await send(radiologist, 'Imaging/Link', {}); if (!m || /Images linked/.test(m)) throw new Error('message: ' + m); });
  await attempt('report is written and authorised by the radiologist', async () => {
    await visit(radiologist, '/Radiology/EditResult/' + study.match(/\d+/)[0]); await send(radiologist, 'main', { Findings: 'Synthetic findings', Impression: 'Synthetic', Status: 'Completed' }, 'button[type=submit]');
    await visit(radiologist, study); has(await send(radiologist, 'Imaging/Authorise', {}), 'authorised');
  });

  // ── Beds ──
  let bed;
  await attempt('a bed can be reserved, and only for that patient', async () => {
    await visit(nurse, '/BedFlow'); bed = await nurse.locator('select[name=bedId]').evaluate(s => s.options[1].value);
    await nurse.locator('details').first().evaluate(d => d.open = true); await pick(nurse, 'main', name.split(' ')[1]);
    has(await send(nurse, 'Reserve', { bedId: bed, reason: 'Synthetic' }), 'Bed reserved');
    if (await nurse.locator(`select[name=bedId] option[value="${bed}"]`).count()) throw new Error('still offered');
  });
  await attempt('the reservation can be cancelled and is in the history', async () => {
    const row = nurse.locator('tr', { hasText: name }).first(); await Promise.all([nurse.waitForNavigation(), row.locator('button').click()]); has(await message(nurse), 'bed is free'); has(await nurse.locator('main').innerText(), 'Available to Reserved');
  });

  // ── Theatre ──
  await attempt('theatre record: team and checklist', async () => {
    // Its own operation, because older ones can be finished or belong to a restricted chart.
    await visit(admin, '/OperationTheatre/Create'); const sel = admin.locator('select[name=PatientId]'); if (await sel.count()) await sel.selectOption(String(patientId));
    await send(admin, 'main', { ProcedureName: 'Synthetic procedure ' + stamp, SurgeonDoctorId: { index: 1 }, OperationTheatreId: { index: 1 }, ScheduledDate: local(new Date(Date.now() + 864e5 * (3 + Number(stamp.slice(-3)) % 300))).slice(0, 11) + '10:00' });
    const operation = sql(`SELECT Id FROM OTSchedules WHERE ProcedureName='Synthetic procedure ${stamp}'`).trim(); if (!operation) throw new Error('not booked: ' + await message(admin));
    await visit(doctor, '/TheatreRecords/Operation/' + operation);
    if (doctor.url().includes('EmergencyAccess')) throw new Error('restricted chart');
    has(await send(doctor, 'AddMember', { name: 'Synthetic Nurse ' + stamp }), 'Team member added');
    await Promise.all([doctor.waitForNavigation(), doctor.locator('li', { hasText: 'Synthetic Nurse ' + stamp }).locator('button').click()]); has(await message(doctor), 'removed');
  });

  // ── Roster ──
  await attempt('roster: a shift is planned, an overlap is left out', async () => {
    await visit(admin, '/Roster'); const fields = { staffId: { index: 2 }, shiftId: { index: 0 }, from: day(40 + Number(stamp.slice(-2))), to: day(40 + Number(stamp.slice(-2))) };
    const first = await send(admin, '/Roster/Plan', fields), second = await send(admin, '/Roster/Plan', fields);
    if (!/planned\./.test(first)) throw new Error(first); has(second, 'Not planned');
  });
  await attempt('staff see their own shifts and cannot plan', async () => { await visit(nurse, '/Roster/Mine'); await visit(nurse, '/Roster'); return await nurse.locator('form[action*="/Roster/Plan"]').count() === 0; });

  // ── Purchasing ──
  await attempt('request, approval, order, bill', async () => {
    await visit(nurse, '/Procurement'); has(await send(nurse, 'RequestItems', { department: 'Ward ' + stamp, reason: 'Synthetic', 'items[0].InventoryItemId': { index: 1 }, 'items[0].Quantity': 3 }), 'sent for approval');
    await visit(accountant, '/Procurement'); const row = accountant.locator('tr', { hasText: 'Ward ' + stamp }); await Promise.all([accountant.waitForNavigation(), row.locator('button[value=true]').click()]); has(await message(accountant), 'approved');
    await visit(accountant, await accountant.locator('tr', { hasText: 'Ward ' + stamp }).locator('a').getAttribute('href'));
    has(await send(accountant, 'main', { vendorId: { index: 1 }, 'items[0].UnitCost': 12.5 }), 'order created'); has(await accountant.locator('main').innerText(), '37.50');
    has(await send(accountant, '/Procurement/Bill', { invoiceNumber: 'SYN-' + stamp }), 'draft purchase bill'); return accountant.url().includes('/PurchaseBills/Details');
  });
  await attempt('nurses cannot approve purchases', async () => { const r = await visit(nurse, '/Procurement/Order'); return /AccessDenied/.test(nurse.url()) || r.status() === 403; });
  await attempt('transfer of more stock than there is is refused', async () => { await visit(admin, '/Procurement/Transfers'); const m = await send(admin, '/Procurement/Transfer', { fromItemId: { index: 1 }, toHospitalId: { index: 2 }, quantity: 99999, reason: 'Synthetic' }); if (/Stock transferred/.test(m)) throw new Error('accepted'); });
  await attempt('expiry list opens', async () => (await visit(nurse, '/Procurement/Expiry?days=365')).status() === 200);

  // ── Insurance claims ──
  await attempt('claim moves only along its steps and never above the claimed amount', async () => {
    await visit(receptionist, '/Tpa/CreateClaim'); await send(receptionist, 'main', { TpaProviderId: { index: 1 }, PatientId: String(patientId), ClaimedAmount: 1000, Remarks: 'Synthetic ' + stamp });
    await visit(accountant, '/Claims?status=Pending'); await visit(accountant, await accountant.locator('tr', { hasText: name }).first().locator('a').getAttribute('href'));
    const move = async (status, fields) => { const f = accountant.locator('form', { has: accountant.locator(`input[name=status][value="${status}"]`) }); for (const [k, v] of Object.entries(fields)) { await f.locator(`[name=${k}]`).evaluate((e, v) => { e.removeAttribute('max'); e.value = v; }, String(v)); } await Promise.all([accountant.waitForNavigation(), f.locator('button').click()]); return message(accountant); };
    has(await move('Submitted', { details: 'ref' }), 'Claim updated'); has(await move('Approved', { amount: 5000 }), 'from 0.01'); has(await move('Approved', { amount: 800 }), 'Claim updated'); has(await move('Settled', { amount: 800 }), 'Claim updated');
    has(await accountant.locator('main').innerText(), 'This claim is finished');
  });

  // ── Infection control and indicators ──
  await attempt('infection is reported and closed', async () => {
    await visit(nurse, '/InfectionControl'); await nurse.locator('details').first().evaluate(d => d.open = true); await pick(nurse, 'main', name.split(' ')[1]);
    has(await send(nurse, 'InfectionControl/Report', { Organism: 'Synthetic ' + stamp }), 'Infection reported');
    const row = nurse.locator('tr', { hasText: 'Synthetic ' + stamp }); await Promise.all([nurse.waitForNavigation(), row.locator('button[value=true]').click()]); await message(nurse);
  });
  await attempt('quality indicators show the counts behind them', async () => { await visit(admin, '/InfectionControl/Indicators'); has(await admin.locator('main').innerText(), 'patient days of'); });

  // ── Specialist services ──
  await visit(doctor, '/Specialty');
  for (const service of await doctor.locator('a[href*="/Specialty?service="]').evaluateAll(a => a.map(x => x.getAttribute('href'))))
    await attempt(`specialist case with a completed form: ${service.split('=')[1]}`, async () => {
      await visit(doctor, service); await doctor.locator('main details').first().evaluate(d => d.open = true); await pick(doctor, 'main', name.split(' ')[1]);
      const m = await send(doctor, '/Specialty/Open', { reason: 'Synthetic ' + stamp }); has(m, 'Case opened'); const page = doctor.url();
      await visit(doctor, await doctor.locator('a[href*="/ClinicalChart/Form?"]').first().getAttribute('href'));
      for (const f of await doctor.locator('main [name^="f_"]').all()) { const t = await f.evaluate(e => e.type); if (t === 'select-one') await f.selectOption({ index: 1 }); else if (t === 'number') await f.fill(await f.evaluate(e => e.min || '1')); else if (t === 'date') await f.fill(day(0)); else if (t === 'datetime-local') await f.fill(local(new Date())); else await f.fill('Synthetic'); }
      has(await send(doctor, 'SaveForm', {}), 'saved'); if (doctor.url().split('?')[0] !== page.split('?')[0]) throw new Error('did not return to the case');
      has(await send(doctor, '/Specialty/Update', { nextReview: day(7) }), 'review saved');
      await doctor.locator('form', { has: doctor.locator('textarea[name=summary]') }).evaluate(f => { f.closest('details').open = true; f.querySelector('textarea').value = 'Synthetic end'; });
      await Promise.all([doctor.waitForNavigation(), doctor.locator('button', { hasText: 'Close case' }).click()]); has(await message(doctor), 'Case closed');
    });

  // ── The way home: the last step of the journey of clinical.js ──
  await attempt('doctor discharges the patient; the report names the allergy and the bed is free again', async () => {
    const { admission } = JSON.parse(fs.readFileSync(path.join(__dirname, 'results', 'journey.json'))), bed = sql(`SELECT BedId FROM IPDAdmissions WHERE Id=${admission}`);
    const allergy = sql(`SELECT TOP 1 Substance FROM PatientAllergies WHERE PatientId=${patientId}`);
    await visit(doctor, '/Discharge/Patient?admissionId=' + admission);
    await doctor.selectOption('[name=ConditionAtDischarge]', { index: 1 });
    for (const [k, v] of Object.entries({ FinalDiagnosis: 'Synthetic diagnosis', HospitalCourse: 'Synthetic course', DischargeMedications: 'None', AdviceOnDischarge: 'Synthetic advice' })) await doctor.fill(`[name=${k}]`, v);
    doctor.once('dialog', d => d.accept());
    await Promise.all([doctor.waitForNavigation(), doctor.locator('button.btn-success[type=submit]').last().click()]);
    has(await doctor.locator('main').innerText(), allergy);
    if (sql(`SELECT Status FROM IPDAdmissions WHERE Id=${admission}`) !== 'Discharged') throw new Error('still admitted');
    const state = sql(`SELECT Status FROM Beds WHERE Id=${bed}`); if (state === 'Occupied') throw new Error('the bed is still occupied');
  });

  for (const [n, p] of Object.entries(people)) check(`no script or server errors for ${n}`, !p.problems.length, [...new Set(p.problems)].join('; '));
  await browser.close(); finish('operations');
})().catch(e => { console.error(e); process.exit(2); });
