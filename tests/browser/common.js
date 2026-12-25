// Shared by the browser tests. They run against a COPY of the database only (see README.md).
const fs = require('fs'), path = require('path');
const crypto = require('crypto');
const { chromium, firefox } = require('playwright');
const root = path.join(__dirname, '..', '..');
// MEDYX_RESULTS gives a second run at the same time a folder of its own.
const resultsDir = process.env.MEDYX_RESULTS || path.join(__dirname, 'results');
const base = process.env.MEDYX_URL || 'http://localhost:5600';
if (!/^http:\/\/(localhost|127\.0\.0\.1):/.test(base) || /:5000\b/.test(base)) throw new Error('These tests create records. Point MEDYX_URL at a local test copy.');

// The password of the seeded UAT accounts is read from the seed itself, so it is written down in one place only.
const password = process.env.MEDYX_TEST_PASSWORD || fs.readFileSync(path.join(root, 'Services/Implementations/DatabaseInitializer.cs'), 'utf8').match(/CreateAsync\(user, "(UatRole[^"]+)"/)[1];

const results = [];
function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail: String(detail ?? '').replace(/\s+/g, ' ').slice(0, 300) });
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok || !detail ? '' : '  -> ' + results.at(-1).detail}`);
  return !!ok;
}
async function attempt(name, work) { try { const d = await work(); check(name, d !== false, d === false ? 'condition not met' : ''); } catch (e) { check(name, false, e.message.split('\n').slice(0, 3).join(' | ')); } }
function finish(suite) {
  const failed = results.filter(r => !r.ok).length;
  fs.mkdirSync(resultsDir, { recursive: true });
  fs.writeFileSync(path.join(resultsDir, suite + '.json'), JSON.stringify({ suite, finished: new Date().toISOString(), passed: results.length - failed, failed, results }, null, 1));
  console.log(`\n${suite}: ${results.length - failed} passed, ${failed} failed`);
  process.exitCode = failed ? 1 : 0;
}

// Administrators must use two-step sign-in. The test admin enrols like a person would; the key stays in results/ (not in git).
const keyFile = role => path.join(resultsDir, 'mfa-' + role.replace(/\W/g, '_') + '.txt');
function code(secret) {
  const bits = [...secret.replace(/=|\s/g, '').toUpperCase()].map(c => 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'.indexOf(c).toString(2).padStart(5, '0')).join('');
  const key = Buffer.from(bits.match(/.{8}/g).map(b => parseInt(b, 2)));
  const counter = Buffer.alloc(8); counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000)));
  const h = crypto.createHmac('sha1', key).update(counter).digest(), o = h[19] & 15;
  return String((h.readUInt32BE(o) & 0x7fffffff) % 1e6).padStart(6, '0');
}
// A code works only once, so the same account waits for the next one when it signs in again soon.
const usedFile = role => keyFile(role) + '.used';
async function freshCode(page, role, secret) {
  // Claimed with a file that can be made only once, so suites running side by side never use the same code.
  for (;;) {
    const now = code(secret), step = Math.floor(Date.now() / 30000), claim = `${usedFile(role)}-${step}`;
    try {
      fs.writeFileSync(claim, '', { flag: 'wx' });
      for (const f of fs.readdirSync(path.dirname(claim))) { const m = f.match(/\.used-(\d+)$/); if (m && Number(m[1]) < step - 4) fs.rmSync(path.join(path.dirname(claim), f), { force: true }); }
      return now;
    } catch (e) { if (e.code !== 'EEXIST') throw e; await page.waitForTimeout(1000); }
  }
}
async function twoSteps(page, role) {
  fs.mkdirSync(resultsDir, { recursive: true });
  if (page.url().includes('VerifyMFA')) {
    if (!fs.existsSync(keyFile(role))) throw new Error(role + ': two-step sign-in was set up by another test copy; its key is not here');
    await page.fill('[name=Code]', await freshCode(page, role, fs.readFileSync(keyFile(role), 'utf8')));
  } else if (page.url().includes('EnableMFA')) {
    const secret = (await page.locator('code.user-select-all').innerText()).trim();
    fs.writeFileSync(keyFile(role), secret);
    await page.fill('[name=code]', await freshCode(page, role, secret));
  } else return;
  await Promise.all([page.waitForNavigation(), page.locator('form:has([name=Code]), form:has([name=code])').locator('button[type=submit]').first().click()]);
  // After the first set-up the recovery codes are shown under an address that also has MFA in it.
  if (/MFA/.test(page.url()) && await page.locator('form [name=Code], form [name=code]').count()) throw new Error(role + ': the two-step code was not accepted');
}
// Opens a page; waits when the application says there are too many requests.
async function visit(page, url) {
  for (let i = 0; ; i++) {
    let response;
    // In Firefox a button pressed before may start its own page change a moment later and stop this one: ask again, at most three times.
    for (let again = 0; !response; again++)
      try { response = await page.goto(url.startsWith('http') ? url : base + url, { waitUntil: 'load', timeout: 45000 }); }
      catch (e) { if (again === 3 || !/interrupted by another navigation/.test(e.message)) throw e; await page.waitForLoadState().catch(() => {}); }
    if (response.status() !== 429 || i === 8) return response;
    await page.waitForTimeout(10000); page.problems.length = 0;
  }
}

async function signIn(browser, role, options = {}) {
  // Firefox has no phone mode; the size of the screen and touch stay.
  if (isFirefox) { options = { ...options }; delete options.isMobile; }
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, ...options });
  await context.addInitScript(realForms);
  // The print window of Firefox waits for a person, without a screen too. The call is noted, nothing is printed.
  if (isFirefox) await context.addInitScript(() => { window.print = () => console.info('print window opened'); });
  const page = await context.newPage();
  page.problems = [];
  page.on('pageerror', e => page.problems.push('script error: ' + e.message));
  page.on('console', m => { if (m.type() === 'error') page.problems.push('console: ' + m.text()); });
  page.on('response', r => { if (r.status() >= 500 && r.url().startsWith(base)) page.problems.push(`HTTP ${r.status()} ${r.url()}`); });
  await visit(page, '/Account/Login');
  await page.fill('#emailInput', role.includes('@') ? role : role + '.uat@hospital.com');
  await page.fill('#passwordInput', password);
  await page.click('#checkRolesBtn');
  // Polled from here: the page's content security policy does not allow evaluated strings.
  for (let i = 0; i < 100; i++) {
    if (!page.url().includes('/Account/Login')) break;
    const state = await page.evaluate(() => ['hospitalStep', 'ajaxError'].some(id => document.getElementById(id) && !document.getElementById(id).classList.contains('d-none'))).catch(() => false);
    if (state) break;
    await page.waitForTimeout(300);
  }
  await page.waitForLoadState('load');
  if (page.url().includes('/Account/Login')) {
    if (!await page.locator('#hospitalStep').isVisible()) throw new Error(`${role}: sign-in stopped: ` + (await page.locator('.alert:visible, .validation-summary-errors:visible, #ajaxError:visible').allTextContents()).join(' ').replace(/\s+/g, ' ').trim() + ` (${page.url()}) ${page.problems.join(' ; ')}`);
    await page.locator('#hospitalStep input[type=radio]').first().check();
    await page.locator('#hospitalStep button:visible').last().click();
    await page.waitForURL(u => !u.pathname.startsWith('/Account/Login'), { timeout: 30000 });
  }
  await twoSteps(page, role);
  await visit(page, '/');
  if (role === 'admin' || role === 'superadmin') { await visit(page, '/Dashboard'); await twoSteps(page, role); }
  page.setDefaultTimeout(8000);
  return page;
}
const local = d => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);

// Fills the named fields of one form and sends it.
async function send(page, action, fields, button) {
  const form = page.locator(action === 'main' ? 'main form[method=post]' : `form[action*="${action}"]`).first();
  await form.waitFor({ state: 'attached' });
  await form.evaluate(f => { for (let e = f.parentElement; e; e = e.parentElement) { if (e.tagName === 'DETAILS') e.open = true; if (e.classList?.contains('tab-pane')) bootstrap.Tab.getOrCreateInstance(document.querySelector(`[data-bs-target="#${e.id}"]`)).show(); } });
  await page.waitForTimeout(250);
  for (const [name, value] of Object.entries(fields)) {
    const f = form.locator(`[name="${name}"]:not([disabled])`).first();
    const kind = await f.evaluate(e => e.type);
    if (kind === 'checkbox') await f.setChecked(!!value);
    else if (kind === 'select-one') { if (value && value.first) await f.selectOption({ index: 1 }); else await f.selectOption(typeof value === 'object' ? value : String(value)); }
    else if (kind === 'hidden') await f.evaluate((e, v) => e.value = v, String(value));
    else await f.fill(String(value));
  }
  await Promise.all([page.waitForLoadState('load'), page.waitForNavigation({ timeout: 30000 }), (button ? form.locator(button) : form.locator('button[type=submit]')).first().click()]);
  return message(page);
}
async function pick(page, scope, text) {
  const box = page.locator(`${scope} [data-patient-picker]`).first();
  await box.locator('input[type=text]').fill(text);
  await box.locator('.picker-list button').first().click();
}
// A decision-support rule on its way into force: written and tested by one doctor, approved by another. tests: [fields, must alert]
async function ruleInForce(author, approver, type, fields, tests) {
  await visit(author, '/DecisionSupport/Rules'); await author.selectOption('#rtp', type);
  has(await send(author, 'AddRule', fields), 'draft');
  const url = author.url();
  for (const [input, alert] of tests) has(await send(author, 'TestRule', { scenario: 'Scenario ' + JSON.stringify(input), ...input, expectAlert: String(alert) }), 'Test passed');
  await visit(approver, url); has(await send(approver, 'ApproveRule', { ApprovingAuthority: 'Automated test, not clinical' }), 'approved');
  return url;
}
const has = (text, part) => { if (!text.includes(part)) throw new Error(`expected "${part}", got "${text.slice(0, 260)}"`); };

// Looks up or prepares rows in the test copy. Never in the real database.
const database = process.env.MEDYX_DB || 'MedyxHMS_Upgrade';
// With whole = true a single long value (JSON) comes back uncut and in UTF-8.
function sql(query, whole) {
  if (database.toLowerCase() === 'medyxhms') throw new Error('MEDYX_DB must name a test copy.');
  return require('child_process').execFileSync('sqlcmd', ['-S', process.env.MEDYX_SQL || '.\\SQLEXPRESS', '-E', '-C', '-I', '-d', database, ...(whole ? ['-y', '0', '-f', 'o:65001'] : ['-h', '-1', '-w', '65535', '-W']), '-b', '-Q', 'SET NOCOUNT ON; ' + query], { encoding: 'utf8', maxBuffer: 1 << 28 }).trim();
}

// MEDYX_BROWSER: chrome, msedge or firefox. Firefox is the ordinary one of Mozilla; MEDYX_FIREFOX names its firefox.exe when it is not installed.
const isFirefox = process.env.MEDYX_BROWSER === 'firefox';
const launch = (options = {}) => isFirefox
  ? firefox.launch({ channel: 'moz-firefox', executablePath: process.env.MEDYX_FIREFOX || undefined, headless: true, firefoxUserPrefs: options.camera ? { 'media.navigator.streams.fake': true, 'media.navigator.permission.disabled': true, 'media.peerconnection.ice.loopback': true } : {} })
  : chromium.launch({ channel: process.env.MEDYX_BROWSER || 'chrome', headless: true, args: options.camera ? ['--use-fake-device-for-media-stream', '--use-fake-ui-for-media-stream'] : [] });
const open = () => { freeBeds(); return launch(); };
// Every run leaves its synthetic beds on Cleaning. Old ones are made free again, or there is none left some day.
function freeBeds() { try { sql("UPDATE Beds SET Status = 'Available', PatientId = NULL WHERE Status = 'Cleaning' AND BedNumber LIKE 'Synthetic%' AND ISNULL(LastUpdated, '2000-01-01') < DATEADD(minute, -5, GETDATE())"); } catch { /* no database at hand */ } }
const message = async page => (await page.locator('.alert:visible').allTextContents()).map(t => t.trim().replace(/\s+/g, ' ')).join(' | ');
// In a form with a field called "method" or "action", form.method is that field. This gives every page the real ones.
const realForms = () => { for (const name of ['method', 'action', 'enctype']) { const d = Object.getOwnPropertyDescriptor(HTMLFormElement.prototype, name); window['form_' + name] = f => d.get.call(f); } };

module.exports = { realForms, mfaCode: code, resultsDir, base, launch, isFirefox, open, signIn, check, attempt, finish, message, visit, send, pick, has, local, results, root, sql, password, ruleInForce };
