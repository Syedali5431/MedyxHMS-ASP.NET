# Patient chart, orders, results and alerts

## How do I open a patient's chart?
> url: /ClinicalChart | keywords: ehr, electronic health record, medical record, patient history, clinical record, chart, timeline
1. Open **Patient Charts > Charts**.
2. Type the patient's name or ID and choose the patient.

The chart brings together problems, allergies, medicines, vital signs, notes, forms, orders, results and visits. The banner at the top always shows the allergies.

## How do I record an allergy?
> url: /ClinicalChart/Chart | open: /ClinicalChart | keywords: allergy, reaction, reacts to, allergic to, penicillin, intolerance, add allergy
1. Open the patient's chart under **Patient Charts > Charts**. The **Overview** tab opens.
2. Open **Add allergy**, enter the substance, the type, the reaction and the severity, and save it.

From then on the allergy is shown in the banner, and orders for that medicine raise an alert.

## How do I record a diagnosis or problem?
> url: /ClinicalChart/Chart | open: /ClinicalChart | keywords: diagnosis, problem list, condition, icd, code, record diagnosis
1. Open the patient's chart. The **Overview** tab opens.
2. Open **Add problem**, enter the problem, a code if your hospital uses one, the date it started and notes, and save it.
3. When it is over, change the status of the problem there.

Only doctors can add a diagnosis.

## How do I open another app for a patient?
> url: /ConnectedApps | keywords: connected apps, app, external app, allow app, open app, end access, third party app
1. As a doctor or nurse, open the patient's chart and click **Connected apps**.
2. Click the name of the app. It opens in a new tab and asks for permission.
3. Check the patient and the list of data, then click **Allow** or **Refuse**.

The app can read this one patient for an hour at most and cannot change anything. **End access** on the same page stops it at once. Confidential charts are never given to an app. If no app is listed, an administrator has to add it under **Connections**.

## How do I write a clinical note?
> url: /ClinicalChart/Chart | open: /ClinicalChart | keywords: progress note, soap, doctor note, sign note, addendum, documentation, ward round, progress note
1. Open the patient's chart and choose the **Notes and forms** tab.
2. Open **Write a note**, choose the note type, enter a title and the text.
3. Save it as a draft, or sign it when it is finished.

A signed note cannot be changed. Corrections are added as a new version, and the earlier version stays readable.

## How do I order a lab test, an X-ray, a medicine or a procedure?
> url: /Orders/Create | keywords: new order, request lab test, imaging request, prescribe medicine, medication order, blood test, scan, procedure order, investigation, new order
1. Open **Patient Charts > Orders** and click **New order**, or click **New order** on the patient's chart.
2. Find the patient and choose what you want to order: laboratory, imaging, medication or procedure.
3. Choose the test, examination, procedure or medicine. For a medicine also enter dose, route and how often.
4. Enter the priority and the reason, and click **Place order**.

A doctor's order goes straight to the laboratory, radiology or the ward. An order entered by a nurse waits until a doctor authorises it. If an alert appears, choose another medicine or, as a doctor, enter the reason why you continue.

A medicine is also compared with the outpatient prescriptions whose days are not over. The alert then names the day of the prescription. Ask the patient whether the medicine is still taken.

## How do I record the medicines a patient takes at home?
> url: /MedicineReconciliation/Patient | open: /MedicineReconciliation | keywords: home medicines, medicines at home, own medicines, medication history, medicine list, takes at home, current medication, regular medicines
1. Open **Patient Charts > Medicine Comparison** and click the patient. **All patients in the hospital** also shows those with nothing to do. For other patients open the chart, tab **Medicines**, and click **Open list**.
2. Under **Add a medicine** enter the name and strength, the dose, how often it is taken, when it was last taken and who says so. Click **Add**.
3. Medicines from your own pharmacy of the last six months are offered below the form. Click **The patient takes it: add** when that is true.

Use **Change** in the row to correct a dose or to close an entry. A reason is needed. Doctors, nurses and pharmacists can do this. An allergy to the medicine is shown at once.

