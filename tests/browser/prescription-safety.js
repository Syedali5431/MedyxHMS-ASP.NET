// Prescriptions of outpatients: allergy, double medicine, interaction and dose checks, the reason of a doctor, what general staff see.
// A new synthetic patient is used. All limits and rules are invented; everything is removed at the end.
const { open, signIn, attempt, finish, visit, send: press, has, sql } = require('./common');
(async () => {
  const browser = await open(); const [doctor, nurse, pharmacist, admin] = await Promise.all(['doctor', 'nurse', 'pharmacist', 'admin'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const main = p => p.locator('main').innerText(), at = p => new URL(p.url()).pathname, hasNot = (t, part) => { if (t.includes(part)) throw new Error(`"${part}" is shown`); };
  // The answer of a form: the boxes, and the page with the messages above the form.
  const send = async (...a) => await press(...a) + ' | ' + await main(a[0]);
  const tables = ['ClinicalAlerts', 'Prescriptions', 'PharmacyBills', 'DoseLimits', 'ClinicalRules', 'ClinicalOrderEvents', 'ClinicalOrders', 'MedicationOrders', 'PatientAllergies', 'EmergencyAccessGrants', 'PatientRestrictions', 'Patients'];
  const before = Object.fromEntries(tables.map(t => [t, +one(`SELECT ISNULL(MAX(Id), 0) FROM ${t}`)]));
  const inUse = one("SELECT Id FROM DoseLimits WHERE Status = 'Approved'").split(/\s+/).filter(Boolean), sets = one("SELECT Id FROM MedicineReferenceSets WHERE Status = 'Active'").split(/\s+/).filter(Boolean);
  // A copy of an existing row with some columns changed: needs no list of the columns here.
  const clone = (table, change) => { const cols = sql(`SELECT STRING_AGG(CAST(name AS nvarchar(max)), ',') FROM sys.columns WHERE object_id = OBJECT_ID('${table}') AND is_identity = 0 AND is_computed = 0`, true).split(','); return one(`INSERT ${table} (${cols.map(c => `[${c}]`)}) SELECT TOP 1 ${cols.map(c => c in change ? change[c] : `[${c}]`)} FROM ${table} ORDER BY Id; SELECT CAST(SCOPE_IDENTITY() AS int)`); };
  const stamp = Date.now().toString(36), patient = clone('Patients', { PatientId: `'RX${stamp}'`, FirstName: "'Synthetic'", LastName: `'Rx${stamp}'`, UserId: 'NULL', IsActive: '1', Email: `'rx${stamp}@example.com'`, Allergies: "'None'" });
  const pill = "IsActive = 1 AND ISNULL(HospitalId, 1) = 1 AND StockQuantity > 100 AND NOT EXISTS (SELECT 1 FROM ControlledMedicines c WHERE c.MedicineId = m.Id)";
  const [medicine, generic] = one(`SELECT TOP 1 CONCAT(Id, '|', GenericName) FROM Medicines m WHERE GenericName LIKE 'Cetirizine%' AND ${pill} ORDER BY Id`).split('|');
  const [other, otherGeneric] = one(`SELECT TOP 1 CONCAT(Id, '|', GenericName) FROM Medicines m WHERE Id <> ${medicine} AND GenericName NOT LIKE 'Cetirizine%' AND LEN(GenericName) > 4 AND GenericName NOT LIKE '%[+/&,]%' AND ${pill} ORDER BY Id`).split('|');
  const count = t => +one(`SELECT COUNT(*) FROM ${t} WHERE Id > ${before[t]}`), stock = id => +one(`SELECT StockQuantity FROM Medicines WHERE Id = ${id}`), stocks = { [medicine]: stock(medicine), [other]: stock(other) };
  const P = o => Object.fromEntries(Object.entries(o).map(([k, v]) => ['Prescription.' + k, v]));
  // Fills in a new form. The lists may hold only a part of the patients, so the value is added.
  const write = async (p, change = {}) => {
    await visit(p, '/Prescription/Create');
    await p.locator('[name="Prescription.PatientId"]').evaluate((e, v) => { if (![...e.options].some(o => o.value === v)) e.add(new Option('Synthetic patient', v)); e.value = v; }, patient);
    const { Frequency = 'Twice daily', ...rest } = change;
    await p.locator('[name="Prescription.Frequency"]').evaluate((e, v) => { if (![...e.options].some(o => o.value === v)) e.add(new Option(v, v)); e.value = v; }, Frequency);
    return send(p, 'main', P({ MedicineId: medicine, Dosage: '10 mg', Duration: 5, Quantity: 3, ...rest }));
  };
  const wipe = () => { sql(`DELETE ClinicalOrderEvents WHERE Id > ${before.ClinicalOrderEvents}; DELETE ClinicalOrders WHERE Id > ${before.ClinicalOrders}; DELETE MedicationOrders WHERE Id > ${before.MedicationOrders}; DELETE ClinicalAlerts WHERE Id > ${before.ClinicalAlerts}; DELETE Prescriptions WHERE Id > ${before.Prescriptions}; DELETE PharmacyBills WHERE Id > ${before.PharmacyBills}`); for (const [id, n] of Object.entries(stocks)) sql(`UPDATE Medicines SET StockQuantity = ${n} WHERE Id = ${id}`); };
  const untouched = () => { expect('prescriptions', count('Prescriptions'), 0); expect('bills', count('PharmacyBills'), 0); expect('alerts', count('ClinicalAlerts'), 0); expect('stock', stock(medicine), stocks[medicine]); };
  // Columns that are not named get an empty value of their kind.
  const insert = (table, c) => { const kind = Object.fromEntries(one(`SELECT CONCAT(c.name, ':', t.name) FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID('${table}') AND c.is_identity = 0 AND c.is_nullable = 0`).split(/\s+/).map(x => x.split(':'))), names = [...new Set([...Object.keys(kind), ...Object.keys(c)])];
    sql(`INSERT ${table} (${names}) VALUES (${names.map(n => n in c ? (typeof c[n] === 'number' ? c[n] : `'${c[n]}'`) : /date/.test(kind[n]) ? 'GETDATE()' : /char/.test(kind[n]) ? "''" : 0)})`); };
  const allergy = substance => insert('PatientAllergies', { PatientId: +patient, Substance: substance, AllergyType: 'Medication', Reaction: 'Browser rash', Severity: 'Severe', Status: 'Active', RecordedBy: 'Browser test' });
  const limit = more => insert('DoseLimits', { Substance: 'Cetirizine', Route: '', Unit: 'mg', MaxSingle: 20, MaxDaily: 40, Severity: 'Critical', Source: 'Browser test, invented', Status: 'Approved', ...more });
  try {
    for (const id of inUse) sql(`UPDATE DoseLimits SET Status = 'Paused by test' WHERE Id = ${id}`);
    for (const id of sets) sql(`UPDATE MedicineReferenceSets SET Status = 'Paused by test' WHERE Id = ${id}`);

    await attempt('nurses and pharmacists cannot write a prescription', async () => { for (const p of [nurse, pharmacist]) { await visit(p, '/Prescription/Create'); has(p.url(), 'AccessDenied'); } });
    await attempt('without limits the form and the message say that the dose is not checked', async () => {
      await visit(doctor, '/Prescription/Create'); has(await main(doctor), 'no dose limits in use'); has(await write(doctor), 'dose was not checked'); expect('page', at(doctor), '/Prescription'); expect('saved', count('Prescriptions'), 1); expect('alerts', count('ClinicalAlerts'), 0); });
    await attempt('the same medicine again is stopped while the first lasts', async () => { has(await write(doctor), 'needs your decision'); const t = await main(doctor); has(t, 'Duplicate medicine'); has(t, 'prescription of'); expect('saved', count('Prescriptions'), 1); wipe(); });

    allergy('Cetirizine');
    await attempt('an allergy stops the prescription: nothing is saved, the form keeps what was typed', async () => {
      has(await write(doctor, { Instructions: 'Browser text that stays', Frequency: 'Every 8 hours' }), 'needs your decision'); has(await main(doctor), 'Recorded allergy to Cetirizine'); untouched();
      for (const [n, v] of Object.entries(P({ PatientId: patient, MedicineId: medicine, Dosage: '10 mg', Frequency: 'Every 8 hours', Duration: 5, Quantity: 3, Instructions: 'Browser text that stays' }))) expect(n, await doctor.inputValue(`[name="${n}"]`), v); });
    await attempt('an empty reason does not count', async () => { has(await send(doctor, 'main', { OverrideReason: '   ' }), 'needs your decision'); untouched(); });
    await attempt('with the reason of the doctor it is saved, and the alert is kept', async () => {
      await send(doctor, 'main', { OverrideReason: 'Browser: tolerated last year' }); has(at(doctor), '/Prescription/Details/'); const t = await main(doctor); has(t, 'Recorded allergy to Cetirizine'); has(t, 'Browser: tolerated last year');
      expect('alert', one(`SELECT CONCAT(SourceType, '|', Status, '|', AnswerNote, '|', CASE WHEN SourceId = (SELECT MAX(Id) FROM Prescriptions) THEN 'same' END) FROM ClinicalAlerts WHERE Id > ${before.ClinicalAlerts}`), 'Prescription|Overridden|Browser: tolerated last year|same');
      await visit(pharmacist, at(doctor)); has(await main(pharmacist), 'Browser: tolerated last year'); await visit(nurse, '/DecisionSupport?answered=true'); has(await main(nurse), 'Browser: tolerated last year'); });
    await attempt('an administrator who is no doctor cannot continue', async () => {
      wipe(); has(await write(admin), 'ask a doctor'); expect('reason field', await admin.locator('#rx-override').count(), 0); has(await main(admin), 'Recorded allergy to Cetirizine');
      await admin.locator('main form[method=post]').evaluate(f => { for (const [n, v] of [['OverrideReason', 'forged'], ['AlertsSeen', 'forged']]) { const e = document.createElement('input'); e.type = 'hidden'; e.name = n; e.value = v; f.append(e); } }); has(await send(admin, 'main', {}), 'ask a doctor'); untouched(); });
    await attempt('general staff see that there is an alert, not what it says', async () => {
      const user = one("SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'receptionist.uat@hospital.com'"), old = one(`SELECT RoleId FROM AspNetUserRoles WHERE UserId = '${user}'`).split(/\s+/).filter(Boolean), role = one("SELECT Id FROM AspNetRoles WHERE Name = 'Staff'");
      sql(`DELETE AspNetUserRoles WHERE UserId = '${user}'; INSERT AspNetUserRoles (UserId, RoleId) VALUES ('${user}', '${role}')`);
      try { const k = await signIn(browser, 'receptionist'); has(await write(k), 'ask a doctor'); const t = await main(k); has(t, 'Allergy'); hasNot(t, 'Recorded allergy'); hasNot(t, 'rash'); untouched();
        await write(doctor); await send(doctor, 'main', { OverrideReason: 'Browser: private reason' }); await visit(k, at(doctor)); const d = await main(k); has(d, 'Alerts about this prescription'); hasNot(d, 'Recorded allergy'); hasNot(d, 'private reason'); }
      finally { sql(`DELETE AspNetUserRoles WHERE UserId = '${user}'; ${old.map(r => `INSERT AspNetUserRoles (UserId, RoleId) VALUES ('${user}', '${r}')`).join(';')}`); } });
    await attempt('a reason does not pass on to another medicine', async () => {
      wipe(); allergy(otherGeneric); await write(doctor); has(await send(doctor, 'main', { ...P({ MedicineId: other }), OverrideReason: 'Browser: written for the first medicine' }), 'not the ones your reason was written for'); has(await main(doctor), otherGeneric); untouched(); sql(`DELETE PatientAllergies WHERE Id > ${before.PatientAllergies}`); });

    await attempt('an interaction with an earlier prescription is found', async () => {
      wipe(); insert('ClinicalRules', { RuleType: 'Medicine interaction', Name: 'Browser rule', TermA: generic, TermB: otherGeneric, Severity: 'Critical', Message: 'Browser interaction.', SourceReference: 'Invented', IsActive: 1, ValidatedAt: new Date().toISOString().slice(0, 10) });
      await write(doctor, { MedicineId: other }); expect('first', count('Prescriptions'), 1); has(await write(doctor), 'needs your decision'); has(await main(doctor), 'Browser interaction.'); wipe(); sql(`DELETE ClinicalRules WHERE Id > ${before.ClinicalRules}`); });

    await attempt('an order on the chart is compared with the prescription', async () => {
      wipe(); await write(doctor); const url = `/Orders/Create?patientId=${patient}&orderType=Medication`, fields = { MedicineId: medicine, Dose: '10 mg', Frequency: 'Twice daily', ScheduleTimes: '08:00, 20:00', ClinicalReason: 'Browser test' };
      await visit(nurse, url); const t = await send(nurse, 'main', fields, 'text=Place order'); has(t, 'Duplicate medicine'); has(t, 'prescription of');
      await visit(doctor, url); has(await send(doctor, 'main', fields, 'text=Place order'), 'prescription of'); expect('orders', count('MedicationOrders'), 0);
      await send(doctor, 'main', { OverrideReason: 'Browser: replaces the tablets from home' }, 'text=Place order'); has(at(doctor), '/Orders/Details/'); const d = await main(doctor); has(d, 'prescription of'); has(d, 'Browser: replaces the tablets from home'); expect('orders', count('MedicationOrders'), 1); wipe(); });

    limit({});
    await attempt('a dose above the limit stops it; within the limit it is saved', async () => {
      wipe(); has(await write(doctor, { Dosage: '3 tablets' }), 'needs your decision'); const t = await main(doctor); has(t, 'one dose of 30 mg is above the limit of 20 mg'); has(t, '1 substance(s)'); untouched();
      hasNot(await write(doctor, { Dosage: '20 mg' }), 'not checked'); expect('saved', count('Prescriptions'), 1); expect('alerts', count('ClinicalAlerts'), 0); wipe(); });
    for (const [what, change, why] of [['a dosage', { Dosage: 'as the leaflet says' }, 'could not be read'], ['the frequency "As needed"', { Frequency: 'As needed' }, 'number of doses a day is not clear'], ['a frequency of letters', { Frequency: 'BD' }, 'number of doses a day is not clear']])
      await attempt(`${what} that cannot be read is shown as not checked`, async () => { wipe(); await write(doctor, change); has(at(doctor), '/Prescription/Details/'); const t = await main(doctor); has(t, 'Dose not checked'); has(t, why); expect('kept', one(`SELECT AlertType FROM ClinicalAlerts WHERE Id > ${before.ClinicalAlerts}`), 'Dose not checked'); wipe(); });
    await attempt('a limit for one route is not checked, because a prescription has no route', async () => { wipe(); sql(`DELETE DoseLimits WHERE Id > ${before.DoseLimits}`); limit({ Route: 'Oral', MaxSingle: 1 }); await write(doctor); has(await main(doctor), 'does not say how the medicine is given'); wipe(); });

    await attempt('too much for the stock: no empty bill remains', async () => { wipe(); has(await write(doctor, { Quantity: 9999 }), 'Not enough'); untouched(); });
    await attempt('on a phone the alert is not wider than the page', async () => { allergy('Cetirizine'); await doctor.setViewportSize({ width: 390, height: 800 }); await write(doctor); await doctor.locator('#rx-override').waitFor(); const wide = await doctor.evaluate(() => document.documentElement.scrollWidth - innerWidth); if (wide > 1) throw new Error(wide + ' px'); await doctor.setViewportSize({ width: 1440, height: 900 }); });
    await attempt('axe-core finds nothing on the stopped form and the page with the alert', async () => {
      const axe = require('fs').readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8'), scan = async what => { await doctor.evaluate(axe + ';0'); const v = await doctor.evaluate(() => axe.run(document, { runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'], resultTypes: ['violations'] }).then(x => x.violations.map(y => y.id + ' ' + y.nodes[0].html.slice(0, 120)))); if (v.length) throw new Error(what + ': ' + v.join(' | ')); };
      await doctor.emulateMedia({ reducedMotion: 'reduce' }); await write(doctor); await scan('form'); await send(doctor, 'main', { OverrideReason: 'Browser: seen' }); await scan('details'); wipe(); });
    await attempt('a confidential chart needs emergency access first', async () => {
      insert('PatientRestrictions', { PatientId: +patient, IsActive: 1, Reason: 'Browser test', SetBy: 'Somebody else' });
      has(await write(doctor), 'confidential'); hasNot(await main(doctor), 'Recorded allergy'); expect('link', await doctor.locator(`main a[href="/ClinicalChart/EmergencyAccess/${patient}"]`).count(), 1); untouched(); });
    await attempt('no page errors', async () => { const p = [doctor, nurse, pharmacist, admin].flatMap(x => x.problems).filter(x => !/40[03]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    wipe();
    for (const t of tables) sql(`DELETE ${t} WHERE Id > ${before[t]}`);
    for (const id of inUse) sql(`UPDATE DoseLimits SET Status = 'Approved' WHERE Id = ${id}`);
    for (const id of sets) sql(`UPDATE MedicineReferenceSets SET Status = 'Active' WHERE Id = ${id}`);
    await browser.close(); finish('prescription-safety');
  }
})().catch(e => { console.error(e); process.exit(1); });
