// One patient's journey through the clinical modules, with the real pages and different people signed in.
const { base, open, signIn, check, attempt, finish, message, visit } = require('./common');
const stamp = Date.now().toString().slice(-6);
const local = d => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);

// Fills the named fields of one form and sends it.
async function send(page, action, fields, button) {
  const form = page.locator(action === 'main' ? 'main form[method=post]' : `form[action*="${action}"]`).first();
  await form.waitFor({ state: 'attached' });
  await form.evaluate(f => { for (let e = f.parentElement; e; e = e.parentElement) { if (e.tagName === 'DETAILS') e.open = true; if (e.classList?.contains('tab-pane')) bootstrap.Tab.getOrCreateInstance(document.querySelector(`[data-bs-target="#${e.id}"]`)).show(); } });
  await page.waitForTimeout(250);
  for (const [name, value] of Object.entries(fields)) {
    const f = form.locator(`[name="${name}"]:not([disabled])`).first();
    const kind = await f.evaluate(e => e.type);
    if (kind === 'checkbox') await f.setChecked(!!value);
    else if (kind === 'select-one') { if (value && value.first) await f.selectOption({ index: 1 }); else await f.selectOption(typeof value === 'object' ? value : String(value)); }
    else if (kind === 'hidden') await f.evaluate((e, v) => e.value = v, String(value));
    else await f.fill(String(value));
  }
  await Promise.all([page.waitForLoadState('load'), page.waitForNavigation({ timeout: 30000 }), (button ? form.locator(button) : form.locator('button[type=submit]')).first().click()]);
  return message(page);
}
async function pick(page, scope, text) {
  const box = page.locator(`${scope} [data-patient-picker]`).first();
  await box.locator('input[type=text]').fill(text);
  await box.locator('.picker-list button').first().click();
}
const has = (text, part) => { if (!text.includes(part)) throw new Error(`expected "${part}", got "${text.slice(0, 260)}"`); };