## How do I compare home medicines with the hospital orders?
> url: /MedicineReconciliation/Compare | open: /MedicineReconciliation | keywords: medicine reconciliation, medication reconciliation, compare medicines, medicines at admission, medicines after transfer, continue change stop, home medicines forgotten
1. As a doctor open **Patient Charts > Medicine Comparison** and click **Compare** in the row of the patient.
2. Choose for each medicine: continue, change, pause or stop. A reason is needed unless it goes on as before, and always when a critical alert is shown.
3. Choose with whom the home list was checked and click **Save decisions**.
4. The next page shows which medicines are **Not ordered** yet. Click **Order now** to order them.

**Pause** and **Stop** end the hospital order at once. Nothing is ordered by itself. The comparison is due at admission, after a move to another ward and before discharge. If it was not done 24 hours after the admission, a clinical alert reminds the care team; the hospital can change this time.

## How do I decide which medicines a patient takes after discharge?
> url: /MedicineReconciliation/Compare | open: /MedicineReconciliation | keywords: medicines for home, discharge medicines, medicines after discharge, take home medicines, medicines on discharge report
1. On the page **Discharge Patient** click **Decide now** in the line about the medicines.
2. Decide for each medicine: as before, change, pause or stop. A medicine that was new in the hospital can be taken on at home or marked **Only in the hospital**.
3. Click **Save decisions**, then **Discharge patient**.

The discharge report prints the list with the words new, changed, unchanged, paused and stopped. At the discharge the home list is brought up to date and all hospital orders end. You can discharge without this list, but the report then has only the free text.

## How do I authorise or cancel an order?
> url: /Orders | keywords: authorise, approve order, verbal order, cancel order, pending order, stop medicine
Open **Patient Charts > Orders**. **To authorise** lists orders that wait for a doctor. Open one with a click and authorise or reject it. To cancel an open order, open it, enter the reason and click **Cancel order**. A running medicine is stopped on the medication chart with **Stop** and a reason.

## How do I review laboratory and imaging results?
> url: /Results | keywords: results, review result, critical result, abnormal, acknowledge result, results not looked at, unread results
1. Open **Patient Charts > Results to Review**. Critical results are listed under **Critical**.
2. Open the result and check it.
3. Enter what you did about it. This is required for critical results. Then click **Reviewed**.

Only doctors can review results. A critical result that nobody reviews in time is brought to attention again.

## What are clinical alerts?
> url: /DecisionSupport | keywords: decision support, alert, interaction, warning, critical alert, cds
Alerts warn about recorded allergies, the same medicine ordered or prescribed twice, and the rules your hospital has approved (interactions, duplicate therapy, limits for vital signs and laboratory values). They support the clinician and never decide. Open **Patient Charts > Clinical Alerts** to see open alerts and answer them.

## How do I add a clinical alert rule?
> url: /DecisionSupport/Rules | keywords: validate rule, medical rule, limit, alert rule, decision support rule, drug interaction rule, new rule, interaction, dose limit, approve rule, test rule, warn doctors, combined drugs
1. Open **Patient Charts > Alert Rules** and fill in **Add a rule**. The clinical source is required.
2. Click **Save as draft**. A draft gives no alerts.
3. Open the rule and test the version with **Run test**: one case that must alert and one that must stay silent.
4. Another qualified person enters the approving authority and clicks **Approve**.

MedyxHMS contains no medical rules of its own. Your hospital is responsible for the content.

## Why is a patient's chart closed to me?
> url: /ClinicalChart | keywords: confidential, restricted chart, emergency access, break the glass, cannot open chart
The chart is marked confidential. It opens for the staff who treat the patient. If you need it in an emergency, enter the reason on the emergency access page and click **Open in an emergency**. You then get access for a limited time. Every use is recorded and reviewed by an administrator under **Patient Charts > Emergency Access Review**.

## How do I make a chart confidential?
> url: /ClinicalChart/Chart | open: /ClinicalChart | keywords: restrict, privacy, vip, sensitive, protect record
A doctor or administrator opens the patient's chart, opens **Confidentiality**, enters the reason and saves it. **Open to all clinical staff** ends it again.

