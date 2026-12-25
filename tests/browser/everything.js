// Goes through the whole program as one role: opens every page it can reach by links, presses every button that does not
// send a form, and then sends every form with plausible values. Reports pages that fail, buttons that do nothing and
// forms that end in a server error. Changes many records: only for a test copy (see common.js).
//   ROLES=admin,doctor node everything.js      PAGES=400 limits the pages per role
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, finish, visit, sql } = require('./common');
const roles = (process.env.ROLES || 'doctor,nurse,receptionist,accountant,pharmacist,lab,pathologist,radiologist,patient,admin,superadmin').split(',');
const limit = +(process.env.PAGES || 500);
// Never pressed or sent: it would end the session, lock the test account or touch the machine.
const skipUrl = /Logout|\/Account\/(ForceChangePassword|DisableMFA|EnableMFA|CompleteMFASetup|VerifyMFA)|Download|Export|Pdf|Excel|\/Backups?\b|PrintTest|\/uploads\/|Synthetic/i;
const skipForm = /Logout|MFA|ChangePassword|ResetPassword|Backup|ModuleManagement|SecuritySettings|\/License|SelectHospital|\/Hospital\/Switch|Deactivate|\/Staff\/Delete|\/Account\/|TestConnection|Smtp|Printer|RunRetention|Purge|DeleteMyHistory|WithdrawConsent|SaveRole|UpdateRole|Permission|UserAccess|PatientPortal\/Account/i;
// AXE=1 also checks each page once for accessibility (WCAG A and AA).
const axe = process.env.AXE ? fs.readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8') : null;
const template = u => { const x = new URL(u, base); return x.pathname.replace(/\/\d+(?=\/|$)/g, '/#').replace(/\/[0-9a-f]{8}-[0-9a-f-]{27}/gi, '/#').toLowerCase().replace(/\/$/, '') + '?' + [...x.searchParams.keys()].sort().join('&'); };

// What the database wrote down about this person since the given entry: the proof that a form saved something.
const lastEntry = () => Number(sql('SELECT ISNULL(MAX(Id), 0) FROM AuditLogs'));
const saved = (role, since) => sql(`SELECT CONCAT(l.Action, ' ', l.EntityName, CASE WHEN l.Action = 'SAVE' THEN CONCAT(' [', LEFT(REPLACE(REPLACE(SUBSTRING(l.NewValues, CHARINDEX(': ', l.NewValues) + 2, 160), CHAR(10), ' '), CHAR(13), ' '), 160), ']') ELSE '' END) FROM AuditLogs l JOIN AspNetUsers u ON u.Id = l.UserId WHERE l.Id > ${since} AND u.Email = '${role}.uat@hospital.com' AND l.Action NOT LIKE 'LOG%' ORDER BY l.Id`).split(/\r?\n/).filter(Boolean).slice(0, 4);

