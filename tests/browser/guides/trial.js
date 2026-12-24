// Writes the checklists for the trial with invented patients: docs/testing/trial/TRIAL_CHECKLISTS.html and .pdf
// The steps are walked by tests/browser/trial.js. Change them there too.
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const out = path.join(__dirname, '..', '..', '..', 'docs', 'testing', 'trial');
const sheets = [
  { role: 'Administrator', who: 'Sets up the trial, then checks the control pages.', before: 'You need your own administrator account with two-step sign-in.', parts: [
    ['Before the others start', [
      ['Open <b>Human Resource &gt; Staff</b>, click <b>Add Staff Member</b> and make one account for each tester. Tick only the role of that tester.', 'Each person appears in the staff list.'],
      ['Open <b>Human Resource &gt; Leave</b>, click <b>Leave Types</b> and add “Annual Leave”, 20 days, unless it is there.', 'The kind of leave is in the list.'],
      ['Hand each first password over in person. Ask the testers to sign in.', 'Each tester gets in and sees only the menus of the role.'],
      ['After the patient has signed up: open <b>Accounts Approval</b> and click <b>Approve</b> for Anna Trial.', 'The request is no longer pending. Anna can sign in.']]],
    ['While the others work', [
      ['Open <b>Staff Roster &gt; Roster</b>, choose a person, a shift and dates and click <b>Plan</b>.', 'The shift stands in the week. The person sees it under <b>My Shifts</b>.'],
      ['Ask the nurse to request leave. Open <b>Human Resource &gt; Leave</b> and approve it.', 'The status is Approved.'],
      ['Open <b>Audit Logs</b> and choose today.', 'You see who did what and when.'],
      ['Try to add a staff member with a user name that exists already.', 'A clear message. No second account, and the ticked roles are still ticked.']]],
    ['SuperAdmin only', [
      ['Open <b>Security &amp; Backups</b> and the list of backups.', 'The backup of last night is there and verified.']]]] },
  { role: 'Patient', who: 'Plays Anna Trial and uses only the patient portal.', before: 'Use a phone or a computer. Invent all details. Use an e-mail address ending in @example.com.', parts: [
    ['At the start', [
      ['On the sign-in page click <b>Patient sign up</b>. Enter the name <b>Anna Trial</b> and invented details.', 'A message says that the hospital must approve the account.'],
      ['Try to sign in before the approval.', 'You are not let in.'],
      ['Sign in after the approval. Open <b>My Profile</b>.', 'Your own name and details, nobody else’s.'],
      ['Open <b>Medical Records</b>, <b>Billing</b> and <b>My Documents</b>.', '<b>All lists are empty.</b> If you see anything that is not yours, stop and report it at once.'],
      ['Open <b>My Appointments</b>, click <b>Book New Appointment</b> and choose hospital, doctor, date and time.', 'The appointment is in your list.'],
      ['Move the appointment with <b>Reschedule</b>, then cancel it.', 'The list shows the new time, then Cancelled.']]],
    ['After the laboratory has entered the result', [
      ['Before the pathologist signs: open <b>Medical Records</b> and click <b>Pathology</b>.', 'The value is <b>not</b> there yet.'],
      ['After the signature: open it again.', 'The blood count with its value is there.']]],
    ['At the end', [
      ['Open <b>Discharge Reports</b> and download yours.', 'A PDF with your name and the right diagnosis.'],
      ['Open <b>Billing</b> and your bill.', 'The amount and the payments are right.'],
      ['Was anything hard to understand? Write it below in your own words.', '']]]] },
  { role: 'Receptionist', who: 'Registers patients, books appointments and receives emergencies.', before: 'Start when Anna Trial has been approved.', parts: [
    ['Patients and appointments', [
      ['Open <b>Patients &gt; Patient List</b> and search for <b>Trial</b>.', 'Anna Trial is found.'],
      ['Open <b>Patients &gt; Add Patient</b> and register <b>Ben Trial</b> with invented details. Click <b>Create Patient</b>.', 'Ben is in the list with a number of his own.'],
      ['Start another patient and leave the last name empty. Click <b>Create Patient</b>.', 'A message shows what is missing. Nothing is saved.'],
      ['Open <b>Appointments &gt; Schedule New</b>. Type Trial, click <b>Search</b> and <b>Select Patient</b> for Ben. Choose doctor, date and time and click <b>Schedule Appointment</b>.', 'The appointment is in the list.'],
      ['Book another patient with the same doctor at the same time.', 'It is refused, because the doctor is busy.'],
      ['Open <b>Appointments &gt; Calendar</b>.', 'Ben’s appointment is on the right day.']]],
    ['Emergency', [
      ['Open <b>Emergency &gt; Register Arrival</b>. Find Anna Trial, choose how she came and write “fever and cough”. Click <b>Register arrival</b>.', 'Anna is on the <b>Emergency Board</b>. Tell the nurse.'],
      ['Look at Anna’s emergency visit.', 'You do not see notes of doctors or nurses.']]],
    ['Front desk', [
      ['Open <b>Front Office &gt; Visitors</b> and add a visitor.', 'The visitor is in the list.'],
      ['Look for salaries, laboratory results or staff records.', 'You cannot open them.']]]] },
  { role: 'Nurse', who: 'Assesses Anna in the emergency department and cares for her on the ward.', before: 'Start when reception has registered Anna’s arrival.', parts: [
    ['Emergency', [
      ['Open <b>Emergency &gt; Emergency Board</b> and click Anna Trial.', 'Her visit opens.'],
      ['Under <b>Triage the patient</b> choose a level, write what you found and save.', 'The level is on the board. (The levels are examples and not approved yet.)'],
      ['Record observations: temperature 38.4, pulse 96, blood pressure 124/78, oxygen 97.', 'The values are saved with your name and the time.'],
      ['Enter a pulse of 999.', 'It is refused. Tell the doctor that Anna is ready.']]],
    ['On the ward, after the doctor has admitted Anna', [
      ['Open <b>Nursing &gt; Ward Nursing</b>.', 'Anna is in the list with her bed. Her allergy is marked in red on her page.'],
      ['Open <b>Nursing &gt; Medicine Round</b> and click <b>Open chart</b> for Anna.', 'The ordered medicine is due.'],
      ['Record the dose without ticking the check.', 'It is refused.'],
      ['Tick “No scanner: I checked patient, medicine, dose, route and time myself” and save.', 'The dose is recorded with name and time.'],
      ['On Anna’s nursing page add a task and mark it <b>Done</b>.', 'The task is finished.'],
      ['Open <b>Handover</b>, write one and save it. Try to accept it yourself.', 'It is saved. You cannot accept your own handover.'],
      ['Open <b>Human Resource &gt; Leave</b> and request a day. Look for the leave of other people.', 'Your request is there. You see only your own.']]]] },
  { role: 'Doctor', who: 'Treats Anna from arrival to discharge.', before: 'Start when the nurse has assessed Anna.', parts: [
    ['Treat and admit', [
      ['Open <b>Patient Charts &gt; Charts</b>, find Anna and add the allergy <b>Paracetamol</b>, reaction rash, severe.', 'The red strip at the top shows the allergy.'],
      ['Open <b>Emergency Board</b> and Anna’s visit. Choose yourself and click <b>Start treatment</b>.', 'Your name and the time are shown.'],
      ['Open <b>Admit to a ward</b>, choose a free bed, enter diagnosis and plan and click <b>Admit</b>.', 'Anna is on the ward. The bed is no longer free.']]],
    ['Order', [
      ['Click <b>New order</b> and order <b>Trial Paracetamol</b>.', '<b>A warning stops the order.</b> If there is no warning, report it at once.'],
      ['Order <b>Trial Cetirizine</b> instead: 1 tablet by mouth, once daily, at a time within the next hour.', 'The order is placed. Tell the pharmacist and the nurse.'],
      ['Order the laboratory test <b>Complete Blood Count</b>.', 'The order is placed. Tell the laboratory.'],
      ['In Anna’s chart open <b>Notes and forms</b>, write a note and save it. Correct one word afterwards.', 'The first text can still be read.']]],
    ['After the laboratory result', [
      ['Open <b>Patient Charts &gt; Results to Review</b>. Write what you did and click <b>Reviewed</b>.', 'The result moves to Reviewed.'],
      ['Open <b>IPD &gt; Discharge Reports</b> and click <b>Discharge Patient</b> for Anna. Fill in the report and click <b>Discharge and complete report</b>.', 'The report names the allergy. The bed is free again.'],
      ['Print or download the report and read it as a colleague would.', 'Nothing is missing or wrong.']]]] },
  { role: 'Laboratory and pathologist', who: 'Handles Anna’s sample. The pathologist signs the result.', before: 'Start when the doctor has ordered the blood count. Two people: one from the laboratory, one pathologist.', parts: [
    ['Laboratory', [
      ['Open <b>Pathology &gt; Specimen Tracking</b>. Find Anna, choose the kind of sample and click <b>Collected</b>.', 'The sample moves to “Collected – to receive”.'],
      ['Open that list and click the bar code button of Anna.', 'The label shows her name, the test and a number.'],
      ['Click <b>Receive</b>.', 'The sample moves to “In lab – awaiting result”.'],
      ['Click <b>Enter result</b>. Enter the value <b>11.2</b>, set the status to Completed and save.', 'The result waits under “Awaiting sign-off”.'],
      ['Tell the patient tester: “Look now.”', 'The patient does <b>not</b> see the value yet.'],
      ['Look for <b>Sign off result</b>.', 'You cannot sign. Only the pathologist can.']]],
    ['Pathologist', [
      ['Open <b>Awaiting sign-off</b> and click <b>Review &amp; sign off</b>.', 'The result with patient, sample and value.'],
      ['Tick the statement, enter a <b>wrong</b> password and sign.', 'It is refused.'],
      ['Sign with the right password. Tell the patient tester and the doctor.', 'Your name and the time are shown. The patient now sees the value.']]],
    ['Quality', [
      ['Open <b>Laboratory Quality &gt; Quality Control and Import</b> and enter a control: target 100, standard deviation 2, measured 101.', 'It is accepted.'],
      ['Enter the same control with 110 measured.', 'It is rejected, and the page asks what you did about it.']]]] },
  { role: 'Pharmacist', who: 'Checks ward orders and looks after the medicines.', before: 'Start at the beginning: the doctor needs the two trial medicines.', parts: [
    ['Before the others need them', [
      ['Open <b>Pharmacy &gt; Medicines</b> and click <b>Add Medicine</b>. Add <b>Trial Paracetamol</b>: generic name Paracetamol, tablet, price 10, stock 20, minimum 5, expiry next year.', 'It is in the list. Write the generic name exactly: the allergy warning needs it.'],
      ['Add <b>Trial Cetirizine</b> in the same way: generic name Cetirizine.', 'It is in the list. Tell the doctor.'],
      ['Add another one with stock <b>-5</b>.', 'It is refused.']]],
    ['Ward order, after the doctor has ordered for Anna', [
      ['Open <b>Nursing &gt; Medicine Round</b>. Find Anna under “Orders for the pharmacist to check”.', 'Medicine, dose, times and prescriber are shown.'],
      ['Compare the order with her allergy and click <b>Checked</b>.', 'The order leaves the list.'],
      ['Try to record a dose for Anna.', 'You cannot. Only nurses and doctors can.']]],
    ['Medicines', [
      ['Edit Trial Cetirizine and change the stock to 3.', 'It is marked <b>Low Stock</b>.'],
      ['Open <b>Purchasing &gt; Expiry Dates</b>.', 'Medicines that expire soon are listed.'],
      ['Open <b>Purchasing &gt; Requests and Orders</b>, choose an item, a quantity and a reason and click <b>Send for approval</b>.', 'The request waits for approval. You cannot approve it yourself.'],
      ['Open <b>Pharmacy &gt; Prescriptions</b> and print one.', 'The print-out is complete and easy to read.'],
      ['When the trial is over: edit both trial medicines and take away the tick at “Active”.', 'They can no longer be ordered.']]]] },
  { role: 'Billing', who: 'Makes Anna’s bill and takes the payment.', before: 'Use an account with the role Accountant. Never enter a real card.', parts: [
    ['Bill and payment', [
      ['Open <b>Billing &gt; New Bill</b> and choose Anna Trial. Add “Blood count”, quantity 2, price 750. Click <b>Create Bill</b>.', 'The total is <b>1,500</b>.'],
      ['Open the bill, click <b>Pay Bill</b> and pay 500 in cash.', 'Paid 500, open 1,000.'],
      ['Try to pay 2,000 now.', 'It is refused, because only 1,000 is open.'],
      ['Pay the other 1,000.', 'The status is <b>Paid</b>.'],
      ['Print the receipt and download the invoice.', 'Name, items, sums and payments are right.'],
      ['Click <b>Pay Now</b> twice quickly on another small bill.', 'The payment is recorded only once.']]],
    ['Control', [
      ['Open <b>Billing &gt; Bills</b> and filter by unpaid.', 'Anna’s paid bill is not in the list.'],
      ['Open <b>Finance</b> for today. Add up your payments by hand.', 'The report shows the same sum for your payments.'],
      ['Save the report as PDF and Excel.', 'Both files open and show the same figures.'],
      ['Look for Anna’s diagnosis or laboratory value.', 'You cannot open them.']]]] }];
