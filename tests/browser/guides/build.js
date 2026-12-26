// Writes docs/user-guides from what the application really offers:
//   steps             Help/topics/*.md   (the assistant answers from the same text)
//   fields, buttons   Help/pages.json    (read from the pages by build-help-index.js)
//   who can open it   access.json        (menus recorded while signed in as each role by screenshots.js)
//   pictures          docs/screenshots   (taken by screenshots.js)
//   everything else   modules.js, roles.js
// Usage: node guides/build.js     Fails when a picture, page, menu entry or related guide does not exist.
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', '..'), out = path.join(root, 'docs', 'user-guides'), shotsDir = path.join(root, 'docs', 'screenshots');
const modules = require('./modules'), roles = require('./roles'), access = require('./access.json');
const pages = require(path.join(root, 'Help', 'pages.json')), shots = JSON.parse(fs.readFileSync(path.join(shotsDir, 'index.json')));
const problems = [], problem = t => { if (!problems.includes(t)) problems.push(t); };
const same = (a, b) => a.toLowerCase().replace(/\/index$/, '') === b.toLowerCase().replace(/\/index$/, '');
const roleNames = { superadmin: 'SuperAdmin', admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', receptionist: 'Receptionist', accountant: 'Accountant', pharmacist: 'Pharmacist', lab: 'Lab Technician', pathologist: 'Pathologist', radiologist: 'Radiologist' };

// ── Help topics ──
const topics = fs.readdirSync(path.join(root, 'Help', 'topics')).sort().flatMap(file => fs.readFileSync(path.join(root, 'Help', 'topics', file), 'utf8').replace(/\r/g, '').split(/^## /m).slice(1).map(t => {
  const [heading, ...rest] = t.split('\n'), meta = rest.find(l => l.startsWith('> ')) || '';
  return { file: file.slice(0, 2), heading: heading.trim(), buttons: (/button: ([^|]+)/.exec(meta)?.[1] || '').split(',').map(b => b.trim().toLowerCase()).filter(Boolean), text: rest.filter(l => l !== meta).join('\n').trim() };
}));
const buttonHelp = topics.filter(t => t.buttons.length);
// What a button does, when its name does not already say it.
const explain = name => {
  if (/^(search|filter|apply|show|apply filter)$/i.test(name)) return 'Shows only the rows that match your choice. Nothing is changed.';
  if (/^(reset|clear|clear filters)$/i.test(name)) return 'Removes the filters and shows everything again.';
  if (/^(cancel|back|close)$/i.test(name)) return 'Leaves the page without saving.';
  const exact = buttonHelp.find(t => t.buttons.includes(name.toLowerCase())); if (exact) return exact.text.split('\n')[0];
  const rules = [[/^(add|new|create|register|schedule|book|plan|generate|order|issue|request|compose|report)\b/i, 'Opens the form for a new entry, or saves it when you are already on the form.'], [/^(edit|change|update)\b/i, 'Opens the entry so that you can change it, or saves the change.'], [/^print|slip|label|receipt|invoice/i, 'Opens a version for the printer.'], [/^(export|download|csv|pdf|excel)/i, 'Saves the data as a file on your computer.'], [/^(upload|import|choose)/i, 'Sends a file to the system.'],
    [/^(view|open|details|show)/i, 'Opens the entry.'], [/^(all|back|.* list$)/i, 'Goes to the list.'], [/^(approve|authorise|accept|confirm|verify|checked|reviewed)/i, 'Records your decision with your name and the time.'], [/^(reject|refuse|cancel)/i, 'Stops the entry. A reason is usually required.'], [/^(save|submit|sign|complete|close|discharge|admit|pay|mark|assign|transfer|reserve)/i, 'Saves this step with your name and the time.']];
  return rules.find(([r]) => r.test(name))?.[1];
};

const page = url => pages.find(p => same(p.url, url));
const menuOf = url => { for (const r of Object.keys(access)) { const hit = access[r].find(a => same(a.url, url)); if (hit) return hit.menu; } return null; };
const rolesOf = url => Object.keys(access).filter(r => access[r].some(a => same(a.url, url)));
const names = list => list.length === Object.keys(roleNames).length ? 'All staff' : list.map(r => roleNames[r]).join(', ') || '–';
const cell = t => String(t).replace(/\|/g, '/').replace(/\s+/g, ' ').trim();
const table = (head, rows) => ['| ' + head.join(' | ') + ' |', '|' + head.map(() => '---').join('|') + '|', ...rows.map(r => '| ' + r.map(cell).join(' | ') + ' |')].join('\n');
const list = (items, numbered) => items.map((x, i) => (numbered ? `${i + 1}. ` : '- ') + x).join('\n');
const picture = name => { if (!shots[name] || !fs.existsSync(path.join(shotsDir, name + '.png'))) { problem('no picture ' + name); return ''; } return `![${shots[name].caption}](../screenshots/${name}.png)\n\n*${shots[name].caption}. Page \`${shots[name].page.split('?response_type')[0]}\`, signed in as ${roleNames[shots[name].role] || shots[name].role}.*`; };
const fileOf = id => { if (!modules.some(m => m.id === id)) problem('no guide ' + id); return `module-${id}.md`; };
const link = id => `[${modules.find(m => m.id === id)?.title}](${fileOf(id)})`;

