// Blood bank: bags, blood group by two people, cross-match, refusals, emergency release, bedside check, reaction, return.
// The business result is read from the database each time, not only from the message.
const { open, signIn, check, attempt, finish, visit, send, has, sql } = require('./common');
const stamp = Date.now().toString().slice(-7), today = n => new Date(Date.now() + n * 864e5).toISOString().slice(0, 10);
const one = q => sql(q).trim().split(/\r?\n/)[0].trim();
const bag = n => `T${stamp}-${n}`;

(async () => {
  const browser = await open(), p = {};
  for (const r of ['lab', 'pathologist', 'nurse', 'doctor', 'receptionist']) p[r] = await signIn(browser, r);
  const { lab, pathologist, nurse, doctor, receptionist } = p;
  // Two patients who have no tested group yet.
  const [a, b] = sql("SELECT TOP 2 CONCAT(Id, '|', PatientId, '|', FirstName) FROM Patients p WHERE IsActive = 1 AND NOT EXISTS (SELECT 1 FROM BloodGroupTests t WHERE t.PatientId = p.Id) AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id AND r.IsActive = 1) ORDER BY Id DESC").trim().split(/\r?\n/).map(l => { const [id, number, name] = l.trim().split('|'); return { id, number, name }; });
  const unit = n => one(`SELECT CONCAT(Id, '|', Status) FROM BloodUnits WHERE BagNumber = '${bag(n)}'`).split('|');
  const stock = g => one(`SELECT CONCAT(SUM(UnitsAvailable), '|', SUM(UnitsReserved)) FROM BloodInventories i WHERE BloodGroup = '${g}' AND HospitalId = (SELECT TOP 1 HospitalId FROM BloodUnits WHERE BagNumber = '${bag(1)}')`).split('|').map(Number);
  const issues = () => Number(one('SELECT COUNT(*) FROM BloodIssues'));
  const add = async (n, group, more = {}) => { await visit(lab, '/BloodBank/Units'); return send(lab, 'AddUnit', { BagNumber: bag(n), BloodGroup: group, Component: 'Red cells', VolumeMl: 280, ExpiresOn: today(20), Source: 'Synthetic', ...more }); };
  const tests = (page, who) => visit(page, '/BloodBank/Tests?patientId=' + who.id);

  // ── Bags ──
  await attempt('the laboratory adds a bag and the stock rises by one', async () => {
    has(await add(1, 'A+'), 'Bag added'); const before = stock('A+')[0]; has(await add(2, 'A+'), 'Bag added'); return stock('A+')[0] === before + 1;
  });
  await attempt('the same bag cannot be added twice', async () => has(await add(1, 'A+'), 'in the list already'));
  await attempt('a bag from the counted stock does not raise the count', async () => { const before = stock('A+')[0]; has(await add(3, 'A+', { alreadyCounted: true }), 'Bag added'); return stock('A+')[0] === before; });
  await attempt('an expired bag is refused by the server too', async () => {
    await visit(lab, '/BloodBank/Units'); await lab.locator('#bagExpiry').evaluate(e => e.removeAttribute('min'));
    has(await send(lab, 'AddUnit', { BagNumber: bag(90), BloodGroup: 'A+', ExpiresOn: today(-3) }), 'has expired'); return unit(90)[0] === '' || unit(90).length === 1;
  });
  for (const [n, g] of [[4, 'O-'], [5, 'B+'], [6, 'O-'], [7, 'A+']]) await attempt(`bag ${n} of group ${g} is added`, async () => has(await add(n, g), 'Bag added'));
  await attempt('the count cannot fall below the numbered bags', async () => { await visit(lab, '/BloodBank'); const f = lab.locator('form:has(input[name=bloodGroup][value="A+"])').first(); await f.locator('[name=unitsAvailable]').fill('0'); await Promise.all([lab.waitForNavigation(), f.locator('button').click()]); has(await lab.locator('.alert-danger').innerText(), 'are in the list'); });

  // ── Refusals before the tests ──
  await attempt('without a tested group no bag is offered to a nurse', async () => { await visit(nurse, '/BloodBank/Issue?patientId=' + a.id); has(await nurse.locator('main').innerText(), 'not tested and confirmed'); return await nurse.locator('[name=unitIds]').count() === 0; });
  await attempt('a forged issue of such a bag is refused', async () => {
    const before = issues(); await visit(nurse, '/BloodBank/Issue?patientId=' + a.id);
    const answer = await nurse.evaluate(async ([patient, id]) => { const t = document.querySelector('input[name=__RequestVerificationToken]').value; const r = await fetch('/BloodBank/Issue', { method: 'POST', body: new URLSearchParams({ patientId: patient, unitIds: id, emergency: 'true', emergencyReason: 'x', __RequestVerificationToken: t }) }); return r.text(); }, [a.id, unit(4)[0]]);
    has(answer, 'Only a doctor can release blood'); return issues() === before && unit(4)[1] === 'Available';
  });

  // ── Blood group ──
  await attempt('a patient is found by name in the list', async () => {
    await visit(lab, '/BloodBank/Tests'); const box = lab.locator('[data-patient-picker]').first(); await box.locator('input[type=text]').fill(a.number);
    await Promise.all([lab.waitForNavigation(), box.locator('.picker-list button').first().click()]); return lab.url().endsWith('patientId=' + a.id);
  });
  await attempt('the first result waits and is not shown', async () => { await tests(lab, a); has(await send(lab, 'AddGroupTest', { sampleNumber: 'S1' + stamp, bloodGroup: 'A+', antibodyScreen: 'Negative' }), 'second person'); await tests(pathologist, a); has(await pathologist.locator('main').innerText(), 'shown after confirmation'); });
  await attempt('the same person cannot confirm', async () => { await tests(lab, a); return await lab.locator('form[action*="ConfirmGroupTest"]').count() === 0; });
  await attempt('a second person confirms, the banner shows the tested group', async () => {
    await tests(pathologist, a); has(await send(pathologist, 'ConfirmGroupTest', { bloodGroup: 'A+' }), 'confirmed'); await visit(nurse, '/BloodBank/Issue?patientId=' + a.id);
    has(await nurse.locator('.patient-banner').innerText(), 'blood group A+ (tested)'); return one(`SELECT BloodGroup FROM Patients WHERE Id = ${a.id}`) === 'A+';
  });
  await attempt('two different results put the group in doubt', async () => {
    await tests(lab, b); await send(lab, 'AddGroupTest', { sampleNumber: 'S2' + stamp, bloodGroup: 'B+', antibodyScreen: 'Negative' }); await tests(pathologist, b);
    has(await send(pathologist, 'ConfirmGroupTest', { bloodGroup: 'O+' }), 'results differ'); return one(`SELECT Status FROM BloodGroupTests WHERE PatientId = ${b.id}`) === 'Results differ';
  });

  // ── Cross-match and issue ──
  await attempt('only suitable bags are offered for the cross-match', async () => { await tests(lab, a); const t = await lab.locator('#cmUnit').innerText(); has(t, bag(1)); return !t.includes(bag(5)); });
  await attempt('without a cross-match nothing is ready', async () => { await visit(nurse, '/BloodBank/Issue?patientId=' + a.id); return await nurse.locator(`input[value="${unit(1)[0]}"][name=unitIds]`).count() === 0; });
  const match = async (n, result, who = a) => { await tests(lab, who); return send(lab, 'CrossMatch', { unitId: unit(n)[0], sampleNumber: 'S1' + stamp, result }); };
  await attempt('an incompatible bag stays refused', async () => { has(await match(7, 'Incompatible'), 'Incompatible'); await visit(doctor, '/BloodBank/Issue?patientId=' + a.id); return await doctor.locator(`input[name=unitIds][value="${unit(7)[0]}"]`).count() === 0; });
  await attempt('a compatible bag is kept for the patient', async () => { const before = stock('A+')[1]; has(await match(1, 'Compatible'), 'kept for this patient'); has(await match(2, 'Compatible'), 'kept for this patient'); return unit(1)[1] === 'Reserved' && stock('A+')[1] === before + 2; });
  await attempt('the nurse issues both bags: stock, bill and list agree', async () => {
    const before = stock('A+'); await visit(nurse, '/BloodBank/Issue?patientId=' + a.id);
    for (const n of [1, 2]) await nurse.locator(`input[name=unitIds][value="${unit(n)[0]}"]`).check();
    has(await send(nurse, 'main', { requestedBy: 'Synthetic ward' }), '2 bag(s) issued');
    const after = stock('A+'), bill = one(`SELECT TOP 1 CONCAT(b.TotalAmount, '|', i.UnitsIssued, '|', i.CrossMatchStatus) FROM BloodIssues i JOIN Bills b ON b.Id = i.BillId WHERE i.PatientId = ${a.id} ORDER BY i.Id DESC`);
    return after[0] === before[0] - 2 && after[1] === before[1] - 2 && /^3000(\.00)?\|2\|Compatible$/.test(bill);
  });

  // ── Bedside ──
  const row = (page, n) => page.locator('tr', { hasText: bag(n) }).first();
  const act = async (page, n, action, fields, button = 'button') => {
    await visit(page, '/BloodBank/Transfusions'); const f = row(page, n).locator(`form[action*="${action}"]`);
    await f.evaluate(x => { const d = x.closest('details'); if (d) d.open = true; });
    for (const [k, v] of Object.entries(fields)) { const e = f.locator(`[name="${k}"]`); const kind = await e.evaluate(x => x.type); if (kind === 'select-one') await e.selectOption(v); else if (kind === 'checkbox') await e.setChecked(v); else await e.fill(String(v)); }
    await Promise.all([page.waitForNavigation(), f.locator(button).first().click()]); return (await page.locator('.alert:visible').allTextContents()).join(' ');
  };
  const course = n => one(`SELECT CONCAT(t.Status, '|', t.VolumeGivenMl) FROM BloodTransfusions t JOIN BloodUnits u ON u.Id = t.BloodUnitId WHERE u.BagNumber = '${bag(n)}' ORDER BY t.Id DESC`);
  await visit(nurse, '/BloodBank/Transfusions');
  const second = await row(nurse, 1).locator('[name=secondUserId] option').evaluateAll(o => o.map(x => x.value).filter(Boolean)[0]);
  await attempt('the nurse cannot choose themself as the second person', async () => !(await row(nurse, 1).locator('[name=secondUserId]').innerText()).includes('nurse.uat'));
  await attempt('a wrong patient number stops the start', async () => { has(await act(nurse, 1, 'StartTransfusion', { patientNumber: b.number, bagNumber: bag(1), secondUserId: second }), 'STOP: the patient number'); return course(1).startsWith('Issued'); });
  await attempt('a wrong bag number stops the start', async () => { has(await act(nurse, 1, 'StartTransfusion', { patientNumber: a.number, bagNumber: bag(2), secondUserId: second }), 'STOP: the bag number'); return course(1).startsWith('Issued'); });
  await attempt('the right numbers start the transfusion', async () => { has(await act(nurse, 1, 'StartTransfusion', { patientNumber: a.number, bagNumber: bag(1), secondUserId: second }), 'has started'); return course(1).startsWith('Running'); });
  await attempt('a second bag cannot run at the same time', async () => has(await act(nurse, 2, 'StartTransfusion', { patientNumber: a.number, bagNumber: bag(2), secondUserId: second }), 'is running for this patient'));
  await attempt('a reaction stops it and tells the laboratory', async () => {
    const before = Number(one("SELECT COUNT(*) FROM SystemNotifications WHERE Type = 'Clinical' AND Title = 'Transfusion reaction'"));
    has(await act(nurse, 1, 'ReportReaction', { severity: 'Moderate', signs: 'Synthetic fever', actionTaken: 'Stopped', volumeMl: 60 }), 'Reaction reported');
    return course(1) === 'Stopped|60' && Number(one("SELECT COUNT(*) FROM SystemNotifications WHERE Type = 'Clinical' AND Title = 'Transfusion reaction'")) > before;
  });
  await attempt('the nurse cannot start another bag before the investigation', async () => has(await act(nurse, 2, 'StartTransfusion', { patientNumber: a.number, bagNumber: bag(2), secondUserId: second }), 'not investigated yet'));
  await attempt('a nurse cannot close the investigation, the pathologist can', async () => {
    await visit(nurse, '/BloodBank/Transfusions'); if (await nurse.locator('form[action*="CloseReaction"]').count()) return false;
    await visit(pathologist, '/BloodBank/Transfusions'); const f = pathologist.locator('tr', { hasText: 'Synthetic fever' }).locator('form[action*="CloseReaction"]').first(); await f.locator('[name=conclusion]').fill('Synthetic: no haemolysis'); await Promise.all([pathologist.waitForNavigation(), f.locator('button').click()]);
    return one(`SELECT TOP 1 Status FROM TransfusionReactions WHERE PatientId = ${a.id} ORDER BY Id DESC`) === 'Closed';
  });
  await attempt('the banner warns about the earlier reaction', async () => { await visit(doctor, '/ClinicalChart/Chart/' + a.id); has(await doctor.locator('.patient-banner').innerText(), 'Earlier transfusion reaction'); });
  await attempt('the second bag runs and ends', async () => { has(await act(nurse, 2, 'StartTransfusion', { patientNumber: a.number, bagNumber: bag(2), secondUserId: second }), 'has started'); has(await act(nurse, 2, 'EndTransfusion', { volumeMl: 280 }), 'completed'); return course(2) === 'Completed|280' && unit(2)[1] === 'Transfused'; });

  // ── Emergency and return ──
  await attempt('a doctor needs a reason for the emergency release', async () => { await visit(doctor, '/BloodBank/Issue?patientId=' + b.id); await doctor.locator(`input[name=unitIds][value="${unit(4)[0]}"]`).check(); has(await send(doctor, 'main', { emergency: true }), 'is needed'); return unit(4)[1] === 'Available'; });
  await attempt('with a tested group in doubt only O negative red cells and AB plasma are offered', async () => { await visit(doctor, '/BloodBank/Issue?patientId=' + b.id); const offered = await doctor.locator('table tbody tr').evaluateAll(rows => rows.map(r => [r.cells[2].innerText.trim(), r.cells[3].innerText.trim()])); return offered.some(([g]) => g === 'O-') && offered.every(([g, c]) => /plasma/i.test(c) ? g.startsWith('AB') : g === 'O-'); });
  await attempt('the emergency release is marked', async () => { await visit(doctor, '/BloodBank/Issue?patientId=' + b.id); await doctor.locator(`input[name=unitIds][value="${unit(4)[0]}"]`).check(); has(await send(doctor, 'main', { emergency: true, emergencyReason: 'Synthetic bleeding' }), 'issued'); has(await row(doctor, 4).innerText(), 'Emergency release'); return one(`SELECT TOP 1 CrossMatchStatus FROM BloodIssues WHERE PatientId = ${b.id} ORDER BY Id DESC`) === 'Emergency release'; });
  await attempt('a bag that was not kept cool is discarded when it comes back', async () => { const before = stock('O-')[0]; has(await act(lab, 4, 'ReturnBag', { reason: 'Synthetic: not needed' }), 'returned'); return unit(4)[1] === 'Discarded' && stock('O-')[0] === before; });
  await attempt('a bag that was kept cool is free again', async () => {
    await visit(doctor, '/BloodBank/Issue?patientId=' + b.id); await doctor.locator(`input[name=unitIds][value="${unit(6)[0]}"]`).check(); await send(doctor, 'main', { emergency: true, emergencyReason: 'Synthetic' });
    const before = stock('O-')[0]; await act(lab, 6, 'ReturnBag', { reason: 'Synthetic: not needed', keptCool: true }); return unit(6)[1] === 'Available' && stock('O-')[0] === before + 1;
  });
  await attempt('a discarded bag leaves the stock', async () => { const before = stock('B+')[0]; await visit(lab, '/BloodBank/Units'); const f = row(lab, 5).locator('form[action*="DiscardUnit"]'); await f.locator('[name=reason]').fill('Synthetic: damaged'); await Promise.all([lab.waitForNavigation(), f.locator('button').click()]); return unit(5)[1] === 'Discarded' && stock('B+')[0] === before - 1; });

  // ── Rights and record ──
  await attempt('the reception has no blood bank', async () => { const r = await visit(receptionist, '/BloodBank/Transfusions'); return r.status() === 403 || /AccessDenied/.test(receptionist.url()); });
  await attempt('a nurse cannot add a bag or a blood group', async () => { await visit(nurse, '/BloodBank/Units'); if (await nurse.locator('form[action*="AddUnit"]').count()) return false; await tests(nurse, a); return await nurse.locator('form[action*="AddGroupTest"]').count() === 0; });
  await attempt('the steps are in the audit trail', async () => Number(one("SELECT COUNT(DISTINCT CONCAT(EntityName, Action)) FROM AuditLogs WHERE EntityName IN ('BloodUnit', 'BloodGroupTest', 'BloodCrossMatch', 'BloodIssue', 'BloodTransfusion', 'TransfusionReaction')")) >= 12);
  // Refused requests are expected here (403 for the reception).
  for (const [r, page] of Object.entries(p)) if (r !== 'receptionist') check(`no error in the pages of ${r}`, page.problems.length === 0, page.problems.slice(0, 3).join(' | '));
  await browser.close(); finish('blood-bank');
})();