## How do I use an order set?
> url: /OrderSets/Place | open: /OrderSets | keywords: order set, order sets, use a set, group of orders, bundle of orders, order several things together, standard orders, place set
1. Open the ward page, the emergency visit or the chart of the patient and click **Order set**. Then click **Use this set**.
2. Remove the tick from every line this patient does not need. Lines that are ordered already cannot be ticked.
3. Read the notes under the medicines. Enter each dose marked **to be decided**.
4. Write the reason and click **Place the ticked orders**.

Every line goes through the same checks as a single order. If one line needs a correction, nothing is ordered yet and what you typed stays. Only a doctor can continue in spite of an alert, with a reason. The set of a nurse waits for a doctor, who can authorise all its lines together.

## How do I write or approve an order set?
> url: /OrderSets/Edit | open: /OrderSets | keywords: write order set, create order set, change order set, approve order set, new version of set, switch off set, review of set, send set back
1. As a doctor open **Patient Charts > Order Sets** and click **Write a set**. Enter the name, for which patients it is meant and the clinical source.
2. Click **Add a line** for each test, examination, medicine or procedure.
3. Click **Send for approval**.
4. A doctor who did not write on it opens the set, reads it, enters the date of the next review and clicks **Approve**, or **Send back** with a reason.

An approved set is not changed: start a new version. The old one stays in use until the new one is approved. An administrator or a doctor can switch a set off at once. MedyxHMS brings no sets of its own.

## How do I record the growth of a child?
> url: /Growth | keywords: growth chart, percentile, child weight, child height, head circumference, baby weight, growth curve, premature, corrected age
1. Open **Patient Charts > Growth Charts** and choose the child, or click **Growth** in the chart of the child.
2. Open **Record a measurement**, enter the day and the values: weight in kilograms, length or height and head circumference in centimetres.
3. Choose **Lying** or **Standing**. The curves for the two are different.
4. Click **Save**.

For a child born before 37 weeks enter the weeks at birth and click **Save weeks**. The page then uses the corrected age until the age the hospital has set. Weight and height from the vital signs are shown on the same page. A wrong value is struck out with a reason. A percentile is no diagnosis.

## Why does the growth chart show no percentiles?
> url: /Growth/References | keywords: no percentiles, no curves, growth reference, CDC, WHO growth, approve reference
There are four reasons. No growth reference has been approved. The approved one does not cover this age. The sex at birth is not recorded as male or female. Or the child was born early and has not reached the day it was due.

## How do I put a growth reference into use?
> url: /Growth/References | for: Doctor, Admin | keywords: growth reference, CDC growth charts, WHO table, LMS, approve growth, load percentile table
1. Open **Patient Charts > Growth References**.
2. Enter the ages and click **Load as a draft** under the CDC growth charts, or load a table of your own with its source and your right to use it.
3. A different doctor opens **Tables and values to compare with the source**, compares, enters the approving authority and clicks **Approve**.

Two references cannot be in use for the same age. To change one, click **Take out of use** first.

## How do I get a draft of a note?
> url: /ClinicalChart/Chart | open: /ClinicalChart | for: Doctor | keywords: draft note, prepare a draft, write note automatically, automatic note, AI note, model writes, course in hospital draft, discharge report draft
1. Open **Write a note** in the chart, or the discharge form of the patient, and click **Prepare a draft**. It can take a minute or two. You can go on writing.
2. Compare each line with the entry of the record shown below it. A yellow remark names words or numbers that are not in the entry.
3. Mark the lines that are right and click **Put the marked lines into the text**.
4. Read **In the record but not in the draft** and add what is missing. Change the text as you need, then save it.

Nothing is saved until you save it, and it is then your own note. A language model on the hospital's own computer writes the lines. They can be wrong or incomplete.

## Why is a line left out of a draft, or no draft offered?
> url: /Drafts | for: Doctor, Admin | keywords: draft left out, no draft, draft switched off, prepare a draft missing, draft does not work, draft failed
A line is left out when it names a number, a medicine or an act that is not in the entry it comes from, or says the opposite. The reason is shown under the lines left out.

The button is only there for doctors, when the hospital has switched drafts on and a language model runs on its own computer. The page **Drafts of Notes** shows how drafts are used.

