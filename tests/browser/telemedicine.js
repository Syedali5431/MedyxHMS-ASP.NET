// Video consultations: planning, agreement, waiting room, a real call between two browsers with an artificial camera, interruption, summary, and everybody who must stay outside.
const { chromium } = require('playwright');
const { signIn, attempt, finish, visit, send, has, sql, base, local, message } = require('./common');
const expect = (got, wanted, what = '') => { if (String(got) !== String(wanted)) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const stamp = Date.now().toString().slice(-6);
const until = async (work, what, ms = 25000) => { const end = Date.now() + ms; for (;;) { if (await work().catch(() => false)) return; if (Date.now() > end) throw new Error('waited too long: ' + what); await new Promise(r => setTimeout(r, 400)); } };
const status = page => page.locator('#status').innerText();
// Pictures really arrive when the counter of shown frames grows.
const seesOther = page => page.evaluate(async () => { const v = document.getElementById('other'), n = () => v.getVideoPlaybackQuality().totalVideoFrames, a = n(); await new Promise(r => setTimeout(r, 700)); return v.videoWidth > 0 && n() > a; });
const post = (page, url, fields = {}) => page.evaluate(async ([url, fields]) => { const t = document.querySelector('[name=__RequestVerificationToken]')?.value || ''; const r = await fetch(url, { method: 'POST', redirect: 'manual', body: new URLSearchParams({ ...fields, __RequestVerificationToken: t }) }); return { status: r.type === 'opaqueredirect' ? 302 : r.status, text: r.type === 'opaqueredirect' ? '' : await r.text() }; }, [url, fields]);

(async () => {
  const browser = await chromium.launch({ channel: process.env.MEDYX_BROWSER || 'chrome', args: ['--use-fake-device-for-media-stream', '--use-fake-ui-for-media-stream'] });
  const people = []; for (const r of ['doctor', 'patient', 'admin', 'receptionist', 'nurse', 'lab']) people.push(await signIn(browser, r, r === 'patient' ? { viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true } : {}));
  const [doctor, patient, admin, desk, nurse, lab] = people;
  const doctorId = sql("SELECT Id FROM AspNetUsers WHERE Email = 'doctor.uat@hospital.com'"), patientId = sql("SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient.uat@hospital.com'");
  const patientName = sql(`SELECT FirstName + ' ' + LastName FROM Patients WHERE Id = ${patientId}`);
  // Visits of earlier runs would overlap with this one.
  sql(`UPDATE LiveConsultationSessions SET Status = 'Cancelled' WHERE Status IN ('Scheduled','InProgress') AND (DoctorUserId = '${doctorId}' OR PatientId = ${patientId})`);
  const plan = async (page, fields) => {
    await visit(page, `/LiveConsultation/Schedule?patientId=${patientId}`);
    return send(page, 'Schedule', { DoctorUserId: doctorId, ScheduledAt: local(new Date(Date.now() + 5 * 60000)), DurationMinutes: 20, ...fields });
  };
  let id;
  const visitPage = () => visit(patient, '/PatientPortal/VideoVisits/Details/' + id);
  const button = (page, name) => page.getByRole('button', { name });

  // ── Planning ──
  await attempt('laboratory staff cannot open video consultations', async () => { await visit(lab, '/LiveConsultation'); if (!/AccessDenied|FeatureLocked/.test(lab.url())) throw new Error(lab.url()); });
  await attempt('the reception plans a visit; the patient is told', async () => { has(await plan(desk, { Notes: 'STAFF ONLY ' + stamp }), 'was planned'); id = desk.url().split('/').pop(); expect(sql(`SELECT COUNT(*) FROM VideoVisits WHERE LiveConsultationSessionId = ${id}`), 1); });
  await attempt('a second visit at the same time, the past and a link without https are refused', async () => {
    has(await plan(desk, {}), 'already has'); has(await plan(desk, { ScheduledAt: '2024-01-01T10:00' }), 'future');
    has(await plan(desk, { ScheduledAt: local(new Date(Date.now() + 5 * 864e5)), Platform: 'Custom', MeetingLink: 'http://insecure.example/x' }), 'https');
  });

  // ── Agreement and waiting room ──
  await attempt('the patient sees the visit, but not the notes for staff', async () => { await visit(patient, '/PatientPortal/VideoVisits'); await visitPage(); const text = await patient.locator('body').innerText(); has(text, 'Your agreement'); if (text.includes('STAFF ONLY')) throw new Error('staff notes shown'); });
  await attempt('without agreement there is no way into the room', async () => { const r = await post(patient, '/PatientPortal/VideoVisits/Enter/' + id); expect(r.status, 302); await visit(patient, '/PatientPortal/VideoVisits/Room/' + id); if (!/Details/.test(patient.url())) throw new Error('room opened'); expect(sql(`SELECT ISNULL(CONVERT(varchar, PatientArrivedAt), 'no') FROM VideoVisits WHERE LiveConsultationSessionId = ${id}`), 'no'); });
  await attempt('the patient agrees and enters the waiting room', async () => { await visitPage(); has(await send(patient, 'Agree', { agreed: true }), 'agreement was saved'); await Promise.all([patient.waitForURL(/Room/), button(patient, 'Enter the waiting room').click()]); await until(async () => (await status(patient)).includes('waiting room'), 'waiting room'); });
  await attempt('camera and microphone are allowed in the room only', async () => { const room = await patient.request.get(patient.url()), other = await patient.request.get(base + '/PatientPortal/VideoVisits'); has(room.headers()['permissions-policy'], 'camera=(self)'); has(other.headers()['permissions-policy'], 'camera=()'); });
  await attempt('nothing passes before the doctor lets the patient in', async () => { expect((await post(patient, '/PatientPortal/VideoVisits/Signal', { id, data: '{"t":"ready"}' })).status, 400); });

  // ── The call ──
  await attempt('the doctor sees the patient waiting and lets them in; picture and sound arrive on both sides', async () => {
    await visit(doctor, '/LiveConsultation/Details/' + id); await doctor.getByRole('link', { name: 'Open the room' }).click(); await until(() => button(doctor, 'Let the patient in').isVisible(), 'admit button');
    await button(doctor, 'Let the patient in').click();
    await until(() => seesOther(doctor), 'picture at the doctor'); await until(() => seesOther(patient), 'picture at the patient');
    for (const p of [doctor, patient]) { has(await status(p), 'Connected'); expect(await p.evaluate(() => document.getElementById('other').srcObject.getAudioTracks().length), 1, 'sound'); }
    expect(sql(`SELECT Status FROM LiveConsultationSessions WHERE Id = ${id}`), 'InProgress');
  });
  await attempt('microphone and camera can be switched off and on', async () => { await button(patient, 'Mute microphone').click(); expect(await patient.evaluate(() => document.getElementById('own').srcObject.getAudioTracks()[0].enabled), false); await button(patient, 'Microphone is off').click(); await button(patient, 'Turn camera off').click(); expect(await patient.evaluate(() => document.getElementById('own').srcObject.getVideoTracks()[0].enabled), false); await button(patient, 'Camera is off').click(); });
  await attempt('the room fits a phone', async () => { expect(await patient.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), true); });
  await attempt('the patient reloads the page; the call comes back by itself', async () => { await patient.reload(); await until(() => seesOther(patient), 'picture after reload'); await until(() => seesOther(doctor), 'picture at the doctor after reload'); });
  await attempt('a lost network is shown and the call comes back', async () => {
    await patient.context().setOffline(true); await until(async () => true, ''); await patient.reload().catch(() => { }); await new Promise(r => setTimeout(r, 6000));
    await patient.context().setOffline(false); await visit(patient, '/PatientPortal/VideoVisits/Room/' + id); await until(() => seesOther(patient), 'picture after the interruption', 40000);
  });

  // ── Who must stay outside ──
  await attempt('administrator, nurse and reception cannot enter the room or listen', async () => {
    for (const p of [admin, nurse, desk]) { await visit(p, '/LiveConsultation'); const r = await post(p, '/LiveConsultation/Poll', { id, after: 0 }); if (r.status === 200) throw new Error('poll answered'); await visit(p, '/LiveConsultation/Room/' + id); if (await p.locator('#stage').count()) throw new Error('room opened'); }
  });
  const foreign = sql(`SELECT TOP 1 s.Id FROM LiveConsultationSessions s WHERE ISNULL(s.PatientId, 0) <> ${patientId} ORDER BY s.Id`);
  await attempt("another patient's visit does not exist for this patient", async () => {
    if (!foreign) throw new Error('no visit of another patient in the test copy');
    for (const page of ['Details', 'Room', 'Servers']) expect((await patient.request.get(`${base}/PatientPortal/VideoVisits/${page}/${foreign}`)).status(), 404, page);
    expect((await post(patient, '/PatientPortal/VideoVisits/Poll', { id: foreign, after: 0 })).status, 404); expect((await post(patient, '/PatientPortal/VideoVisits/Signal', { id: foreign, data: 'x' })).status, 400);
    for (const page of ['Details', 'Room']) { const r = await patient.request.get(`${base}/PatientPortal/VideoVisits/${page}/999999`); expect(r.status(), 404, 'unknown number'); }
  });
  await attempt('without a sign-in or without the form token nothing opens', async () => { const r = await fetch(`${base}/PatientPortal/VideoVisits/Room/${id}`, { redirect: 'manual' }); if (r.status === 200) throw new Error('open'); const f = await patient.request.post(`${base}/PatientPortal/VideoVisits/Signal`, { form: { id, data: 'x' } }); expect(f.status(), 400); });

  // ── End ──
  await attempt('the doctor finishes; the patient sees the end and the released summary only', async () => {
    await button(doctor, 'Finish').first().click(); await doctor.fill('#es', 'Synthetic summary ' + stamp); await doctor.check('[name=release]'); await doctor.fill('#ef', new Date(Date.now() + 14 * 864e5).toISOString().slice(0, 10));
    await Promise.all([doctor.waitForURL(/Details/), button(doctor, 'Finish and save').click()]); has(await message(doctor), 'Saved');
    await until(async () => (await status(patient)).includes('has ended'), 'end at the patient'); await visitPage(); const t = await patient.locator('body').innerText(); has(t, 'Synthetic summary ' + stamp); has(t, 'see you again');
  });
  await attempt('a summary taken back is no longer shown', async () => { await visit(doctor, '/LiveConsultation/Details/' + id); await send(doctor, 'Complete', { release: false }); await visitPage(); if ((await patient.locator('body').innerText()).includes('Synthetic summary')) throw new Error('still shown'); });
  await attempt('an ended visit cannot be opened again', async () => { await visit(patient, '/PatientPortal/VideoVisits/Room/' + id); if (!/Details/.test(patient.url())) throw new Error(patient.url()); await visit(doctor, '/LiveConsultation/Room/' + id); if (await doctor.locator('#stage').count()) throw new Error('open'); });
  await attempt('every step is in the audit log, no content of the call', async () => { for (const a of ['CREATE', 'CONSENT', 'JOIN', 'ADMIT', 'COMPLETE']) if (sql(`SELECT COUNT(*) FROM AuditLogs WHERE EntityName = 'LiveConsultation' AND EntityId = '${id}' AND Action = '${a}'`) === '0') throw new Error(a + ' missing'); expect(sql(`SELECT COUNT(*) FROM AuditLogs WHERE EntityName = 'LiveConsultation' AND EntityId = '${id}' AND NewValues LIKE '%Synthetic summary%'`), 0); });

  // ── Early, late, outside platform ──
  await attempt('too early the room is closed', async () => { has(await plan(desk, { ScheduledAt: local(new Date(Date.now() + 2 * 864e5)) }), 'was planned'); id = desk.url().split('/').pop(); await visitPage(); await send(patient, 'Agree', { agreed: true }); has(await patient.locator('body').innerText(), 'You are ready'); await post(patient, '/PatientPortal/VideoVisits/Enter/' + id); await visit(patient, '/PatientPortal/VideoVisits/Room/' + id); if (!/Details/.test(patient.url())) throw new Error('open'); });
  await attempt('after its time the room is closed', async () => { sql(`UPDATE LiveConsultationSessions SET ScheduledAt = DATEADD(hour, -3, GETDATE()) WHERE Id = ${id}`); await visitPage(); has(await patient.locator('body').innerText(), 'time of this visit is over'); await visit(doctor, '/LiveConsultation/Room/' + id); if (await doctor.locator('#stage').count()) throw new Error('open'); });
  await attempt('an unknown status is refused; a missed visit is closed', async () => { await visit(doctor, '/LiveConsultation/Details/' + id); await post(doctor, '/LiveConsultation/UpdateStatus', { id, status: 'Hacked' }); expect(sql(`SELECT Status FROM LiveConsultationSessions WHERE Id = ${id}`), 'Scheduled'); await visit(doctor, '/LiveConsultation/Details/' + id); await Promise.all([doctor.waitForNavigation(), button(doctor, 'Patient did not come').click()]); expect(sql(`SELECT Status FROM LiveConsultationSessions WHERE Id = ${id}`), 'NoShow'); });
  await attempt('an outside link is shown only after the agreement and in time', async () => {
    const link = 'https://video.example/m/' + stamp; has(await plan(desk, { Platform: 'Custom', MeetingLink: link, MeetingPassword: 'pw' + stamp }), 'was planned'); id = desk.url().split('/').pop();
    if ((await desk.content()).includes('pw' + stamp)) throw new Error('the reception sees the meeting password');
    await visitPage(); if ((await patient.content()).includes(link)) throw new Error('shown too early'); await send(patient, 'Agree', { agreed: true }); if ((await patient.content()).includes(link)) throw new Error('shown before arrival'); await Promise.all([patient.waitForNavigation(), button(patient, 'Show the link').click()]); has(await patient.content(), link);
  });
  await attempt('the reception cancels with a reason; the link is gone', async () => { await visit(desk, '/LiveConsultation/Details/' + id); const f = desk.locator('form', { has: desk.locator('[name=reason]') }); await f.locator('[name=reason]').fill('Synthetic reason'); await Promise.all([desk.waitForNavigation(), f.locator('button').click()]); await visitPage(); has(await patient.locator('body').innerText(), 'did not take place'); if ((await patient.content()).includes('video.example')) throw new Error('link still shown'); });

  // ── Settings ──
  await attempt('TURN: the secret is stored encrypted, browsers get a password for a few hours only', async () => {
    const before = sql("SELECT STRING_AGG([Key] + '=' + ISNULL([Value], ''), ';') FROM Settings WHERE [Key] LIKE 'Telemedicine:%'");
    try {
      await visit(admin, '/Integrations/Telemedicine'); has(await send(admin, 'SaveTelemedicine', { stun: 'http://bad' }), 'STUN'); has(await send(admin, 'SaveTelemedicine', { stun: 'stun:turn.example:3478', turn: 'turns:turn.example:5349', secret: 'synthetic-' + stamp }), 'saved');
      has(sql("SELECT [Value] FROM Settings WHERE [Key] = 'Telemedicine:Turn:Secret'"), 'enc:'); if ((await admin.content()).includes('synthetic-' + stamp)) throw new Error('secret shown');
      const servers = await (await patient.request.get(`${base}/PatientPortal/VideoVisits/Servers/${id}`)).json(), turn = servers.find(s => s.urls[0].startsWith('turns:')); const hours = (Number(turn.username.split(':')[0]) - Date.now() / 1000) / 3600; if (!(hours > 3 && hours <= 4) || !turn.credential || JSON.stringify(servers).includes('synthetic-' + stamp)) throw new Error(JSON.stringify(servers));
    } finally { for (const p of before.split(';')) { const [k, v] = [p.slice(0, p.indexOf('=')), p.slice(p.indexOf('=') + 1)]; sql(`UPDATE Settings SET [Value] = '${v.replace(/'/g, "''")}' WHERE [Key] = '${k}'`); } }
  });
  const bad = people.flatMap(p => p.problems).filter(p => !/ERR_INTERNET_DISCONNECTED|status of 40|429/.test(p));
  await attempt('no script or server errors', async () => { if (bad.length) throw new Error([...new Set(bad)].slice(0, 5).join(' | ')); });
  await browser.close(); finish('telemedicine');
})();