async function pressAll(page, url, out) {
  // Buttons and "#" links that do not send a form. A press counts when anything at all follows.
  const mark = () => page.evaluate(() => {
    let n = 0; const list = [];
    for (const e of document.querySelectorAll('main button, main a[href="#"], main a:not([href]), main [data-call]:not(input, select, textarea), main [data-do], main input[type=button], .content-wrapper button')) {
      if (e.dataset.press) continue;
      if (e.matches('.nav-link.active, .active[data-bs-toggle], [class*=fc-], [class*=fc-] *')) continue; // the open tab; the calendar's own buttons
      const sends = e.matches('button') && e.form && (e.type === 'submit');
      if (sends || e.disabled || e.getAttribute('aria-disabled') === 'true' || e.closest('form[action*="Logout"]') || !e.offsetParent || e.matches('input[type=submit]') || e.matches('a[href]:not([href="#"])')) continue;
      e.dataset.press = ++n; list.push([n, (e.innerText || e.title || e.getAttribute('aria-label') || e.id || e.className).trim().replace(/\s+/g, ' ').slice(0, 60), e.className + ' ' + (e.getAttribute('data-bs-dismiss') || '')]);
    }
    return list;
  });
  const key = template(url); let buttons = await mark(); const seen = new Set();
  for (const [n, name, css] of buttons) {
    const id = name.replace(/\d+/g, '#'); if (seen.has(id) || out.pressed.has(key + id)) continue; seen.add(id); out.pressed.add(key + id);
    if (/Calendar/.test(url) && name === 'Today') continue; // it already shows today
    if (/delete|remove|deactivate/i.test(name) && /\/Staff|\/Users|\/Hospital/.test(url)) continue;
    let happened = false, said = '';
    const effects = new Set(), yes = r => { happened = true; effects.add('asks the server: ' + r.method() + ' ' + new URL(r.url()).pathname.replace(/\/\d+/g, '/#')); }, tab = () => { happened = true; effects.add('opens a window'); }, file = () => { happened = true; effects.add('downloads a file'); };
    const dialog = d => { happened = true; said = d.message(); effects.add('asks: ' + said.slice(0, 80)); d.dismiss().catch(() => {}); };
    page.on('dialog', dialog); page.on('request', yes); page.context().on('page', tab); page.on('download', file);
    const before = page.problems.length;
    try {
      await page.evaluate(() => {
        window.__n = 0; window.__p = 0; window.print = () => { window.__n++; window.__p++; };
        window.__o?.disconnect(); window.__o = new MutationObserver(m => { window.__n += m.length; }); window.__o.observe(document.documentElement, { subtree: true, childList: true, attributes: true, characterData: true });
        window.__v = [...document.querySelectorAll('input,select,textarea')].map(e => e.value + e.checked).join('|'); window.__y = scrollY; window.__f = document.activeElement;
      });
      await page.locator(`[data-press="${n}"]`).click({ timeout: 2500 });
      await page.waitForTimeout(250);
      if (!happened) happened = await page.evaluate(() => window.__n === undefined || window.__n > 0 || window.__v !== [...document.querySelectorAll('input,select,textarea')].map(e => e.value + e.checked).join('|') || window.__y !== scrollY || (document.activeElement !== window.__f && /INPUT|SELECT|TEXTAREA/.test(document.activeElement.tagName))).catch(() => true);
      out.presses++;
      if (happened && !effects.size) effects.add(await page.evaluate(() => window.__p ? 'prints' : document.querySelector('.modal.show, dialog[open], .offcanvas.show') ? 'opens a dialog' : document.querySelector('.dropdown-menu.show') ? 'opens a menu' : 'changes the page').catch(() => 'goes to another page'));
      out.controls.push({ on: key, name, effect: happened ? [...effects].slice(0, 3).join('; ') : 'NOTHING' });
      if (!happened) out.dead.push(`${url} "${name}"`);
      if (/would be implemented|not implemented|coming soon/i.test(said)) out.dead.push(`${url} "${name}" says: ${said.slice(0, 80)}`);
      if (page.problems.slice(before).some(p => /429/.test(p))) { page.problems.length = before; await page.waitForTimeout(20000); }
      if (page.problems.length > before) out.bad.push(`${url} "${name}": ${page.problems.slice(before).join('; ').slice(0, 250)}`);
    } catch (e) { out.controls.push({ on: key, name, effect: 'NOT PRESSED: ' + e.message.split('\n')[0].slice(0, 80) }); if (!/Timeout|intercepts|not visible|detached/.test(e.message)) out.bad.push(`${url} "${name}": ${e.message.split('\n')[0]}`); }
    page.off('dialog', dialog); page.off('request', yes); page.context().off('page', tab); page.off('download', file);
    for (const p of page.context().pages()) if (p !== page) await p.close().catch(() => {});
    page.problems.length = 0;
    await visit(page, url); await mark();
  }
}