## How do I allow or stop drafts of notes?
> url: /Drafts | for: Admin | keywords: allow drafts, AI notes setting, approve drafts, stop drafts
1. Open **Patient Charts > Drafts of Notes**.
2. Tick or untick **Doctors may use drafts**. To switch on, enter who approved the use in the hospital.
3. Click **Save**.

The setting counts everywhere and every change is recorded. Drafts can only be switched on when a language model runs on the hospital's own computer.

## How do I record a resuscitation decision?
> url: /CareDecisions/Patient | open: /CareDecisions | for: Doctor | keywords: resuscitation, DNR, DNAR, do not resuscitate, not for resuscitation, goals of care, limits of treatment, comfort care, code status
1. Open **Patient Charts > Care Decisions** and choose the patient, or click **Care decisions** in the chart.
2. Choose the resuscitation and the treatment. Write the reason, what is given and what is not.
3. Choose with whom it was discussed. If it was not discussed, write why.
4. Enter the day of the next review and click **Save decision**.

The decision stands at the top of every page of this patient. Only a doctor can record or withdraw it. A new decision replaces the one before, which stays readable. If nothing is recorded, the rules of your hospital apply.

## Why does the page say that a doctor must check the resuscitation decision?
> url: /CareDecisions | keywords: review is late, from before this stay, two different decisions, resuscitation review, old DNR
The day of the review has passed, the decision was made before this stay, or two records of the patient were put together and their decisions differ. The newest decision still counts until a doctor records it again or changes it. A decision never ends by itself.

## Where do I record an advance care directive or who decides for the patient?
> url: /CareDecisions/Patient | open: /CareDecisions | for: Doctor, Nurse | keywords: advance directive, living will, substitute decision maker, power of attorney, next of kin decides, wishes of the patient, advance care plan
1. Open **Patient Charts > Care Decisions** and choose the patient.
2. Under **Advance care plan** choose the kind. For a decision maker enter the name and the phone number, for a directive what it says and where the original is kept.
3. Click **Add to the plan**.

If a document does not count any more, open **Does not count any more** and write why. It stays readable.

## How do I set the highest dose of a medicine?
> url: /DoseLimits | for: Doctor, Pharmacist | keywords: dose limit, maximum dose, highest dose, daily maximum, mg per kg, paediatric dose, child dose, overdose warning, renal dose, kidney dose, approve limit
1. Open **Patient Charts > Dose Limits** and click **New limit**.
2. Enter the substance, for which ages it is, and the highest dose at once and in 24 hours. Limits for each kilogram and for weak kidneys are possible. Enter the source with its page.
3. Click **Save as draft**.
4. Another pharmacist or doctor opens the limit, compares it with the source, tries it under **Try this limit** and clicks **Approve**.

MedyxHMS brings no dose limits. Until one is approved, no dose is checked. An approved limit is not edited: **Change this limit** makes a new draft.

## What does "Dose not checked" mean?
> url: /DoseLimits | keywords: dose not checked, dose could not be read, no recent weight, no recent kidney value, dose not compared, dose warning missing
There is a limit for the medicine, but the program could not compare the dose. The reason stands in the message: the dose is not a number with a unit, the strength of the tablet is missing, the medicine has two substances, there is no recent weight or kidney value, or the frequency of a prescription does not say how often a day. A limit for one route is not compared with a prescription, because a prescription has no route. Check the dose yourself. A medicine without a limit gets no message: the page **Dose Limits** lists these medicines.

## How do I check the doses of a patient and enter a kidney value?
> url: /DoseLimits/Patient | open: /ClinicalChart | for: Doctor, Nurse, Pharmacist | keywords: eGFR, creatinine clearance, kidney function, renal function, check doses, GFR, dose check
1. Open the chart of the patient and click **Dose check**. It compares every present medicine with the limits.
2. To add a kidney value enter it in mL/min with the day and the method, and click **Add**. Do not enter the creatinine.

If a dose is above a limit with the new value, an alert appears in the chart. A pharmacist or a doctor can choose a laboratory test under **Dose Limits**, whose result is then used as the kidney value.
