// Laboratory analysers and the image archive, with simulated equipment: an analyser that talks HL7 over the network and a small DICOMweb server.
const net = require('net'), http = require('http');
const { open, signIn, attempt, check, finish, visit, send, has, sql, message, base } = require('./common');
const stamp = Date.now().toString().slice(-6), port = 20000 + Number(stamp.slice(-4)), pacsPort = port + 10001;
const expect = (got, wanted, what = '') => { if (String(got) !== String(wanted)) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const wait = ms => new Promise(r => setTimeout(r, ms));
const hl7 = (control, sample, patient, { code = 'SYN' + stamp, value = '5.4', unit = 'u' + stamp } = {}) => `MSH|^~\\&|SIM|LAB|||20260304||ORU^R01|${control}|P|2.5.1\rPID|1||${patient}\rOBR|1||${sample}\rOBX|1|NM|${code}||${value}|${unit}||N|||F\r`;
// Sends raw bytes and gives back the answer, or '' when the other side closes or stays silent.
const talk = (bytes, ms = 8000) => new Promise(done => { let got = ''; const s = net.connect(port, 'localhost', () => s.write(bytes)); const end = () => { s.destroy(); done(got); }; const t = setTimeout(end, ms); s.on('data', d => { got += d.toString('latin1'); if (got.endsWith('\x1c\r')) { clearTimeout(t); end(); } }); s.on('error', () => { clearTimeout(t); end(); }); s.on('close', () => { clearTimeout(t); done(got); }); });
const mllp = text => talk('\x0b' + text + '\x1c\r');

(async () => {
  const browser = await open();
  const people = []; for (const r of ['admin', 'pathologist', 'lab', 'nurse', 'radiologist']) people.push(await signIn(browser, r));
  const [admin, pathologist, lab, nurse, radiologist] = people;
  const hospital = sql("SELECT TOP 1 a.HospitalId FROM UserHospitalAccesses a JOIN AspNetUsers u ON u.Id = a.UserId WHERE u.Email = 'lab.uat@hospital.com' ORDER BY a.IsDefault DESC") || sql('SELECT TOP 1 Id FROM Hospitals WHERE IsDefault = 1');
  const [patientId, patientNumber] = sql(`SELECT TOP 1 CAST(Id AS varchar) + '|' + PatientId FROM Patients WHERE IsActive = 1 AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = Patients.Id AND r.IsActive = 1) ORDER BY Id`).split('|');
  // A test of its own and samples of a synthetic order, so nothing else is touched.
  const test = sql(`INSERT INTO LabTests (TestName, TestCode, Category, Description, Price, NormalRange, Unit, PreparationTimeHours, IsActive, CreatedDate) VALUES ('Synthetic analyser test ${stamp}', 'S${stamp}', 'Biochemistry', '', 0, '4-6', 'u${stamp}', 1, 1, GETDATE()); SELECT SCOPE_IDENTITY()`);
  const columns = sql("SELECT STRING_AGG(c.name, ',') FROM sys.columns c WHERE c.object_id = OBJECT_ID('LabResults') AND c.is_nullable = 0 AND c.is_identity = 0 AND c.default_object_id = 0").split(',');
  const sample = (n, status = 'Received') => {
    const values = { HospitalId: hospital, PatientId: patientId, LabTestId: test, OrderNumber: `'T${stamp}${n}'`, AccessionNumber: `'A${stamp}${n}'`, OrderDate: 'GETDATE()', CreatedDate: 'GETDATE()', Status: "'Ordered'", SampleStatus: `'${status}'` };
    for (const c of columns) if (!(c in values)) values[c] = "''";
    sql(`INSERT INTO LabResults (${Object.keys(values).join(',')}) VALUES (${Object.values(values).join(',')})`); return `A${stamp}${n}`;
  };
  const value = s => sql(`SELECT ResultValue + '/' + Status FROM LabResults WHERE AccessionNumber = '${s}'`);
  let device;

  // ── Set-up ──
  await attempt('nurses cannot open the analysers, laboratory staff cannot set them up', async () => { const r = await visit(nurse, '/LabDevices'); if (!/AccessDenied/.test(nurse.url()) && r.status() !== 403) throw new Error('open'); await visit(lab, '/LabDevices'); expect(await lab.locator('form[action*="Save"]').count(), 0); });
  await attempt('an administrator adds a network analyser', async () => {
    await visit(admin, '/LabDevices'); has(await send(admin, 'Save', { Name: 'Simulator ' + stamp, Format: 'HL7', Connection: 'Network', Address: '127.0.0.1', Port: port, SampleField: 'OBR-3' }), 'saved');
    device = admin.url().split('/').pop(); expect(sql(`SELECT HospitalId FROM LabDevices WHERE Id = ${device}`), hospital, 'hospital');
  });
  await attempt('a pathologist links the code; a different unit is refused', async () => { await visit(pathologist, '/LabDevices/Device/' + device); has(await send(pathologist, 'LinkTest', { code: 'SYN' + stamp, testId: test, unit: 'other' }), 'not converted'); has(await send(pathologist, 'LinkTest', { code: 'SYN' + stamp, testId: test, unit: '' }), 'linked'); });
  await attempt('the program listens within a minute', async () => { for (let i = 0; i < 40; i++) { await visit(lab, '/LabDevices'); if (/Listening/.test(await lab.locator('tr', { hasText: 'Simulator ' + stamp }).innerText())) return; await wait(1500); } throw new Error('not listening'); });

  // ── Messages ──
  const s1 = sample(1), s2 = sample(2), s3 = sample(3, 'Collected');
  await attempt('a good message is acknowledged and entered, not completed', async () => { has(await mllp(hl7('C1', s1, patientNumber)), 'MSA|AA|C1'); expect(value(s1), '5.4/In Progress'); });
  await attempt('the same message again is acknowledged and not entered twice', async () => { has(await mllp(hl7('C1', s1, patientNumber)), 'MSA|AA|C1'); expect(sql(`SELECT CAST(COUNT(*) AS varchar) + '/' + CAST(MAX(Repeats) AS varchar) FROM LabDeviceMessages WHERE LabDeviceId = ${device}`), '1/1'); });
  await attempt('the number of another patient stops the result', async () => { has(await mllp(hl7('C2', s2, 'SOMEBODY-ELSE')), 'MSA|AA|C2'); expect(value(s2), '/Ordered'); });
  await attempt('an unknown code and a wrong unit are refused', async () => { await mllp(hl7('C3', s2, patientNumber, { code: 'NOPE' })); await mllp(hl7('C4', s2, patientNumber, { unit: 'mg' })); expect(value(s2), '/Ordered'); });
  await attempt('an unreadable message is answered with an error', async () => { has(await mllp('MSH|^~\\&|X||||||ADT^A01|C5|P|2.5\r'), 'MSA|AE|C5'); });
  await attempt('a connection cut half-way stores nothing; the repeat works', async () => { const before = sql('SELECT COUNT(*) FROM LabDeviceMessages'); await talk('\x0b' + hl7('C6', s2, patientNumber).slice(0, 60), 800); expect(sql('SELECT COUNT(*) FROM LabDeviceMessages'), before); has(await mllp(hl7('C6', s2, patientNumber)), 'MSA|AA|C6'); expect(value(s2), '5.4/In Progress'); });
  await attempt('two messages in one connection are both answered', async () => { const s = [sample(5), sample(6)]; const both = await new Promise(done => { let got = ''; const c = net.connect(port, 'localhost', () => c.write(s.map((x, i) => '\x0b' + hl7('D' + i, x, patientNumber) + '\x1c\r').join(''))); c.on('data', d => { got += d; if (got.split('MSA|AA').length === 3) { c.destroy(); done(got); } }); setTimeout(() => { c.destroy(); done(got); }, 8000); }); has(both, 'MSA|AA|D0'); has(both, 'MSA|AA|D1'); s.forEach(x => expect(value(x), '5.4/In Progress')); });
  await attempt('a sample that has not arrived waits; "Try again" enters it later', async () => {
    await mllp(hl7('C7', s3, patientNumber)); const id = sql(`SELECT Id FROM LabDeviceMessages WHERE ControlId = 'C7' AND LabDeviceId = ${device}`);
    await visit(lab, '/LabDevices/Message/' + id); has(await lab.locator('main').innerText(), 'not received'); sql(`UPDATE LabResults SET SampleStatus = 'Received' WHERE AccessionNumber = '${s3}'`);
    has(await send(lab, 'Retry', {}), 'All results were entered'); expect(value(s3), '5.4/In Progress');
  });
  await attempt('refused messages are listed and dismissed with a reason', async () => { await visit(lab, '/LabDevices/Messages?deviceId=' + device); expect(await lab.locator('tbody tr').count(), 4); await lab.locator('tbody a').first().click(); await lab.waitForLoadState(); has(await send(lab, 'Dismiss', { reason: 'Synthetic test' }), 'dismissed'); });
  await attempt('a file sent by hand works too', async () => { const s = sample(8); await visit(lab, '/LabDevices'); await lab.selectOption('#ud', device); await lab.setInputFiles('#uf', { name: 'x.hl7', mimeType: 'text/plain', buffer: Buffer.from(hl7('U1', s, patientNumber)) }); has(await send(lab, 'Upload', {}), 'All results were entered'); expect(value(s), '5.4/In Progress'); });
  await attempt('switched off, the port closes', async () => { await visit(admin, '/LabDevices/Device/' + device); has(await send(admin, 'Save', { IsActive: false }), 'saved'); for (let i = 0; i < 25; i++) { if (await talk('\x0b', 300) === '' && await new Promise(r => { const c = net.connect(port, 'localhost', () => { c.destroy(); r(false); }); c.on('error', () => r(true)); })) return; await wait(1000); } throw new Error('still open'); });

  // ── Image archive ──
  const pictures = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==', 'base64');
  let owner = patientNumber, seen = []; const tag = (t, v) => ({ [t]: { vr: 'LO', Value: [v] } });
  const pacs = http.createServer((q, r) => {
    seen.push([q.url, q.headers.authorization]);
    if (q.headers.authorization !== 'Basic ' + Buffer.from('synthetic:pacs-' + stamp).toString('base64')) { r.writeHead(401); return r.end(); }
    if (/rendered/.test(q.url)) { r.writeHead(200, { 'Content-Type': 'image/png' }); return r.end(pictures); }
    const body = /instances/.test(q.url) ? [tag('00080018', '1.2.3.4.5')] : /series/.test(q.url) ? [{ ...tag('0020000E', '1.2.3.4'), ...tag('00080060', 'CT'), ...tag('0008103E', 'Synthetic series'), ...tag('00201209', 3) }] : [{ ...tag('0020000D', '1.2.3.' + stamp), ...tag('00100020', owner) }];
    r.writeHead(200, { 'Content-Type': 'application/dicom+json' }); r.end(JSON.stringify(body));
  }).listen(pacsPort, '127.0.0.1');
  const saved = JSON.parse(sql("SELECT [Key], [Value] FROM Settings WHERE [Key] LIKE 'Pacs:%' FOR JSON PATH").replace(/\r?\n/g, ''));
  try {
    const setup = { enabled: true, address: `http://127.0.0.1:${pacsPort}/dicom-web`, viewer: '', signIn: 'Basic', username: 'synthetic', password: 'pacs-' + stamp };
    await attempt('the PACS is connected; the password is stored encrypted and not shown', async () => { await visit(admin, '/Integrations/Pacs'); has(await send(admin, 'SavePacs', setup), 'saved'); has(sql("SELECT [Value] FROM Settings WHERE [Key] = 'Pacs:Password'"), 'enc:v1:'); if ((await admin.content()).includes('pacs-' + stamp)) throw new Error('shown'); has(await send(admin, 'TestPacs', {}), 'The PACS answered'); });
    const result = sql(`SELECT TOP 1 Id FROM RadiologyResults r WHERE HospitalId = ${hospital} AND Status <> 'Cancelled' AND NOT EXISTS (SELECT 1 FROM PatientRestrictions x WHERE x.PatientId = r.PatientId AND x.IsActive = 1) ORDER BY Id DESC`);
    owner = 'SOMEBODY-ELSE';
    await attempt('images of another patient are not linked', async () => { await visit(radiologist, '/Imaging/Study/' + result); has(await send(radiologist, 'Link', { studyUid: '' }), 'different patient number'); has(await send(radiologist, 'Link', { studyUid: '1.2.3.' + stamp }), 'different patient number'); });
    owner = sql(`SELECT p.PatientId FROM Patients p JOIN RadiologyResults r ON r.PatientId = p.Id WHERE r.Id = ${result}`);
    await attempt('the study is found, series and preview are shown', async () => { has(await send(radiologist, 'Link', { studyUid: '' }), 'Images linked'); await radiologist.locator('figure', { hasText: 'Synthetic series' }).waitFor(); expect(await radiologist.locator('figure img').evaluate(async i => { i.loading = 'eager'; await i.decode(); return i.naturalWidth; }), 1); });
    await attempt('a preview needs a sign-in and a valid number', async () => { const r = await fetch(`${base}/Imaging/Preview/${result}?series=1.2.3.4`, { redirect: 'manual' }); if (r.status === 200) throw new Error('open'); expect((await radiologist.request.get(`${base}/Imaging/Preview/${result}?series=../x`)).status(), 404); });
    await attempt('a silent PACS gives a clear message, not an error page', async () => { pacs.close(); pacs.closeAllConnections(); await visit(radiologist, '/Imaging/Study/' + result); await radiologist.locator('[data-load]', { hasText: 'did not answer' }).waitFor({ timeout: 15000 }); });
    await attempt('a new address forgets the saved password', async () => { await visit(admin, '/Integrations/Pacs'); await send(admin, 'SavePacs', { ...setup, address: 'https://other.example/dicom-web', password: '' }); expect(sql("SELECT LEN([Value]) FROM Settings WHERE [Key] = 'Pacs:Password'"), 0); });
  } finally { pacs.close(); for (const s of saved) sql(`UPDATE Settings SET [Value] = '${(s.Value || '').replace(/'/g, "''")}' WHERE [Key] = '${s.Key}'`); }
  const problems = people.flatMap(p => p.problems).filter(p => !/status of (403|404)/.test(p));
  check('no script or server errors', problems.length === 0, problems.join(' ; '));
  await browser.close(); finish('diagnostics');
})();
