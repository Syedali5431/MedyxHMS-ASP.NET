// Writes the script for the 20-minute demo with an invented patient: docs/demo/DEMO_SCRIPT.html and .pdf
// The steps are walked by tests/browser/demo.js and, with visible clicks only, by demo-clicks.js. Change them there too.
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const out = path.join(__dirname, '..', '..', '..', 'docs', 'demo');
const scenes = [
  { n: 1, title: 'Arrival', min: 2, who: 'Window 1: reception.main', say: 'Everything starts with one record. From here on nobody types her name again.', steps: [
    ['<b>Patients &gt; Add Patient</b>. First name <b>Sara</b>, last name <b>Karim</b>, e-mail <b>sara.karim@example.com</b>, telephone <b>03005550142</b>, date of birth <b>14 May 1980</b>, gender <b>Female</b>. <b>Create Patient</b>.', 'She has a patient number.'],
    ['<b>Emergency &gt; Register Arrival</b>. Find <b>Karim</b>, arrived by <b>Ambulance</b>, problem <b>Fever and cough for three days, short of breath</b>. <b>Register arrival</b>.', 'The visit is “Awaiting triage”.']] },
  { n: 2, title: 'Urgency', min: 2, who: 'Window 2: nurse.main', say: 'The nurse did not get a call or a slip of paper. The patient is already on the board.', steps: [
    ['<b>Emergency &gt; Emergency Board</b>. Click <b>Sara Karim</b>.', 'The board shows who waits and for how long.'],
    ['Under <b>Triage</b> choose <b>Very urgent</b>, findings <b>Short of breath when walking</b>. <b>Save</b>.', '“To be seen by” shows a time.'],
    ['<b>Record observations</b>: temperature <b>38.6</b>, pulse <b>104</b>, breathing rate <b>22</b>, blood pressure <b>124 / 78</b>, oxygen <b>93</b>, pain <b>3</b>. <b>Save observations</b>.', 'The values stand in the visit.']] },
  { n: 3, title: 'Allergy and bed', min: 3, who: 'Window 3: doctor.main', say: 'She says that amoxicillin made her face swell. The doctor writes it down once.', steps: [
    ['<b>Emergency &gt; Emergency Board</b>, click <b>Sara Karim</b>, then <b>Chart</b> at the top right.', 'Her chart opens.'],
    ['<b>Add allergy</b>: <b>Amoxicillin</b>, reaction <b>Swelling of the face</b>, <b>Severe</b>. <b>Add</b>.', 'A red box with the allergy stands at the top.'],
    ['Back to the board and to her visit. Doctor taking over: <b>Imran Qureshi</b>. <b>Start treatment</b>.', '“Treatment started”.'],
    ['Under <b>Admit to a ward</b> choose <b>Imran Qureshi</b>, a free bed, diagnosis <b>Pneumonia</b>, plan <b>Oxygen, fluids and a blood count.</b> <b>Admit</b>.', 'Her ward page opens. The red box is there too.']] },
  { n: 4, title: 'The order that is stopped', min: 3, who: 'Window 3: doctor.main', say: 'Now the doctor is tired and picks the wrong medicine. Watch.', steps: [
    ['<b>New order</b>. The form begins with “Laboratory”: change it to <b>Medication</b>. <b>Amoxil 250</b>, dose <b>500 mg</b>, <b>Three times daily</b>, time <b>five minutes from now</b>, reason <b>Pneumonia</b>. <b>Place order</b>.', '<b>The order is stopped.</b> Pause here. This is what people remember.'],
    ['Change the medicine to <b>Calpol 500</b>, reason <b>Fever</b>. <b>Place order</b>.', 'The order is placed.'],
    ['<b>Chart</b>, <b>New order</b>, <b>Laboratory</b>, <b>Complete Blood Count</b>, reason <b>Pneumonia</b>. <b>Place order</b>.', 'The result is “Not ready”.']] },
  { n: 5, title: 'Laboratory', min: 3, who: 'Window 4: lab.main, then window 5: pathologist.main', say: 'Nobody has to ask where the sample is.', steps: [
    ['Window 4: <b>Pathology &gt; Specimen Tracking</b>. <b>Collected</b>. Open <b>Collected – to receive</b>, <b>Receive</b>. Open <b>In lab – awaiting result</b>, <b>Enter result</b>.', 'The sample moves from list to list.'],
    ['Result <b>WBC 15.2, Hb 12.9, platelets 310</b>, status <b>Completed</b>, interpretation <b>White cells high</b>. <b>Save</b>.', 'It waits for a signature.'],
    ['Window 5: <b>Pathology &gt; Specimen Tracking</b>, <b>Awaiting sign-off</b>, <b>Review &amp; sign off</b>. Tick the box, type the password, <b>Sign off result</b>.', 'Point at “Chain of custody”: each step has a name and a time.']] },
  { n: 6, title: 'The dose', min: 1, who: 'Window 2: nurse.main', say: 'The nurse sees what is due now, for the whole ward.', steps: [
    ['<b>Nursing &gt; Medicine Round</b>, <b>Open chart</b> for Sara Karim. <b>Record dose</b>, tick <b>No scanner: I checked patient, medicine, dose, route and time myself</b>. <b>Save</b>.', 'The dose is “Given”. With a barcode scanner the program checks patient and medicine.']] },
  { n: 7, title: 'Going home', min: 3, who: 'Window 3: doctor.main', say: 'The model runs on this computer. It writes a proposal; the doctor stays responsible.', steps: [
    ['<b>Patient Charts &gt; Results to Review</b>. Next to her blood count write <b>Seen, treatment continues</b>. <b>Reviewed</b>.', 'The result leaves the list.'],
    ['<b>IPD &gt; Discharge Reports</b>. In the row of <b>Sara Karim</b> click <b>Discharge Patient</b>. Check the name at the top: every patient has this button. <b>Prepare a draft</b>. Talk while it works: 11 to 27 seconds in our practice runs.', 'Each line shows the entry it came from. Below stands what the draft left out.'],
    ['Compare and tick some lines aloud. <b>Put the marked lines into the text</b>. Final diagnosis <b>Pneumonia</b>, condition, medicines, advice. <b>Discharge and complete report</b>, confirm.', 'The report is finished and can be printed or saved as PDF.']] },
  { n: 8, title: 'Bill and overview', min: 1, who: 'Window 6: accounts.main, then window 7: admin.main', say: 'She has just left. Her stay and her blood test are already billed, and nobody typed a price.', steps: [
    ['Window 6: <b>Billing &gt; Bills</b>, open the first bill of Sara Karim, <b>Pay Bill</b>, <b>Pay Now</b>.', 'The bill of the stay is “Paid”.'],
    ['Back to <b>Bills</b>, open her second bill.', 'The blood count, put there when the doctor ordered it.'],
    ['Window 7: the dashboard, then <b>Reports &amp; Audit &gt; Audit Logs</b>.', 'The discharge and the payment of a minute ago, with name and time.']] }];
