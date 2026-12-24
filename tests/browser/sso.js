// Single sign-on with a simulated identity provider (OpenID Connect with signed tokens, PKCE and nonce). No real provider is needed.
const http = require('http'), crypto = require('crypto');
const { open, signIn, attempt, finish, visit, send, has, sql, base, message, password } = require('./common');
const port = 5698, issuer = `http://127.0.0.1:${port}`, client = 'medyx-test', clientSecret = 'synthetic-client-' + Date.now();
const stamp = Date.now().toString().slice(-7);
const expect = (got, wanted, what = '') => { if (String(got) !== String(wanted)) throw new Error(`${what} expected ${wanted}, got ${got}`); };

const keys = crypto.generateKeyPairSync('rsa', { modulusLength: 2048 }), foreign = crypto.generateKeyPairSync('rsa', { modulusLength: 2048 });
const b64 = v => Buffer.from(typeof v === 'string' ? v : JSON.stringify(v)).toString('base64url');
let person, fault = null, ended = 0, lastToken = null; const codes = new Map();
function token(nonce) {
  const now = Math.floor(Date.now() / 1000);
  const body = { iss: issuer, aud: client, iat: now, nbf: now, exp: now + 300, nonce, ...person };
  if (fault === 'expired') Object.assign(body, { iat: now - 7200, nbf: now - 7200, exp: now - 3600 });
  if (fault === 'audience') body.aud = 'another-program';
  if (fault === 'issuer') body.iss = 'http://127.0.0.1:1';
  if (fault === 'nonce') body.nonce = 'another';
  if (fault === 'subject') delete body.sub;
  const head = b64({ alg: fault === 'unsigned' ? 'none' : 'RS256', kid: 'k1', typ: 'JWT' }) + '.' + b64(body);
  if (fault === 'unsigned') return head + '.';
  return head + '.' + crypto.sign('RSA-SHA256', Buffer.from(head), (fault === 'signature' ? foreign : keys).privateKey).toString('base64url');
}
const provider = http.createServer((q, r) => {
  let text = ''; q.on('data', d => text += d).on('end', () => {
    const url = new URL(q.url, issuer), json = (code, v) => { r.writeHead(code, { 'Content-Type': 'application/json' }); r.end(JSON.stringify(v)); }, go = to => { r.writeHead(302, { Location: to }); r.end(); };
    if (url.pathname === '/.well-known/openid-configuration') return json(200, { issuer, authorization_endpoint: issuer + '/authorize', token_endpoint: issuer + '/token', jwks_uri: issuer + '/keys', end_session_endpoint: issuer + '/logout', response_types_supported: ['code'], subject_types_supported: ['public'], id_token_signing_alg_values_supported: ['RS256'] });
    if (url.pathname === '/keys') return json(200, { keys: [{ ...keys.publicKey.export({ format: 'jwk' }), kid: 'k1', use: 'sig', alg: 'RS256' }] });
    if (url.pathname === '/authorize') {
      const p = url.searchParams, back = new URL(p.get('redirect_uri')); back.searchParams.set('state', p.get('state'));
      if (p.get('response_type') !== 'code' || p.get('code_challenge_method') !== 'S256' || !p.get('nonce') || p.get('client_id') !== client) return json(400, { error: 'invalid_request' });
      if (fault === 'refused') back.searchParams.set('error', 'access_denied');
      else { const code = crypto.randomUUID(); codes.set(code, { challenge: p.get('code_challenge'), nonce: p.get('nonce') }); back.searchParams.set('code', code); }
      return go(back.href);
    }
    if (url.pathname === '/token') {
      const f = new URLSearchParams(text), c = codes.get(f.get('code')); codes.delete(f.get('code'));
      if (!c || f.get('client_secret') !== clientSecret || crypto.createHash('sha256').update(f.get('code_verifier') || '').digest('base64url') !== c.challenge) return json(400, { error: 'invalid_grant' });
      return json(200, { access_token: 'unused', token_type: 'Bearer', expires_in: 300, id_token: lastToken = token(c.nonce) });
    }
    if (url.pathname === '/logout') { ended++; return go(url.searchParams.get('post_logout_redirect_uri') + '?state=' + encodeURIComponent(url.searchParams.get('state') || '')); }
    json(404, {});
  });
});

