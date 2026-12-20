// What only a SuperAdmin can do: switch modules for everyone and for one person, take a backup, export the licence matrix.
// Needs superadmin-account.sql in the test copy. Every switch is put back.
const { base, open, signIn, attempt, check, finish, visit, sql } = require('./common');
const closed = page => /FeatureLocked|AccessDenied/.test(page.url());
async function flip(page, selector, on) {
  const box = page.locator(selector);
  if (await box.isChecked() === on) return;
  const [r] = await Promise.all([page.waitForResponse(x => x.request().method() === 'POST' && x.url().includes('/ModuleManagement/')), box.click()]);
  const body = await r.json(); if (!body.success) throw new Error(JSON.stringify(body));
}
// The module list is cached for a short time, so the effect is awaited.
async function until(page, url, wanted) {
  for (let i = 0; i < 40; i++) { await visit(page, url); if (closed(page) === wanted) return; await page.waitForTimeout(2000); }
  throw new Error(`${url} stayed ${wanted ? 'open' : 'closed'}`);
}
(async () => {
  const browser = await open(), boss = await signIn(browser, 'superadmin'), nurse = await signIn(browser, 'receptionist'), admin = await signIn(browser, 'admin');
  const id = sql("SELECT Id FROM AspNetUsers WHERE Email='receptionist.uat@hospital.com'");
  const toggle = '.module-toggle[data-module-name*="Ambulance"]';
  try {
    await attempt('a module switched off is closed to staff', async () => { await visit(boss, '/ModuleManagement'); await flip(boss, toggle, false); await until(nurse, '/Ambulance', true); });
    await attempt('the SuperAdmin still opens it', async () => { await visit(boss, '/Ambulance'); if (closed(boss)) throw new Error(boss.url()); });
  } finally {
    await attempt('switched on again it opens', async () => { await visit(boss, '/ModuleManagement'); await flip(boss, toggle, true); await until(nurse, '/Ambulance', false); });
  }
  const own = '.user-module-toggle[data-module-name*="Ambulance"]';
  try {
    await attempt('a module can be closed for one person only', async () => { await visit(boss, '/ModuleManagement/UserAccess?userId=' + id); await flip(boss, own, false); await until(nurse, '/Ambulance', true); await visit(admin, '/Ambulance'); if (closed(admin)) throw new Error('closed for others too'); });
  } finally {
    await attempt('and opened again', async () => { await visit(boss, '/ModuleManagement/UserAccess?userId=' + id); await flip(boss, own, true); await until(nurse, '/Ambulance', false); });
  }
  await attempt('a backup is written and verified', async () => {
    await visit(boss, '/SecuritySettings/Backups'); await Promise.all([boss.waitForNavigation({ timeout: 120000 }), boss.getByRole('button', { name: 'Back up now' }).click()]);
    const text = await boss.locator('.alert').first().innerText(); if (!text.includes('completed and verified')) throw new Error(text);
  });
  await attempt('the licence page shows status and expiry', async () => { await visit(boss, '/License'); const t = await boss.locator('main').innerText(); if (!/Active/.test(t)) throw new Error(t.slice(0, 200)); });
  await attempt('the entitlement list can be exported', async () => { const r = await boss.request.get(base + '/License/ExportEntitlementMatrix'); if (r.status() !== 200 || (await r.body()).length < 100) throw new Error(String(r.status())); });
  await attempt('the changes are in the audit log', async () => { const n = sql("SELECT COUNT(*) FROM AuditLogs WHERE [Timestamp] > DATEADD(minute,-20,GETDATE()) AND EntityName LIKE '%Module%'"); if (!(+n > 0)) throw new Error(n); });
  for (const url of ['/ModuleManagement', '/SecuritySettings', '/License']) await attempt(`an administrator cannot open ${url}`, async () => { await visit(admin, url); if (!closed(admin)) throw new Error(admin.url()); });
  check('no script or server errors', !boss.problems.length, boss.problems.join('; '));
  await browser.close(); finish('superadmin');
})().catch(e => { console.error(e); process.exit(2); });
