// Shared by the browser tests. They run against a COPY of the database only (see README.md).
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const root = path.join(__dirname, '..', '..');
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
  fs.mkdirSync(path.join(__dirname, 'results'), { recursive: true });
  fs.writeFileSync(path.join(__dirname, 'results', suite + '.json'), JSON.stringify({ suite, finished: new Date().toISOString(), passed: results.length - failed, failed, results }, null, 1));
  console.log(`\n${suite}: ${results.length - failed} passed, ${failed} failed`);
  process.exitCode = failed ? 1 : 0;
}

async function signIn(browser, role, options = {}) {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, ...options });
  const page = await context.newPage();
  page.problems = [];
  page.on('pageerror', e => page.problems.push('script error: ' + e.message));
  page.on('console', m => { if (m.type() === 'error') page.problems.push('console: ' + m.text()); });
  page.on('response', r => { if (r.status() >= 500 && r.url().startsWith(base)) page.problems.push(`HTTP ${r.status()} ${r.url()}`); });
  await page.goto(base + '/Account/Login');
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
    const error = await page.locator('#ajaxError:visible').textContent().catch(() => null);
    if (error) throw new Error(`${role}: ${error.trim()}`);
    await page.locator('#hospitalStep input[type=radio]').first().check();
    await page.locator('#hospitalStep button:visible').last().click();
    await page.waitForURL(u => !u.pathname.startsWith('/Account/Login'), { timeout: 30000 });
  }
  return page;
}
const open = (browser) => chromium.launch({ channel: process.env.MEDYX_BROWSER || 'chrome', headless: true });
const message = async page => (await page.locator('.alert:visible').allTextContents()).map(t => t.trim().replace(/\s+/g, ' ')).join(' | ');
module.exports = { base, open, signIn, check, attempt, finish, message, results, root };
