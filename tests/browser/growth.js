// Growth charts: references with approval by a second doctor, measurements, percentiles, corrected age, striking out and who may do what.
// The reference and the child are synthetic rows of the test copy; everything is removed at the end.
const { open, signIn, attempt, finish, visit, send, has, sql } = require('./common');
(async () => {
  const browser = await open(); const [doctor, doctor2, nurse, lab, desk] = await Promise.all(['doctor', 'doctor2', 'nurse', 'lab', 'receptionist'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const tables = ['GrowthMeasurements', 'GestationRecords', 'GrowthReferences', 'VitalSigns', 'PatientNationalDetails', 'Patients'], before = Object.fromEntries(tables.map(t => [t, +one(`SELECT ISNULL(MAX(Id), 0) FROM ${t}`)]));
  const inUse = one("SELECT Id FROM GrowthReferences WHERE Status IN ('Approved', 'Draft')").split(/\s+/).filter(Boolean), old = inUse.map(id => [id, one(`SELECT Status FROM GrowthReferences WHERE Id = ${id}`)]);
  const body = p => p.locator('main').innerText();
  let child;
  try {
    if (inUse.length) sql(`UPDATE GrowthReferences SET Status = 'Out of use' WHERE Id IN (${inUse})`);
    const cols = one("SELECT QUOTENAME(name) FROM sys.columns WHERE object_id = OBJECT_ID('Patients') AND is_identity = 0 AND is_computed = 0 AND system_type_id <> 189").split(/\s+/);
    const changes = { PatientId: "'P-GROW-1'", FirstName: "'Growthchild'", LastName: "'Synthetic'", UserId: 'NULL', Email: "'grow1@test.local'", Gender: "'Male'", IsActive: 1, DateOfBirth: 'DATEADD(day, -289, CONVERT(date, GETDATE()))' };
    sql(`INSERT Patients (${cols.join(',')}) SELECT TOP 1 ${cols.map(c => changes[c.slice(1, -1)] ?? c).join(',')} FROM Patients WHERE IsActive = 1 ORDER BY Id`);
    child = +one('SELECT MAX(Id) FROM Patients'); const page = '/Growth/Patient/' + child, today = one('SELECT CONVERT(char(10), GETDATE(), 23)');

    await attempt('who may open what', async () => {
      await visit(desk, page); if (new URL(desk.url()).pathname === page) throw new Error('the desk sees the growth of a patient');
      for (const [p, u] of [[nurse, '/Growth/References'], [lab, '/Growth/References']]) { await visit(p, u); if (new URL(p.url()).pathname === u) throw new Error(u + ' is open'); }
      await visit(lab, page); expect('forms for the laboratory', await lab.locator('main form').count(), 0); });
    await attempt('without a reference the page says why there are no percentiles', async () => {
      await visit(nurse, page); has(await body(nurse), 'No growth reference is approved');
      has(await send(nurse, 'Growth/Add', { measuredOn: today, weightKg: '9.7', lengthCm: '72', position: 'Lying', headCm: '45' }), 'Measurement saved'); expect('charts', await nurse.locator('main figure svg').count(), 3); has(await nurse.locator('main figure').first().innerText(), 'No approved reference'); });
    await attempt('a wrong unit is refused and what was typed stays', async () => {
      await nurse.locator('#g-weight').evaluate(e => e.max = ''); has(await send(nurse, 'Growth/Add', { measuredOn: today, weightKg: '9700', notes: 'Text that stays' }), 'kilograms, not grams'); expect('note', await nurse.inputValue('#g-notes'), 'Text that stays'); expect('rows', one(`SELECT COUNT(*) FROM GrowthMeasurements WHERE PatientId = ${child}`), 1); });
    await attempt('the CDC tables are loaded as a draft that the same doctor cannot approve', async () => {
      await visit(doctor, '/Growth/References'); has(await send(doctor, 'LoadCdc', { from: 0, until: 240 }), 'as a draft'); has(await send(doctor, 'Decide', { note: 'Browser board' }, 'button[value=true]'), 'different doctor');
      await visit(nurse, page); has(await body(nurse), 'No growth reference is approved'); });
    await attempt('the second doctor compares the tables and approves', async () => {
      await visit(doctor2, '/Growth/References'); await doctor2.locator('main details summary').first().click(); has(await body(doctor2), 'Boys'); has(await send(doctor2, 'Decide', { note: 'Browser board, synthetic' }, 'button[value=true]'), 'approved and in use'); });
    await attempt('the example of the CDC gives percentile 58 on the page', async () => {
      await visit(nurse, page); const row = await nurse.locator('main tbody tr').first().innerText(); has(row, '58'); has(row, 'lying'); has(await body(nurse), 'Centers for Disease Control and Prevention'); has(await body(nurse), 'no endorsement');
      expect('curves of the weight', await nurse.locator('main figure').first().locator('polyline').count(), 8); });
    await attempt('a second reference for the same ages is refused', async () => {
      await visit(doctor, '/Growth/References'); has(await send(doctor, 'LoadCdc', { from: 12, until: 24 }), 'as a draft'); await visit(doctor2, '/Growth/References'); has(await send(doctor2, 'Decide', { note: 'x' }, 'button[value=true]'), 'same ages'); has(await send(doctor2, 'Decide', { note: 'Same ages' }, 'button[value=false]'), 'rejected'); });
    await attempt('a file with a fault is refused with its line', async () => {
      await visit(doctor, '/Growth/References'); await doctor.locator('#i-file').setInputFiles({ name: 'own.csv', mimeType: 'text/csv', buffer: Buffer.from('Measure,Sex,AgeMonths,L,M,S\nWeight,M,0,1,x,0.1') });
      has(await send(doctor, 'Growth/Import', { name: 'Own', source: 'Synthetic', right: 'Test', from: 0, until: 3 }), 'Line 2'); });
    await attempt('weeks at birth: the corrected age counts', async () => {
      await visit(nurse, page); has(await send(nurse, 'Gestation', { weeks: 28, days: 0 }), 'Saved'); const text = await body(nurse); has(text, 'Corrected age'); has(text, 'corrected:'); if (/\b58\s*z 0\.2/.test(text)) throw new Error('the percentile did not change'); });
    await attempt('a value from the vital signs is in the same table', async () => {
      const vit = one("SELECT QUOTENAME(name) FROM sys.columns WHERE object_id = OBJECT_ID('VitalSigns') AND is_identity = 0 AND is_nullable = 0").split(/\s+/).map(c => c.slice(1, -1)), value = { PatientId: child, RecordedAt: 'DATEADD(day, -30, GETDATE())', RecordedBy: "'Synthetic'" };
      sql(`INSERT VitalSigns (WeightKg, ${vit.join(',')}) VALUES (9.1, ${vit.map(c => value[c] ?? (/At$/.test(c) ? 'GETDATE()' : /^Is|^On/.test(c) ? 0 : "''")).join(',')})`); await visit(nurse, page); has(await body(nurse), 'Vital signs'); expect('points', await nurse.locator('main figure').first().locator('circle').count(), 2); });
    await attempt('a struck out value stays in the table and leaves the picture', async () => {
      has(await send(nurse, 'StrikeOut', { reason: 'Browser: wrong child' }), 'struck out'); has(await body(nurse), 'Browser: wrong child'); expect('points', await nurse.locator('main figure').first().locator('circle').count(), 1); });
    await attempt('without a recorded sex there are no percentiles', async () => { sql(`UPDATE Patients SET Gender = 'Other' WHERE Id = ${child}`); await visit(nurse, page); has(await body(nurse), 'published for boys and girls'); expect('curves', await nurse.locator('main figure').first().locator('polyline').count(), 1); });
    await attempt('the chart of a child leads to the growth page', async () => { await visit(nurse, '/ClinicalChart/Chart/' + child); await Promise.all([nurse.waitForNavigation(), nurse.locator(`main a[href="${page}"]`).click()]); has(nurse.url(), page); });
    await attempt('on a phone nothing is wider than the page', async () => { await nurse.setViewportSize({ width: 390, height: 800 }); await visit(nurse, page); const wide = await nurse.evaluate(() => document.documentElement.scrollWidth - innerWidth); if (wide > 1) throw new Error(wide + ' px too wide'); });
    await attempt('no page errors', async () => { const p = [doctor, doctor2, nurse, lab].flatMap(x => x.problems).filter(x => !/40[03]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    for (const t of tables) sql(`DELETE ${t} WHERE Id > ${before[t]}`);
    for (const [id, status] of old) sql(`UPDATE GrowthReferences SET Status = '${status}' WHERE Id = ${id}`);
    await browser.close(); finish('growth');
  }
})();
