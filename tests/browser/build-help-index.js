// Captures what is really on every page (title, fields, buttons, table columns) for the assistant's help index.
// Only labels are stored: never values, list options or table contents, so no patient data gets into the index.
// Usage: start the application on a TEST copy, then: node build-help-index.js   (writes Help/pages.json)
const fs = require('fs'), path = require('path');
const { open, signIn, visit } = require('./common');
const out = path.join(__dirname, '..', '..', 'Help', 'pages.json');
const roles = (process.env.ROLES || 'admin,superadmin,doctor,nurse,receptionist,accountant,pharmacist,lab,pathologist,radiologist,patient').split(',');
// Pages that act, download or print when they are opened.
const skip = /Logout|Export|Download(?!Center)|Thermal|Print(?!Settings)|GetAvailable|\/Get|Json|UnreadCount|MarkAll|Switch|GatewayReturn|Checkout|Image|Attachment|ViewReport|Document\b|\/Site|Api|EnableMFA|Disable|Regenerate|Recovery|Expired|ThemeStylesheet|ExternalLogin|\/Home\/Error|\.\w{2,4}$/i;
const routeOf = href => { const u = new URL(href, 'http://x'); if (u.host !== 'x' && !/localhost/.test(u.host)) return null; let p = u.pathname.replace(/\/[^/]*\d[^/]*$/, '').replace(/\/Index$/i, '').replace(/\/$/, ''); return p || null; };

// Keeps titles and labels general: no names of people, vendors or medicines, no counters.
function tidy(p) {
  const words = p.url.split('?')[0].split('/').pop().replace(/([a-z])([A-Z])/g, '$1 $2');
  let title = p.title.split(/ [–—-] | #|: /)[0].replace(/\s*\b[A-Z]{2,4}-?\d[\w-]*/g, '').trim();
  if (p.url === '/Vendors/Details') title = 'Vendor details'; else if (p.url === '/Equipment/Details') title = 'Equipment details'; else if (p.url === '/PurchaseBills/Details') title = 'Purchase bill'; else if (p.url === '/ClinicalChart/FormEntry') title = 'Completed form';
  if (p.url.startsWith('/Specialty?')) title = 'Specialist Services: ' + p.url.split('=')[1].replace(/-/g, ' ');
  if (/^(Claim|Theatre|Incident)$/.test(title)) title += ' details';
  const fields = p.url.startsWith('/Hospital/') && /Access$/.test(p.url) ? [] : p.fields.filter(x => !/\w+\.\w+@|for \w+\.\w+$/.test(x.label)).map(x => ({ ...x, required: x.required && x.type !== 'checkbox' }));
  return { ...p, url: p.url.replace(/(encounterType|encounterId|scheduleId)=[^&]*&?/g, '').replace(/[&?]$/, ''), title: title || words, fields, buttons: [...new Set(p.buttons.map(b => b.replace(/\s*\(?\d+\)?$/, '').trim()))].filter(b => b.length > 1) };
}
if (process.argv[2] === 'tidy') { write(JSON.parse(fs.readFileSync(out, 'utf8'))); process.exit(); }
function write(list) {
  const pages = new Map(list.map(tidy).sort((a, b) => a.url.localeCompare(b.url)).map(p => [p.url, p]));
  fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, '[\n' + [...pages.values()].map(p => ' ' + JSON.stringify(p)).join(',\n') + '\n]\n'); console.log(pages.size, 'pages written');
}

// The facts of the page that is open.
const readPage = () => {
  const main = document.querySelector('main') || document.body, text = e => (e?.innerText || e?.textContent || '').replace(/\s+/g, ' ').trim();
  const fields = [], buttons = new Set(), columns = new Set();
  for (const e of main.querySelectorAll('input,select,textarea')) {
    if (['hidden', 'submit', 'button', 'radio'].includes(e.type)) continue;
    const label = text(e.id && main.querySelector('label[for="' + CSS.escape(e.id) + '"]')) || text(e.closest('label')) || text(e.parentElement?.querySelector('label')) || e.getAttribute('aria-label') || e.placeholder || '';
    const name = label.replace(/[*:]+\s*$/, '').trim(); if (!name || name.length > 90 || fields.some(f => f.label === name)) continue;
    fields.push({ label: name, required: e.required || /\*\s*$/.test(label) || e.dataset.valRequired !== undefined, type: e.tagName === 'SELECT' ? 'list' : e.tagName === 'TEXTAREA' ? 'text' : e.type });
  }
  for (const e of main.querySelectorAll('button,a.btn,input[type=submit]')) { const t = text(e) || e.value || e.title || e.getAttribute('aria-label') || ''; if (t && t.length <= 45 && !/\d{2,}/.test(t)) buttons.add(t); }
  for (const e of main.querySelectorAll('th')) { const t = text(e); if (t && t.length <= 40 && !/\d{2,}/.test(t)) columns.add(t); }
  return { title: document.title.replace(/ - (MedyxHMS|Patient Portal).*$/, '').trim(), fields: fields.slice(0, 60), buttons: [...buttons].slice(0, 30), columns: [...columns].slice(0, 25) };
};

(async () => {
  const browser = await open(), pages = new Map();
  for (const role of roles) {
    let page; try { page = await signIn(browser, role); } catch (e) { console.log(role, 'not signed in:', e.message.slice(0, 120)); continue; }
    await visit(page, role === 'patient' ? '/PatientPortal/Dashboard' : '/Dashboard');
    const links = where => page.$$eval(where, a => a.map(x => x.getAttribute('href')).filter(h => h && h.startsWith('/')));
    const queue = await links('a[href]'), seen = new Set();
    while (queue.length) {
      const href = queue.shift(), route = routeOf(href);
      const key = route && route + (route === '/ClinicalChart/Form' || route === '/Specialty' ? new URL(href, 'http://x').search.replace(/(patientId|returnUrl|caseId|ipdAdmissionId|specialtyCaseId)=[^&]*&?/gi, '') : '');
      if (!route || seen.has(key) || skip.test(route)) continue; seen.add(key);
      let response; try { response = await visit(page, href); } catch { continue; }
      if (response.status() !== 200 || !(response.headers()['content-type'] || '').includes('html') || /AccessDenied|FeatureLocked|Login|EmergencyAccess/.test(page.url())) continue;
      // A page that leads on to another one (its first tab): look at that one.
      if (routeOf(page.url())?.toLowerCase() !== route.toLowerCase()) { queue.push(new URL(page.url()).pathname); continue; }
      queue.push(...(await links('main a[href]')));
      let facts; try { facts = await page.evaluate(readPage); } catch { await page.waitForLoadState(); facts = await page.evaluate(readPage); }
      const old = pages.get(key);
      if (!old) pages.set(key, { url: key, ...facts });
      else { for (const b of facts.buttons) if (!old.buttons.includes(b)) old.buttons.push(b); for (const f of facts.fields) if (!old.fields.some(x => x.label === f.label)) old.fields.push(f); }
    }
    console.log(role, seen.size, 'routes;', pages.size, 'pages so far'); await page.context().close();
  }
  write([...pages.values()]); // who may open a page is checked live, not stored here
  await browser.close();
})();