// The message texts that the program really contains; only those are shown as quotes.
let source = ''; (function walk(dir) { for (const e of fs.readdirSync(dir, { withFileTypes: true })) { const full = path.join(dir, e.name); if (e.isDirectory()) { if (!/^(bin|obj|node_modules|docs|tests|Help|\.git|lib|logs|App_Data)$/i.test(e.name)) walk(full); } else if (/\.(cs|cshtml|js)$/.test(e.name)) source += fs.readFileSync(full, 'utf8'); } })(root);
const message = m => m.split('…').every(part => source.includes(part.trim())) ? `"${m}"` : m;

function moduleGuide(m) {
  const steps = m.topics.flatMap(([file, filter]) => topics.filter(t => t.file === file && (!filter || filter.test(t.heading))));
  if (!steps.length) problem(`${m.id}: no steps`);
  for (const u of m.pages) if (!page(u) && !menuOf(u)) problem(`${m.id}: unknown page ${u}`);
  const portal = m.id === 'patient-portal', inMenu = m.pages.filter(menuOf);
  const forms = m.pages.map(page).filter(p => p && p.fields.some(f => f.required)).slice(0, 5);
  const buttons = new Map(); for (const p of m.pages.map(page).filter(Boolean)) for (const b of p.buttons) { const e = explain(b); if (e && !buttons.has(b.toLowerCase()) && buttons.size < 22) buttons.set(b.toLowerCase(), [`**${b}**`, p.title, e]); }
  const p = [`# ${m.title}`, '', `[All guides](INDEX.md) · [Getting started](${fileOf('getting-started')})`, ''];
  const section = (n, title, ...body) => p.push(`## ${n}. ${title}`, '', body.filter(Boolean).join('\n\n'), '');
  section(1, 'Module overview', m.overview, m.limits && `> **Not included:** ${m.limits}`);
  section(2, 'Purpose', m.purpose);
  section(3, 'Who can access it', portal ? 'Patients with a portal account. Staff use their own pages.' : 'These roles have the pages in their menu. Your hospital can give one person several roles.', inMenu.length && !portal && table(['Page', 'In the menu under', 'Roles'], inMenu.map(u => [page(u)?.title || menuOf(u).split(' > ').pop(), menuOf(u), names(rolesOf(u))])));
  section(4, 'Required permissions', list([...(portal ? ['An active patient account that is linked to your patient record.'] : ['A role from the table above.', 'The module is switched on for the hospital and for you, and is part of the licence.', 'Access to the hospital whose records you want to see.']), ...(m.permissions || [])]));
  section(5, 'How to open it', portal ? 'Open the address your hospital gave you, click **Patient sign in** and enter your e-mail and password.' : inMenu.length ? list([`Sign in and look at the menu on the left.`, `Click **${menuOf(inMenu[0]).split(' > ')[0]}**${menuOf(inMenu[0]).includes(' > ') ? ', then the page you need (see the table above)' : ''}.`, 'Not in your menu? Then your role does not include it. Ask your administrator.'], true) : 'Sign in. ' + (m.open || ''));
  section(6, 'The main screen', list(m.look));
  section(7, 'Step by step', steps.map(t => `### ${t.heading}\n\n${t.text}`).join('\n\n'));
  section(8, 'Important buttons', buttons.size ? table(['Button', 'On the page', 'What it does'], [...buttons.values()]) : 'This module has no buttons of its own.');
  section(9, 'Important form fields', forms.length ? forms.map(f => `**${f.title}**\n\n` + table(['Field', 'Required', 'Kind'], f.fields.slice().sort((a, b) => b.required - a.required).slice(0, 14).map(x => [x.label, x.required ? 'Yes' : 'No', { list: 'choose from a list', checkbox: 'tick box', number: 'number', date: 'date', 'datetime-local': 'date and time', time: 'time', month: 'month', email: 'e-mail address', tel: 'phone number', password: 'password', file: 'file' }[x.type] || 'text'])) + (f.fields.length > 14 ? `\n\nThe form has ${f.fields.length - 14} more optional or less used fields.` : '')).join('\n\n') : 'The pages of this module only have search and filter fields. None of them is required.');
  section(10, 'Example', list(m.example, true));
  section(11, 'Screenshots', 'All pictures come from the running application with invented patients.', m.shots.map(picture).join('\n\n'));
  section(12, 'Common errors', table(['Message or problem', 'What to do'], m.errors.map(([a, b]) => [message(a), b])));
  section(13, 'Troubleshooting', list([...(m.trouble || []), 'A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.', 'A form does not save: look for red messages, also in folded parts of the form.', 'A page is closed to you: ask an administrator whether your role or the module is missing.', `Still stuck: click the round **Help** button and ask the assistant (see ${link('assistant')}).`]));
  section(14, 'Frequently asked questions', m.faq.map(([q, a]) => `**${q}**\n\n${a}`).join('\n\n'), m.safety && `> **Safety:** ${m.safety}`);
  section(15, 'Related modules', list(m.related.map(link)));
  return p.join('\n').trimEnd() + '\n';
}

