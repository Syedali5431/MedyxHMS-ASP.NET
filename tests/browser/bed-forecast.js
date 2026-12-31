// Free beds ahead: an expected day and a planned admission change the numbers of the right days; nobody is counted twice. Synthetic rows, removed at the end.
const { open, signIn, attempt, finish, visit, send, pick, has, sql } = require('./common');
(async () => {
  const browser = await open(); const [nurse, nurse2, admin, desk] = await Promise.all(['nurse', 'nurse2', 'admin', 'receptionist'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const top = t => +one(`SELECT ISNULL(MAX(Id), 0) FROM ${t}`), plans = top('PlannedAdmissions'), estimates = top('DischargeEstimates');
  const [stay, ward, name] = one("SELECT TOP 1 CONCAT(a.Id, '|', w.Id, '|', w.Name) FROM IPDAdmissions a JOIN Beds b ON b.Id = a.BedId JOIN Wards w ON w.Id = b.WardId WHERE a.Status = 'Admitted' AND b.IsActive = 1 AND a.HospitalId = 1 AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = a.PatientId) ORDER BY a.Id").split('|');
  const current = one(`SELECT Id FROM DischargeEstimates WHERE IPDAdmissionId = ${stay} AND IsCurrent = 1`), day = n => one(`SELECT CONVERT(char(10), DATEADD(day, ${n}, GETDATE()), 23)`);
  const patient = one("SELECT TOP 1 PatientId FROM Patients p WHERE IsActive = 1 AND NOT EXISTS (SELECT 1 FROM IPDAdmissions a WHERE a.PatientId = p.Id AND a.Status = 'Admitted') AND NOT EXISTS (SELECT 1 FROM PlannedAdmissions a WHERE a.PatientId = p.Id) AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id) ORDER BY Id DESC");
  const row = () => nurse.locator('main table').first().locator('tbody tr').filter({ hasText: name }).first(), free = async () => { await visit(nurse, '/BedFlow/Forecast'); return (await row().locator('td strong').allInnerTexts()).map(Number); };
  try {
    if (current) sql(`UPDATE DischargeEstimates SET IsCurrent = 0 WHERE Id = ${current}`);
    const start = await free();
    await attempt('the desk may look, not enter', async () => { await visit(desk, '/BedFlow/Forecast'); if (new URL(desk.url()).pathname === '/BedFlow/Forecast') expect('forms', await desk.locator('main form').count(), 0); await visit(admin, '/BedFlow/Forecast'); expect('forms of the administrator', await admin.locator('main form').count(), 0); });
    await attempt('the numbers of today agree with the beds in the database', async () => {
      const wanted = one(`SELECT SUM(CASE WHEN b.Status NOT IN ('Maintenance', 'Blocked') THEN 1 ELSE 0 END) FROM Beds b WHERE b.WardId = ${ward} AND b.IsActive = 1`); expect('days', start.length, 7); expect('beds', parseInt(await row().locator('td').first().innerText()), wanted); });
    await attempt('an expected day frees the bed from that evening on', async () => {
      await visit(nurse, '/IPD/Details/' + stay); has(await nurse.locator('main').innerText(), 'not entered'); has(await send(nurse, 'BedFlow/Expected', { expectedOn: day(3), waitsFor: 'Browser transport' }), 'was saved'); has(await nurse.locator('main').innerText(), 'Browser transport');
      const now = await free(); expect('free', now.join(), start.map((v, i) => i >= 3 ? v + 1 : v).join()); has(await nurse.locator('main').innerText(), 'Waits for: Browser transport'); });
    await attempt('a later day replaces the first; both are kept', async () => { const form = nurse.locator(`form:has([name=admissionId][value="${stay}"])`); await form.locator('[name=expectedOn]').fill(day(5)); await Promise.all([nurse.waitForNavigation(), form.locator('button').click()]);
      expect('free', (await free()).join(), start.map((v, i) => i >= 5 ? v + 1 : v).join()); expect('kept', one(`SELECT COUNT(*) FROM DischargeEstimates WHERE Id > ${estimates}`), 2); });
    await attempt('two nurses at the same moment leave one day in force', async () => {
      await Promise.all([visit(nurse, '/IPD/Details/' + stay), visit(nurse2, '/IPD/Details/' + stay)]); await Promise.all([send(nurse, 'BedFlow/Expected', { expectedOn: day(4) }), send(nurse2, 'BedFlow/Expected', { expectedOn: day(4) })]); expect('in force', one(`SELECT COUNT(*) FROM DischargeEstimates WHERE IPDAdmissionId = ${stay} AND IsCurrent = 1`), 1); });
    await attempt('a planned admission takes a bed for its nights', async () => {
      const start = await free(); await pick(nurse, 'form[action*="BedFlow/Plan"]', patient); has(await send(nurse, 'BedFlow/Plan', { wardId: ward, plannedFor: day(1), expectedNights: 2, reason: 'Browser operation' }), 'is planned');
      expect('free', (await free()).join(), start.map((v, i) => i === 1 || i === 2 ? v - 1 : v).join());
      const plan = nurse.locator('tr', { hasText: 'Browser operation' }); await Promise.all([nurse.waitForNavigation(), plan.getByRole('button', { name: 'Arrived' }).click()]); has(await nurse.locator('main').innerText(), 'Admit the patient first');
      await visit(nurse, '/BedFlow/Forecast'); await plan.locator('summary').click(); await plan.locator('[name=reason]').fill('Browser postponed'); await Promise.all([nurse.waitForNavigation(), plan.getByRole('button', { name: 'Cancel admission' }).click()]);
      expect('free after cancelling', (await free()).join(), start.join()); });
    await attempt('14 and 28 days', async () => { for (const d of [14, 28]) { await visit(nurse, '/BedFlow/Forecast?days=' + d); expect('days', await row().locator('td strong').count(), d); } });
    await attempt('no page errors', async () => { const p = [nurse, nurse2, admin].flatMap(x => x.problems).filter(x => !/40[03]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    sql(`DELETE PlannedAdmissions WHERE Id > ${plans}`); sql(`DELETE DischargeEstimates WHERE Id > ${estimates}`); if (current) sql(`UPDATE DischargeEstimates SET IsCurrent = 1 WHERE Id = ${current}`);
    await browser.close(); finish('bed-forecast');
  }
})();
