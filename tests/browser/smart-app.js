// Sign-in of a doctor or nurse from another app (SMART App Launch) with a simulated app: registration, both ways in, the token, one patient only, refusals, end. Runs after clinical.js.
const http = require('http'), crypto = require('crypto'), fs = require('fs'), path = require('path');
const { base, resultsDir, open, signIn, attempt, check, finish, visit, send, has, sql, message, password } = require('./common');
const { patientId } = JSON.parse(fs.readFileSync(path.join(resultsDir, 'journey.json')));
const stamp = Date.now().toString().slice(-6), expect = (got, wanted, what = '') => { if (got !== wanted) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const b64 = b => b.toString('base64url'), word = () => b64(crypto.randomBytes(48)), sha = t => b64(crypto.createHash('sha256').update(t).digest());
const server = http.createServer((q, a) => { a.setHeader('Content-Type', 'text/html'); a.end('<!doctype html><title>Simulated app</title><h1>Simulated app</h1>'); });
(async () => {
  await new Promise(r => server.listen(0, '127.0.0.1', r));
  const app = `http://127.0.0.1:${server.address().port}`, back = app + '/callback';
  const browser = await open();
  const [admin, nurse, doctor] = await Promise.all(['admin', 'nurse', 'doctor'].map(r => signIn(browser, r)));
  const add = async (name, kind, rights, more = {}) => {
    await visit(admin, '/Integrations/Fhir'); const f = admin.locator('form[action*="AddFhirClient"]');
    await f.locator('[name=name]').fill(name + ' ' + stamp); await f.locator('[name=purpose]').fill('Automated test'); await f.locator('#k-' + kind).check();
    await f.locator('[name=redirectUris]').fill(more.back ?? back); await f.locator('[name=launchUrl]').fill(more.launch ?? '');
    for (const r of rights) await f.locator('#r-' + r).check();
    await Promise.all([admin.waitForNavigation(), f.locator('button[type=submit]').click()]);
    const text = await admin.locator('main').innerText(), codes = await admin.locator('main code').allTextContents();
    return { id: codes[0], secret: /Client secret/.test(text) ? codes[1] : null, text };
  };
  const link = (id, o = {}) => { const verifier = word(), state = word(), p = { response_type: 'code', client_id: id, redirect_uri: back, scope: 'launch/patient patient/*.rs', state, aud: base + '/fhir', code_challenge: sha(verifier), code_challenge_method: 'S256', ...o }; for (const k in p) if (p[k] === null) delete p[k]; return { verifier, state, url: '/ConnectedApps/Authorize?' + new URLSearchParams(p) }; };
  const returned = async page => { await page.waitForURL(u => u.href.startsWith(app), { timeout: 15000 }); return Object.fromEntries(new URL(page.url()).searchParams); };
  const allow = async (page, q, patient = patientId) => { await visit(page, q.url + (patient ? '&patientId=' + patient : '')); await page.locator('button[name=allow][value=true]').click(); const r = await returned(page); expect(r.state, q.state, 'state'); return r.code; };
  const token = (id, secret, code, verifier, o = {}) => fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'authorization_code', client_id: id, code, redirect_uri: back, code_verifier: verifier, ...(secret ? { client_secret: secret } : {}), ...o }) });
  const get = async (url, t, headers = {}) => { const r = await fetch(base + '/fhir/' + url, { headers: { Authorization: 'Bearer ' + t, ...headers } }); return { status: r.status, headers: r.headers, json: await r.json().catch(() => null) }; };
  const home = sql(`SELECT TOP 1 HospitalId FROM IPDAdmissions WHERE PatientId = ${patientId} ORDER BY Id DESC`);
  const second = sql(`SELECT TOP 1 a.PatientId FROM Appointments a WHERE a.HospitalId = ${home} AND a.PatientId <> ${patientId} AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = a.PatientId AND r.IsActive = 1)`);
  let one, web, tok, session;

  // ── Registration ──
  await attempt('an app without a return address or with an unsafe one is refused', async () => { for (const bad of ['', 'http://app.example/x', 'https://a.example/x#y']) { await add('Bad', 'server', ['Patient'], { back: bad }); has(await message(admin), 'return addresses'); } });
  await attempt('an app on a server gets a secret, an app in a browser none', async () => { one = await add('Server app', 'server', ['Patient', 'Observation', 'Encounter', 'AllergyIntolerance'], { launch: app + '/launch' }); web = await add('Browser app', 'browser', ['Observation']); expect(one.secret.length, 64); expect(web.secret, null); has(web.text, 'gets no secret'); });
  await attempt('the list shows that people sign in', async () => { await visit(admin, '/Integrations/Fhir'); has(await admin.locator('tr', { hasText: one.id }).innerText(), 'People sign in'); has(await admin.locator('tr', { hasText: web.id }).innerText(), 'without a secret'); });
  await attempt('the description names the addresses and is open to every site', async () => { const r = await fetch(base + '/fhir/.well-known/smart-configuration', { headers: { Origin: 'https://any.example' } }), j = await r.json(); expect(j.authorization_endpoint, base + '/ConnectedApps/Authorize'); expect(j.token_endpoint, base + '/fhir/token'); expect(j.code_challenge_methods_supported.join(), 'S256'); expect(r.headers.get('access-control-allow-origin'), '*'); has(JSON.stringify((await (await fetch(base + '/fhir/metadata')).json()).rest[0].security), 'SMART-on-FHIR'); });

  // ── Way 1: the app is opened first ──
  await attempt('a person who is not signed in signs in first and then sees the question of the app', async () => {
    const c = await browser.newContext(), p = await c.newPage(), q = link(one.id); await p.goto(base + q.url); has(p.url(), '/Account/Login');
    await p.fill('#emailInput', 'nurse.uat@hospital.com'); await p.fill('#passwordInput', password); await p.click('#checkRolesBtn');
    for (let i = 0; i < 40 && !/\/ConnectedApps/.test(new URL(p.url()).pathname); i++) { if (await p.locator('#hospitalStep').isVisible().catch(() => false)) { await p.locator('#hospitalStep input[type=radio]').first().check(); await p.locator('#hospitalStep button:visible').last().click(); } await p.waitForTimeout(400); }
    has(new URL(p.url()).pathname, '/ConnectedApps/Authorize'); has(await p.locator('main').innerText(), 'Which patient?'); await c.close();
  });
  await attempt('the nurse finds the patient, sees what is asked for and allows it', async () => {
    const q = link(one.id), last = sql(`SELECT LastName FROM Patients WHERE Id = ${patientId}`); await visit(nurse, q.url);
    await nurse.locator('#q').fill(last); await Promise.all([nurse.waitForNavigation(), nurse.locator('button', { hasText: 'Find' }).click()]);
    await Promise.all([nurse.waitForNavigation(), nurse.locator(`form:has(input[name=patientId][value="${patientId}"]) button`).click()]);
    const text = await nurse.locator('main').innerText(); for (const t of [last, 'Vital signs', 'Allergies', 'cannot change anything']) has(text, t); if (/Ordered medicines|Medicare/.test(text)) throw new Error('names more than the app may read');
    await nurse.locator('button[name=allow][value=true]').click(); const r = await returned(nurse); expect(r.state, q.state);
    const a = await token(one.id, one.secret, r.code, q.verifier), j = await a.json(); expect(a.status, 200); expect(a.headers.get('cache-control'), 'no-store'); expect(j.patient, String(patientId)); if (!(j.expires_in > 3500 && j.expires_in <= 3600)) throw new Error('life ' + j.expires_in); if (j.refresh_token) throw new Error('refresh token'); tok = j.access_token; has(j.scope, 'patient/Observation.rs');
  });
  await attempt('the token reads this patient', async () => { expect((await get('Patient/' + patientId, tok)).status, 200); const o = await get('Observation?patient=' + patientId, tok); expect(o.status, 200); if (!(o.json.total > 0)) throw new Error('empty'); });
  await attempt('no other patient can be read or found', async () => { expect((await get('Patient/' + second, tok)).status, 404); for (const t of ['Observation', 'Encounter', 'AllergyIntolerance']) expect((await get(`${t}?patient=${second}`, tok)).json.total, 0, t); const all = await get('Patient?birthdate=ge1900-01-01&_count=100', tok); expect(all.json.total, 1); });
  await attempt('kinds of data the app has no right for are closed', async () => { for (const t of ['MedicationRequest', 'Condition', 'DocumentReference']) expect((await get(`${t}?patient=${patientId}`, tok)).status, 403, t); });
  await attempt('nothing can be written', async () => { const r = await fetch(base + '/fhir/Patient/' + patientId, { method: 'PUT', headers: { Authorization: 'Bearer ' + tok, 'Content-Type': 'application/fhir+json' }, body: '{}' }); expect(r.status, 405); });
  await attempt('the token does not open the website or the mobile interface', async () => { for (const u of ['/ClinicalChart/Chart/' + patientId, '/api/mobile/v1/me']) { const r = await fetch(base + u, { headers: { Authorization: 'Bearer ' + tok }, redirect: 'manual' }); if (r.status === 200) throw new Error(u + ' opened'); } });
  await attempt('a chart that becomes confidential closes at once', async () => {
    sql(`INSERT INTO PatientRestrictions (PatientId, Reason, IsActive, SetBy, SetAt, RemovedBy) VALUES (${patientId}, 'SMART test ${stamp}', 1, 'Test', GETDATE(), '')`);
    try { expect((await get('Patient/' + patientId, tok)).status, 404); expect((await get('Observation?patient=' + patientId, tok)).json.total, 0); const q = link(one.id); await visit(nurse, q.url + '&patientId=' + patientId); if (await nurse.locator('button[name=allow]').count()) throw new Error('can be allowed'); }
    finally { sql(`DELETE FROM PatientRestrictions WHERE Reason = 'SMART test ${stamp}'`); }
  });

  // ── Way 2: from the chart ──
  await attempt('a doctor opens the app from the chart: the patient is fixed', async () => {
    await visit(doctor, '/ClinicalChart/Chart/' + patientId); await Promise.all([doctor.waitForNavigation(), doctor.locator('a', { hasText: 'Connected apps' }).first().click()]);
    const [tab] = await Promise.all([doctor.context().waitForEvent('page'), doctor.locator('a', { hasText: 'Server app ' + stamp }).click()]); await tab.waitForURL(u => u.href.startsWith(app));
    const got = Object.fromEntries(new URL(tab.url()).searchParams); expect(got.iss, base + '/fhir'); if (got.launch.includes(String(patientId)) && got.launch.length < 40) throw new Error('launch is readable');
    const q = link(one.id, { launch: got.launch, scope: 'launch patient/Patient.read' }); await visit(tab, q.url); if (/Choose another patient/.test(await tab.locator('main').innerText())) throw new Error('patient can be changed');
    await tab.locator('button[name=allow][value=true]').click(); const r = await returned(tab), j = await (await token(one.id, one.secret, r.code, q.verifier)).json(); expect(j.patient, String(patientId)); expect(j.scope, 'launch patient/Patient.read'); expect((await get('Observation?patient=' + patientId, j.access_token)).status, 403); session = j.access_token;
    const n = link(one.id, { launch: got.launch, scope: 'launch patient/Patient.read' }); await visit(nurse, n.url); expect((await returned(nurse)).error, 'invalid_request', 'launch of somebody else'); await tab.close();
  });
  await attempt('the person sees the access and ends it', async () => { await visit(doctor, '/ConnectedApps'); has(await doctor.locator('main').innerText(), 'Server app ' + stamp); has(await send(doctor, 'ConnectedApps/End', {}), 'no longer read'); expect((await get('Patient/' + patientId, session)).status, 401); });
  await attempt('nobody ends the access of somebody else', async () => { const id = sql(`SELECT TOP 1 s.Id FROM FhirAppSessions s JOIN FhirClients c ON c.Id = s.FhirClientId WHERE c.ClientId = '${one.id}' AND s.EndedAt IS NULL ORDER BY s.Id`); const s = await doctor.evaluate(async id => { const t = document.querySelector('[name=__RequestVerificationToken]')?.value; const r = await fetch('/ConnectedApps/End', { method: 'POST', body: new URLSearchParams({ id, __RequestVerificationToken: t || '' }) }); return r.status; }, id); if (s >= 500) throw new Error(s); expect((await get('Patient/' + patientId, tok)).status, 200); });

  // ── App in a browser ──
  await attempt('an app in a browser works without a secret, called from its own page', async () => {
    const q = link(web.id), code = await allow(nurse, q);
    const r = await nurse.evaluate(async ([base, id, code, back, verifier, patient]) => { const t = await (await fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'authorization_code', client_id: id, code, redirect_uri: back, code_verifier: verifier }) })).json(); const o = await fetch(`${base}/fhir/Observation?patient=${patient}`, { headers: { Authorization: 'Bearer ' + t.access_token } }); return [o.status, (await o.json()).total > 0]; }, [base, web.id, code, back, q.verifier, patientId]); expect(r.join(), '200,true');
  });
  await attempt('other sites are not let in by the browser', async () => { for (const [origin, wanted] of [['https://evil.example', null], [app, app]]) { const r = await fetch(base + '/fhir/Observation', { method: 'OPTIONS', headers: { Origin: origin, 'Access-Control-Request-Method': 'GET', 'Access-Control-Request-Headers': 'authorization' } }); expect(r.headers.get('access-control-allow-origin'), wanted, origin); if (r.headers.get('access-control-allow-credentials')) throw new Error('credentials allowed'); } });

  // ── Refusals ──
  await attempt('an unknown app or return address gets nobody sent anywhere', async () => { for (const q of [link('medyx-unknown'), link(one.id, { redirect_uri: back + '/x' }), link(one.id, { redirect_uri: 'https://evil.example/' })]) { const r = await visit(nurse, q.url); expect(r.status(), 400); has(nurse.url(), base); has(await nurse.locator('main').innerText(), 'was not opened'); } });
  await attempt('mistakes go back to the app with the name of the standard', async () => { for (const [o, error] of [[{ response_type: 'token' }, 'unsupported_response_type'], [{ code_challenge: null }, 'invalid_request'], [{ code_challenge_method: 'plain' }, 'invalid_request'], [{ aud: 'https://evil.example/fhir' }, 'invalid_request'], [{ scope: 'user/*.rs openid' }, 'invalid_scope']]) { const q = link(one.id, o); await nurse.goto(base + q.url); const r = await returned(nurse); expect(r.error, error); expect(r.state, q.state); if (r.code) throw new Error('a code was given'); } });
  await attempt('the person can refuse', async () => { const q = link(one.id); await visit(nurse, q.url + '&patientId=' + patientId); await nurse.locator('button[name=allow][value=false]').click(); const r = await returned(nurse); expect(r.error, 'access_denied'); });
  await attempt('a code works once, and the second use ends the token', async () => { const q = link(one.id), code = await allow(nurse, q), t = (await (await token(one.id, one.secret, code, q.verifier)).json()).access_token; expect((await get('Patient/' + patientId, t)).status, 200); const again = await token(one.id, one.secret, code, q.verifier); expect(again.status, 400); expect((await again.json()).error, 'invalid_grant'); expect((await get('Patient/' + patientId, t)).status, 401); });
  await attempt('of ten simultaneous uses of a code at most one gets a token', async () => { const q = link(one.id), code = await allow(nurse, q), all = await Promise.all(Array.from({ length: 10 }, () => token(one.id, one.secret, code, q.verifier))); const ok = all.filter(r => r.status === 200).length; if (ok > 1 || all.some(r => r.status >= 500)) throw new Error(all.map(r => r.status).join()); });
  await attempt('wrong secret word, secret or address: no token', async () => { let q = link(one.id), code = await allow(nurse, q); expect((await token(one.id, 'wrong', code, q.verifier)).status, 401); expect((await token(web.id, null, code, q.verifier)).status, 400); expect((await token(one.id, one.secret, code, word())).status, 400); expect((await token(one.id, one.secret, code, q.verifier)).status, 400); q = link(one.id); code = await allow(nurse, q); expect((await token(one.id, one.secret, code, q.verifier, { redirect_uri: back + '2' })).status, 400); });
  await attempt('an app for people never gets a token without a person', async () => { const r = await fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'client_credentials', client_id: one.id, client_secret: one.secret }) }); expect(r.status, 401); });
  await attempt('a forged form of another site is refused', async () => { const q = link(one.id); const s = await nurse.request.post(base + '/ConnectedApps/Decide', { form: { ...Object.fromEntries(new URL(base + q.url).searchParams), patientId: String(patientId), allow: 'true' }, maxRedirects: 0 }); expect(s.status(), 400); });
  await attempt('people of the office cannot allow an app', async () => { const p = await signIn(browser, 'receptionist'), q = link(one.id); await visit(p, q.url); has(p.url(), 'AccessDenied'); await p.context().close(); });

  // ── Record and end ──
  await attempt('the audit log names the person, the app and the patient', async () => { for (const a of ['FHIR_APP_ALLOWED', 'FHIR_APP_TOKEN', 'FHIR_READ', 'FHIR_APP_ENDED']) if (sql(`SELECT COUNT(*) FROM AuditLogs l JOIN AspNetUsers u ON u.Id = l.UserId WHERE l.Action = '${a}' AND u.Email LIKE '%.uat@hospital.com' AND l.Timestamp > DATEADD(minute, -10, GETUTCDATE())`) === '0') throw new Error(a + ' is missing'); });
  await attempt('the code is stored as a fingerprint only', async () => { expect(sql(`SELECT MIN(LEN(CodeHash)) FROM FhirAppSessions`), '64'); });
  await attempt('switching the app off ends every token at once', async () => { for (const c of [one, web]) { await visit(admin, '/Integrations/Fhir'); await Promise.all([admin.waitForNavigation(), admin.locator('tr', { hasText: c.id }).locator('button').click()]); has(await message(admin), 'switched off'); } expect((await get('Patient/' + patientId, tok)).status, 401); const r = await visit(nurse, link(one.id).url); expect(r.status(), 400); });
  const problems = [admin, nurse, doctor].flatMap(p => p.problems).filter(p => !/status of (400|401|403|404)|favicon/.test(p)); check('no script or server errors', problems.length === 0, problems.join(' ; '));
  await browser.close(); server.close(); finish('smart-app');
})();