(async () => {
  await new Promise(done => provider.listen(port, '127.0.0.1', done));
  const browser = await open(), admin = await signIn(browser, 'superadmin');
  const saved = sql("SELECT STRING_AGG(CAST([Key] + CHAR(1) + ISNULL([Value], '') AS nvarchar(max)), CHAR(2)) FROM Settings WHERE Category = 'Sso'");
  const fresh = async () => { const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage(); page.setDefaultTimeout(10000); return page; };
  const start = async (page, back = '') => { await visit(page, '/Account/Login' + back); await page.getByRole('link', { name: 'Sign in with Example Health' }).click(); await page.waitForLoadState('load'); return page; };
  const inside = async page => { const r = await page.request.get(base + '/Notifications', { maxRedirects: 0 }); return r.status() === 200; };
  const someone = (name, extra = {}) => ({ sub: `${name}-${stamp}`, name: `Synthetic ${name}`, given_name: 'Synthetic', family_name: name, email: `${name}.${stamp}@example.test`, groups: ['Ward nurses'], ...extra });
  const settings = (more = {}) => send(admin, 'SaveSignOn', { enabled: true, name: 'Example Health', authority: issuer, clientId: client, clientSecret, roleMap: 'Ward nurses = Nurse', allowRequests: true, ...more });
  const userId = email => sql(`SELECT Id FROM AspNetUsers WHERE Email = '${email}'`);
  const links = email => sql(`SELECT COUNT(*) FROM AspNetUserLogins l JOIN AspNetUsers u ON u.Id = l.UserId WHERE u.Email = '${email}'`);
  const nurse = 'nurse.uat@hospital.com';
  sql(`DELETE l FROM AspNetUserLogins l WHERE l.LoginProvider = 'Sso'`);
  try {
    // ── Settings ──
    await attempt('switched off there is no button and no way in', async () => { sql("UPDATE Settings SET [Value] = 'false' WHERE [Key] = 'Sso:Enabled'"); const p = await fresh(); await visit(p, '/Account/Login'); expect(await p.getByRole('link', { name: /Sign in with/ }).count(), 0); expect((await p.request.get(base + '/Account/SsoStart', { maxRedirects: 0 })).status(), 404); expect((await p.request.get(base + '/Account/SsoDone', { maxRedirects: 0 })).status(), 404); });
    await attempt('an administrator role for a group is refused', async () => { await visit(admin, '/Integrations/SignOn'); has(await settings({ roleMap: 'IT = SuperAdmin' }), 'not a line like'); });
    await attempt('a provider without https is refused', async () => has(await settings({ authority: 'http://login.example' }), 'https'));
    await attempt('the settings are saved, the secret encrypted and never shown', async () => { has(await settings(), 'saved'); const v = sql("SELECT [Value] FROM Settings WHERE [Key] = 'Sso:ClientSecret'"); if (!v.startsWith('enc:v1:')) throw new Error('not encrypted'); if ((await admin.content()).includes(clientSecret)) throw new Error('the secret is on the page'); });
    await attempt('the connection test reads the addresses and keys of the provider', async () => has(await send(admin, 'TestSignOn', {}), 'answered'));
    await attempt('other roles cannot open or save the settings', async () => { const n = await signIn(browser, 'nurse'); has((await visit(n, '/Integrations/SignOn')).url(), 'AccessDenied'); await n.context().close(); });

    // ── Connecting ──
    await attempt('a known e-mail address alone does not open an account', async () => { person = someone('stranger', { email: nurse }); const p = await start(await fresh()); has(p.url(), 'SsoConnect'); expect(await inside(p), false); expect(links(nurse), 0); });
    await attempt('and no second account can be asked for with it', async () => { person = someone('stranger', { email: nurse }); const p = await start(await fresh()); has(await send(p, 'SsoRequest', { employeeId: 'S' + stamp, requestedRole: 'Nurse' }), 'already an account'); });
    await attempt('a wrong password does not connect', async () => { person = someone('nurse'); const p = await start(await fresh()); has(await send(p, 'SsoConnectWithPassword', { email: nurse, password: 'wrong-' + stamp }), 'Invalid'); expect(await inside(p), false); expect(links(nurse), 0); });
    await attempt('the right password connects and signs in', async () => { person = someone('nurse'); const p = await start(await fresh()); await send(p, 'SsoConnectWithPassword', { email: nurse, password }); expect(await inside(p), true); expect(links(nurse), 1); });
    await attempt('from then on the button is enough, and the wanted page opens', async () => { person = someone('nurse'); const p = await start(await fresh(), '?ReturnUrl=%2FNotifications'); has(p.url(), '/Notifications'); expect(sql(`SELECT TOP 1 Action FROM AuditLogs WHERE UserId = '${userId(nurse)}' AND Action LIKE 'LOGIN%' ORDER BY Id DESC`), 'LOGIN_SUCCESS_SSO'); });
    await attempt('a changed e-mail address or an administrator group at the provider changes nothing', async () => { person = someone('nurse', { email: 'superadmin.uat@hospital.com', groups: ['SuperAdmin', 'Admin'], role: 'SuperAdmin', roles: ['SuperAdmin'] }); const p = await start(await fresh()); expect(await inside(p), true); has((await visit(p, '/Integrations/SignOn')).url(), 'AccessDenied'); });
    await attempt('a return address outside the program is ignored', async () => { person = someone('nurse'); const p = await fresh(); await visit(p, '/Account/SsoStart?returnUrl=https%3A%2F%2Fevil.example'); has(p.url(), base); expect(await inside(p), true); });
    await attempt('signed in, a person connects the own account only after a question', async () => { person = someone('accountant'); const p = await signIn(browser, 'accountant'); await visit(p, '/Account/Profile'); await p.locator('a[href="/Account/SsoStart"]').click(); await p.waitForURL(/SsoConnect/); expect(links('accountant.uat@hospital.com'), 0); has(await send(p, 'SsoConnectMine', {}), 'connected'); expect(links('accountant.uat@hospital.com'), 1); expect(await inside(p), true); });
    await attempt('an account of the organisation belongs to one person only', async () => { person = someone('nurse'); const p = await signIn(browser, 'doctor'); await visit(p, '/Account/SsoStart'); await send(p, 'SsoConnectMine', {}); expect(links('doctor.uat@hospital.com'), 0); expect(links(nurse), 1); });

    // ── Two steps ──
    await attempt('two-step sign-in stays in force', async () => { const id = userId(nurse); sql(`UPDATE AspNetUsers SET MFAEnabled = 1 WHERE Id = '${id}'`); try { person = someone('nurse'); const p = await start(await fresh()); has(p.url(), 'VerifyMFA'); expect(await inside(p), false); } finally { sql(`UPDATE AspNetUsers SET MFAEnabled = 0 WHERE Id = '${id}'`); } });

    // ── Hospital ──
    await attempt('the person sees only the own hospitals', async () => {
      const id = userId(nurse), stay = h => sql(`SELECT TOP 1 Id FROM IPDAdmissions WHERE HospitalId = ${h} ORDER BY Id DESC`), had = sql(`SELECT COUNT(*) FROM UserHospitalAccesses WHERE UserId = '${id}'`);
      expect(had, 0, 'the test nurse has fixed hospitals already:'); sql(`INSERT INTO UserHospitalAccesses (UserId, HospitalId, IsDefault, CreatedDate) VALUES ('${id}', 1, 1, GETDATE())`);
      try { person = someone('nurse'); const p = await start(await fresh()); expect((await visit(p, '/IPD/Details/' + stay(1))).status(), 200, 'own hospital'); has(p.url(), '/IPD/Details/'); const r = await visit(p, '/IPD/Details/' + stay(2)); if (r.status() === 200 && p.url().includes('/IPD/Details/')) throw new Error('a stay of another hospital opened'); }
      finally { sql(`DELETE FROM UserHospitalAccesses WHERE UserId = '${id}'`); }
    });

    // ── Invalid answers ──
    for (const [kind, text] of [['refused', 'a refusal by the provider'], ['expired', 'an expired token'], ['signature', 'a token signed with another key'], ['unsigned', 'an unsigned token'], ['audience', 'a token for another program'], ['issuer', 'a token of another issuer'], ['nonce', 'a token of another sign-in'], ['subject', 'a token without a person']])
      await attempt(text + ' does not sign in', async () => { person = someone('nurse'); fault = kind; try { const p = await start(await fresh()); has(p.url(), '/Account/Login'); expect(await inside(p), false); } finally { fault = null; } });
    await attempt('an invented or repeated answer does not sign in', async () => { person = someone('nurse'); const p = await fresh(); let answer; p.on('request', r => { if (r.url().includes('/signin-sso?')) answer = r.url(); }); await start(p); expect(await inside(p), true); const q = await fresh(); await visit(q, answer); expect(await inside(q), false); await visit(q, '/signin-sso?code=x&state=y'); expect(await inside(q), false); const again = await p.request.get(answer, { maxRedirects: 0 }); has(again.headers().location, 'SsoFailed'); });
    await attempt('forms without the form token are refused', async () => { person = someone('new'); const p = await start(await fresh()); expect((await p.request.post(base + '/Account/SsoRequest', { form: { employeeId: 'X' + stamp, requestedRole: 'Nurse' }, maxRedirects: 0 })).status(), 400); });

    // ── New people ──
    const mail = `new.${stamp}@example.test`;
    await attempt('an administrator role cannot be asked for', async () => { person = someone('new'); const p = await start(await fresh()); await p.locator('#sr').evaluate(e => { e.add(new Option('SuperAdmin', 'SuperAdmin')); }); has(await send(p, 'SsoRequest', { employeeId: 'N' + stamp, requestedRole: 'SuperAdmin' }), 'Choose a role'); expect(userId(mail), ''); });
    await attempt('a new person asks for an account; the group proposes the role', async () => { person = someone('new'); const p = await start(await fresh()); expect(await p.locator('#sr').inputValue(), 'Nurse'); await send(p, 'SsoRequest', { employeeId: 'N' + stamp }); expect(sql(`SELECT CONCAT(IsActive, '') FROM AspNetUsers WHERE Email = '${mail}'`), '0'); expect(await inside(p), false); });
    await attempt('before the approval the person cannot sign in', async () => { person = someone('new'); const p = await start(await fresh()); expect(await inside(p), false); has(p.url(), '/Account/Login'); });
    await attempt('after the approval the person can, without rights of an administrator', async () => { const id = sql(`SELECT r.Id FROM AccountApprovalRequests r JOIN AspNetUsers u ON u.Id = r.RequestedUserId WHERE u.Email = '${mail}'`); await visit(admin, '/AccountsApproval'); const form = admin.locator(`form[action*="Approve"]:has(input[name=id][value="${id}"]), form[action$="/Approve/${id}"]`).first(); admin.once('dialog', d => d.accept()); await Promise.all([admin.waitForNavigation(), form.locator('button[type=submit]').click()]); person = someone('new'); const p = await start(await fresh()); expect(await inside(p), true); expect(sql(`SELECT STRING_AGG(r.Name, ',') FROM AspNetUserRoles x JOIN AspNetRoles r ON r.Id = x.RoleId WHERE x.UserId = '${userId(mail)}'`), 'Nurse'); });

    // ── Switched off, disconnected, signed out ──
    await attempt('a switched-off account cannot sign in', async () => { sql(`UPDATE AspNetUsers SET IsActive = 0 WHERE Email = '${mail}'`); person = someone('new'); const p = await start(await fresh()); expect(await inside(p), false); });
    await attempt('a changed role counts from the next sign-in', async () => { const id = userId(nurse); person = someone('nurse'); const before = await start(await fresh()); has((await visit(before, '/Payroll')).url(), 'AccessDenied'); sql(`INSERT INTO AspNetUserRoles (UserId, RoleId) SELECT '${id}', Id FROM AspNetRoles WHERE Name = 'Accountant'`); try { const p = await start(await fresh()); const r = await visit(p, '/Payroll'); if (/AccessDenied/.test(r.url())) throw new Error('the new role is not there'); } finally { sql(`DELETE x FROM AspNetUserRoles x JOIN AspNetRoles r ON r.Id = x.RoleId WHERE x.UserId = '${id}' AND r.Name = 'Accountant'`); } });
    await attempt('signing out offers to end the session at the provider too', async () => { person = someone('nurse'); const p = await start(await fresh()); await p.locator('form[action*="Logout"]').first().evaluate(f => f.submit()); await p.waitForURL(/SsoSignedOut/); expect(await inside(p), false); const n = ended; await p.getByRole('link', { name: 'Sign out there too' }).click(); await p.waitForURL(/Account\/Login/); expect(ended, n + 1); });
    await attempt('an account without a password cannot be locked out by disconnecting', async () => { sql(`UPDATE AspNetUsers SET IsActive = 1 WHERE Email = '${mail}'`); person = someone('new'); const p = await start(await fresh()); await visit(p, '/Account/Profile'); await send(p, 'SsoDisconnect', {}); expect(links(mail), 1); });
    await attempt('a person disconnects the own account', async () => { person = someone('nurse'); const p = await start(await fresh()); await visit(p, '/Account/Profile'); has(await send(p, 'SsoDisconnect', {}), 'no longer connected'); expect(links(nurse), 0); expect(await inside(p), true); });
    await attempt('an administrator disconnects an account', async () => { await visit(admin, '/Integrations/SignOn'); await Promise.all([admin.waitForNavigation(), admin.getByRole('button', { name: 'Disconnect accountant.uat' }).click()]); expect(links('accountant.uat@hospital.com'), 0); });
    await attempt('a new address of the provider forgets the old secret', async () => { await visit(admin, '/Integrations/SignOn'); await settings({ authority: 'http://127.0.0.1:5697', clientSecret: '' }); expect(sql("SELECT LEN([Value]) FROM Settings WHERE [Key] = 'Sso:ClientSecret'"), 0); });
    await attempt('while the provider is down the password still works', async () => { const p = await fresh(); const r = await visit(p, '/Account/SsoStart'); if (r.status() >= 500 || !p.url().includes('/Account/Login')) throw new Error(`HTTP ${r.status()} ${p.url()}`); const n = await signIn(browser, 'nurse'); expect(await inside(n), true); });
    await attempt('no script errors on the way', async () => { if (admin.problems.length) throw new Error(admin.problems.join('; ')); });
  } finally {
    for (const row of saved.split('\x02')) { const [k, v] = row.split('\x01'); if (k) sql(`UPDATE Settings SET [Value] = '${(v || '').replace(/'/g, "''")}' WHERE [Key] = '${k}'`); }
    sql(`DELETE FROM AspNetUserLogins WHERE LoginProvider = 'Sso'; UPDATE AspNetUsers SET IsActive = 0 WHERE Email LIKE '%${stamp}@example.test'`);
    await browser.close(); provider.close();
  }
  finish('sso');
})();
