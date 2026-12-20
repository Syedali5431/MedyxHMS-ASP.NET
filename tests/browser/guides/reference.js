// Writes the reference lists from the code, so that they cannot drift from it:
//   docs/reference/Function_List.md     every page/action and service with its purpose (purposes already written by hand are kept)
//   docs/reference/Sidebar.md           the menu and which role sees what (access.json, recorded while signed in)
//   docs/COMPLETE-PAGE-DIRECTORY.md     every page with title, roles, fields, buttons and columns (Help/pages.json)
// Usage: node guides/reference.js
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', '..'), read = f => fs.readFileSync(path.join(root, f), 'utf8').replace(/^\uFEFF/, '').replace(/\r/g, '');
const access = require('./access.json'), pages = require(path.join(root, 'Help', 'pages.json'));
const roleNames = { superadmin: 'SuperAdmin', admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', receptionist: 'Receptionist', accountant: 'Accountant', pharmacist: 'Pharmacist', lab: 'LabTechnician', pathologist: 'Pathologist', radiologist: 'Radiologist' };
const cell = t => String(t ?? '').replace(/\|/g, '/').replace(/\s+/g, ' ').trim() || '–';
const table = (head, rows) => ['| ' + head.join(' | ') + ' |', '|' + head.map(() => '---').join('|') + '|', ...rows.map(r => '| ' + r.map(cell).join(' | ') + ' |')].join('\n');
const note = '> Generated from the code with `node tests/browser/guides/reference.js`. Change the code or the generator, not this file.';
const words = n => n.replace(/Async$/, '').replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/([A-Z]+)([A-Z][a-z])/g, '$1 $2').toLowerCase();

// ── Functions ──
const listFile = 'docs/reference/Function_List.md', kept = {};
{ let section = ''; for (const line of read(listFile).split('\n')) { const h = /^#+ `?(\w+Controller)/.exec(line); if (h) section = h[1]; const own = /^\| `(\w+)` \| (GET|POST) \| [^|]* \| (.+) \|$/.exec(line), old = !own && /^\| `(\w+)\([^`]*`(?: \[(GET|POST)\])? \| (.+) \|$/.exec(line), f = own || old; if (f && !/^(Shows|Saves): /.test(f[3])) kept[section + '.' + f[1] + '.' + (f[2] || '')] ??= f[3];
  const s = /^\| `I\w+` \| `(\w+)` \|.*\| ([^|]+) \|$/.exec(line) || /^\| `(\w+)` \| [^|]* \| `(?:Services|Extensions)\/[^|]*` \| ([^|]+) \|$/.exec(line); if (s && !/^[a-z ]+$/.test(s[2])) kept['service.' + s[1]] ??= s[2].trim(); } }
const files = dir => fs.readdirSync(path.join(root, dir), { withFileTypes: true }).flatMap(e => e.isDirectory() ? files(dir + '/' + e.name) : e.name.endsWith('.cs') ? [dir + '/' + e.name] : []);
const clean = t => t.replace(/<[^>]+>/g, '').replace(/\s+/g, ' ').trim();
const firstSentence = t => (/^.*?[.!?](?= |$)/.exec(t) || [t])[0];
// Role lists are often constants; the tables show the roles themselves.
const constants = {}; for (const f of [...files('Services'), ...files('Controllers')]) for (const m of read(f).matchAll(/const string (\w+) = ([^;]+);/g)) constants[m[1]] ??= m[2];
const roleText = t => { t = t || ''; for (let i = 0; i < 4; i++) t = t.replace(/(?:\w+\.)?\b(\w+)\b/g, (x, n) => constants[n] && !/"/.test(x) && /Roles?$|^Managers$|^Staff$|^Clinicians$|^Ward$|^Emergency$|^Results$|^ChartReaders$/.test(n) && (x.includes('.') || /Roles?$/.test(n)) ? constants[n] : x); return t.replace(/["\s+]/g, '').replace(/,(?=\S)/g, ', '); };
const out = ['# MedyxHMS function list', '', note, '', '## Pages and actions', '', 'A page address is `/Controller/Action`. Addresses of the patient portal start with `/PatientPortal`.', ''];
let actions = 0, controllers = 0;
for (const file of files('Controllers')) {
  const lines = read(file).split('\n'); let cls = null, roles = '', comment = [], attrs = [], rows = [], classNote = '', whole = '';
  const flush = () => { if (cls && rows.length) { controllers++; actions += rows.length; out.push(`### ${cls}${file.includes('PatientPortal') ? ' (patient portal)' : ''}`, '', `**File:** \`${file}\`${whole ? ` · **Roles:** ${whole}` : ''}`, '', ...(classNote ? [classNote, ''] : []), table(['Action', 'Kind', 'Roles, if different', 'Purpose'], rows), ''); } rows = []; };
  for (const raw of lines) {
    const line = raw.trim();
    if (line.startsWith('///') || line.startsWith('// ')) { comment.push(line.replace(/^\/+ ?/, '')); continue; }
    for (const m of line.matchAll(/^\[(.+)\]/g)) attrs.push(m[1]);
    const c = /class (\w+Controller)\b/.exec(line);
    if (c) { flush(); cls = c[1]; whole = roleText((/Roles = ([^)]+)/.exec(attrs.join(' ')) || [])[1]); classNote = clean(comment.join(' ')).replace(/^Purpose: Contains application code.*/, ''); comment = []; attrs = []; continue; }
    const a = /public (?:async )?(?:Task<)?(?:IActionResult|ActionResult|JsonResult|FileResult)>? (\w+)\(/.exec(line.replace(/^(\[.*?\]\s*)+(?=public)/, ''));
    if (a && cls) {
      const all = attrs.join(' '), kind = /HttpPost/.test(all) ? 'POST' : 'GET', r = roleText((/Roles = ([^)]+)/.exec(all) || [])[1]);
      const said = clean(comment.join(' ')).replace(/^(GET|POST):.*$/, ''), purpose = kept[`${cls}.${a[1]}.${kind}`] || kept[`${cls}.${a[1]}.`] || firstSentence(said) || (a[1] === 'Index' ? 'Main page of this area' : (kind === 'POST' ? 'Saves: ' : 'Shows: ') + words(a[1]));
      rows.push([`\`${a[1]}\``, kind, /AllowAnonymous/.test(all) ? 'without signing in' : r, purpose]);
    }
    if (line && !line.startsWith('[')) { comment = []; attrs = []; } else if (!line) comment = [];
  }
  flush();
}
const services = [];
for (const file of [...files('Services'), ...files('Extensions')]) { const text = read(file), head = /\/\/ Purpose: ([\s\S]*?)(?=\n(?!\/\/))/.exec(text), top = head ? clean(head[1].replace(/\n\/\/ ?/g, ' ')) : '';
  for (const m of text.matchAll(/((?:^[ \t]*\/\/\/.*\n)*)^[ \t]*public (?:sealed |static |partial |abstract )*class (\w+)(?:\([^)]*\))?(?:\s*:\s*([\w<>, .]+))?/gm)) {
    if (/Exception$|Options$|Result$|ViewModel$|Input$/.test(m[2])) continue;
    const own = clean(m[1].replace(/^[ \t]*\/\/\/ ?/gm, ' ')), contract = (m[3] || '').split(',').map(x => x.trim()).find(x => /^I[A-Z]/.test(x)) || (/BackgroundService/.test(m[3] || '') ? 'background job' : '');
    services.push([`\`${m[2]}\``, contract, `\`${file}\``, kept['service.' + m[2]] || firstSentence(own) || (/^Contains application code/.test(top) ? '' : firstSentence(top)) || words(m[2])]); } }
