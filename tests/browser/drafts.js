// Drafts of notes: the panel on the note and discharge forms, the check of every line, taking over, saving, and who may do what.
// A stand-in for the language model answers on port 5698, so the result is the same every time.
// Start the test copy with Assistant__BaseUrl=http://127.0.0.1:5698
const http = require('http');
const { open, signIn, attempt, finish, visit, send, has, sql } = require('./common');
let mode = 'good', asked = '', calls = 0, delay = 0;
const model = http.createServer((req, res) => {
  let body = ''; req.on('data', d => body += d).on('end', () => {
    if (!req.url.startsWith('/api/chat')) { res.end('{"models":[{"name":"stand-in"}]}'); return; }
    calls++; asked = JSON.parse(body).messages.map(m => m.content).join('\n');
    const fact = part => (asked.split('Facts:\n')[1].match(new RegExp(`^\\[(\\d+)\\].*${part}`, 'm')) || [])[1] || 999;
    const answers = { good: `The patient was ordered Browsamycin 7 mg. [${fact('Browser round')}]\nThe patient walked 40 metres. [${fact('Browser round')}]\nThe patient walked 90 metres. [${fact('Browser round')}]\nThe patient had fever. [${fact('Browser round')}]\nThe patient strolled 40 metres. [${fact('Browser round')}]\nThe patient is cured <script>window.bad = 1</script>. [${fact('Browser round')}]`, nothing: 'I cannot help with this.' };
    setTimeout(() => { if (mode === 'broken') { res.statusCode = 500; res.end('no'); } else res.end(JSON.stringify({ message: { content: answers[mode] }, done_reason: 'stop' })); }, delay);
  });
});
(async () => {
  await new Promise((yes, no) => model.once('error', no).listen(5698, '127.0.0.1', yes));
  const browser = await open(); const [doctor, doctor2, nurse, admin] = await Promise.all(['doctor', 'doctor2', 'nurse', 'admin'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const tables = ['NoteDrafts', 'ClinicalNotes', 'DischargeSummaries'], before = Object.fromEntries(tables.map(t => [t, +one(`SELECT ISNULL(MAX(Id), 0) FROM ${t}`)]));
  const [stay, patient] = one("SELECT TOP 1 CONCAT(a.Id, ' ', a.PatientId) FROM IPDAdmissions a WHERE a.Status = 'Admitted' AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = a.PatientId AND r.IsActive = 1) ORDER BY a.HospitalId, a.Id").split(' ');
  const was = one("SELECT Value FROM Settings WHERE [Key] = 'Drafts:Enabled'"), rule = one("SELECT ISNULL(MAX(Value), '') FROM Settings WHERE [Key] = 'Drafts:ApprovedBy'"), setting = v => sql(`UPDATE Settings SET Value = '${v}' WHERE [Key] = 'Drafts:Enabled'`);
  const chart = '/ClinicalChart/Chart/' + patient, leaving = '/Discharge/Patient?admissionId=' + stay, panel = p => p.locator('.draft-panel').first();
  const openNote = async p => { await visit(p, chart); await p.locator('#t-notes').click(); await p.locator('#notes details > summary').first().click(); };
  const ask = async p => { await panel(p).locator('[data-draft-ask]').click(); await p.waitForFunction(() => !document.querySelector('.draft-panel [data-draft-ask]').disabled, null, { timeout: 40000, polling: 200 }).catch(async () => { for (let i = 0; i < 60 && await panel(p).locator('[data-draft-ask]').isDisabled(); i++) await p.waitForTimeout(500); }); };
  const notes = () => one(`SELECT COUNT(*) FROM ClinicalNotes WHERE PatientId = ${patient}`);
  try {
    setting('true');
    const [first, last] = one(`SELECT CONCAT(FirstName, '|', LastName) FROM Patients WHERE Id = ${patient}`).split('|');
    sql(`INSERT ClinicalNotes (PatientId, EncounterType, NoteType, Title, Body, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, AuthorRole, WrittenAt) VALUES (${patient}, 'IPD', 'Progress note', 'Browser round', '${first} ${last} walked 40 metres. No fever. Browsamycin 7 mg was ordered.', 1, 1, '', 'x', 'browser', 'Doctor', DATEADD(minute, -9, GETDATE()))`);

    await attempt('the panel is only there for doctors', async () => { await openNote(doctor); expect('doctor', await panel(doctor).isVisible(), true); await openNote(nurse); expect('nurse', await nurse.locator('.draft-panel').count(), 0); });
    await attempt('switched off, there is no panel and a direct request is refused', async () => {
      const url = '/Drafts/Start', token = await doctor.locator('[name=__RequestVerificationToken]').first().inputValue(); setting('false');
      const r = await doctor.request.post(new URL(url, doctor.url()).href, { form: { kind: 'Progress', patientId: patient, encounterType: 'Chart', __RequestVerificationToken: token } }); expect('status', r.status(), 400); has(await r.text(), 'switched off');
      await openNote(doctor); expect('panels', await doctor.locator('.draft-panel').count(), 0); expect('calls', calls, 0); });
    await attempt('an administrator switches drafts on, and must name who approved them', async () => {
      await visit(admin, '/Drafts'); has(await admin.locator('main').innerText(), 'Switched off');
      await admin.locator('#don').check(); await admin.locator('#dap').fill(''); has(await send(admin, '/Drafts/Rules', {}), 'approved'); expect('still off', one("SELECT Value FROM Settings WHERE [Key] = 'Drafts:Enabled'"), 'false');
      await admin.locator('#don').check(); await admin.locator('#dap').fill('Browser test, not a real approval'); has(await send(admin, '/Drafts/Rules', {}), 'Saved'); expect('on', one("SELECT Value FROM Settings WHERE [Key] = 'Drafts:Enabled'"), 'true'); has(await admin.locator('main').innerText(), 'Browser test, not a real approval');
      await visit(doctor, '/Drafts'); expect('form for a doctor', await doctor.locator('form[action*="/Drafts/Rules"]').count(), 0); });
    await attempt('a draft shows lines beside the record, marks doubts and leaves out what is wrong', async () => {
      await openNote(doctor); const count = notes(); await ask(doctor); const box = panel(doctor); const text = await box.innerText();
      expect('lines to mark', await box.locator('[data-draft-lines] input').count(), 3); expect('marked by itself', await box.locator('[data-draft-lines] input:checked').count(), 0); expect('button', await box.locator('[data-draft-take]').isDisabled(), true);
      has(text, 'Record: '); has(text, 'Not in the entry: strolled'); has(text, 'In the record but not in the draft');
      await box.locator('[data-draft-left-box] summary').click(); const left = await box.locator('[data-draft-left]').innerText(); has(left, 'number 90'); has(left, 'denies "fever"'); has(left, 'cured');
      expect('script of the model', await doctor.evaluate(() => window.bad), 'undefined'); expect('notes', notes(), count); expect('text', await doctor.inputValue('#shared_notefor-body-3'), ''); });
    await attempt('the model gets no name, number or telephone of the patient', async () => { const secrets = one(`SELECT CONCAT(FirstName, '|', LastName, '|', PatientId, '|', NULLIF(Phone, '')) FROM Patients WHERE Id = ${patient}`).split('|').filter(s => s.length > 2);
      has(asked, 'walked 40 metres'); for (const s of secrets) if (new RegExp(`(^|[^A-Za-z])${s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}([^A-Za-z]|$)`).test(asked.split('Facts:')[1])) throw new Error('the model was given a personal detail'); });
    await attempt('marked lines come into the text, once, and what was typed stays', async () => {
      const box = panel(doctor), area = doctor.locator('#shared_notefor-body-3'); await area.fill('Own words first.');
      const take = async () => { await box.locator('[data-draft-take]').click(); for (let i = 0; i < 40 && !(await box.locator('[data-draft-status]').innerText()).includes('in the text'); i++) await doctor.waitForTimeout(150); await doctor.waitForTimeout(300); };
      await box.locator('[data-draft-lines] input').nth(1).check(); await take(); expect('text', await area.inputValue(), 'Own words first.\nThe patient walked 40 metres.');
      await box.locator('[data-draft-lines] input').nth(0).check(); await take(); expect('again', await area.inputValue(), 'Own words first.\nThe patient was ordered Browsamycin 7 mg.\nThe patient walked 40 metres.'); });
    await attempt('the doctor saves, and the note says where it came from', async () => {
      const count = +notes(); await doctor.locator('#shared_notefor-title-2').fill('Browser note'); has(await send(doctor, 'AddNote', {}), 'Note saved'); expect('notes', notes(), count + 1);
      await doctor.locator('#t-notes').click(); has(await doctor.locator('#notes').innerText(), 'Prepared with a draft by the program and checked by the author');
      expect('evidence', one(`SELECT TOP 1 CONCAT(LinesOffered, ' ', LinesLeftOut, ' ', LinesTaken, ' ', SavedAs, ' ', WasChanged) FROM NoteDrafts WHERE Id > ${before.NoteDrafts} ORDER BY Id DESC`), '3 3 2 ClinicalNote 1'); });
    await attempt('another doctor can neither read nor use the draft', async () => {
      const id = one('SELECT MAX(Id) FROM NoteDrafts'); await openNote(doctor2); const r = await doctor2.request.get(new URL('/Drafts/State/' + id, doctor2.url()).href); expect('status', r.status(), 400); has(await r.text(), 'not found');
      await visit(doctor2, '/Drafts'); expect('rows', (await doctor2.locator('main').innerText()).includes('No drafts yet') || !(await doctor2.locator('main tbody').innerText()).includes('Browser'), true); });
    await attempt('an answer without use, and a model that fails, are said plainly', async () => {
      await openNote(doctor); mode = 'nothing'; await ask(doctor); has(await panel(doctor).innerText(), 'nothing that agrees'); expect('result', await panel(doctor).locator('[data-draft-result]').isVisible(), false); });
    await attempt('the course in hospital: draft, take over, save the report as a draft', async () => {
      mode = 'good'; await visit(doctor, leaving); const area = doctor.locator('#HospitalCourse'); await area.fill(''); await ask(doctor); await panel(doctor).locator('[data-draft-lines] input').nth(1).check(); await panel(doctor).locator('[data-draft-take]').click();
      for (let i = 0; i < 40 && !await area.inputValue(); i++) await doctor.waitForTimeout(150); expect('text', await area.inputValue(), 'The patient walked 40 metres.'); expect('reports', one(`SELECT COUNT(*) FROM DischargeSummaries WHERE Id > ${before.DischargeSummaries}`), 0); });
    await attempt('too much text is refused before it is lost', async () => { const area = doctor.locator('#HospitalCourse'); await area.fill('x'.repeat(3990)); await panel(doctor).locator('[data-draft-lines] input').nth(1).check(); await panel(doctor).locator('[data-draft-take]').click(); await doctor.waitForTimeout(1500); has(await panel(doctor).locator('[data-draft-status]').innerText(), '4000'); expect('length', (await area.inputValue()).length, 3990); });
    await attempt('a nurse sees no draft on the discharge form', async () => { await visit(nurse, leaving); expect('panels', await nurse.locator('.draft-panel').count(), 0); await visit(nurse, '/Drafts'); if (new URL(nurse.url()).pathname === '/Drafts') throw new Error('the overview is open to nurses'); });
    await attempt('on a phone nothing is wider than the page', async () => { await doctor.setViewportSize({ width: 390, height: 800 }); await openNote(doctor); await ask(doctor); const wide = await doctor.evaluate(() => document.documentElement.scrollWidth - innerWidth); if (wide > 1) throw new Error(wide + ' px too wide'); await doctor.setViewportSize({ width: 1440, height: 900 }); });
    await attempt('the overview shows the figures', async () => { await visit(admin, '/Drafts'); const text = await admin.locator('main').innerText(); has(text, 'Switched on'); has(text, 'left out by the check'); has(text, 'changed by the doctor'); });
    await attempt('a model that fails is said plainly', async () => { mode = 'broken'; await openNote(doctor); await ask(doctor); has(await panel(doctor).innerText(), 'did not answer'); });
    await attempt('no page errors', async () => { const p = [doctor, doctor2, nurse, admin].flatMap(x => x.problems).filter(x => !/40[03]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    setting(was); sql(`UPDATE Settings SET Value = '${rule.replace(/'/g, "''")}' WHERE [Key] = 'Drafts:ApprovedBy'`); for (const t of tables) sql(`DELETE ${t} WHERE Id > ${before[t]}`);
    await browser.close(); model.close(); finish('drafts');
  }
})();