function roleGuide(r) {
  const p = [`# ${r.title}`, '', '[All guides](INDEX.md)', '', r.intro, '', '## Your first day', '', list(r.first, true), '', '## Your work, step by step', ''];
  for (const t of r.tasks) {
    p.push(`### ${t.title}`, '', list(t.steps, true), ''); if (t.shot) p.push(picture(t.shot), ''); p.push(`More: ${t.more.map(link).join(', ')}`, '');
  }
  if (r.menus) { const groups = new Map(); for (const key of r.menus) for (const a of access[key]) { const [g, n] = a.menu.includes(' > ') ? a.menu.split(' > ') : ['', a.menu]; if (!groups.has(g)) groups.set(g, new Set()); groups.get(g).add(n); }
    p.push('## Your menu', '', `These pages are open to ${r.menus.map(k => roleNames[k]).join(' / ')}. Fewer pages appear when a module is switched off.`, '', table(['Menu', 'Pages'], [...groups].map(([g, n]) => [g || '(top level)', [...n].join(', ')])), ''); }
  p.push('## Not possible with this role', '', list(r.limits), '', '## Rules to remember', '', list(r.rules), '', '## Questions', '', r.faq.map(([q, a]) => `**${q}**\n\n${a}`).join('\n\n'), '');
  return p.join('\n').trimEnd() + '\n';
}

fs.mkdirSync(out, { recursive: true });
for (const f of fs.readdirSync(out)) if (f.endsWith('.md')) fs.unlinkSync(path.join(out, f));
for (const m of modules) fs.writeFileSync(path.join(out, fileOf(m.id)), moduleGuide(m));
for (const r of roles) fs.writeFileSync(path.join(out, r.file), roleGuide(r));
const used = new Set([...modules.flatMap(m => m.shots), ...roles.flatMap(r => r.tasks.map(t => t.shot).filter(Boolean))]);
for (const s of Object.keys(shots)) if (!used.has(s)) problem('picture not used in any guide: ' + s);
for (const f of fs.readdirSync(shotsDir)) if (f.endsWith('.png') && !shots[f.slice(0, -4)]) problem('picture without entry: ' + f);
fs.writeFileSync(path.join(out, 'INDEX.md'), ['# MedyxHMS user guides', '', 'New here? Read [Getting started](module-getting-started.md), then the guide of your role.', '', '## Guides by role', '', table(['Guide', 'For'], roles.map(r => [`[${r.title}](${r.file})`, r.who])), '', '## Guides by module', '', table(['Module', 'What it is for'], modules.map(m => [link(m.id), m.purpose])), '', '## Find a task', '', table(['I want to know …', 'Guide'], topics.filter(t => !t.buttons.length).map(t => { const m = modules.find(x => x.topics.some(([f, q]) => f === t.file && (!q || q.test(t.heading)))); if (!m) { problem('help topic in no guide: ' + t.heading); return [t.heading, '']; } return [t.heading, link(m.id)]; })), '', '## More documents', '', '- [All documents](../reference/INDEX.md)', '- [What is not finished or not included](../reference/PRD.md#30-known-limitations)', '', '---', '', '*These guides are generated (`node tests/browser/guides/build.js`) from the help texts of the application, the pages themselves and pictures of the running system. Change the sources, not these files.*', ''].join('\n'));
console.log(`${modules.length} module guides, ${roles.length} role guides, ${used.size} pictures used`);
if (problems.length) { console.log(problems.map(x => 'PROBLEM ' + x).join('\n')); process.exit(1); }