out.push('## Services, middleware and background jobs', '', table(['Class', 'Contract', 'File', 'Purpose'], services), '', '## Summary', '', table(['What', 'Count'], [['Controllers', controllers], ['Actions', actions], ['Service classes', services.length]]), '');
fs.writeFileSync(path.join(root, listFile), out.join('\n'));

// ── Menu ──
const menu = new Map(); for (const role of Object.keys(roleNames)) for (const a of access[role]) { const key = a.menu + '|' + a.url; if (!menu.has(key)) menu.set(key, { ...a, roles: [] }); menu.get(key).roles.push(roleNames[role]); }
const groups = new Map(); for (const m of menu.values()) { const [g, n] = m.menu.includes(' > ') ? m.menu.split(' > ') : ['Top level', m.menu]; if (!groups.has(g)) groups.set(g, []); groups.get(g).push([n, '`' + m.url + '`', m.roles.length === 10 ? 'All staff' : m.roles.join(', ')]); }
fs.writeFileSync(path.join(root, 'docs/reference/Sidebar.md'), ['# MedyxHMS menu', '', note, '', 'The menu is drawn by `Components/SidebarNavViewComponent.cs` and `Views/Shared/Components/SidebarNav/Default.cshtml`. An entry appears only when the person may open the page: `INavAccessService` reads the same role rules that protect the page. Entries disappear when the module is switched off for the hospital or the person. The table shows what each role saw with all modules switched on.', '', ...[...groups].flatMap(([g, rows]) => [`## ${g}`, '', table(['Entry', 'Address', 'Roles'], rows), ''])].join('\n'));

// ── Pages ──
const rolesOf = url => { const r = Object.keys(roleNames).filter(x => access[x].some(a => a.url.toLowerCase().replace(/\/index$/, '') === url.toLowerCase())); return r.length === 10 ? 'All staff' : r.map(x => roleNames[x]).join(', '); };
const areas = new Map(); for (const p of pages) { const parts = p.url.split('?')[0].split('/'), a = parts[1] === 'PatientPortal' ? 'Patient portal' : parts[1].replace(/([a-z])([A-Z])/g, '$1 $2'); if (!areas.has(a)) areas.set(a, []); areas.get(a).push(p); }
fs.writeFileSync(path.join(root, 'docs/COMPLETE-PAGE-DIRECTORY.md'), ['# MedyxHMS page directory', '', note, '', `${pages.length} pages, read from the running application while signed in as each role (\`tests/browser/build-help-index.js\`). Pages that only act, print or download are listed in [Function_List.md](reference/Function_List.md). Public pages start with \`/Site\` and the mobile interface with \`/api/v1\` and \`/api/v2\` (see [MOBILE-API-COMPATIBILITY.md](design/MOBILE-API-COMPATIBILITY.md)).`, '', ...[...areas].sort(([a], [b]) => a.localeCompare(b)).flatMap(([a, list]) => [`## ${a}`, '', ...list.flatMap(p => [`### ${p.title}`, '', `- **Address:** \`${p.url}\``, `- **In the menu of:** ${a === 'Patient portal' ? 'Patient' : rolesOf(p.url) || 'opened from another page'}`, ...(p.fields.length ? [`- **Fields:** ${p.fields.map(f => cell(f.label) + (f.required ? ' \\*' : '')).join(', ')}`] : []), ...(p.buttons.length ? [`- **Buttons:** ${p.buttons.map(cell).join(', ')}`] : []), ...(p.columns.length ? [`- **Table columns:** ${p.columns.map(cell).join(', ')}`] : []), ''])])].join('\n'));
console.log(`${controllers} controllers, ${actions} actions, ${services.length} classes; ${menu.size} menu entries; ${pages.length} pages`);