const flow = [['Administrator', 'makes the accounts'], ['Pharmacist', 'adds two trial medicines'], ['Patient', 'signs up'], ['Administrator', 'approves'], ['Receptionist', 'registers the emergency'], ['Nurse', 'assesses'], ['Doctor', 'treats, admits, orders'], ['Pharmacist', 'checks the medicine'], ['Nurse', 'gives it'], ['Laboratory', 'enters the result'], ['Pathologist', 'signs'], ['Doctor', 'reviews, discharges'], ['Billing', 'makes the bill'], ['Patient', 'sees everything']];
let n;
const row = ([d, e]) => `<tr><td class="n">${++n}</td><td>${d}</td><td>${e}</td><td class="b"><i></i></td><td class="b"><i></i></td></tr>`;
const sheet = s => { n = 0; return `<section><header><h2>${s.role}</h2><p>${s.who}</p></header><div class="who"><span>Name</span><span>Date</span><span>Device</span></div><p class="before"><b>Before you start:</b> ${s.before}</p><table><thead><tr><th></th><th>Do this</th><th>This should happen</th><th>Yes</th><th>No</th></tr></thead>${s.parts.map(([t, r]) => `<tbody><tr class="part"><td colspan="5">${t}</td></tr>${r.map(row).join('')}</tbody>`).join('')}</table><div class="notes"><b>Notes</b> (step number and what happened)</div></section>`; };
const html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>MedyxHMS trial checklists</title><style>
@page{size:A4;margin:11mm 12mm}*{box-sizing:border-box}body{font:10.4pt/1.34 "Segoe UI",Arial,sans-serif;color:#1c2733;margin:0 auto;max-width:186mm}section{break-after:page;min-height:272mm;display:flex;flex-direction:column}section:last-child{break-after:auto}
h1{font-size:25pt;margin:0 0 2mm;color:#123c5a}h2{font-size:17pt;margin:0;color:#123c5a}h3{font-size:12.5pt;margin:4mm 0 1.2mm;color:#123c5a}header{border-bottom:2px solid #123c5a;padding-bottom:1.5mm}header p{margin:0}p{margin:0 0 2mm}
.who{display:flex;gap:5mm;margin:4mm 0 2.5mm}.who span{flex:1;border-bottom:1px solid #67788a;padding-bottom:.5mm;color:#4a5a69}table{border-collapse:collapse;width:100%}th{text-align:left;font-weight:600;border-bottom:1.5px solid #123c5a;padding:1mm 1.5mm}td{border-bottom:1px solid #c5ced6;padding:1.25mm 1.5mm;vertical-align:top}
section:not(:first-child) td:nth-child(2),th:nth-child(2){width:52%}.n{width:7mm;color:#4a5a69}.b{width:10mm;text-align:center}.b i{display:inline-block;width:4.4mm;height:4.4mm;border:1.2px solid #1c2733;border-radius:.6mm}.part td{background:#e8eff4;font-weight:600;border:0}tr{break-inside:avoid}.notes{flex:1;min-height:22mm;margin-top:3mm;border:1px solid #67788a;border-radius:1mm;padding:1.5mm 2mm;color:#4a5a69}
.warn{border:1.5px solid #a33;border-radius:1mm;padding:2mm 3mm;margin:3mm 0}ol,ul{margin:0 0 2mm;padding-left:6mm}li{margin-bottom:.6mm}.flow{columns:2;column-gap:8mm}.problem td{height:21mm}section .problem th:nth-child(2),section .problem td:nth-child(2){width:auto!important}
@media screen{body{padding:8mm}section{margin-bottom:12mm}}</style></head><body>
<section><h1>MedyxHMS trial checklists</h1><p>Version 2.2. Eight sheets, one per role. The testers follow one invented patient, <b>Anna Trial</b>, from sign-up to the paid bill.</p>
<div class="warn"><b>Invented patients only.</b> Never enter a real person, a real card or a real diagnosis. The system has no clinical approval: do not use anything it shows to treat somebody.</div>
<h3>The order</h3><ol class="flow">${flow.map(([a, b]) => `<li><b>${a}</b> ${b}</li>`).join('')}</ol><p>One person can play several roles, but needs an account for each.</p>
<h3>How to use a sheet</h3><ul><li>Do the steps from top to bottom and compare with “This should happen”.</li><li>Tick <b>Yes</b> or <b>No</b>. With No, write the step number and what you saw. A photo or screenshot helps.</li><li>Some steps are wrong on purpose. There the program must refuse.</li><li>Do not look for a way around a problem. The problem is what we want to know.</li></ul>
<h3>Stop and call the administrator at once if</h3><ul><li>you see the records of somebody else in the patient portal,</li><li>the program does not warn about the allergy,</li><li>a result, dose or payment is saved for the wrong person, or twice,</li><li>you can open something your role should not see.</li></ul>
<h3>How bad is a problem?</h3><table><tbody><tr><td style="width:9mm"><b>A</b></td><td>Danger for a patient, wrong person, wrong sum, or data open to others. Stop the trial.</td></tr><tr><td><b>B</b></td><td>The work cannot be finished.</td></tr><tr><td><b>C</b></td><td>It works, but it is slow, unclear or ugly.</td></tr></tbody></table>
<h3>After the trial</h3><p>The administrator switches off the accounts of the testers. The records with the name Trial stay and are easy to find.</p>
<h3>When is the trial passed?</h3><p>Every sheet is finished, no A or B is open, and each role says: “I could work with this.” A passed trial is <b>not</b> a clinical approval.</p></section>
${sheets.map(sheet).join('\n')}
<section><header><h2>Problem list</h2><p>The administrator collects all problems here.</p></header><table class="problem" style="margin-top:4mm"><thead><tr><th style="width:9mm">No.</th><th style="width:27mm">Role and step</th><th>What happened? What did you expect?</th><th style="width:14mm">A/B/C</th><th style="width:21mm">Solved on</th></tr></thead><tbody>${Array.from({ length: 10 }, (_, i) => `<tr><td class="n">${i + 1}</td><td></td><td></td><td></td><td></td></tr>`).join('')}</tbody></table><div class="who" style="margin-top:9mm"><span>Trial finished on</span><span>Name</span><span>Signature</span></div></section></body></html>`;
(async () => {
  fs.mkdirSync(out, { recursive: true }); const file = path.join(out, 'TRIAL_CHECKLISTS.html'); fs.writeFileSync(file, html);
  const b = await chromium.launch({ channel: 'msedge' }), p = await b.newPage(); await p.goto('file:///' + file.replace(/\\/g, '/')); await p.pdf({ path: path.join(out, 'TRIAL_CHECKLISTS.pdf'), preferCSSPageSize: true, printBackground: true });
  await p.setViewportSize({ width: 794, height: 1123 }); await p.emulateMedia({ media: 'print' }); console.log('heights in mm: ' + (await p.locator('section').evaluateAll(s => s.map(x => Math.round(x.getBoundingClientRect().height / 3.7795)))).join(', ')); await b.close();
})();
