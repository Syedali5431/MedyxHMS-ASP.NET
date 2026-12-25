// Australian details of patients and the national numbers of doctors and hospitals: pages, rights, FHIR, audit. Runs after clinical.js.
const { resultsDir, base, open, signIn, attempt, check, finish, visit, has, sql, message } = require('./common');
const fs = require('fs'), path = require('path');
const { patientId } = JSON.parse(fs.readFileSync(path.join(resultsDir, 'journey.json')));
const stamp = Date.now().toString().slice(-6);
const expect = (got, wanted, what = '') => { if (got !== wanted) throw new Error(`${what} expected ${wanted}, got ${got}`); };
// Made-up numbers with a correct check digit.
const luhn = d => [...d].reverse().reduce((s, c, i) => { let n = +c; if (i % 2) { n *= 2; if (n > 9) n -= 9; } return s + n; }, 0) % 10 === 0;
const health = prefix => { const body = prefix + ('000' + stamp).slice(-9); return [...'0123456789'].map(c => body + c).find(luhn); };
const ihi = health('800360'), hpii = health('800361'), hpio = health('800362');
(async () => {
  const browser = await open();
  const admin = await signIn(browser, 'admin'), nurse = await signIn(browser, 'nurse'), desk = await signIn(browser, 'receptionist'), chemist = await signIn(browser, 'pharmacist');
  const url = `/NationalData/Patient/${patientId}`;
  const save = async page => { await Promise.all([page.waitForNavigation(), page.locator('main form[action*="NationalData"] button[type=submit], form[action*="NationalData/Patient"] button[type=submit]').first().click()]); };
  sql(`DELETE FROM PatientNationalDetails WHERE PatientId = ${patientId}`);

  // ── Page ──
  await attempt('the button on the patient page leads reception to the form', async () => {
    await visit(desk, `/Patient/Details/${patientId}`);
    await Promise.all([desk.waitForNavigation(), desk.locator('a[href*="/NationalData/Patient"]').click()]); has(desk.url(), url);
  });
  await attempt('wrong numbers are explained beside the field and nothing is saved', async () => {
    await desk.fill('#Ihi', ihi.slice(0, 15) + ((+ihi[15] + 1) % 10)); await desk.fill('#MedicareNumber', '2123456711'); await desk.fill('#DvaNumber', 'A1'); await save(desk);
    const text = await desk.locator('form[action*="NationalData/Patient"]').innerText();
    for (const t of ['not a valid IHI', 'not a valid Medicare number', 'not a valid DVA number']) has(text, t);
    expect(sql(`SELECT COUNT(*) FROM PatientNationalDetails WHERE PatientId = ${patientId}`), '0');
  });
  await attempt('right details are saved, also when typed with spaces', async () => {
    await desk.fill('#Ihi', ihi.replace(/(.{4})/g, '$1 ').trim()); await desk.fill('#MedicareNumber', '2123 45670 1 1'); await desk.fill('#MedicareValidTo', '2030-05'); await desk.fill('#DvaNumber', 'nbur9080');
    await desk.selectOption('#DvaCard', 'DVG'); await desk.selectOption('#IndigenousStatus', '4'); await desk.selectOption('#SexAtBirth', 'female');
    await desk.selectOption('#GenderIdentity', 'other'); await desk.fill('#GenderIdentityText', 'Own <b>term</b>'); await desk.selectOption('#Pronouns', 'they'); await save(desk);
    has(await message(desk), 'saved');
    expect(sql(`SELECT CONCAT(Ihi,'|',MedicareNumber,'|',CONVERT(varchar(10),MedicareValidTo,23),'|',DvaNumber,'|',DvaCard,'|',IndigenousStatus,'|',Pronouns) FROM PatientNationalDetails WHERE PatientId = ${patientId}`), `${ihi}|21234567011|2030-05-01|NBUR9080|DVG|4|they`);
  });
  await attempt('the form shows the saved values again', async () => { await visit(desk, url); expect(await desk.inputValue('#Ihi'), ihi); expect(await desk.inputValue('#MedicareValidTo'), '2030-05'); expect(await desk.inputValue('#GenderIdentity'), 'other'); });
  await attempt('the patient page shows the answers, own words as text and only the end of the numbers', async () => {
    await visit(nurse, `/Patient/Details/${patientId}`); const t = await nurse.locator('#national').innerText();
    for (const x of ['Neither Aboriginal nor Torres Strait Islander', 'Own <b>term</b>', 'they/them', ihi.slice(-4)]) has(t, x);
    if (t.includes(ihi) || t.includes('21234567011')) throw new Error('a full number is shown');
  });
  await attempt('the audit log names the fields, not the values', async () => {
    const row = sql(`SELECT TOP 1 CONCAT(NewValues, ' ', OldValues) FROM AuditLogs WHERE EntityName = 'PatientNationalDetail' AND EntityId = '${patientId}' ORDER BY Id DESC`);
    has(row, 'MedicareNumber'); if (row.includes(ihi) || row.includes('21234567011')) throw new Error('a number is in the audit log');
  });
  await attempt('the same IHI is refused for a second patient', async () => {
    const other = sql(`SELECT TOP 1 Id FROM Patients p WHERE IsActive = 1 AND Id <> ${patientId} AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id AND r.IsActive = 1)`);
    await visit(desk, `/NationalData/Patient/${other}`); await desk.fill('#Ihi', ihi); await save(desk); has(await desk.locator('form[action*="NationalData/Patient"]').innerText(), 'Another patient already has this IHI');
  });

  // ── Rights ──
  const closed = async (page, address) => { const r = await visit(page, address); return /AccessDenied/.test(page.url()) || r.status() === 403; };
  await attempt('nurses and pharmacists cannot open the form', async () => await closed(nurse, url) && await closed(chemist, url));
  await attempt('reception cannot open the numbers of doctors and hospitals', () => closed(desk, '/NationalData'));
  await attempt('a form without its security token is refused', async () => { const s = await desk.evaluate(async u => (await fetch(u, { method: 'POST', body: new URLSearchParams({ Ihi: '' }) })).status, url); expect(s, 400); });
  await attempt('an unknown patient is not found', async () => expect((await visit(desk, '/NationalData/Patient/99999999')).status(), 404));
  await attempt('a confidential chart closes the form, for saving too', async () => {
    sql(`INSERT INTO PatientRestrictions (PatientId, Reason, IsActive, SetBy, SetAt, RemovedBy) VALUES (${patientId}, 'AU test ${stamp}', 1, 'Test', GETDATE(), '')`);
    try {
      await visit(desk, url); if (await desk.locator('#Ihi').count()) throw new Error('the form was shown');
      await visit(desk, '/Patient/Create'); const token = await desk.locator('[name=__RequestVerificationToken]').first().inputValue();
      await desk.evaluate(async ([u, t]) => { await fetch(u, { method: 'POST', body: new URLSearchParams({ Ihi: '', __RequestVerificationToken: t }) }); }, [url, token]);
      expect(sql(`SELECT Ihi FROM PatientNationalDetails WHERE PatientId = ${patientId}`), ihi);
    } finally { sql(`DELETE FROM PatientRestrictions WHERE PatientId = ${patientId} AND Reason = 'AU test ${stamp}'`); }
  });

  // ── Numbers of doctors and hospitals ──
  const home = sql(`SELECT TOP 1 HospitalId FROM IPDAdmissions WHERE PatientId = ${patientId} ORDER BY Id DESC`), doctor = sql('SELECT TOP 1 Id FROM Doctors WHERE IsActive = 1 ORDER BY Id');
  const row = async (field, value, more) => { await visit(admin, '/NationalData'); await admin.fill(field, value); if (more) await admin.fill(...more); await Promise.all([admin.waitForNavigation(), admin.locator(`form:has(${field}) button`).click()]); return message(admin); };
  await attempt('an administrator saves the number of a doctor', async () => { has(await row('#d-' + doctor, hpii), 'saved'); expect(sql(`SELECT HpiI FROM DoctorNationalNumbers WHERE DoctorId = ${doctor}`), hpii); });
  await attempt('a wrong kind of number is refused', async () => { has(await row('#d-' + doctor, ihi), 'not a valid HPI-I'); expect(sql(`SELECT HpiI FROM DoctorNationalNumbers WHERE DoctorId = ${doctor}`), hpii); });
  await attempt('an administrator saves the numbers of a hospital', async () => has(await row('#ho-' + home, hpio, ['#ha-' + home, '51 824 753 556']), 'saved'));

  // ── FHIR ──
  const client = async national => {
    await visit(admin, '/Integrations/Fhir'); const form = admin.locator('form[action*="AddFhirClient"]');
    await form.locator('[name=name]').fill(`AU ${national} ${stamp}`); await form.locator('[name=purpose]').fill('Automated test');
    for (const r of ['Patient', 'Practitioner', 'Organization', ...(national ? ['National'] : [])]) await form.locator('#r-' + r).check();
    await Promise.all([admin.waitForNavigation(), form.locator('button[type=submit]').click()]);
    const [id, secret] = await admin.locator('main code').allTextContents(); sql(`UPDATE FhirClients SET HospitalId = ${home} WHERE ClientId = '${id}'`);
    const answer = await (await fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'client_credentials', client_id: id, client_secret: secret }) })).json();
    if (/National/.test(answer.scope)) throw new Error('the right is no FHIR scope');
    return async address => { const r = await fetch(base + '/fhir/' + address, { headers: { Authorization: 'Bearer ' + answer.access_token } }); return { status: r.status, text: await r.text() }; };
  };
  let wide, small;
  await attempt('a program with the right reads the details', async () => {
    wide = await client(true); const p = (await wide('Patient/' + patientId)).text; for (const x of [ihi, 'indigenous-status', 'DVG', '"2030-05"', 'Own \\u003Cb']) has(p, x);
    has((await wide('Practitioner/' + doctor)).text, hpii); has((await wide('Organization/' + home)).text, hpio);
  });
  await attempt('it finds the patient by the IHI', async () => { const r = await wide('Patient?identifier=' + encodeURIComponent('http://ns.electronichealth.net.au/id/hi/ihi/1.0|' + ihi)); expect(JSON.parse(r.text).total, 1); });
  await attempt('a program without the right gets nothing of it', async () => {
    small = await client(false); const p = await small('Patient/' + patientId); expect(p.status, 200); if (/extension|electronichealth/.test(p.text) || p.text.includes(ihi)) throw new Error('details were sent');
    expect((await small('Patient?identifier=' + encodeURIComponent('http://ns.electronichealth.net.au/id/hi/ihi/1.0|' + ihi))).status, 403);
  });
  sql(`UPDATE FhirClients SET IsActive = 0 WHERE Name LIKE 'AU % ${stamp}'`);

  // ── Look ──
  await attempt('the form fits a phone', async () => { const p = await signIn(browser, 'receptionist', { viewport: { width: 375, height: 800 } }); await visit(p, url); const w = await p.evaluate(() => document.documentElement.scrollWidth); if (w > 376) throw new Error('width ' + w); await p.screenshot({ path: path.join(resultsDir, 'australian-phone.png'), fullPage: true }); });
  await visit(desk, url); await desk.screenshot({ path: path.join(resultsDir, 'australian-form.png'), fullPage: true });
  await visit(admin, '/NationalData'); await admin.screenshot({ path: path.join(resultsDir, 'australian-numbers.png') });
  const problems = [admin, nurse, desk, chemist].flatMap(p => p.problems).filter(p => !/status of (400|403|404)/.test(p));
  check('no script or server errors', problems.length === 0, problems.join(' ; '));
  await browser.close(); finish('australian-data');
})();