// Sends one form from inside the page, like the browser does, and returns the status.
// A hidden patient field is filled as if somebody had been picked. The form is found by its address: its place changes when others vanish.
const sendForm = (page, index, action, patient) => page.evaluate(async ([index, action, patient]) => {
  const same = a => new URL(a, location.href).pathname.replace(/\/\d+(?=\/|$)/g, ''), all = [...document.querySelectorAll('main form, .content-wrapper form')], f = all[index] && same(form_action(all[index])) === same(action) ? all[index] : all.find(x => same(form_action(x)) === same(action)); if (!f) return null;
  const day = new Date(Date.now() + 864e5 * 3).toISOString().slice(0, 10);
  for (const e of f.elements) {
    if (e.type === 'hidden' && /PatientId$/.test(e.name) && (!e.value || e.value === '0')) e.value = patient;
    if (e.type === 'number' && e.value === '0' && !/age|day|discount|tax|charge|fee/i.test(e.name)) e.value = '1';
    if (e.name === 'Website') continue; // the trap for robots on the booking page
    if (!e.name || e.type === 'hidden' || e.disabled || e.type === 'file') continue;
    if (e.tagName === 'SELECT') { if (!e.value) { const o = [...e.options].find(o => o.value); if (o) e.value = o.value; } continue; }
    if (e.type === 'checkbox') continue; if (e.type === 'radio') { if (![...f.elements].some(x => x.name === e.name && x.checked)) e.checked = true; continue; }
    if (e.value) continue;
    e.value = { number: e.min && +e.min > 0 ? e.min : '1', date: day, 'datetime-local': day + 'T10:00', time: '10:00', email: 'synthetic@example.com', tel: '03001234567', url: 'https://example.com', month: day.slice(0, 7) }[e.type] ?? ('Synthetic ' + e.name.split('.').pop()).slice(0, e.maxLength > 0 ? e.maxLength : 60);
  }
  const body = new FormData(f), multi = form_enctype(f) === 'multipart/form-data';
  const r = await fetch(form_action(f), { method: 'POST', body: multi ? body : new URLSearchParams([...body].filter(([, v]) => typeof v === 'string')), headers: { Accept: 'text/html' } });
  const t = await r.text(); const m = t.match(/<title>([^<]*)/);
  const answer = new DOMParser().parseFromString(t, 'text/html'), says = [...answer.querySelectorAll('.alert, .validation-summary-errors li, .field-validation-error, .text-danger')].map(e => e.textContent.trim().replace(/\s+/g, ' ')).filter(x => x.length > 2).slice(0, 3).join(' | ').slice(0, 200);
  return { says, fields: [...f.elements].filter(e => e.name && e.type !== 'hidden').length, status: r.status, url: r.url, title: m ? m[1].trim() : '', crash: /An unhandled exception|SqlException|NullReferenceException|See the inner exception|Object reference not set/.test(t) ? (t.match(/[^<>]{0,120}(SqlException|NullReferenceException|inner exception|Object reference not set)[^<>]{0,160}/) || [''])[0] : '' };
}, [index, action, patient]);

