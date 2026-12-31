// Walks the demo of docs/demo/DEMO_SCRIPT.html: one invented patient from the door to the bill. Run it on a copy before a demo.
// MEDYX_DEMO_ACCOUNTS: {"receptionist":"e-mail", ...} when the copy has other accounts than the test accounts. MEDYX_DEMO_SHOTS: folder for a picture of each step.
// MEDYX_DEMO_SURNAME: another surname, for pictures; the copy must not have it yet.
// The language model must run and drafts must be allowed for the step with the draft; without it that step says so and the demo goes on.
const fs = require('fs'), path = require('path');
const { base, open, signIn, attempt, finish, message, visit, send, pick, has, sql, password, local } = require('./common');
const accounts = JSON.parse(process.env.MEDYX_DEMO_ACCOUNTS || '{}'), shots = process.env.MEDYX_DEMO_SHOTS, surname = process.env.MEDYX_DEMO_SURNAME || 'Demo' + Date.now().toString().slice(-5);
const one = q => sql(q).trim();
const menu = async (page, section, entry) => {
  await visit(page, '/Dashboard');
  const nav = page.locator('[class*=sidebar] a').filter({ hasText: new RegExp('^\\s*' + entry.replace(/[()&/]/g, '\\$&') + '\\s*$') });
  for (const a of await nav.all()) {
    const heads = await a.evaluate(e => { const out = []; for (let p = e; p && p !== document.body; p = p.parentElement) for (let s = p.previousElementSibling; s; s = s.previousElementSibling) if (s.matches('button, a, [data-bs-toggle]')) { out.push(s.textContent.trim().replace(/\s+/g, ' ')); break; } return out.join(' / '); });
    if (heads.includes(section)) { await visit(page, await a.getAttribute('href')); return; }
  }
  throw new Error(`menu ${section} > ${entry} not found`);
};
const shot = async (page, name, target) => { if (!shots) return; if (target) await page.locator(target).first().evaluate(e => e.scrollIntoView({ block: 'center' })); else await page.evaluate(() => scrollTo(0, 0)); await page.waitForTimeout(300); await page.screenshot({ path: path.join(shots, name + '.png') }); };
const press = async (page, text) => { const what = `button:has-text("${text}"), a:has-text("${text}")`, row = page.locator('tr', { hasText: surname }).filter({ has: page.locator(what) }).first(); await Promise.all([page.waitForNavigation(), row.locator(what).first().click()]); };
(async () => {
  const browser = await open(), staff = {};
  for (const r of ['receptionist', 'nurse', 'doctor', 'lab', 'pathologist', 'accountant', 'admin']) staff[r] = await signIn(browser, accounts[r] || r);
  const { receptionist, nurse, doctor, lab, pathologist, accountant, admin } = staff;
  let id, visitId, stay, labId;
  // The physician of the story when the copy has him, otherwise the first in the list.
  const physician = form => doctor.locator(`form[action*="${form}"] [name=doctorId]`).first().evaluate(s => ([...s.options].find(o => /Imran Qureshi/.test(o.text)) || s.options[1]).value);

  await attempt('1. reception registers the patient', async () => {
    await menu(receptionist, 'Patients', 'Add Patient');
    for (const [k, v] of Object.entries({ FirstName: 'Sara', LastName: surname, DateOfBirth: '1980-05-14', Phone: '03005550142', Email: `sara.${surname.toLowerCase()}@example.com`, Address: '12 Example Street' })) await receptionist.fill(`main [name$="${k}"]`, v);
    await receptionist.selectOption('main select[name$=Gender]', { label: 'Female' }); await shot(receptionist, '1a-register');
    await Promise.all([receptionist.waitForNavigation(), receptionist.click('button:has-text("Create Patient")')]);
    id = one(`SELECT MAX(Id) FROM Patients WHERE LastName = '${surname}'`); if (!+id) throw new Error(await message(receptionist));
  });
  await attempt('1. reception registers the arrival', async () => {
    await menu(receptionist, 'Emergency', 'Register Arrival'); await pick(receptionist, 'main', surname);
    await send(receptionist, 'main', { arrivalMode: 'Ambulance', complaint: 'Fever and cough for three days, short of breath' }); visitId = receptionist.url().match(/Details\/(\d+)/)[1]; await shot(receptionist, '1b-arrival');
  });
  await attempt('2. the nurse sees her on the board, sets the urgency and records observations', async () => {
    await menu(nurse, 'Emergency', 'Emergency Board'); await shot(nurse, '2a-board'); await nurse.locator('a', { hasText: surname }).first().click(); await nurse.waitForLoadState('load');
    has(await send(nurse, '/Emergency/Triage', { categoryId: { label: await nurse.locator('[name=categoryId] option', { hasText: /very urgent/i }).first().innerText() }, notes: 'Short of breath when walking' }), 'Triage saved');
    has(await send(nurse, 'AddVitals', { Temperature: 38.6, Pulse: 104, RespiratoryRate: 22, SystolicBp: 124, DiastolicBp: 78, OxygenSaturation: 93, PainScore: 3 }), 'Observations saved'); await shot(nurse, '2b-observations');
  });
  await attempt('3. the doctor records the allergy; it is on every page of the patient', async () => {
    await menu(doctor, 'Emergency', 'Emergency Board'); await doctor.locator('a', { hasText: surname }).first().click(); await doctor.waitForLoadState('load');
    await Promise.all([doctor.waitForNavigation(), doctor.locator('.patient-banner a:has-text("Chart")').first().click()]);
    has(await send(doctor, 'AddAllergy', { substance: 'Amoxicillin', reaction: 'Swelling of the face', severity: 'Severe' }), 'Allergy recorded'); has(await doctor.locator('.patient-banner').innerText(), 'Amoxicillin'); await shot(doctor, '3a-allergy');
  });
  await attempt('3. the doctor admits her to a free bed', async () => {
    await visit(doctor, '/Emergency/Details/' + visitId); has(await send(doctor, 'StartTreatment', { doctorId: await physician('StartTreatment') }), 'Treatment started');
    const bed = await doctor.locator('form[action*="/Emergency/Admit"] select[name=bedId]').evaluate(s => s.options[1]?.value); if (!bed) throw new Error('no free bed: set one to Available first');
    has(await send(doctor, '/Emergency/Admit', { doctorId: await physician('/Emergency/Admit'), bedId: bed, diagnosis: 'Pneumonia', notes: 'Oxygen, fluids and a blood count.' }), 'admitted'); stay = doctor.url().match(/Patient\/(\d+)/)[1]; await shot(doctor, '3b-admitted');
  });
  const order = async (match, extra) => {
    await visit(doctor, `/Orders/Create?patientId=${id}&encounterType=IPD&encounterId=${stay}&orderType=Medication`);
    const v = await doctor.locator('#mi').evaluate((s, m) => [...s.options].find(o => new RegExp(m, 'i').test(o.text))?.value, match); if (!v) throw new Error('no medicine ' + match);
    const at = new Date(Date.now() + 5 * 60000), hh = String(at.getHours()).padStart(2, '0') + ':' + String(at.getMinutes()).padStart(2, '0');
    return send(doctor, 'main', { MedicineId: v, Route: 'Oral', ScheduleTimes: hh, StartAt: local(new Date()), ...extra }, 'text=Place order');
  };
  await attempt('4. the order she is allergic to is stopped', async () => { has(await order('Amoxil', { Dose: '500 mg', Frequency: 'Three times daily', ClinicalReason: 'Pneumonia' }), 'llerg'); if (!/Create/.test(doctor.url())) throw new Error('placed'); await shot(doctor, '4a-stopped'); });
  await attempt('4. another medicine and a blood count are ordered', async () => {
    has(await order('Calpol', { Dose: '500 mg', Frequency: 'Three times daily', ClinicalReason: 'Fever' }), 'was placed'); await visit(doctor, `/Orders/Create?patientId=${id}&encounterType=IPD&encounterId=${stay}&orderType=Laboratory`);
    const v = await doctor.locator('[name=LabTestId]').evaluate(s => [...s.options].find(o => /complete blood count/i.test(o.text))?.value); has(await send(doctor, 'main', { LabTestId: v, ClinicalReason: 'Pneumonia' }, 'text=Place order'), 'was placed'); labId = one(`SELECT MAX(Id) FROM LabResults WHERE PatientId = ${id}`); await shot(doctor, '4b-ordered');
  });
  await attempt('5. the laboratory follows the sample and enters the result', async () => {
    await menu(lab, 'Pathology', 'Specimen Tracking'); await shot(lab, '5a-samples'); await press(lab, 'Collected'); await lab.click('text=Collected – to receive'); await lab.waitForLoadState('load'); await press(lab, 'Receive'); await lab.click('text=In lab – awaiting result'); await lab.waitForLoadState('load'); await press(lab, 'Enter result');
    await lab.fill('[name=ResultValue]', 'WBC 15.2, Hb 12.9, platelets 310'); await lab.selectOption('[name=Status]', { label: 'Completed' }); await lab.fill('[name=Interpretation]', 'White cells high'); await Promise.all([lab.waitForNavigation(), lab.click('main button:has-text("Save")')]);
  });
  await attempt('5. the pathologist signs with the password', async () => {
    await menu(pathologist, 'Pathology', 'Specimen Tracking'); await pathologist.click('text=Awaiting sign-off'); await pathologist.waitForLoadState('load'); await press(pathologist, 'Review & sign off');
    await pathologist.check('#confirmSign'); await pathologist.fill('form[action*=SignOff] [name=password]', password); await shot(pathologist, '5b-sign', '#confirmSign'); await Promise.all([pathologist.waitForNavigation(), pathologist.click('button:has-text("Sign off result")')]);
    if (!one(`SELECT ISNULL(SignedOffBy, '') FROM LabResults WHERE Id = ${labId}`)) throw new Error(await message(pathologist));
  });
  await attempt('6. the nurse gives the dose from the medicine round', async () => {
    await menu(nurse, 'Nursing', 'Medicine Round'); await shot(nurse, '6a-round'); await press(nurse, 'Open chart'); const m = await send(nurse, 'Record', { ManualCheck: true }); if (!/record|saved|given/i.test(m)) throw new Error(m); await shot(nurse, '6b-given');
  });
  await attempt('7. the doctor reviews the result', async () => {
    await menu(doctor, 'Patient Charts', 'Results to Review'); await shot(doctor, '7a-results', `text=${surname}`); const row = doctor.locator('tr, .card, li', { hasText: surname }).filter({ has: doctor.locator('button:has-text("Reviewed")') }).last(); await row.locator('input[type=text], input:not([type=hidden]), textarea').first().fill('Seen, treatment continues'); await Promise.all([doctor.waitForNavigation(), row.locator('button:has-text("Reviewed")').click()]);
  });
  await attempt('7. a draft of the course in hospital, or a clear word why not', async () => {
    await menu(doctor, 'IPD', 'Discharge Reports'); await visit(doctor, '/Discharge/Patient?admissionId=' + stay); const ask = doctor.locator('[data-draft-ask]').first();
    if (!await ask.count()) { console.log('  drafts are switched off: this step is left out'); return; }
    const t = Date.now(); await ask.click(); for (let i = 0; i < 400 && await ask.isDisabled(); i++) await doctor.waitForTimeout(500); const boxes = doctor.locator('[data-draft-lines] input'); console.log(`  draft: ${await boxes.count()} lines after ${Math.round((Date.now() - t) / 1000)} seconds`);
    if (!await boxes.count()) throw new Error(await doctor.locator('.draft-panel').innerText()); for (const b of (await boxes.all()).slice(0, 4)) await b.check(); await shot(doctor, '7b-draft', '[data-draft-lines]');
    await doctor.locator('[data-draft-take]').click(); for (let i = 0; i < 40 && !await doctor.inputValue('#HospitalCourse'); i++) await doctor.waitForTimeout(200); if (!await doctor.inputValue('#HospitalCourse')) throw new Error('no text');
  });
  await attempt('7. the doctor discharges her and completes the report', async () => {
    if (!/Discharge\/Patient/.test(doctor.url())) await visit(doctor, '/Discharge/Patient?admissionId=' + stay);
    if (!await doctor.inputValue('#HospitalCourse')) await doctor.fill('#HospitalCourse', 'Treated with oxygen and fluids. Fever went down.');
    await doctor.selectOption('[name=ConditionAtDischarge]', { index: 1 }); for (const [k, v] of Object.entries({ FinalDiagnosis: 'Pneumonia', DischargeMedications: 'Paracetamol 500 mg when needed', AdviceOnDischarge: 'Rest and drink enough. Come back if breathing gets worse.' })) await doctor.fill(`[name=${k}]`, v);
    doctor.once('dialog', d => d.accept()); await Promise.all([doctor.waitForNavigation(), doctor.click('button:has-text("Discharge and complete report")')]); if (one(`SELECT Status FROM IPDAdmissions WHERE Id = ${stay}`) !== 'Discharged') throw new Error(await message(doctor)); await shot(doctor, '7c-report');
  });
  await attempt('8. the bill of the stay is there and is paid', async () => {
    await menu(accountant, 'Billing', 'Bills'); console.log('  bills: ' + one(`SELECT ISNULL(STRING_AGG(CONCAT(Id, ' ', CAST(TotalAmount AS int), ' ', Status), '; '), 'none') FROM Bills WHERE PatientId = ${id}`));
    const bill = one(`SELECT MAX(Id) FROM Bills WHERE PatientId = ${id}`); if (!+bill) throw new Error('no bill'); await visit(accountant, '/Billing/Details/' + bill); await shot(accountant, '8a-bill');
    await visit(accountant, '/Billing/Pay/' + bill); await Promise.all([accountant.waitForNavigation(), accountant.click('main button:has-text("Pay Now")')]); const s = one(`SELECT Status FROM Bills WHERE Id = ${bill}`); if (s !== 'Paid') throw new Error(s + ' ' + await message(accountant));
  });
  await attempt('8. the blood count is billed by hand', async () => {
    await menu(accountant, 'Billing', 'New Bill'); await accountant.selectOption('[name="Bill.PatientId"]', id).catch(async () => accountant.evaluate(v => { const s = document.querySelector('[name="Bill.PatientId"]'); s.add(new Option('x', v)); s.value = v; }, id));
    if (!await accountant.locator('[name="LineItems[0].Description"]').count()) await accountant.click('main button:has-text("Add Item")');
    for (const [k, v] of Object.entries({ Description: 'Complete Blood Count', Quantity: '1', UnitPrice: '350' })) await accountant.fill(`[name="LineItems[0].${k}"]`, v);
    await Promise.all([accountant.waitForNavigation(), accountant.click('main button:has-text("Create Bill")')]); if (one(`SELECT COUNT(*) FROM Bills WHERE PatientId = ${id} AND TotalAmount = 350`) !== '1') throw new Error(await message(accountant));
  });
  await attempt('8. the manager sees the day and who did what', async () => {
    await visit(admin, '/Dashboard'); await shot(admin, '8b-dashboard'); await menu(admin, 'System Management', 'Audit Logs').catch(() => visit(admin, '/Audit')); has(await admin.locator('main').innerText(), 'Audit'); await shot(admin, '8c-audit');
  });
  await attempt('no script or server errors', async () => { const p = Object.values(staff).flatMap(x => x.problems); if (p.length) throw new Error(p.join(' | ')); });
  await browser.close(); finish('demo');
})().catch(e => { console.error(e); process.exit(1); });