const questions = [
  ['Which hospitals use it?', 'None yet. It has been tested with invented patients. That is why we propose a trial on one ward.'],
  ['Is it approved for medical use?', 'No. Your own doctors must approve the clinical content first; we bring a checklist. Which rules apply to such software in your country must be settled before real use.'],
  ['Is it secure?', 'It has two-step sign-in, rights by role, a log and checked backups, and we have tested it ourselves. An independent security test is still to be done and is part of the plan.'],
  ['Does the bill contain everything?', 'The daily charge, laboratory tests and imaging are billed by themselves. A cancelled test comes off again. A test without a price, or one that was paid and then cancelled, waits under <b>Billing &gt; Charges for Tests</b> for a decision. Single services of doctors and nurses are still added by the accounts department (<b>Billing &gt; New Bill</b>).'],
  ['Does it check all interactions between medicines?', 'It checks recorded allergies, duplicate medicines and rules that your doctors have approved. It does not come with a complete interaction database.'],
  ['Does patient data go to an AI company?', 'No. The model for drafts runs on the hospital’s own computer and is off until your doctors allow it.'],
  ['Can we bring our old data?', 'Not shown today, and we have not agreed on a way yet. We need to see your present system first.'],
  ['What does it cost?', '[Your price. Agree on it before the meeting.]']];
const trouble = [
  ['The page asks you to sign in again', 'You are signed out after 30 minutes without use. Sign in again; nothing is lost.'],
  ['The dose is not in the medicine round', 'Its time is too far away. Order it for five minutes from now.'],
  ['No free bed', '<b>Bed Flow</b>, or start a new demo: that takes less than a minute.'],
  ['The draft does not come', 'Say so openly and write one sentence yourself. The discharge works without a draft.'],
  ['Anything else goes wrong', 'Go on with the presentation. It has pictures of the same story.']];