(async () => {
  const browser = await open();
  const reception = await signIn(browser, 'receptionist'), nurse = await signIn(browser, 'nurse'), doctor = await signIn(browser, 'doctor'), doctor2 = await signIn(browser, 'doctor2');
  const pharmacist = await signIn(browser, 'pharmacist'), lab = await signIn(browser, 'lab'), admin = await signIn(browser, 'admin');
  const everyone = { reception, nurse, doctor, doctor2, pharmacist, lab, admin };
  let patientId, visitId, admission, hospitalNo, medicineOrderUrl;

  await attempt('reception registers a patient', async () => {
    await visit(reception, base + '/Patient/Create');
    const fill = { FirstName: 'Synthetic', LastName: 'Journey' + stamp, Phone: '03001' + stamp, Email: `synthetic${stamp}@example.com`, Address: 'Test street 1', DateOfBirth: '1980-05-01', EmergencyContact: 'Test Contact', EmergencyPhone: '03002' + stamp, CNIC: '' };
    for (const [k, v] of Object.entries(fill)) { const f = reception.locator(`main [name$="${k}"]`).first(); if (v && await f.count()) await f.fill(v); }
    for (const s of await reception.locator('main form select').all()) { if (!(await s.inputValue())) await s.selectOption({ index: 1 }); }
    const allergies = reception.locator('main [name$="Allergies"]').first(); if (await allergies.count()) await allergies.fill('');
    await Promise.all([reception.waitForNavigation(), reception.locator('main form button[type=submit]').last().click()]);
    const found = await reception.evaluate(async q => (await fetch('/PatientLookup?q=' + q)).json(), 'Journey' + stamp);
    if (!found.length) throw new Error('not found after saving: ' + reception.url() + ' ' + await message(reception) + ' ' + (await reception.locator('.field-validation-error:visible').allTextContents()).join(';'));
    patientId = found[0].id; hospitalNo = found[0].detail.split(' · ')[0];
  });

  // ── Emergency department ──
  await attempt('reception registers the emergency arrival', async () => {
    await visit(reception, base + '/Emergency/Register');
    await pick(reception, 'main', 'Journey' + stamp);
    await send(reception, 'main', { arrivalMode: 'Ambulance', complaint: 'Synthetic test complaint ' + stamp });
    visitId = reception.url().match(/Details\/(\d+)/)[1];
  });
  await attempt('a second open emergency visit is refused', async () => {
    await visit(reception, `${base}/Emergency/Register?patientId=${patientId}`);
    const m = await send(reception, 'main', { complaint: 'again' });
    if (/registered\. Next/.test(m)) throw new Error('accepted twice');
  });
  await attempt('reception does not see clinical notes or triage controls', async () => {
    await visit(reception, `${base}/Emergency/Details/${visitId}`);
    return await reception.locator('form[action*="/Emergency/Triage"], form[action*="AddNote"]').count() === 0;
  });
  await attempt('nurse triages the patient', async () => { await visit(nurse, `${base}/Emergency/Details/${visitId}`); has(await send(nurse, '/Emergency/Triage', { categoryId: { index: 2 }, notes: 'Synthetic triage' }), 'Triage saved'); });
  await attempt('nurse records observations', async () => has(await send(nurse, 'AddVitals', { Temperature: 37.2, Pulse: 88, SystolicBp: 128, DiastolicBp: 80, OxygenSaturation: 97 }), 'Observations saved'));
  await attempt('an impossible observation is refused', async () => { const m = await nurse.evaluate(async id => { const t = document.querySelector('input[name=__RequestVerificationToken]').value; const r = await fetch('/ClinicalChart/AddVitals', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: new URLSearchParams({ __RequestVerificationToken: t, PatientId: id, EncounterType: 'Chart', Pulse: '9999', RecordedAt: new Date().toISOString() }) }); return r.text(); }, patientId); return !/Observations saved/.test(m); });
  await attempt('the live board shows the patient', async () => { await visit(nurse, base + '/Emergency'); has(await nurse.locator('#edBoard').innerText(), 'Journey' + stamp); });
  await attempt('doctor starts treatment', async () => { await visit(doctor, `${base}/Emergency/Details/${visitId}`); has(await send(doctor, 'StartTreatment', { doctorId: { index: 1 } }), 'Treatment started'); });
  await attempt('doctor admits the patient to a ward bed', async () => {
    const bed = await doctor.locator('form[action*="/Emergency/Admit"] select[name=bedId]').evaluate(s => s.options[1].value);
    has(await send(doctor, '/Emergency/Admit', { doctorId: { index: 1 }, bedId: bed, diagnosis: 'Synthetic diagnosis ' + stamp, notes: 'Synthetic plan' }), 'admitted to the ward');
    admission = doctor.url().match(/Patient\/(\d+)/)[1];
    const again = await visit(doctor2, base + '/BedFlow').then(() => doctor2.locator(`select[name=bedId] option[value="${bed}"]`).count());
    if (again) throw new Error('the bed is still offered as free');
  });

  // ── Allergy, orders, decision support ──
  await attempt('nurse records an allergy', async () => { await visit(nurse, `${base}/ClinicalChart/Chart/${patientId}`); has(await send(nurse, 'AddAllergy', { substance: 'Paracetamol', reaction: 'Rash', severity: 'Severe' }), 'Allergy recorded'); });
  await attempt('the allergy is in the patient banner', async () => has(await nurse.locator('.patient-banner').innerText(), 'ALLERGIES: Paracetamol'));
  const orderMedicine = async (page, name, extra = {}) => {
    await visit(page, `${base}/Orders/Create?patientId=${patientId}&encounterType=IPD&encounterId=${admission}&orderType=Medication`);
    const value = await page.locator('#mi').evaluate((s, n) => [...s.options].find(o => n ? o.text.toLowerCase().includes(n) : o.value && !/paracetamol/i.test(o.text))?.value, name);
    if (!value) throw new Error('medicine not in the list: ' + name);
    const now = new Date(Date.now() + 5 * 60000), hh = String(now.getHours()).padStart(2, '0') + ':' + String(now.getMinutes()).padStart(2, '0');
    return send(page, 'main', { MedicineId: value, Dose: '1 test unit', Route: 'Oral', Frequency: 'Once daily', ScheduleTimes: hh, StartAt: local(new Date()), ClinicalReason: 'Synthetic test', ...extra }, 'text=Place order');
  };
  await attempt('ordering the medicine the patient is allergic to is stopped', async () => { const m = await orderMedicine(doctor, 'paracetamol'); has(m, 'llerg'); if (!doctor.url().includes('/Orders/Create')) throw new Error('order was placed'); });
  await attempt('doctor orders another medicine', async () => { has(await orderMedicine(doctor, ''), 'was placed'); medicineOrderUrl = doctor.url(); });
  await attempt('the same medicine cannot be ordered twice unnoticed', async () => { const m = await orderMedicine(doctor, ''); if (/was placed/.test(m)) throw new Error('duplicate was accepted without an alert'); });
  await attempt('a nurse order waits for a doctor', async () => {
    await visit(nurse, `${base}/Orders/Create?patientId=${patientId}&orderType=Laboratory`);
    has(await send(nurse, 'main', { LabTestId: { index: 1 }, ClinicalReason: 'Synthetic' }, 'text=Place order'), 'sent to the doctor');
  });
  await attempt('doctor authorises it and the laboratory receives it', async () => {
    await visit(doctor, nurse.url()); has(await send(doctor, '/Orders/Authorise', {}), 'authorised');
    has(await doctor.locator('main').innerText(), 'Not ready');
  });

  // ── eMAR ──
  await attempt('pharmacist checks the medicine order', async () => { await visit(pharmacist, base + '/Emar'); const row = pharmacist.locator('tr', { hasText: 'Journey' + stamp }).filter({ has: pharmacist.locator('form[action*="Verify"]') }).first(); await Promise.all([pharmacist.waitForNavigation(), row.locator('button').click()]); has(await message(pharmacist), 'Order checked'); });
  await attempt('a dose without any check is refused', async () => { await visit(nurse, `${base}/Emar/Chart/${patientId}`); const m = await send(nurse, '/Emar/Record', { Outcome: 'Given' }); if (/Dose recorded/.test(m)) throw new Error('recorded'); has(m, 'Scan'); });
  await attempt('a dose scanned for the wrong patient is refused', async () => has(await send(nurse, '/Emar/Record', { Outcome: 'Given', PatientCode: 'WRONG', DoseCode: 'X' }), 'Wrong patient'));
  await attempt('the right scan records the dose', async () => {
    const page = await nurse.context().newPage(); await visit(page, `${base}/Emar/Labels/${patientId}`);
    const code = (await page.locator('main').innerText()).match(/MO-\d{8}/)[0]; await page.close();
    has(await send(nurse, '/Emar/Record', { Outcome: 'Given', PatientCode: hospitalNo, DoseCode: code }), 'Dose recorded');
  });
  await attempt('the same dose cannot be recorded twice', async () => await nurse.locator('form[action*="/Emar/Record"]').count() === 0);
  await attempt('a pharmacist cannot record doses', async () => { await visit(pharmacist, `${base}/Emar/Chart/${patientId}`); return await pharmacist.locator('form[action*="/Emar/Record"]').count() === 0; });

  // ── Ward nursing ──
  await visit(nurse, `${base}/Nursing/Patient/${admission}`);
  await attempt('nurse adds a task', async () => has(await send(nurse, 'AddTask', { title: 'Synthetic task', dueAt: local(new Date(Date.now() + 3600e3)) }), 'Task added'));
  await attempt('nurse completes the task', async () => has(await send(nurse, 'FinishTask', { outcome: 'ok' }), 'Task done'));
  await attempt('fluid balance adds up', async () => { const now = local(new Date()); await send(nurse, 'AddFluid', { direction: 'Intake', fluidType: 'Oral', volumeMl: 500, recordedAt: now }); await send(nurse, 'AddFluid', { direction: 'Output', fluidType: 'Urine', volumeMl: 200, recordedAt: now }); has(await nurse.locator('#fluids').innerText(), '300 ml'); });
  await attempt('care plan', async () => has(await send(nurse, 'AddPlan', { problem: 'Synthetic', goal: 'Synthetic', interventions: 'Synthetic' }), 'Care plan added'));
  await attempt('handover is written', async () => has(await send(nurse, 'AddHandover', { Situation: 's', Background: 'b', Assessment: 'a', Recommendation: 'r' }), 'Handover written'));
  await attempt('the writer cannot accept their own handover', async () => { const m = await send(nurse, 'AcceptHandover', {}); if (/Handover accepted/.test(m)) throw new Error('accepted'); });
  await attempt('the next nurse accepts it', async () => { const n2 = await signIn(browser, 'nurse2'); await visit(n2, `${base}/Nursing/Patient/${admission}`); has(await send(n2, 'AcceptHandover', {}), 'Handover accepted'); await n2.context().close(); });
  await attempt('nursing assessment form', async () => {
    await visit(nurse, `${base}/ClinicalChart/Form?key=nursing-daily&patientId=${patientId}&encounterType=IPD&encounterId=${admission}&returnUrl=/Nursing/Patient/${admission}`);
    for (const f of await nurse.locator('main [name^="f_"]').all()) { const t = await f.evaluate(e => e.type); if (t === 'select-one') await f.selectOption({ index: 1 }); else if (t === 'number') await f.fill(await f.evaluate(e => e.min || '1')); else if (t === 'date') await f.fill('2026-01-01'); else if (t === 'datetime-local') await f.fill(local(new Date())); else await f.fill('Synthetic'); }
    has(await send(nurse, 'SaveForm', {}), 'saved');
  });
  await attempt('note with a later version keeps the first text', async () => {
    await visit(doctor, `${base}/Nursing/Patient/${admission}`); await send(doctor, 'AddNote', { title: 'Round ' + stamp, body: 'First text' });
    const href = await doctor.locator('article', { hasText: 'Round ' + stamp }).locator('a').getAttribute('href'); await visit(doctor, base + href);
    await send(doctor, 'AmendNote', { body: 'Second text', reason: 'Correction' }); const t = await doctor.locator('main').innerText(); has(t, 'Second text'); has(t, 'First text');
  });
  await attempt("another doctor cannot amend the note", async () => { await visit(doctor2, doctor.url()); return await doctor2.locator('form[action*="AmendNote"]').count() === 0; });

  // ── Confidential chart ──
  await attempt('doctor makes the chart confidential', async () => { await visit(doctor, `${base}/ClinicalChart/Chart/${patientId}`); has(await send(doctor, 'Restrict', { reason: 'Synthetic privacy test' }), 'confidential'); });
  for (const path of ['/ClinicalChart/Chart/', '/PatientRecords/Index/', '/Patient/Details/', '/Emar/Chart/'])
    await attempt(`an untreating doctor is stopped at ${path}`, async () => { await visit(doctor2, base + path + patientId); if (!doctor2.url().includes('EmergencyAccess')) throw new Error('opened ' + doctor2.url()); });
  await attempt('emergency access opens the chart and is on the review list', async () => {
    await visit(doctor2, `${base}/ClinicalChart/EmergencyAccess/${patientId}`); has(await send(doctor2, 'EmergencyAccess', { reason: 'Synthetic emergency reason' }), 'Emergency access is open');
    await visit(admin, base + '/ClinicalChart/AccessReview'); has(await admin.locator('main').innerText(), 'Synthetic emergency reason');
    has(await send(admin, 'ReviewAccess', { notes: 'Checked' }), 'Review saved');
  });
  await attempt('the chart is opened again', async () => { await visit(doctor, `${base}/ClinicalChart/Chart/${patientId}`); has(await send(doctor, 'Restrict', {}), 'open to clinical staff'); });

  // ── Decision support rules ──
  await attempt('a new rule is not in force until a second doctor validates it', async () => {
    await visit(doctor, base + '/DecisionSupport/Rules'); await doctor.selectOption('#rtp', 'Vital sign limit');
    await send(doctor, 'AddRule', { Name: 'Synthetic rule ' + stamp, Severity: 'Critical', TermA: 'PainScore', HighLimit: 9, Message: 'Synthetic limit ' + stamp, SourceReference: 'Automated test, not clinical' });
    const row = p => p.locator('tr', { hasText: 'Synthetic rule ' + stamp });
    has(await row(doctor).innerText(), 'Not in force');
    await Promise.all([doctor.waitForNavigation(), row(doctor).locator('button').click()]); if (/in force\./.test(await message(doctor)) && !/not/i.test(await message(doctor))) throw new Error('author validated the own rule');
    await visit(doctor2, base + '/DecisionSupport/Rules'); await Promise.all([doctor2.waitForNavigation(), row(doctor2).locator('button').click()]); has(await message(doctor2), 'in force');
  });
  await attempt('the rule raises an alert that must be answered', async () => {
    await visit(nurse, `${base}/Nursing/Patient/${admission}`); has(await send(nurse, 'AddVitals', { PainScore: 10 }), 'outside');
    await visit(doctor, base + '/DecisionSupport'); const row = doctor.locator('tr', { hasText: 'Synthetic limit ' + stamp }); await row.locator('input[name=note]').fill('Seen'); await Promise.all([doctor.waitForNavigation(), row.locator('button').click()]); has(await message(doctor), 'Alert answered');
  });
  await attempt('the test rule is switched off again', async () => { await visit(doctor2, base + '/DecisionSupport/Rules'); const row = doctor2.locator('tr', { hasText: 'Synthetic rule ' + stamp }); await Promise.all([doctor2.waitForNavigation(), row.locator('button').click()]); has(await message(doctor2), 'switched off'); });

  // ── Permissions ──
  for (const [name, page, path] of [['reception cannot open a chart', reception, `/ClinicalChart/Chart/${patientId}`], ['reception cannot open the medication chart', reception, `/Emar/Chart/${patientId}`], ['the laboratory cannot open ward nursing', lab, '/Nursing'], ['a nurse cannot review emergency access', nurse, '/ClinicalChart/AccessReview'], ['a doctor cannot plan purchase orders', doctor, '/Procurement/Order']])
    await attempt(name, async () => { const r = await visit(page, base + path); return /AccessDenied/.test(page.url()) || r.status() === 403; });

  for (const [n, p] of Object.entries(everyone)) check(`no script or server errors for ${n}`, !p.problems.length, [...new Set(p.problems)].join('; '));
  require('fs').writeFileSync(require('path').join(__dirname, 'results', 'journey.json'), JSON.stringify({ patientId, visitId, admission }), { flag: 'w' });
  await browser.close(); finish('clinical');
})().catch(e => { console.error(e); process.exit(2); });