(async () => {
  const browser = await open(), report = {}, patient = sql('SELECT TOP 1 Id FROM Patients p WHERE IsActive = 1 AND UserId IS NULL AND NOT EXISTS (SELECT 1 FROM IPDAdmissions i WHERE i.PatientId = p.Id) ORDER BY Id DESC');
  for (const role of roles) {
    const out = report[role] = { pages: 0, presses: 0, forms: 0, bad: [], dead: [], visited: [], pressed: new Set(), links: [], controls: [], onPages: {} };
    let page; try { page = await signIn(browser, role); } catch (e) { check(`${role}: sign in`, false, e.message); continue; }
    const start = role === 'patient' ? ['/PatientPortal/Dashboard', '/PatientPortal/Settings', '/PatientPortal/Settings/Security'] : ['/'];
    const from = {}, queue = [...start], seen = new Map(), forms = new Map();
    const links = () => page.evaluate(() => [...document.querySelectorAll('a[href]')].map(a => ({ h: a.getAttribute('href'), t: a.innerText.trim().slice(0, 40), main: !!a.closest('main, footer, .content-wrapper'), does: !!(a.onclick || a.dataset.bsToggle || a.dataset.bsTarget || a.dataset.bsDismiss || a.getAttribute('role')) })));
    while (queue.length && out.pages < limit) {
      const url = queue.shift(), key = template(url);
      if ((seen.get(key) || 0) >= 2) continue; seen.set(key, (seen.get(key) || 0) + 1);
      page.problems.length = 0; let r;
      try { r = await visit(page, url); } catch (e) { if (!/Download is starting|ERR_ABORTED/.test(e.message)) out.bad.push(`${url}: ${e.message.split('\n')[0]}`); continue; }
      out.pages++;
      const here = page.url().replace(base, '');
      if (r.status() >= 400) out.bad.push(`${url}: status ${r.status()}`);
      else if (/AccessDenied|FeatureLocked/.test(here)) out.bad.push(`${url}: offered but closed (${here.split('?')[0]}), from ${from[url]}`);
      page.problems = page.problems.filter(p => !/429/.test(p)); if (page.problems.length) out.bad.push(`${url}: ${[...new Set(page.problems)].join('; ').slice(0, 300)}`);
      const first = !out.visited.some(v => v.key === key); out.visited.push({ key, url, status: r.status(), title: await page.title().catch(() => ''), ms: await page.evaluate(() => Math.round(performance.getEntriesByType('navigation')[0].loadEventEnd)).catch(() => null) });
      if (axe && first && r.status() === 200) { await page.evaluate(() => Promise.race([Promise.all(document.getAnimations().map(a => a.finished.catch(() => 0))), new Promise(r => setTimeout(r, 2000))])); await page.evaluate(axe + ';0'); const v = await page.evaluate(() => axe.run(document, { runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'], resultTypes: ['violations'] }).then(r => r.violations.map(v => v.id + ' ' + v.nodes[0].html.slice(0, 160)))); for (const x of v) out.bad.push(`${url}: accessibility ${x}`); }
      const text = await page.evaluate(() => document.querySelector('main, .content-wrapper')?.innerText || document.body.innerText).catch(() => '');
      const odd = text.match(/.{0,50}(coming soon|not implemented|will be implemented|placeholder|lorem ipsum|undefined|NaN\b|\[object Object\]|System\.Collections|Models\.[A-Z]\w+).{0,60}/i); if (odd && !/Chatbot|Audit/i.test(url)) out.bad.push(`${url}: text "${odd[0].trim()}"`);
      if (first) out.onPages[key] = await page.evaluate(() => { const all = [...document.querySelectorAll('main button, main input[type=button], main input[type=submit], .content-wrapper button')]; return { buttons: all.length, switchedOff: all.filter(b => b.disabled).map(b => (b.innerText || b.title || b.getAttribute('aria-label') || '').trim().slice(0, 40)), links: document.querySelectorAll('main a[href], .content-wrapper a[href]').length, forms: document.querySelectorAll('main form').length, fields: document.querySelectorAll('main input:not([type=hidden]), main select, main textarea').length }; }).catch(() => null);
      for (const a of await links().catch(() => [])) {
        if (a.h === '#' && !a.does && a.main) out.dead.push(`${url} link "${a.t}" goes nowhere`);
        if (!a.h || /^(#|mailto:|tel:|javascript:|https?:)/i.test(a.h) && !a.h.startsWith(base)) continue;
        const u = new URL(a.h, page.url()); const rel = u.pathname + u.search; if (!skipUrl.test(rel) && (seen.get(template(rel)) || 0) < 2) { from[rel] ??= `${here} "${a.t}"`; queue.push(rel); }
      }
      const found = await page.evaluate(() => [...document.querySelectorAll('main form, .content-wrapper form')]
        // A dialog whose form gets its record from the button that opens it cannot be sent on its own.
        .map((f, i) => [i, f.closest('.modal') && (!f.getAttribute('action') || [...f.querySelectorAll('input[type=hidden]')].some(h => /id$/i.test(h.name) && !h.value)) ? 'dialog' : form_method(f), form_action(f)])).catch(() => []);
      for (const [i, method, action] of found) if (method === 'post' && !skipForm.test(action) && !forms.has(template(action))) forms.set(template(action), [here, i, action]);
      await pressAll(page, url, out).catch(e => out.bad.push(`${url}: pressing: ${e.message.split('\n')[0]}`));
    }
    for (const [key, [url, i, action]] of process.env.FORMS === '0' ? [] : forms) {
      try {
        await visit(page, url); const since = lastEntry(), r = await sendForm(page, i, action, patient); if (!r) continue; out.forms++; (out.sent ??= []).push({ key, on: url, status: r.status, fields: r.fields, says: r.says, saved: saved(role, since) });
        if (r.status >= 500 || r.crash || [400, 404, 405, 415].includes(r.status)) out.bad.push(`form ${key} (on ${url}): ${r.status} ${r.crash.trim().slice(0, 260)}`);
      } catch (e) { out.bad.push(`form ${key} (on ${url}): ${e.message.split('\n')[0]}`); }
    }
    out.dead = [...new Set(out.dead)]; out.bad = [...new Set(out.bad)]; delete out.pressed;
    check(`${role}: ${out.pages} pages, ${out.presses} buttons pressed, ${out.forms} forms sent: all work`, !out.bad.length && !out.dead.length, `${out.bad.length} faults, ${out.dead.length} without effect`);
    fs.mkdirSync(resultsDir, { recursive: true }); fs.writeFileSync(path.join(resultsDir, `pressed-${role}.json`), JSON.stringify(out, null, 1));
    await page.context().close();
  }
  await browser.close(); finish('everything' + (process.env.ROLES ? '-' + roles.join('_') : ''));
})().catch(e => { console.error(e); process.exit(2); });