const total = 2 + scenes.reduce((a, s) => a + s.min, 0);
if (total !== 20) throw new Error('the demo takes ' + total + ' minutes');
const html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>MedyxHMS demo script</title><style>
body{font:15px/1.45 "Segoe UI",Arial,sans-serif;color:#2b211c;max-width:900px;margin:24px auto;padding:0 16px}h1{font-size:30px;margin:0 0 4px}h2{font-size:20px;margin:26px 0 6px;break-after:avoid}
table{width:100%;border-collapse:collapse;margin:6px 0}td,th{text-align:left;vertical-align:top;padding:7px 10px 7px 0;border-bottom:1px solid #d8cbb8}th{color:#8a5200}tr,.scene{break-inside:avoid}
.scene{margin-top:22px}.who{color:#8a5200;font-weight:600;margin:0}.say{background:#f6eedf;border-radius:6px;padding:8px 12px;margin:8px 0}.box{border:2px solid #8a5200;border-radius:8px;padding:10px 16px;margin:14px 0}code{background:#f6eedf;padding:1px 5px}
@media print{body{margin:0;max-width:none;font-size:12px}h1{font-size:24px}h2{font-size:16px}}</style></head><body>
<h1>MedyxHMS: the 20-minute demo</h1><p>One invented patient, Sara Karim, from the front door to the bill. For the person who shows the program to a hospital.</p>
<div class="box"><b>Show only the demo, never a system with real patients.</b> The demo has its own database with invented people, beside the live application. It must not be opened to the internet.</div>
<h2>The day before</h2><ol><li>Play the whole script once, aloud and with a clock. Start a new demo afterwards: a second Sara Karim would bring up the page for similar patients.</li><li>Decide on the price and on the person who takes questions about IT.</li><li>Put your contact details on the last slide.</li></ol>
<h2>30 minutes before</h2><ol><li>In the folder <code>MedyxHMS-ASPNET\\scripts</code> run <code>powershell -ExecutionPolicy Bypass -File .\\Start-Demo.ps1</code>. It makes a fresh database, writes a new password and opens seven browser windows. Usually this takes less than a minute; the first time, and after a change of the program, a little longer.</li>
<li>Sign in once in each window, in this order: <b>1</b> reception.main, <b>2</b> nurse.main, <b>3</b> doctor.main, <b>4</b> lab.main, <b>5</b> pathologist.main, <b>6</b> accounts.main, <b>7</b> admin.main. All have the password that the script shows. Do this at most 20 minutes before you begin, because a window that nobody uses signs out after 30 minutes.</li>
<li>Set the browser to 125 % and switch off notifications of the computer.</li><li>In window 3 try <b>Prepare a draft</b> once on the discharge page of another patient, without discharging. The first draft is the slowest.</li></ol>
<h2>Opening (1 minute)</h2><p class="say">“I will not show you menus. We follow one patient through a hospital, and you will see seven people work with one record. She is invented. Stop me at any time.”</p>
${scenes.map(s => `<div class="scene"><h2>${s.n}. ${s.title} (${s.min} minute${s.min > 1 ? 's' : ''})</h2><p class="who">${s.who}</p><p class="say">“${s.say}”</p><table><tr><th style="width:62%">Do</th><th>Show</th></tr>${s.steps.map(x => `<tr><td>${x[0]}</td><td>${x[1]}</td></tr>`).join('')}</table></div>`).join('\n')}
<div class="scene"><h2>Close (1 minute)</h2><p class="say">“You have seen seven people, one record and nothing written twice. Before real patients your doctors must approve the clinical content and an outside company must test the security. I suggest that we start small: one ward, invented patients, and you judge it.”</p><p>Ask for one thing: a ward and a contact person.</p></div>
<div class="scene"><h2>Questions you will hear</h2><table>${questions.map(q => `<tr><td style="width:32%"><b>${q[0]}</b></td><td>${q[1]}</td></tr>`).join('')}</table></div>
<div class="scene"><h2>If something goes wrong</h2><table>${trouble.map(q => `<tr><td style="width:32%"><b>${q[0]}</b></td><td>${q[1]}</td></tr>`).join('')}</table></div>
<h2>Afterwards</h2><p>The same command with <code>-Stop</code> at the end closes the demo; with <code>-Keep</code> it starts the same one again. The next start without <code>-Keep</code> deletes the demo records and begins afresh, so Sara Karim can arrive again.</p>
<p>The minutes are planned, not measured with an audience. Every step was played by a program on a fresh demo database (<code>tests/browser/demo-clicks.js</code>).</p></body></html>`;
(async () => {
  fs.mkdirSync(out, { recursive: true }); const file = path.join(out, 'DEMO_SCRIPT.html'); fs.writeFileSync(file, html);
  const browser = await chromium.launch({ channel: process.env.MEDYX_BROWSER || 'chrome' }), page = await browser.newPage(); await page.goto('file:///' + file.replace(/\\/g, '/'));
  await page.pdf({ path: path.join(out, 'DEMO_SCRIPT.pdf'), format: 'A4', margin: { top: '14mm', bottom: '16mm', left: '14mm', right: '14mm' }, displayHeaderFooter: true, headerTemplate: '<span></span>', footerTemplate: '<div style="font-size:8px;width:100%;text-align:center"><span class="pageNumber"></span> / <span class="totalPages"></span></div>' });
  await browser.close(); console.log('demo script written');
})();
