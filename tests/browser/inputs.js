// Every form that adds something: sent empty, with far too long text, with values of the wrong kind, and twice.
// The answer must be a page with a message, never an error page. Leaves strange records: use a copy made for this test.
const { resultsDir } = require('./common');
const { base, open, signIn, attempt, check, finish, visit, sql } = require('./common');
const roles = (process.env.ROLES || 'admin,doctor,nurse,receptionist,accountant,pharmacist,lab,radiologist').split(',');
const fs = require('fs'), path = require('path');
const ADDS = /\/(Create|Add|New|Form|Book|Register|Generate|Request|Order|Record|Schedule|Transfer|Consume|Issue|Adjust|Upload)[A-Za-z]*(\/|\?|$)/i, NEVER = /Delete|Remove|Logout|Password|Mfa|Settings|Licen|Backup|Restore|Email|Sms|Send|Import/i;
(async () => {
  const browser = await open(), done = new Set(), bad = [], list = [];
  for (const role of roles) {
    const page = await signIn(browser, role), seen = new Set(), todo = ['/Dashboard'];
    while (todo.length && seen.size < 260) {
      const url = todo.shift(), key = url.split('?')[0].replace(/\/\d+(?=\/|$)/g, '/0'); if (seen.has(key)) continue; seen.add(key);
      const r = await visit(page, url).catch(() => null); if (!r || !r.ok() || !/html/.test(r.headers()['content-type'] || '')) continue;
      const found = await page.evaluate(() => ({ links: [...document.querySelectorAll('a[href]')].map(a => a.href), forms: [...document.querySelectorAll('main form')].filter(f => form_method(f) === 'post').map(f => ({ to: form_action(f), file: form_enctype(f) === 'multipart/form-data', fields: [...f.elements].filter(e => e.name).map(e => ({ name: e.name, type: e.type, value: e.type === 'checkbox' || e.type === 'radio' ? (e.checked ? e.value : null) : e.type === 'select-one' ? (e.value || [...e.options].map(o => o.value).find(Boolean) || '') : e.value })) })) }));
      for (const l of found.links) { const u = new URL(l); if (u.origin === base && !NEVER.test(u.pathname) && !/Download|Export|Print|Pdf|Logout/i.test(u.pathname)) todo.push(u.pathname + u.search); }
      for (const form of found.forms) {
        const to = new URL(form.to), name = to.pathname.replace(/\/\d+$/, ''); if (to.origin !== base || form.file || NEVER.test(name) || !ADDS.test(name + '/') || done.has(name)) continue; done.add(name); list.push(role + ' ' + name);
        const fixed = f => f.type === 'hidden', all = change => Object.fromEntries(form.fields.filter(f => f.value !== null).map(f => [f.name, fixed(f) ? f.value : change(f)]));
        const kinds = {
          empty: all(() => ''), long: all(f => /text|area|search|tel/.test(f.type) ? 'Überlang <b>x</b> ' + 'x'.repeat(6000) : f.value || (f.type === 'number' ? '1' : /date/.test(f.type) ? '2026-03-02' : 'x@example.com')),
          wrong: all(f => f.type === 'number' ? '99999999999999999999' : /date|time|month/.test(f.type) ? '0001-13-45' : /select/.test(f.type) ? '-1' : f.type === 'email' ? 'no address' : "' OR 1=1 --"), negative: all(f => f.type === 'number' ? '-5' : /date/.test(f.type) ? '9999-12-31' : f.value || 'Synthetic')
        };
        for (const [kind, fields] of Object.entries(kinds)) for (let i = 0; i < 6; i++) {
          const answer = await page.request.post(form.to, { form: fields, timeout: 45000 }).catch(e => ({ status: () => e.message.split('\n')[0] }));
          if (answer.status() === 429) { await page.waitForTimeout(8000); continue; }
          if (typeof answer.status() !== 'number' || answer.status() >= 500) bad.push(`${name} ${kind}: ${answer.status()}`); break;
        }
      }
    }
    await page.context().close(); console.log(role + ': ' + seen.size + ' pages, ' + done.size + ' forms so far');
  }
  fs.writeFileSync(path.join(resultsDir, 'inputs-forms.txt'), list.join('\n'));
  check(`${done.size} forms answer empty, too long, wrong and negative values without an error page`, done.size > 20 && !bad.length, bad.join(' ; ')); bad.forEach(b => console.log('  ' + b));

  await attempt('no price, stock or number of days below zero was saved', async () => {
    const below = sql("SELECT STRING_AGG(w, ', ') FROM (SELECT 'stock item' w FROM InventoryItems WHERE CurrentStock < 0 OR MinimumStock < 0 OR ReorderLevel < 0 OR UnitCost < 0 UNION ALL SELECT 'laboratory test' FROM LabTests WHERE Price < 0 OR PreparationTimeHours < 0 UNION ALL SELECT 'imaging test' FROM RadiologyTests WHERE Price < 0 OR PreparationTimeHours < 0 UNION ALL SELECT 'bed' FROM Beds WHERE DailyCharges < 0 UNION ALL SELECT 'leave type' FROM LeaveTypes WHERE DefaultDaysPerYear < 0) x");
    if (below && below.trim() !== 'NULL') throw new Error(below); return true;
  });
  await attempt('a double click on a form without a guard of its own sends it once', async () => {
    const page = await signIn(browser, 'receptionist'), last = 'Twice' + String(Date.now()).slice(-6); await visit(page, '/Patient/Create');
    for (const [k, v] of Object.entries({ FirstName: 'Synthetic', LastName: last, Phone: '03009000000', Email: last + '@example.com', DateOfBirth: '1980-01-01' })) await page.locator(`main [name="Patient.${k}"]`).fill(v);
    for (const s of await page.locator('main form select').all()) if (!await s.inputValue()) await s.selectOption({ index: 1 });
    await page.evaluate(() => { const b = [...document.querySelectorAll('main form button[type=submit]')].pop(); b.click(); b.click(); b.click(); }).catch(() => {}); await page.waitForTimeout(4000);
    const n = sql(`SELECT COUNT(*) FROM Patients WHERE LastName = '${last}'`).trim(); if (n !== '1') throw new Error(n + ' patients');
  });
  await attempt('an ambulance needs a number of its own, when added and when changed', async () => {
    const page = await signIn(browser, 'admin'), no = 'SYN-' + String(Date.now()).slice(-6), all = () => sql("SELECT CONCAT(COUNT(*), '|', COUNT(DISTINCT VehicleNumber), '|', SUM(CASE WHEN VehicleNumber = '' THEN 1 ELSE 0 END)) FROM AmbulanceVehicles").trim();
    const save = async (url, number) => { await visit(page, url); const form = await page.locator('main form[method=post]').first().evaluate(f => Object.fromEntries(new FormData(f))); return (await page.request.post(base + url, { form: { ...form, VehicleNumber: number }, maxRedirects: 0 })).status(); };
    if (await save('/Ambulance/Create', no) !== 302 || await save('/Ambulance/Create', no + 'B') !== 302) throw new Error('a good number was refused');
    const before = all(), id = sql(`SELECT Id FROM AmbulanceVehicles WHERE VehicleNumber = '${no}B'`).trim();
    for (const [url, number] of [['/Ambulance/Create', ''], ['/Ambulance/Create', no], ['/Ambulance/Edit/' + id, no], ['/Ambulance/Edit/' + id, '']]) if (await save(url, number) !== 200) throw new Error(url + ' accepted "' + number + '"');
    if (all() !== before) throw new Error(before + ' -> ' + all());
  });
  await browser.close(); finish('inputs');
})();
