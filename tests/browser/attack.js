// Attacks the test copy the way an intruder would: every page without an account and as a patient, scripts in names,
// SQL in the address, guessed two-step codes, stolen cookies, switched-off accounts, pictures that are none, forged fields.
// Only for a local test copy (see README.md). Prepares and puts back its own synthetic rows with sqlcmd.
const fs = require('fs'), path = require('path');
const { base, open, signIn, attempt, check, finish, visit, sql, root, password } = require('./common');
const one = query => sql(query).split('\n')[0].trim();
const sleep = ms => new Promise(r => setTimeout(r, ms));

// Every page address, read from the source of the controllers.
function addresses() {
  const found = [];
  for (const [folder, area] of [['Controllers', ''], ['Controllers/PatientPortal', '/PatientPortal']])
    for (const file of fs.readdirSync(path.join(root, folder)).filter(f => f.endsWith('.cs'))) {
      const source = fs.readFileSync(path.join(root, folder, file), 'utf8');
      for (const part of source.split(/(?=public (?:sealed )?(?:partial )?class \w+Controller\b)/).slice(1)) {
        const name = part.match(/class (\w+)Controller/)[1], lines = part.split('\n');
        lines.forEach((line, i) => {
          const m = line.match(/public (?:async )?(?:Task<)?(?:IActionResult|ActionResult|JsonResult|FileResult|ViewResult)[<\w>]*>? (\w+)\(/);
          if (!m) return;
          let marks = line; for (let k = i - 1; k > 0 && /^\s*(\[|\/\/)/.test(lines[k]); k--) marks += lines[k];
          if (/\[Http(Post|Put|Delete)/.test(marks) || /NonAction/.test(marks)) return;
          found.push({ url: `${area}/${name}/${m[1]}`, open: /AllowAnonymous/.test(marks) });
        });
      }
    }
  return [...new Map(found.map(f => [f.url, f])).values()];
}
const isPublic = /^\/(App|Home|Site)\//;

(async () => {
  const browser = await open(), all = addresses();
  const get = async (request, url) => { for (;;) { const r = await request.get(base + url, { maxRedirects: 0 }); if (r.status() !== 429) return r; await sleep(5000); } };

  // ── Without an account ──
  const stranger = await browser.newContext();
  await attempt(`none of ${all.length} pages opens without signing in`, async () => {
    const wrong = [];
    for (const a of all) {
      if (a.open || isPublic.test(a.url) || a.url.endsWith('/AccessDenied')) continue;
      for (const url of [a.url, a.url + '/1']) { const r = await get(stranger.request, url); if (r.status() === 200) wrong.push(url); }
    }
    if (wrong.length) throw new Error(wrong.join(', '));
  });

  // ── As a patient: the whole staff side ──
  const patient = await signIn(browser, 'patient');
  await attempt('a patient opens none of the staff pages', async () => {
    const wrong = [], fine = /^\/(App|Home|MyDevices|Site|Account|Chatbot|Notifications|License\/(Expired|FeatureLocked)|DownloadCenter\/Index|SystemManagement\/(ThemeStylesheet|SetTheme))(\/|$)/;
    for (const a of all) {
      if (a.open || fine.test(a.url) || a.url.startsWith('/PatientPortal')) continue;
      for (const url of [a.url, a.url + '/1']) { const r = await get(patient.request, url); if (r.status() === 200) wrong.push(url); }
    }
    if (wrong.length) throw new Error(wrong.join(', '));
  });

  // ── SQL in the address ──
  const doctor = await signIn(browser, 'doctor');
  await attempt('SQL in a search is refused or treated as text', async () => {
    for (const url of ['/Patient?searchTerm=', '/Appointment?searchTerm=', '/OPD?searchTerm=', '/Prescription?searchTerm='])
      for (const text of ["' OR 1=1--", "'; WAITFOR DELAY '0:0:5'--", "%' UNION SELECT PasswordHash FROM AspNetUsers--"]) {
        const begun = Date.now(), r = await get(doctor.request, url + encodeURIComponent(text));
        if (r.status() >= 500 || Date.now() - begun > 4800 || /AQAAAA/.test(await r.text())) throw new Error(`${url}${text}: ${r.status()}`);
      }
  });
  await attempt('a name with an apostrophe can be searched for', async () => { const r = await get(doctor.request, '/Patient?searchTerm=' + encodeURIComponent("O'Brien and Sons")); if (r.status() !== 200) throw new Error(String(r.status())); });

  // ── A script as a patient's name ──
  const admin = await signIn(browser, 'admin');
  await attempt('a script typed as a name does not run on any page', async () => {
    const row = one("SELECT TOP 1 CONCAT(p.Id,'|',p.FirstName,'|',a.Id) FROM Appointments a JOIN Patients p ON p.Id=a.PatientId WHERE a.HospitalId=1 AND a.AppointmentDate>=CAST(GETDATE() AS date) AND p.FirstName NOT LIKE '%''%' ORDER BY a.AppointmentDate");
    const [id, name, appointment] = row.split('|'); if (!appointment) throw new Error('no coming appointment in the copy');
    sql(`UPDATE Patients SET FirstName=N'q'');window.hit=1;(''<img src=x onerror=window.hit=1>' WHERE Id=${id}`);
    try {
      for (const url of ['/Appointment?pageSize=500', '/Appointment/Calendar', `/Appointment/Details/${appointment}`, `/Patient/Details/${id}`, '/Patient', '/Dashboard', '/OPD', '/IPD', '/BedManagement', '/Billing', '/Emergency', '/Nursing']) {
        await visit(admin, url); await admin.waitForTimeout(400);
        if (url.startsWith('/Appointment?')) for (const b of await admin.locator('[data-call=confirmDelete]').all()) await b.evaluate(e => e.click());
        if (url.endsWith('Calendar')) await admin.evaluate(id => window.showAppointmentDetails?.(id), appointment);
        await admin.waitForTimeout(700);
        if (await admin.evaluate(() => window.hit)) throw new Error('the script ran on ' + url);
      }
    } finally { sql(`UPDATE Patients SET FirstName=N'${name.replace(/'/g, "''")}' WHERE Id=${id}`); }
  });
  await attempt('a script in a website page is taken out', async () => {
    const id = one("SELECT TOP 1 Id FROM CmsPages WHERE Status='Published'"), slug = one(`SELECT Slug FROM CmsPages WHERE Id=${id}`);
    sql(`UPDATE CmsPages SET Content=CONCAT('<script>window.hit=1</script><img src=x onerror=window.hit=1>',Content) WHERE Id=${id}`);
    try { const p = await stranger.newPage(); await visit(p, '/Site/Page?slug=' + encodeURIComponent(slug)); await p.waitForTimeout(600); const hit = await p.evaluate(() => window.hit), length = (await p.content()).length; if (hit || length < 500) throw new Error('ran'); await p.close(); }
    finally { sql(`UPDATE CmsPages SET Content=REPLACE(Content,'<script>window.hit=1</script><img src=x onerror=window.hit=1>','') WHERE Id=${id}`); }
  });

  // ── Sessions ──
  await attempt('a copied cookie is worthless after signing out', async () => {
    const p = await signIn(browser, 'pharmacist'), copy = await browser.newContext(); await copy.addCookies(await p.context().cookies());
    if ((await get(copy.request, '/Dashboard')).status() !== 200) throw new Error('the copy did not work before signing out');
    await p.evaluate(() => { const f = document.querySelector('form[action*="Logout" i]'); f.submit(); }); await p.waitForTimeout(2500);
    const s = (await get(copy.request, '/Dashboard')).status(); if (s === 200) throw new Error('still signed in'); await p.context().close(); await copy.close();
  });
  await attempt('switching an account off ends its session within about a minute', async () => {
    const p = await signIn(browser, 'pathologist');
    sql("UPDATE AspNetUsers SET IsActive=0 WHERE Email='pathologist.uat@hospital.com'");
    try { let s = 200; for (let i = 0; i < 16 && s === 200; i++) { await sleep(6000); s = (await get(p.request, '/Dashboard')).status(); } if (s === 200) throw new Error('still signed in after 96 seconds'); }
    finally { sql("UPDATE AspNetUsers SET IsActive=1 WHERE Email='pathologist.uat@hospital.com'"); await p.context().close(); }
  });
  await attempt('pages with patient information are not kept by the browser', async () => { const h = (await get(doctor.request, '/Patient')).headers(); if (!/no-store/.test(h['cache-control'] || '')) throw new Error(h['cache-control']); });

  // ── Guessed two-step codes ──
  await attempt('guessing two-step codes locks the account', async () => {
    const c = await browser.newContext(), p = await c.newPage(), mail = 'admin.uat@hospital.com';
    try {
      await visit(p, '/Account/Login'); await p.fill('#emailInput', mail); await p.fill('#passwordInput', password); await p.click('#checkRolesBtn'); await p.waitForTimeout(2500);
      if (await p.locator('#hospitalStep input[type=radio]:visible').count()) { await p.locator('#hospitalStep input[type=radio]').first().check(); await p.locator('#hospitalStep button:visible').last().click(); }
      await p.waitForURL(/VerifyMFA/, { timeout: 15000 });
      for (let i = 0; i < 6 && p.url().includes('VerifyMFA'); i++) { await p.fill('[name=Code]', '00000' + i); await Promise.all([p.waitForNavigation().catch(() => { }), p.locator('form:has([name=Code]) button[type=submit]').first().click()]); }
      if (!one(`SELECT CASE WHEN LockoutEnd > SYSUTCDATETIME() THEN 'locked' ELSE '' END FROM AspNetUsers WHERE Email='${mail}'`)) throw new Error('not locked; ' + p.url());
    } finally { sql(`UPDATE AspNetUsers SET LockoutEnd=NULL, AccessFailedCount=0 WHERE Email='${mail}'; DELETE l FROM AuditLogs l JOIN AspNetUsers u ON u.Id=l.UserId WHERE u.Email='${mail}' AND l.Action LIKE '%MFA%FAIL%' AND l.Timestamp > DATEADD(hour,-12,SYSUTCDATETIME())`); await c.close(); }
  });

  // ── Rights of administrators ──
  const postAs = (page, url, fields) => page.evaluate(async ([url, fields]) => {
    const f = new FormData(); f.append('__RequestVerificationToken', document.querySelector('[name=__RequestVerificationToken]').value); for (const [k, v] of Object.entries(fields)) f.append(k, v);
    const r = await fetch(url, { method: 'POST', body: f }); return { status: r.status, url: r.url, text: (await r.text()).slice(0, 400) };
  }, [url, fields]);
  await attempt('an administrator cannot switch off a SuperAdmin or the own account', async () => {
    await visit(admin, '/Staff');
    const top = one("SELECT TOP 1 u.Id FROM AspNetUsers u JOIN AspNetUserRoles r ON r.UserId=u.Id JOIN AspNetRoles n ON n.Id=r.RoleId WHERE n.Name='SuperAdmin' AND u.IsActive=1"), own = one("SELECT Id FROM AspNetUsers WHERE Email='admin.uat@hospital.com'");
    for (const id of [top, own]) {
      await postAs(admin, '/Staff/Deactivate', { id }); await postAs(admin, '/Staff/Delete/' + id, { id }); await postAs(admin, '/SystemManagement/MarkUserInactive', { userId: id, id }); await postAs(admin, '/Staff/Bulk', { ids: id, change: 'deactivate' });
      if (one(`SELECT IsActive FROM AspNetUsers WHERE Id='${id}'`) !== '1') { sql(`UPDATE AspNetUsers SET IsActive=1 WHERE Id='${id}'; UPDATE Staff SET IsActive=1 WHERE Id='${id}'`); throw new Error('switched off'); }
    }
  });

  // ── Files ──
  await attempt('a web page named as a picture is refused', async () => {
    await visit(doctor, '/Account/Profile');
    const before = one("SELECT ISNULL(ProfileImage,'') FROM AspNetUsers WHERE Email='doctor.uat@hospital.com'");
    const input = doctor.locator('input[type=file]').first(); await input.setInputFiles({ name: 'face.png', mimeType: 'image/png', buffer: Buffer.from('<html><script>alert(1)</script></html>') });
    const form = doctor.locator('form:has(input[type=file])').first(); await Promise.all([doctor.waitForNavigation().catch(() => { }), form.evaluate(f => f.requestSubmit())]); await doctor.waitForTimeout(800);
    if (one("SELECT ISNULL(ProfileImage,'') FROM AspNetUsers WHERE Email='doctor.uat@hospital.com'") !== before) throw new Error('stored');
  });
  await attempt('folders of the server cannot be read', async () => {
    for (const url of ['/appsettings.json', '/App_Data/keys/', '/..%2fappsettings.json', '/uploads/..%2f..%2fappsettings.json', '/.git/config', '/MedyxHMS.lic', '/logs/', '/web.config']) { const r = await get(stranger.request, url), t = await r.text(); if (r.status() === 200 && /ConnectionStrings|\[core\]|<configuration|encryptedKey/i.test(t)) throw new Error(url); }
  });

  // ── Headers ──
  await attempt('the program does not tell its name, and scripts from elsewhere are checked', async () => {
    const r = await get(stranger.request, '/Account/Login'), h = r.headers(); if (h.server || h['x-powered-by']) throw new Error('server header');
    if (/unsafe-eval/.test(h['content-security-policy']) || !/object-src 'none'/.test(h['content-security-policy'])) throw new Error(h['content-security-policy']);
    if (/script-src[^;]*unsafe-inline/.test(h['content-security-policy'])) throw new Error('inline scripts are allowed');
    const outside = (await r.text()).match(/<(?:script|link)[^>]+(?:src|href)="https?:[^>]+>/); if (outside) throw new Error(outside[0]);
  });
  await attempt('a script or handler that gets into a page does not run', async () => {
    const page = await stranger.newPage(); await page.goto(base + '/Account/Login');
    await page.evaluate(() => { const s = document.createElement('script'); s.textContent = 'window.hacked = 1'; document.body.append(s); const d = document.createElement('div'); d.innerHTML = '<img src="/nothing.png" onerror="window.hacked = 2"><button id="x1" onclick="window.hacked = 3">x</button><button id="x2" data-call="eval" data-args="window.hacked = 4">x</button>'; document.body.append(d); document.getElementById('x1').click(); document.getElementById('x2').click(); });
    await page.waitForTimeout(600); const hacked = await page.evaluate(() => window.hacked); await page.close(); if (hacked) throw new Error('ran: ' + hacked);
    const numbers = new Set(); for (let i = 0; i < 3; i++) numbers.add((await get(stranger.request, '/Account/Login')).headers()['content-security-policy'].match(/nonce-([^']+)/)[1]); if (numbers.size !== 3) throw new Error('the number is repeated');
  });

  // ── The portal ──
  await attempt('a patient can ask for and download the own information only', async () => {
    await visit(patient, '/PatientPortal/Settings/Privacy');
    const [file] = await Promise.all([patient.waitForEvent('download'), patient.locator('form[action*="DownloadMyInformation"] button').click()]);
    if (!/\.xlsx$/.test(file.suggestedFilename())) throw new Error(file.suggestedFilename());
    await patient.selectOption('#kind', { index: 0 }); await patient.fill('#details', 'Synthetic request: please correct my street.');
    await Promise.all([patient.waitForNavigation(), patient.locator('form[action*="AskPrivacy"] button').click()]);
    if (!/Your request was sent/.test(await patient.locator('body').innerText())) throw new Error('not sent');
    sql("DELETE FROM PrivacyRequests WHERE Details LIKE 'Synthetic request:%'");
  });
  await attempt('forged fields do not change somebody else\'s record', async () => {
    const other = one("SELECT TOP 1 CONCAT(Id,'|',ISNULL(Phone,'')) FROM Patients WHERE ISNULL(UserId,'')<>(SELECT Id FROM AspNetUsers WHERE Email='patient.uat@hospital.com') ORDER BY Id"), [id, phone] = other.split('|');
    await visit(patient, '/PatientPortal/Settings'); await postAs(patient, '/PatientPortal/Settings/Update', { 'Patient.Id': id, 'Patient.Phone': '000 111', 'Notices.UserId': 'x' });
    if (one(`SELECT ISNULL(Phone,'') FROM Patients WHERE Id=${id}`) !== phone) throw new Error('changed');
  });

  check('no server errors', ![admin, doctor, patient].some(p => p.problems.some(x => /^HTTP 5/.test(x))), [admin, doctor, patient].flatMap(p => p.problems).join('; '));
  await browser.close(); finish('attack');
})().catch(e => { console.error(e); process.exit(2); });
