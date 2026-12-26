// Messages between staff: who may read, answer and announce, and that an announcement is read and deleted by each person alone (V71 to V73).
const { base, open, signIn, attempt, finish, visit, sql } = require('./common');
const stamp = String(Date.now()).slice(-7), one = q => sql(q).split('\n')[0].trim(), idOf = r => one(`SELECT Id FROM AspNetUsers WHERE Email = '${r}.uat@hospital.com'`);
(async () => {
  const browser = await open(), p = {}; for (const r of ['nurse', 'doctor', 'lab', 'admin']) p[r] = await signIn(browser, r);
  const token = async page => { await visit(page, '/Messaging/Compose'); return page.locator('[name=__RequestVerificationToken]').first().inputValue(); };
  const post = async (who, url, form) => p[who].request.post(base + url, { form: { __RequestVerificationToken: await token(p[who]), ...form }, maxRedirects: 0 });
  const unread = async who => (await (await p[who].request.get(base + '/Messaging/UnreadCount')).json()).count, inbox = async who => { await visit(p[who], '/Messaging'); return p[who].locator('main').innerText(); };
  const last = () => one('SELECT MAX(Id) FROM InternalMessages'), secret = 'Synthetic private text ' + stamp; let mine, announcement;
  await attempt('a nurse writes to a doctor, who sees it as unread and reads it', async () => {
    const before = await unread('doctor'); await visit(p.nurse, '/Messaging/Compose'); await p.nurse.selectOption('#RecipientId', idOf('doctor')); await p.nurse.fill('#Subject', 'Private ' + stamp); await p.nurse.fill('#Body', secret);
    await Promise.all([p.nurse.waitForNavigation(), p.nurse.locator('form[action*="Compose"] button[type=submit]').click()]); mine = last(); if (await unread('doctor') !== before + 1) throw new Error('not counted');
    await visit(p.doctor, '/Messaging/Read/' + mine); if (!(await p.doctor.content()).includes(secret)) throw new Error('text missing'); if (await unread('doctor') !== before) throw new Error('still unread');
  });
  await attempt('somebody else cannot open, answer or delete it', async () => {
    for (const u of ['/Messaging/Read/', '/Messaging/Compose?replyToId=']) { const r = await p.lab.request.get(base + u + mine, { maxRedirects: 0 }); if (r.status() === 200) throw new Error(u + ' opens'); }
    await post('lab', '/Messaging/Delete', { id: mine, folder: 'inbox' }); if (one(`SELECT CONCAT(IsDeletedByRecipient, IsDeletedBySender) FROM InternalMessages WHERE Id = ${mine}`) !== '00') throw new Error('deleted by a stranger');
  });
  await attempt('a forged answer does not show the text of other people', async () => {
    const before = last(), r = await post('lab', '/Messaging/Compose', { RecipientId: idOf('lab'), Subject: 'Forged', Body: 'Forged', ParentMessageId: mine }), r2 = await post('lab', '/Messaging/Compose', { RecipientId: idOf('nurse'), Subject: 'Forged', Body: 'Forged', ParentMessageId: mine });
    const now = last(); if (now !== before) { const page = await p.lab.request.get(base + '/Messaging/Read/' + now); throw new Error((await page.text()).includes(secret) ? 'the private text was shown' : 'saved: ' + r.status() + ' ' + r2.status()); }
  });
  await attempt('a message saved with such a number before does not show it either', async () => {
    const old = one(`SET NOCOUNT ON; INSERT InternalMessages (SenderId, RecipientId, Subject, Body, IsRead, IsBroadcast, ParentMessageId, SentAt, IsDeletedBySender, IsDeletedByRecipient) VALUES ('${idOf('lab')}', '${idOf('lab')}', 'Old', 'Old', 0, 0, ${mine}, GETDATE(), 0, 0); SELECT CAST(SCOPE_IDENTITY() AS int)`);
    await visit(p.lab, '/Messaging/Read/' + old); const text = await p.lab.content(); sql(`DELETE InternalMessages WHERE Id = ${old}`); if (text.includes(secret)) throw new Error('shown');
  });
  await attempt('only an administrator announces: a forged mark is ignored, the page is closed', async () => {
    await post('nurse', '/Messaging/Compose', { RecipientId: idOf('doctor'), Subject: 'Forged announcement ' + stamp, Body: 'x', IsBroadcast: 'true', SenderId: idOf('admin') });
    if (one(`SELECT CONCAT(COUNT(*), '|', SUM(CAST(IsBroadcast AS int)), '|', MIN(IIF(SenderId = '${idOf('nurse')}', 'own', 'forged'))) FROM InternalMessages WHERE Subject = 'Forged announcement ${stamp}'`) !== '1|0|own') throw new Error('an ordinary person announced or used another name');
    const r = await post('nurse', '/Messaging/Broadcast', { Subject: 'x', Body: 'x' }); if (!/AccessDenied/.test(r.headers().location || '')) throw new Error('HTTP ' + r.status());
  });
  await attempt('an announcement: each person reads it alone', async () => {
    const before = { nurse: await unread('nurse'), doctor: await unread('doctor') }; await visit(p.admin, '/Messaging/Broadcast'); await p.admin.fill('#Subject', 'Announcement ' + stamp); await p.admin.fill('#Body', 'Synthetic'); await Promise.all([p.admin.waitForNavigation(), p.admin.locator('form[action*="Broadcast"] button[type=submit]').click()]); announcement = last();
    for (const r of ['nurse', 'doctor']) if (await unread(r) !== before[r] + 1) throw new Error(r + ' is not told');
    await visit(p.nurse, '/Messaging/Read/' + announcement); if (await unread('nurse') !== before.nurse) throw new Error('stays unread for ever'); if (await unread('doctor') !== before.doctor + 1) throw new Error('read for everybody');
  });
  await attempt('an announcement: one person deletes it, the others keep it', async () => {
    await post('nurse', '/Messaging/Delete', { id: announcement, folder: 'inbox' }); if ((await inbox('nurse')).includes('Announcement ' + stamp)) throw new Error('not deleted'); if (!(await inbox('doctor')).includes('Announcement ' + stamp)) throw new Error('gone for everybody');
  });
  await attempt('patients are not in the list of colleagues, an empty message is refused with a reason', async () => {
    await visit(p.nurse, '/Messaging/Compose'); const ids = await p.nurse.locator('#RecipientId option').evaluateAll(o => o.map(x => x.value).filter(Boolean)); const patients = sql("SELECT u.UserId FROM AspNetUserRoles u JOIN AspNetRoles r ON r.Id = u.RoleId WHERE r.Name = 'Patient' AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles o WHERE o.UserId = u.UserId AND o.RoleId <> u.RoleId)").split('\n').map(x => x.trim()).filter(Boolean);
    if (!patients.length || ids.some(i => patients.includes(i))) throw new Error('patients in the list'); const before = last(), r = await post('nurse', '/Messaging/Compose', { RecipientId: idOf('doctor'), Subject: ' ', Body: '' }); if (last() !== before || !/Enter a subject/.test(await r.text())) throw new Error('no reason');
  });
  await browser.close(); finish('messages');
})().catch(e => { console.error(e); process.exit(2); });
