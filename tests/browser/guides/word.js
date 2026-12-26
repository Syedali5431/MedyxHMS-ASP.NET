// Writes docs/MedyxHMS-Complete-Manual.docx: every module with its functions, steps and pictures, from the guides in docs/user-guides.
// Run guides/build.js first. Usage: node guides/word.js <folder with the pictures as jpg>     (needs the npm package docx in NODE_PATH)
const fs = require('fs'), path = require('path'), d = require('docx');
const root = path.join(__dirname, '..', '..', '..'), guides = path.join(root, 'docs', 'user-guides'), jpg = process.argv[2];
const modules = require('./modules'), read = f => fs.readFileSync(f, 'utf8').replace(/\r/g, '');
const W = 9638, blue = '1F4E79', grey = 'D9D9D9', used = new Set();
const { Paragraph, TextRun, Table, TableRow, TableCell, WidthType, HeadingLevel, ImageRun, AlignmentType } = d;

function runs(text, base = {}) {
  text = text.replace(/\[([^\]]+)\]\([^)]+\)/g, '$1');
  return text.split(/(\*\*[^*]+\*\*|`[^`]+`|(?<![*\w])\*[^*]+\*(?![*\w]))/).filter(Boolean).map(t =>
    t.startsWith('**') ? new TextRun({ ...base, text: t.slice(2, -2), bold: true }) : t.startsWith('`') ? new TextRun({ ...base, text: t.slice(1, -1), font: 'Consolas', size: 19 })
      : /^\*[^*]+\*$/.test(t) ? new TextRun({ ...base, text: t.slice(1, -1), italics: true }) : new TextRun({ ...base, text: t }));
}
const p = (text, o = {}) => new Paragraph({ spacing: { after: 110 }, ...o, children: runs(text, o.run) });
const h = (text, level, o = {}) => new Paragraph({ heading: HeadingLevel['HEADING_' + level], ...o, children: [new TextRun(text)] });
const edge = { style: d.BorderStyle.SINGLE, size: 4, color: 'BFBFBF' }, borders = { top: edge, bottom: edge, left: edge, right: edge };
function table(rows) {
  const n = rows[0].length, weight = rows[0].map((_, i) => Math.min(60, Math.max(9, ...rows.map(r => (r[i] || '').length * 0.9)))), sum = weight.reduce((a, b) => a + b);
  const widths = weight.map(w => Math.floor(W * w / sum)); widths[n - 1] += W - widths.reduce((a, b) => a + b);
  return [new Table({ width: { size: W, type: WidthType.DXA }, columnWidths: widths, rows: rows.map((r, k) => new TableRow({ tableHeader: k === 0, cantSplit: true, children: widths.map((w, i) => new TableCell({
    width: { size: w, type: WidthType.DXA }, borders, margins: { top: 50, bottom: 50, left: 90, right: 90 }, shading: k ? undefined : { type: d.ShadingType.CLEAR, fill: 'DCE6F1', color: 'auto' },
    children: [new Paragraph({ children: runs(r[i] || '', { size: 19, bold: k === 0 || undefined }) })] })) })) }), new Paragraph({ spacing: { after: 80 }, children: [] })];
}
function picture(name, caption) {
  const file = path.join(jpg, name + '.jpg'); if (used.has(name) || !fs.existsSync(file)) { if (!used.has(name)) console.log('no picture ' + name); return []; } used.add(name);
  const b = fs.readFileSync(file); let i = 2, size; while (!size) { const len = b.readUInt16BE(i + 2); if (b[i + 1] >= 0xC0 && b[i + 1] <= 0xC3) size = [b.readUInt16BE(i + 7), b.readUInt16BE(i + 5)]; i += 2 + len; }
  const wide = Math.min(600, 600 * size[0] / 1100, 620 * size[0] / size[1]);
  return [new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 40 }, children: [new ImageRun({ type: 'jpg', data: b, transformation: { width: Math.round(wide), height: Math.round(wide * size[1] / size[0]) }, altText: { title: caption, description: caption, name } })] }),
    new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 }, children: [new TextRun({ text: caption, italics: true, size: 19, color: '595959' })] })];
}
let lists = 0;
function markdown(text, shift = 0) {
  const out = [], lines = text.split('\n'); let was = '';
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i]; let m;
    if (!l.trim()) continue;
    if ((m = /^(#+) (.+)/.exec(l))) out.push(h(m[2], Math.min(4, m[1].length + shift)));
    else if (l.startsWith('|')) { const rows = []; while (i < lines.length && lines[i].startsWith('|')) { if (!/^\|[-:| ]+\|$/.test(lines[i])) rows.push(lines[i].slice(1, -1).split('|').map(c => c.trim())); i++; } i--; out.push(...table(rows)); }
    else if ((m = /^!\[([^\]]*)\]\([^)]*\/([\w-]+)\.png\)/.exec(l))) { out.push(...picture(m[2], m[1])); if (/^\*[^*].*\*$/.test(lines[i + 2] || '')) i += 2; }
    else if ((m = /^\d+\. (.+)/.exec(l))) { if (was !== 'number') lists++; out.push(p(m[1], { numbering: { reference: 'steps', level: 0, instance: lists }, spacing: { after: 50 } })); was = 'number'; continue; }
    else if ((m = /^\s*- (.+)/.exec(l))) { out.push(p(m[1], { numbering: { reference: 'dots', level: 0 }, spacing: { after: 50 } })); was = 'dot'; continue; }
    else if (l.startsWith('>')) out.push(p(l.replace(/^> ?/, ''), { indent: { left: 200 }, border: { left: { style: d.BorderStyle.SINGLE, size: 18, color: 'C55A11', space: 8 } } }));
    else out.push(p(l));
    was = '';
  }
  return out;
}
// One chapter from a module guide: the sections that explain what the module does.
const keep = [['Module overview', ''], ['Purpose', 'Why it is there'], ['Who can access it', 'Who can use it'], ['Required permissions', 'Conditions'], ['The main screen', 'What you see'], ['Step by step', 'Functions, step by step'], ['Important buttons', 'Buttons'], ['Example', 'Example'], ['Screenshots', 'Pictures'], ['Frequently asked questions', 'Questions and answers']];
function chapter(m, n) {
  const text = read(path.join(guides, `module-${m.id}.md`)), parts = Object.fromEntries(text.split(/^## \d+\. /m).slice(1).map(s => [s.slice(0, s.indexOf('\n')).trim(), s.slice(s.indexOf('\n') + 1)]));
  const out = [h(`${n}. ${m.title}`, 1, { pageBreakBefore: true })];
  for (const [name, title] of keep) { if (!parts[name]) throw new Error(m.id + ': no section ' + name); if (title) out.push(h(title, 2)); out.push(...markdown(parts[name].replace('All pictures come from the running application with invented patients.', ''))); }
  return out;
}
const moduleTables = read(path.join(root, 'docs', 'reference', 'Modules.md')).split('\n').filter(l => /^\| \d+ \|/.test(l)).map(l => l.slice(1, -1).split('|').map(c => c.trim()));
const chapters = modules.map((m, i) => [m, i + 4]);
const body = [
  h('1. About MedyxHMS', 1, { pageBreakBefore: true }),
  p('MedyxHMS is a hospital management system. Staff use it in a web browser, on a computer or a phone. Patients have a portal of their own. It covers the way of a patient through the hospital: registration, appointment, visit, admission, tests, medicines, operation, discharge and bill. It also covers what runs behind it: staff, stock, purchasing, insurance, quality and reports.'),
  p('This manual explains every module: what it is for, who can use it, each function step by step, and pictures of the pages. The patients in the pictures are invented.'),
  h('How to use this manual', 2),
  ...['New users read chapter 4, Getting started, and then the chapters of their own work.', 'Every chapter has the same parts, so you can jump to the part you need.', 'The help button in the program answers questions with the same text.', 'You see only the menu entries your role and your hospital allow. A page that is missing is usually a right that you do not have.'].map(t => p(t, { numbering: { reference: 'dots', level: 0 } })),
  h('What the hospital must do before real use', 2),
  p('The program supports staff. It does not replace their judgement, and it is not approved for the care of real patients until the hospital has finished these steps:'),
  ...['A qualified clinician approves the medicine warnings, the triage scale, the critical limits and the release of results.', 'The hospital enters licensed medicine reference data. The program contains none and says so when an order is checked.', 'The accounts of partners are set up and tested with them: e-mail, SMS, payments, insurers, image archive, laboratory machines and connected apps.', 'An independent company tests the security.', 'Staff try the program with invented patients before real ones are entered. All demo accounts are removed.'].map(t => p(t, { numbering: { reference: 'dots', level: 0 } })),
  h('2. All modules at a glance', 1, { pageBreakBefore: true }),
  p(`The program has ${moduleTables.length} modules. A SuperAdmin can switch each one on or off, for the hospital or for one person. The licence must cover it.`),
  ...table([['No.', 'Module', 'What it does'], ...moduleTables.map(r => [r[0], r[2], r[3]])]),
  h('3. Roles', 1, { pageBreakBefore: true }),
  p('One person can have several roles and work in several hospitals. The role decides which pages are in the menu.'),
  ...table([['Role', 'Typical work'], ['SuperAdmin', 'Hospitals, modules, licence, security, and everything an Admin does'], ['Admin', 'Runs one hospital: staff, rights, settings, all departments, reports'], ['Doctor', 'Charts, orders, results, visits, admissions, operations, discharge'], ['Nurse', 'Assigned patients, medicine rounds, vital signs, care plans, emergency triage'], ['Receptionist', 'Registration, appointments, visitors, front office'], ['Accountant', 'Bills, payments, insurance claims, payroll'], ['Pharmacist', 'Medicines, stock, dispensing, checking orders'], ['Lab Technician', 'Samples, results, quality control, laboratory machines'], ['Pathologist', 'Signs laboratory results'], ['Radiologist', 'Imaging worklist, reports, authorisation'], ['Staff', 'Own attendance, leave and messages; therapy forms'], ['Patient', 'Portal: own appointments, bills, results, documents and video visits']]),
  ...chapters.flatMap(([m, n]) => chapter(m, n)),
  h(`${modules.length + 4}. Connections to other systems`, 1, { pageBreakBefore: true }),
  p('Each connection must be set up by an administrator. All were tested with simulated partners only. A test with the real partner is needed before use.'),
  ...table([['Connection', 'What it does', 'Needs from the hospital'], ['FHIR R4 interface', 'Approved programs read patient data. Read only, for one hospital, until a date', 'Agreement with the partner'], ['Connected apps (SMART App Launch)', 'A doctor or nurse allows an approved app to read one patient for up to one hour', 'A registered app'], ['Image archive (PACS)', 'Opens images of an examination over DICOMweb', 'Address and account of the archive'], ['Laboratory machines', 'Takes results from analysers: HL7, ASTM or files', 'The machine and its test codes'], ['Insurers', 'Sends claim files and reads the answers', 'The file format of the insurer'], ['Online payment', 'Patients pay bills; the program checks the payment with the provider', 'Contract and keys of a provider'], ['E-mail, SMS, WhatsApp', 'Reminders and notices', 'Account of a provider'], ['Single sign-on', 'Staff sign in with the account of the organisation (OpenID Connect)', 'Registration at the provider'], ['Phone app', 'Staff pages for the phone; Android is built', 'Distribution to the phones']]),
  h(`${modules.length + 5}. Security and privacy`, 1, { pageBreakBefore: true }),
  ...['Sign-in with password and, if switched on, a second step with a code from the phone. Accounts lock after repeated wrong passwords.', 'Every page and every action is checked again on the server: role, right, module, licence and hospital.', 'A confidential chart opens only for the treating team. Others can open it in an emergency with a reason, and that is reviewed.', 'Signed notes are never overwritten. A change makes a new version and the old one stays.', 'The audit log records who did what and when.', 'Patients can ask for a copy or a correction of their data. The program tracks the deadline.', 'Backups run every day when switched on. Keep one copy outside the building and try a restore regularly.'].map(t => p(t, { numbering: { reference: 'dots', level: 0 } })),
];
const head = (size, before, after, color = blue) => ({ run: { font: 'Calibri', size, bold: true, color }, paragraph: { spacing: { before, after }, keepNext: true } });
const today = new Date().toLocaleDateString('en-AU', { day: 'numeric', month: 'long', year: 'numeric' });
const doc = new d.Document({
  title: 'MedyxHMS complete manual', creator: 'MedyxHMS', description: 'All modules and functions', features: { updateFields: false },
  styles: { default: { document: { run: { font: 'Calibri', size: 22 } }, heading1: head(34, 0, 160), heading2: head(26, 260, 100), heading3: head(23, 200, 80, '2E2E2E'), heading4: head(22, 160, 60, '2E2E2E') } },
  numbering: { config: [{ reference: 'dots', levels: [{ level: 0, format: d.LevelFormat.BULLET, text: '•', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 500, hanging: 260 } } } }] }, { reference: 'steps', levels: [{ level: 0, format: d.LevelFormat.DECIMAL, text: '%1.', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 560, hanging: 360 } } } }] }] },
  sections: [{ properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } }, titlePage: true },
    footers: { default: new d.Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ size: 18, color: '595959', children: ['MedyxHMS complete manual, page ', d.PageNumber.CURRENT] })] })] }), first: new d.Footer({ children: [new Paragraph({ children: [] })] }) },
    children: [new Paragraph({ spacing: { before: 3600, after: 200 }, children: [new TextRun({ text: 'MedyxHMS', bold: true, size: 72, color: blue })] }), new Paragraph({ spacing: { after: 200 }, children: [new TextRun({ text: 'Complete manual: all modules and functions', size: 34 })] }), p(`Version 2.2, ${today}`), p('All patients and records shown in this manual are invented.'),
      new Paragraph({ pageBreakBefore: true, spacing: { after: 200 }, children: [new TextRun({ text: 'Contents', bold: true, size: 34, color: blue })] }), new d.TableOfContents('Contents', { hyperlink: true, headingStyleRange: '1-1', stylesWithLevels: [new d.StyleLevel('Heading3', 2), new d.StyleLevel('heading 3', 2)] }), ...body] }],
});
d.Packer.toBuffer(doc).then(b => { const out = process.argv[3] || path.join(root, 'docs', 'MedyxHMS-Complete-Manual.docx'); fs.writeFileSync(out, b); console.log(`${out}: ${modules.length} module chapters, ${used.size} pictures, ${(b.length / 1048576).toFixed(1)} MB`); });
