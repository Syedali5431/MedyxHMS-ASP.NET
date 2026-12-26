// Deleting something never takes records of patients with it that nobody asked to delete (V77, V78). Uses its own synthetic records.
const { base, open, signIn, attempt, finish, visit, sql } = require('./common');
const stamp = String(Date.now()).slice(-7), one = q => sql('SET NOCOUNT ON; ' + q).split('\n')[0].trim();
(async () => {
  const browser = await open(), doctor = await signIn(browser, 'doctor'), admin = await signIn(browser, 'admin');
  const send = async (page, from, url) => { await visit(page, from); const token = await page.locator('[name=__RequestVerificationToken]').first().inputValue(); const r = await page.request.post(base + url, { form: { __RequestVerificationToken: token } }); return r.text(); };
  // A copy of an existing row with a few other values: works with every column the table has.
  const copy = (table, source, set) => one(`DECLARE @c nvarchar(max), @v nvarchar(max), @i int; SELECT @c = STRING_AGG(CAST('[' + name + ']' AS nvarchar(max)), ','), @v = STRING_AGG(CAST(CASE name ${Object.entries(set).map(([k, v]) => `WHEN '${k}' THEN '${String(v).replace(/'/g, "''")}'`).join(' ')} ELSE '[' + name + ']' END AS nvarchar(max)), ',') FROM sys.columns WHERE object_id = OBJECT_ID('${table}') AND is_identity = 0 AND is_computed = 0 AND TYPE_NAME(user_type_id) <> 'timestamp'; DECLARE @s nvarchar(max) = 'INSERT [${table}] (' + @c + ') SELECT ' + @v + ' FROM [${table}] WHERE Id = ${source}; SET @i = SCOPE_IDENTITY()'; EXEC sp_executesql @s, N'@i int OUTPUT', @i OUTPUT; SELECT @i`);
  const other = one('SELECT MAX(Id) FROM Hospitals');
  for (const [area, tests, results, link] of [['Lab', 'LabTests', 'LabResults', 'LabTestId'], ['Radiology', 'RadiologyTests', 'RadiologyResults', 'RadiologyTestId']]) {
    await attempt(`${area}: a test with a result in another hospital is switched off, the result stays`, async () => {
      const name = `Synthetic ${area} ${stamp}`, any = one(`SELECT MIN(Id) FROM ${tests}`), id = copy(tests, any, { TestName: `'${name}'`, IsActive: 1 });
      const result = copy(results, one(`SELECT MAX(Id) FROM ${results}`), { [link]: id, OrderNumber: `'DEL${stamp}'`, HospitalId: other, ...(area === 'Lab' ? { AccessionNumber: `'DEL${stamp}'` } : {}) });
      if (!/^\d+$/.test(result)) throw new Error('no synthetic result: ' + result); const text = await send(doctor, `/${area}`, `/${area}/DeleteTest/${id}`);
      const left = one(`SELECT CONCAT((SELECT COUNT(*) FROM ${results} WHERE Id = ${result}), '|', (SELECT CAST(IsActive AS int) FROM ${tests} WHERE Id = ${id}))`); if (left !== '1|0') throw new Error('result|active: ' + left); if (!/switched off instead of deleted/.test(text)) throw new Error('the person is not told');
      sql(`DELETE ResultReviews WHERE ${area === 'Lab' ? 'LabResultId' : 'RadiologyResultId'} = ${result}; DELETE ${results} WHERE Id = ${result}`); // the program may have put it on the review list by now
    });
    await attempt(`${area}: a test nobody has used is deleted`, async () => { const id = copy(tests, one(`SELECT MIN(Id) FROM ${tests}`), { TestName: `'Synthetic unused ${stamp}'` }); await send(doctor, `/${area}`, `/${area}/DeleteTest/${id}`); if (one(`SELECT COUNT(*) FROM ${tests} WHERE Id = ${id}`) !== '0') throw new Error('still there'); });
  }
  const source = one("SELECT TOP 1 v.Id FROM OPDVisits v WHERE v.HospitalId = 1 AND v.PatientId NOT IN (SELECT PatientId FROM PatientRestrictions) ORDER BY v.Id DESC"), exists = id => one(`SELECT COUNT(*) FROM OPDVisits WHERE Id = ${id}`);
  await attempt('a visit with a diagnosis and notes is not deleted by a doctor', async () => {
    const id = copy('OPDVisits', source, { Diagnosis: `'Synthetic diagnosis ${stamp}'`, Notes: "'x'" }); sql(`INSERT VisitNoteHistories (OPDVisitId, Notes, UpdatedBy, UpdatedAtUtc) VALUES (${id}, 'Synthetic note ${stamp}', 'test', GETUTCDATE())`);
    const text = await send(doctor, '/OPD', '/OPD/Delete/' + id); if (exists(id) !== '1') throw new Error('deleted'); if (!/only an administrator can delete/.test(text)) throw new Error('no reason');
    await send(admin, '/OPD', '/OPD/Delete/' + id); if (exists(id) !== '0') throw new Error('the administrator could not');
    const log = sql(`SELECT TOP 1 CONCAT(OldValues, NewValues) FROM AuditLogs WHERE Action = 'DELETE' AND EntityName = 'OPDVisit' AND EntityId = '${id}'`, true); if (!log.includes('Synthetic diagnosis ' + stamp) || !log.includes('Synthetic note ' + stamp)) throw new Error('the audit log does not keep the text: ' + log);
  });
  await attempt('a visit nobody has written in is deleted by a doctor', async () => { const id = copy('OPDVisits', source, { Diagnosis: "''", Treatment: "''", Prescription: "''", Notes: "''" }); await send(doctor, '/OPD', '/OPD/Delete/' + id); if (exists(id) !== '0') throw new Error('still there'); });
  await browser.close(); finish('deletions');
})().catch(e => { console.error(e); process.exit(2); });
