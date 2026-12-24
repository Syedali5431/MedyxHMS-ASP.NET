// The FHIR interface over HTTP: giving access, sign-in of programs, rights, hospital boundary, limits, audit. Runs after clinical.js.
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, attempt, check, finish, visit, send, has, sql, message } = require('./common');
const { patientId } = JSON.parse(fs.readFileSync(path.join(resultsDir, 'journey.json')));
const stamp = Date.now().toString().slice(-6);
const expect = (got, wanted, what = '') => { if (got !== wanted) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const token = (id, secret, extra = {}) => fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'client_credentials', client_id: id, client_secret: secret, ...extra }) });
const get = async (url, bearer, headers = {}) => { const r = await fetch(url.startsWith('http') ? url : base + '/fhir/' + url, { headers: { ...(bearer ? { Authorization: 'Bearer ' + bearer } : {}), ...headers } }); const text = await r.text(); let json = null; try { json = JSON.parse(text); } catch { } return { status: r.status, headers: r.headers, json, text }; };
(async () => {
  const browser = await open();
  const admin = await signIn(browser, 'admin'), nurse = await signIn(browser, 'nurse');
  const all = ['Patient', 'Practitioner', 'Organization', 'Encounter', 'Appointment', 'Observation', 'Condition', 'AllergyIntolerance', 'MedicationRequest', 'MedicationAdministration', 'DiagnosticReport', 'ServiceRequest', 'Procedure', 'DocumentReference'];
  const add = async (name, resources) => {
    await visit(admin, '/Integrations/Fhir');
    const form = admin.locator('form[action*="AddFhirClient"]');
    await form.locator('[name=name]').fill(name + ' ' + stamp); await form.locator('[name=purpose]').fill('Automated test');
    for (const r of resources) await form.locator('#r-' + r).check();
    await Promise.all([admin.waitForNavigation(), form.locator('button[type=submit]').click()]);
    const codes = await admin.locator('main code').allTextContents(); return { id: codes[0], secret: codes[1] };
  };
  const home = sql(`SELECT TOP 1 HospitalId FROM IPDAdmissions WHERE PatientId = ${patientId} ORDER BY Id DESC`);
  const other = sql(`SELECT TOP 1 h.Id FROM Hospitals h WHERE h.IsActive = 1 AND h.Id <> ${home} AND ${['Appointments', 'OPDVisits', 'IPDAdmissions', 'EmergencyVisits', 'LabResults', 'RadiologyResults', 'Bills', 'ClinicalOrders'].map(t => `NOT EXISTS (SELECT 1 FROM ${t} x WHERE x.HospitalId = h.Id AND x.PatientId = ${patientId})`).join(' AND ')}`);
  let full, few, away, t, tFew, tAway;

  // ── Access ──
  await attempt('a nurse cannot open the connections page', async () => { const r = await visit(nurse, '/Integrations/Fhir'); return /AccessDenied/.test(nurse.url()) || r.status() === 403; });
  await attempt('an administrator gives access and sees the secret once', async () => { full = await add('Full client', all); expect(full.secret.length, 64); const text = await (await visit(admin, '/Integrations/Fhir')).text(); return !text.includes(full.secret) && text.includes(full.id); });
  await attempt('the secret is stored as a fingerprint only', async () => { const h = sql(`SELECT SecretHash FROM FhirClients WHERE ClientId = '${full.id}'`); return h.length === 64 && h.toLowerCase() !== full.secret.toLowerCase(); });
  few = await add('Small client', ['Observation']); away = await add('Other hospital', all);
  await attempt('an administrator cannot give access to a hospital they do not work in', async () => { await visit(admin, '/Integrations/Fhir'); if (await admin.locator(`#fh option[value="${other}"]`).count()) throw new Error('offered'); await admin.locator('#fh option').first().evaluate((o, v) => o.value = v, other); has(await send(admin, 'AddFhirClient', { name: 'x', purpose: 'x', resources: true }), 'Choose a hospital you work in'); });
  // The page offers the administrator's own hospital only, so the client of another hospital is moved there by hand.
  sql(`UPDATE FhirClients SET HospitalId = ${other} WHERE ClientId = '${away.id}'`);
  await attempt('access without any kind of data is refused', async () => { await visit(admin, '/Integrations/Fhir'); has(await send(admin, 'AddFhirClient', { name: 'x', purpose: 'x' }), 'Choose at least one'); });
  await attempt('right credentials give a token for 15 minutes', async () => { const r = await token(full.id, full.secret), j = await r.json(); expect(r.status, 200); expect(j.expires_in, 900); has(j.scope, 'system/Patient.read'); t = j.access_token; tFew = (await (await token(few.id, few.secret)).json()).access_token; tAway = (await (await token(away.id, away.secret)).json()).access_token; });
  await attempt('credentials in the Authorization header work too', async () => { const r = await fetch(base + '/fhir/token', { method: 'POST', headers: { Authorization: 'Basic ' + Buffer.from(full.id + ':' + full.secret).toString('base64') }, body: new URLSearchParams({ grant_type: 'client_credentials' }) }); expect(r.status, 200); });
  await attempt('wrong credentials and other grants are refused', async () => { expect((await token(full.id, 'wrong')).status, 401); expect((await token('nobody', full.secret)).status, 401); expect((await token(full.id, full.secret, { grant_type: 'password' })).status, 400); });
  await attempt('no token, a wrong token or the website sign-in do not open the interface', async () => {
    expect((await get('Patient/' + patientId)).status, 401); expect((await get('Patient/' + patientId, 'abc')).status, 401); expect((await get('Patient/' + patientId, full.secret)).status, 401);
    const s = await admin.evaluate(async u => { const r = await fetch(u); return [r.status, (await r.json()).resourceType]; }, '/fhir/Patient/' + patientId); expect(s.join(), '401,OperationOutcome');
  });

  // ── Reading ──
  await attempt('the capability statement is public and lists what exists', async () => { const r = await get('metadata'); expect(r.status, 200); expect(r.json.fhirVersion, '4.0.1'); expect(r.json.rest[0].resource.map(x => x.type).join(), all.join()); });
  await attempt('the patient is read, with a fingerprint that saves a second transfer', async () => { const r = await get('Patient/' + patientId, t); expect(r.status, 200); has(r.headers.get('content-type'), 'application/fhir+json'); expect(r.headers.get('cache-control'), 'no-store'); expect((await get('Patient/' + patientId, t, { 'If-None-Match': r.headers.get('etag') })).status, 304); });
  await attempt('every offered type answers a search', async () => { for (const type of all) { const r = await get(type + '?' + (type === 'Patient' ? '_id' : ['Practitioner', 'Organization'].includes(type) ? '_count' : 'patient') + '=' + patientId, t); expect(r.status, 200, type); expect(r.json.resourceType, 'Bundle', type); } });
  await attempt('the journey of the patient is there', async () => { for (const type of ['Encounter', 'Observation', 'MedicationRequest', 'MedicationAdministration', 'ServiceRequest']) if (!((await get(`${type}?patient=${patientId}`, t)).json.total > 0)) throw new Error(type + ' is empty'); });
  await attempt('the links lead through all pages', async () => { let url = `Observation?patient=${patientId}&_count=2`, n = 0, total; const ids = new Set(); while (url && n++ < 60) { const r = await get(url, t); expect(r.status, 200); total = r.json.total; r.json.entry?.forEach(e => ids.add(e.fullUrl)); url = r.json.link.find(l => l.relation === 'next')?.url; } expect(ids.size, total); });

  // ── Refusals ──
  await attempt('a client reads only the types it was given', async () => { expect((await get('Patient/' + patientId, tFew)).status, 403); expect((await get(`Observation?patient=${patientId}`, tFew)).status, 200); });
  await attempt('a client of another hospital does not find the patient', async () => { expect((await get('Patient/' + patientId, tAway)).status, 404); for (const type of all.slice(3)) expect((await get(`${type}?patient=${patientId}`, tAway)).json.total, 0, type); });
  await attempt('a confidential chart is closed', async () => {
    sql(`INSERT INTO PatientRestrictions (PatientId, Reason, IsActive, SetBy, SetAt, RemovedBy) VALUES (${patientId}, 'FHIR test ${stamp}', 1, 'Test', GETDATE(), '')`);
    try { expect((await get('Patient/' + patientId, t)).status, 404); expect((await get(`Observation?patient=${patientId}`, t)).json.total, 0); }
    finally { sql(`DELETE FROM PatientRestrictions WHERE PatientId = ${patientId} AND Reason = 'FHIR test ${stamp}'`); }
    expect((await get('Patient/' + patientId, t)).status, 200);
  });
  await attempt('unknown types, ids and parameters are refused as OperationOutcome', async () => {
    for (const [url, status] of [['Claim', 404], ['Patient/abc', 404], ['Patient/0', 404], ["Patient/1'--", 404], ['Observation', 400], [`Observation?patient=${patientId}&bad=1`, 400], ['Patient', 400], ['Patient?birthdate=x', 400], ['Patient?name=ab&_format=xml', 406]]) { const r = await get(url, t); expect(r.status, status, url); expect(r.json?.resourceType, 'OperationOutcome', url); if (/ at |Exception|SELECT/.test(r.text)) throw new Error('internal details: ' + r.text); }
  });
  await attempt('nothing can be changed', async () => { for (const method of ['POST', 'PUT', 'PATCH', 'DELETE']) { const r = await fetch(`${base}/fhir/Patient/${patientId}`, { method, headers: { Authorization: 'Bearer ' + t, 'Content-Type': 'application/fhir+json' }, body: method === 'DELETE' ? undefined : '{}' }); expect(r.status, 405, method); } });
  await attempt('twenty requests at once give the same answer', async () => { const r = await Promise.all(Array.from({ length: 20 }, () => get(`Observation?patient=${patientId}`, tFew))); expect(new Set(r.map(x => x.status + x.text)).size, 1); expect(r[0].status, 200); });

  // ── Audit, limit, end ──
  await attempt('reads, searches and refusals are in the audit log', async () => { for (const a of ['FHIR_READ', 'FHIR_SEARCH', 'FHIR_TOKEN', 'FHIR_REFUSED']) if (sql(`SELECT COUNT(*) FROM AuditLogs WHERE Action = '${a}' AND Timestamp > DATEADD(minute, -10, GETUTCDATE())`) === '0') throw new Error(a); has(sql(`SELECT TOP 1 NewValues FROM AuditLogs WHERE Action = 'FHIR_READ' AND NewValues LIKE '%${full.id}%' ORDER BY Id DESC`), 'patient ' + patientId); });
  await attempt('a client is slowed down after too many requests', async () => { let hit = false; for (let i = 0; i < 16 && !hit; i++) hit = (await Promise.all(Array.from({ length: 25 }, () => get('Claim', tFew)))).some(r => r.status === 429); return hit; });
  sql(`UPDATE FhirClients SET HospitalId = ${home} WHERE ClientId = '${away.id}'`);
  await attempt('switching a client off ends its open tokens at once', async () => {
    for (const c of [full, few, away]) { await visit(admin, '/Integrations/Fhir'); const row = admin.locator('tr', { hasText: c.id }); await Promise.all([admin.waitForNavigation(), row.locator('button').click()]); has(await message(admin), 'switched off'); }
    expect((await get('Patient/' + patientId, t)).status, 401); expect((await token(full.id, full.secret)).status, 401);
  });
  const problems = [admin, nurse].flatMap(p => p.problems).filter(p => !/status of (401|403)/.test(p));
  check('no script or server errors', problems.length === 0, problems.join(' ; '));
  await browser.close(); finish('fhir');
})();
