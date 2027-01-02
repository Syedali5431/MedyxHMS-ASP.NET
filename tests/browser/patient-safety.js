// Patient safety: resuscitation decisions and care plans, dose limits with approval, kidney values, as-needed doses, diets and the kitchen list.
// One admitted demo patient without a decision and without a diet is used. All limits are invented; everything is removed at the end.
const { open, signIn, attempt, finish, visit, send, has, sql, local, resultsDir } = require('./common');
(async () => {
  const browser = await open(); const [doctor, doctor2, nurse, pharmacist, desk, lab] = await Promise.all(['doctor', 'doctor2', 'nurse', 'pharmacist', 'receptionist', 'lab'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const main = p => p.locator('main').innerText(), at = p => new URL(p.url()).pathname;
  const tables = ['MedicationAdministrations', 'ClinicalAlerts', 'ClinicalOrderEvents', 'ClinicalOrders', 'MedicationOrders', 'PatientAllergyEvents', 'PatientAllergyReviews', 'DietOrders', 'KidneyValues', 'DoseLimits', 'AdvanceCareDocuments', 'ResuscitationDecisions', 'PatientAllergies', 'VitalSigns'].filter(t => one(`SELECT COUNT(*) FROM sys.tables WHERE name = '${t}'`) === '1');
  const before = Object.fromEntries(tables.map(t => [t, +one(`SELECT ISNULL(MAX(Id), 0) FROM ${t}`)]));
  const inUse = one("SELECT Id FROM DoseLimits WHERE Status IN ('Approved', 'Draft')").split(/\s+/).filter(Boolean).map(id => [id, one(`SELECT Status FROM DoseLimits WHERE Id = ${id}`)]);
  const [stay, patient] = one("SELECT TOP 1 CONCAT(a.Id, ' ', a.PatientId) FROM IPDAdmissions a WHERE a.Status = 'Admitted' AND ISNULL(a.HospitalId, 1) = 1 AND NOT EXISTS (SELECT 1 FROM ResuscitationDecisions d WHERE d.PatientId = a.PatientId) AND NOT EXISTS (SELECT 1 FROM DietOrders o WHERE o.IPDAdmissionId = a.Id) ORDER BY a.Id").split(' ');
  const medicine = one("SELECT TOP 1 Id FROM Medicines WHERE GenericName LIKE 'Cetirizine%' AND IsActive = 1 AND ISNULL(HospitalId, 1) = 1 ORDER BY Id"), test = one('SELECT TOP 1 Id FROM LabTests WHERE IsActive = 1 ORDER BY Id DESC');
  const care = '/CareDecisions/Patient/' + patient, day = n => local(new Date(Date.now() + n * 864e5)).slice(0, 10);
  const limit = { Substance: 'Cetirizine', MaxSingle: 20, MaxDaily: 40, Source: 'Browser test, invented' };
  const order = async (p, dose, more = {}) => { await visit(p, `/Orders/Create?patientId=${patient}&encounterType=IPD&encounterId=${stay}&orderType=Medication`); return send(p, 'main', { MedicineId: medicine, Dose: dose, Frequency: 'Twice daily', ScheduleTimes: '08:00, 20:00', ClinicalReason: 'Browser test', ...more }, 'text=Place order'); };
  try {
    for (const [id] of inUse) sql(`UPDATE DoseLimits SET Status = 'Out of use' WHERE Id = ${id}`);
    sql(`UPDATE MedicationOrders SET Status = 'Paused by test' WHERE PatientId = ${patient} AND Status = 'Active'`);

    await attempt('who may open what', async () => {
      for (const [p, u] of [[desk, care], [desk, '/DoseLimits'], [desk, '/Diet'], [lab, '/DoseLimits'], [lab, '/Diet'], [nurse, '/DoseLimits/Propose']]) { await visit(p, u); if (at(p) === u) throw new Error(u + ' is open'); }
      await visit(nurse, care); expect('decision forms for a nurse', await nurse.locator('main form[action*="Decide"]').count(), 0); });

    // ── Resuscitation ──
    await attempt('without a decision the banner says so', async () => { await visit(nurse, care); has(await main(nurse), 'No resuscitation decision recorded'); });
    await attempt('a missing day of review is asked for and the text stays', async () => {
      await visit(doctor, care); has(await send(doctor, 'Decide', { decision: 'Not for resuscitation', goal: 'Comfort care', reason: 'Browser reason that stays', discussedWith: 'Patient' }), 'next review'); expect('reason', await doctor.inputValue('#d-reason'), 'Browser reason that stays'); });
    await attempt('the decision of a doctor stands on every page of the patient', async () => {
      has(await send(doctor, 'Decide', { reviewOn: day(7) }), 'recorded');
      for (const u of [`/ClinicalChart/Chart/${patient}`, `/Emar/Chart/${patient}`, `/Nursing/Patient/${stay}`, `/Orders/Create?patientId=${patient}`]) { await visit(nurse, u); has(await main(nurse), 'NOT FOR RESUSCITATION'); } });
    await attempt('the desk does not see the decision', async () => { for (const u of [`/Patient/Details/${patient}`, `/IPD/Details/${stay}`]) { await visit(desk, u); if (/RESUSCITATION/i.test(await main(desk))) throw new Error('shown at ' + u); } });
    await attempt('a late review is marked and still counts', async () => {
      sql(`UPDATE ResuscitationDecisions SET ReviewOn = DATEADD(day, -1, GETDATE()) WHERE PatientId = ${patient}`); await visit(nurse, care); const t = await main(nurse); has(t, 'NOT FOR RESUSCITATION'); has(t, 'review is late');
      await visit(nurse, '/CareDecisions'); has(await nurse.locator(`main tr:has(a[href="${care}"])`).innerText(), 'review is late'); });
    await attempt('a decision maker needs a phone number, and is kept', async () => {
      await visit(nurse, care); has(await send(nurse, 'AddDocument', { kind: 'Substitute decision maker', personName: 'Browser Person' }), 'phone number'); has(await send(nurse, 'AddDocument', { kind: 'Substitute decision maker', personName: 'Browser Person', phone: '000' }), 'Saved'); has(await main(nurse), 'Browser Person');
      has(await send(nurse, 'EndDocument', { reason: 'Browser: other person' }), 'does not count'); });
    await attempt('a new decision replaces the old one, which stays readable', async () => {
      await visit(doctor2, care); has(await send(doctor2, 'Decide', { decision: 'For resuscitation', goal: 'Full treatment', reason: 'Browser: recovered', discussedWith: 'Patient', reviewOn: '' }), 'recorded'); const t = await main(doctor2); has(t, 'Replaced by a newer decision'); if (/NOT FOR/.test(t)) throw new Error('the old one is still in the banner'); });
    await attempt('withdrawing needs a reason', async () => { has(await send(doctor2, 'Withdraw', { reason: 'Browser: mistake' }), 'withdrawn'); has(await main(doctor2), 'No resuscitation decision recorded'); });

    // ── Dose limits ──
    await attempt('without limits nothing is checked, and the order page says so', async () => { await visit(doctor, '/DoseLimits'); has(await main(doctor), 'Doses are not checked'); await visit(doctor, `/Orders/Create?patientId=${patient}&orderType=Medication`); has(await main(doctor), 'no dose limits in use'); });
    await attempt('a pharmacist enters a limit and cannot approve it', async () => {
      await visit(pharmacist, '/DoseLimits/Propose'); has(await send(pharmacist, 'main', { ...limit, MaxDaily: 10 }), 'cannot be lower'); expect('substance', await pharmacist.inputValue('#l-sub'), 'Cetirizine');
      await send(pharmacist, 'main', limit); if (!/\/Limit\/\d+$/.test(at(pharmacist))) throw new Error(at(pharmacist)); has(await main(pharmacist), 'Awaiting approval'); expect('approve buttons', await pharmacist.locator('button[value=true]').count(), 0); });
    const page = at(pharmacist);
    await attempt('the trial compares like a real order', async () => {
      const ask = async q => { await visit(doctor, page + '?' + q); return doctor.locator('#trial').innerText(); };
      has(await ask('dose=20 mg&times=2'), 'No alert'); has(await ask('dose=21 mg&times=1'), 'above the limit of 20 mg'); has(await ask('dose=3 tablets&strength=10mg&times=1'), '30 mg'); has(await ask('dose=some&times=1'), 'could not be read'); });
    await attempt('a draft does not count', async () => { has(await order(doctor, '50 mg'), 'laced'); sql(`DELETE ClinicalOrderEvents WHERE Id > ${before.ClinicalOrderEvents ?? 0}; DELETE ClinicalOrders WHERE Id > ${before.ClinicalOrders}; DELETE MedicationOrders WHERE Id > ${before.MedicationOrders}`); });
    await attempt('the doctor approves it', async () => { await visit(doctor, page); has(await send(doctor, 'Decide', {}, 'button[value=true]'), 'approved'); });
    await attempt('a dose above the limit stops the order until there is a reason', async () => {
      has(await order(doctor, '50 mg'), 'needs your decision'); has(await main(doctor), 'above the limit of 20 mg'); await send(doctor, 'main', { OverrideReason: 'Browser: agreed with the pharmacist' }, 'text=Place order');
      const id = one(`SELECT MAX(Id) FROM ClinicalOrders WHERE PatientId = ${patient}`); await visit(nurse, '/Orders/Details/' + id); has(await main(nurse), 'above the limit of 20 mg'); has(await main(nurse), 'Browser: agreed with the pharmacist');
      sql(`UPDATE MedicationOrders SET Status = 'Paused by test' WHERE PatientId = ${patient} AND Status = 'Active'`); });
    await attempt('an as-needed medicine: the doses of a day are added up', async () => {
      await order(doctor, '20 mg', { IsPrn: true, Frequency: 'every 12 hours', ScheduleTimes: '' }); const id = one(`SELECT MAX(Id) FROM MedicationOrders WHERE PatientId = ${patient} AND Status = 'Active'`); if (id === 'NULL') throw new Error('not ordered: ' + await main(doctor));
      const cols = { MedicationOrderId: id, Outcome: "'Given'", DoseGiven: "'20 mg'", AdministeredAt: 'DATEADD(hour, -5, GETDATE())' }, need = one("SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('MedicationAdministrations') AND is_identity = 0 AND is_nullable = 0").split(/\s+/);
      for (let i = 0; i < 2; i++) sql(`INSERT MedicationAdministrations (${need.join(',')}) VALUES (${need.map(c => cols[c] ?? (/At$/.test(c) ? 'GETDATE()' : /^Is|^Has|^Was/.test(c) ? 0 : "''")).join(',')})`);
      const give = { Outcome: 'Given', ManualCheck: true }; const form = `Record"]:has([name=OrderId][value="${id}"])[method="post`;
      await visit(nurse, '/Emar/Chart/' + patient); has(await send(nurse, form, { ...give, Reason: 'Pain' }), '60 mg in 24 hours'); has(await send(nurse, form, { ...give, Reason: 'Browser: doctor on call agreed', AboveLimitAgreed: true }), 'ecorded'); });
    await attempt('a weak kidney raises an alert about a present medicine', async () => {
      await visit(pharmacist, '/DoseLimits/Propose'); await send(pharmacist, 'main', { Substance: 'Cetirizine', KidneyBelow: 30, Avoid: true, Source: 'Browser test, invented' }); const u = at(pharmacist); await visit(doctor2, u); has(await send(doctor2, 'Decide', {}, 'button[value=true]'), 'approved');
      const own = `/DoseLimits/Patient/${patient}`; await visit(nurse, own); has(await send(nurse, 'AddKidney', { value: 75 }), 'saved'); has(await main(nurse), 'Within the limits'); has(await send(nurse, 'AddKidney', { value: 22 }), '1 dose alert'); has(await main(nurse), 'should not be used');
      await visit(doctor, '/ClinicalChart/Chart/' + patient); has(await main(doctor), 'should not be used');
      await visit(nurse, own); has(await send(nurse, 'StrikeOut', { reason: 'Browser: wrong patient' }), 'struck out'); has(await main(nurse), 'Within the limits'); });
    await attempt('a laboratory test can be the source of the kidney value', async () => {
      const old = one("SELECT Value FROM Settings WHERE [Key] = 'Dose:KidneyLabTestId'"); await visit(pharmacist, '/DoseLimits'); has(await send(pharmacist, 'KidneyTest', { testId: test }), 'Saved'); expect('setting', one("SELECT Value FROM Settings WHERE [Key] = 'Dose:KidneyLabTestId'"), test); sql(`UPDATE Settings SET Value = '${old}' WHERE [Key] = 'Dose:KidneyLabTestId'`); });
    await attempt('a change is a new draft, and ending needs a reason', async () => {
      await visit(pharmacist, page); await Promise.all([pharmacist.waitForNavigation(), pharmacist.click('a[href*="Propose?from="]')]); await send(pharmacist, 'main', { MaxSingle: 15 }); has(await main(pharmacist), 'replaces limit'); await visit(doctor, at(pharmacist)); has(await send(doctor, 'Decide', { note: 'Browser: no' }, 'button[value=false]'), 'rejected');
      await visit(doctor, page); has(await send(doctor, 'DoseLimits/End', { reason: 'Browser: test over' }), 'out of use'); });

    // ── Diets ──
    await attempt('without a diet the kitchen list tells to ask', async () => { await visit(nurse, '/Diet'); has(await nurse.locator(`main tr:has(a[href="/Diet/Stay/${stay}"])`).innerText(), 'No diet ordered'); });
    await attempt('a food allergy must be confirmed', async () => {
      await visit(nurse, '/ClinicalChart/Chart/' + patient); await send(nurse, 'AddAllergy', { substance: 'Browsernuts', allergyType: 'Food', severity: 'Severe' });
      await visit(nurse, '/Diet/Stay/' + stay); has(await send(nurse, 'Diet/Order', { kind: 'Food and drink', fluidLimitMl: 1200, notes: 'Browser note' }), 'Browsernuts'); expect('note', await nurse.inputValue('#f-note'), 'Browser note');
      await nurse.locator('input[value="Vegetarian"]').check(); has(await send(nurse, 'Diet/Order', { allergiesSeen: true }), 'ordered'); await visit(nurse, '/Diet'); const t = await nurse.locator(`main tr:has(a[href="/Diet/Stay/${stay}"])`).innerText(); for (const x of ['Vegetarian', 'Browsernuts', '1200 mL', 'Browser note']) has(t, x); });
    await attempt('nil by mouth needs a reason and stands in the banner', async () => {
      await visit(nurse, '/Diet/Stay/' + stay); has(await send(nurse, 'Diet/Order', { kind: 'Nil by mouth', notes: '' }), 'why the patient must not eat'); has(await send(nurse, 'Diet/Order', { kind: 'Nil by mouth', notes: 'Browser: operation' }), 'ordered'); await visit(doctor, '/Emar/Chart/' + patient); has(await main(doctor), 'NIL BY MOUTH'); });
    await attempt('a planned change waits and can be taken back', async () => {
      await visit(nurse, '/Diet/Stay/' + stay); has(await send(nurse, 'Diet/Order', { kind: 'Clear fluids only', startAt: local(new Date(Date.now() + 5 * 36e5)), notes: '', allergiesSeen: true }), 'ordered'); await visit(nurse, '/Diet'); const t = await nurse.locator(`main tr:has(a[href="/Diet/Stay/${stay}"])`).innerText(); has(t, 'NIL BY MOUTH'); has(t, 'Clear fluids only');
      await visit(nurse, '/Diet/Stay/' + stay); has(await send(nurse, 'Diet/Cancel', { reason: 'Browser: moved' }), 'taken back'); });
    await attempt('the kitchen sees the list, and nothing of the chart', async () => {
      const user = one("SELECT TOP 1 u.Id FROM AspNetUsers u WHERE u.Email = 'receptionist.uat@hospital.com'"), old = one(`SELECT RoleId FROM AspNetUserRoles WHERE UserId = '${user}'`).split(/\s+/), role = one("SELECT Id FROM AspNetRoles WHERE Name = 'Staff'");
      sql(`DELETE AspNetUserRoles WHERE UserId = '${user}'; INSERT AspNetUserRoles (UserId, RoleId) VALUES ('${user}', '${role}')`);
      try { const k = await signIn(browser, 'receptionist'); await visit(k, '/Diet'); const t = await main(k); has(t, 'NIL BY MOUTH'); expect('links to patients', await k.locator('main a[href*="/Diet/Stay"]').count(), 0); for (const u of ['/Diet/Stay/' + stay, care, '/ClinicalChart/Chart/' + patient]) { await visit(k, u); if (at(k) === u) throw new Error(u + ' is open'); } }
      finally { sql(`DELETE AspNetUserRoles WHERE UserId = '${user}'; ${old.map(r => `INSERT AspNetUserRoles (UserId, RoleId) VALUES ('${user}', '${r}')`).join(';')}`); } });
    await attempt('on a phone nothing is wider than the page', async () => { await nurse.setViewportSize({ width: 390, height: 800 }); for (const u of [care, '/CareDecisions', '/DoseLimits', page, `/DoseLimits/Patient/${patient}`, '/Diet', '/Diet/Stay/' + stay]) { await visit(nurse, u); const wide = await nurse.evaluate(() => document.documentElement.scrollWidth - innerWidth); if (wide > 1) throw new Error(`${u}: ${wide} px`); } });
    await attempt('no page errors', async () => { const p = [doctor, doctor2, nurse, pharmacist, desk, lab].flatMap(x => x.problems).filter(x => !/40[03]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    for (const t of tables) sql(`DELETE ${t} WHERE Id > ${before[t]}`);
    sql(`UPDATE MedicationOrders SET Status = 'Active' WHERE Status = 'Paused by test'`);
    for (const [id, status] of inUse) sql(`UPDATE DoseLimits SET Status = '${status}' WHERE Id = ${id}`);
    await browser.close(); finish('patient-safety');
  }
})();
