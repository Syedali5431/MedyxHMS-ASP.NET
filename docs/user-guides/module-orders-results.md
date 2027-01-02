# Orders, results and clinical alerts

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Order laboratory, imaging, medicines and procedures. Review results. Answer alerts. Maintain the alert rules.

## 2. Purpose

Every request has an owner and a status, and no critical result stays unseen.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Clinical Orders | Patient Charts > Orders | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Lab Technician, Pathologist, Radiologist |
| Results to Review | Patient Charts > Results to Review | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist, Radiologist |
| Clinical Alerts | Patient Charts > Clinical Alerts | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Decision Support Rules | Patient Charts > Alert Rules | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Authorising an order and continuing past an alert: doctors.
- Validating an alert rule: a second doctor, not the one who wrote it.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Orders** has tabs by status: to authorise, open, finished.
- **Results to Review** lists results that no doctor has seen, critical ones first.
- **Clinical Alerts** lists open warnings.
- **Alert Rules** holds the hospital's own rules.

## 7. Step by step

### How do I order a lab test, an X-ray, a medicine or a procedure?

1. Open **Patient Charts > Orders** and click **New order**, or click **New order** on the patient's chart.
2. Find the patient and choose what you want to order: laboratory, imaging, medication or procedure.
3. Choose the test, examination, procedure or medicine. For a medicine also enter dose, route and how often.
4. Enter the priority and the reason, and click **Place order**.

A doctor's order goes straight to the laboratory, radiology or the ward. An order entered by a nurse waits until a doctor authorises it. If an alert appears, choose another medicine or, as a doctor, enter the reason why you continue.

A medicine is also compared with the outpatient prescriptions whose days are not over. The alert then names the day of the prescription. Ask the patient whether the medicine is still taken.

### How do I compare home medicines with the hospital orders?

1. As a doctor open **Patient Charts > Medicine Comparison** and click **Compare** in the row of the patient.
2. Choose for each medicine: continue, change, pause or stop. A reason is needed unless it goes on as before, and always when a critical alert is shown.
3. Choose with whom the home list was checked and click **Save decisions**.
4. The next page shows which medicines are **Not ordered** yet. Click **Order now** to order them.

**Pause** and **Stop** end the hospital order at once. Nothing is ordered by itself. The comparison is due at admission, after a move to another ward and before discharge. If it was not done 24 hours after the admission, a clinical alert reminds the care team; the hospital can change this time.

### How do I authorise or cancel an order?

Open **Patient Charts > Orders**. **To authorise** lists orders that wait for a doctor. Open one with a click and authorise or reject it. To cancel an open order, open it, enter the reason and click **Cancel order**. A running medicine is stopped on the medication chart with **Stop** and a reason.

### How do I review laboratory and imaging results?

1. Open **Patient Charts > Results to Review**. Critical results are listed under **Critical**.
2. Open the result and check it.
3. Enter what you did about it. This is required for critical results. Then click **Reviewed**.

Only doctors can review results. A critical result that nobody reviews in time is brought to attention again.

### What are clinical alerts?

Alerts warn about recorded allergies, the same medicine ordered or prescribed twice, and the rules your hospital has approved (interactions, duplicate therapy, limits for vital signs and laboratory values). They support the clinician and never decide. Open **Patient Charts > Clinical Alerts** to see open alerts and answer them.

### How do I add a clinical alert rule?

1. Open **Patient Charts > Alert Rules** and fill in **Add a rule**. The clinical source is required.
2. Click **Save as draft**. A draft gives no alerts.
3. Open the rule and test the version with **Run test**: one case that must alert and one that must stay silent.
4. Another qualified person enters the approving authority and clicks **Approve**.

MedyxHMS contains no medical rules of its own. Your hospital is responsible for the content.

### How do I use an order set?

1. Open the ward page, the emergency visit or the chart of the patient and click **Order set**. Then click **Use this set**.
2. Remove the tick from every line this patient does not need. Lines that are ordered already cannot be ticked.
3. Read the notes under the medicines. Enter each dose marked **to be decided**.
4. Write the reason and click **Place the ticked orders**.

Every line goes through the same checks as a single order. If one line needs a correction, nothing is ordered yet and what you typed stays. Only a doctor can continue in spite of an alert, with a reason. The set of a nurse waits for a doctor, who can authorise all its lines together.

### How do I write or approve an order set?

1. As a doctor open **Patient Charts > Order Sets** and click **Write a set**. Enter the name, for which patients it is meant and the clinical source.
2. Click **Add a line** for each test, examination, medicine or procedure.
3. Click **Send for approval**.
4. A doctor who did not write on it opens the set, reads it, enters the date of the next review and clicks **Approve**, or **Send back** with a reason.

An approved set is not changed: start a new version. The old one stays in use until the new one is approved. An administrator or a doctor can switch a set off at once. MedyxHMS brings no sets of its own.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open** | Clinical Orders | Opens the entry. |
| **All types** | Clinical Orders | Goes to the list. |
| **New order** | Clinical Orders | Opens the form for a new entry, or saves it when you are already on the form. |
| **All orders** | Order | Goes to the list. |
| **Cancel order** | Order | Stops the entry. A reason is usually required. |
| **Reviewed** | Results to Review | Records your decision with your name and the time. |
| **Save as draft** | Decision Support Rules | It stores your work without finishing it. You can open it again and change it. Others see that it is a draft. |

## 9. Important form fields

**New Order**

| Field | Required | Kind |
|---|---|---|
| Laboratory test | Yes | choose from a list |
| Examination | Yes | choose from a list |
| Procedure | Yes | text |
| Medicine | Yes | choose from a list |
| Dose | Yes | text |
| How often | Yes | text |
| Reason for the order | Yes | text |
| Find a patient | No | text |
| What do you want to order? | No | choose from a list |
| Priority | No | choose from a list |
| Route | No | choose from a list |
| At which times | No | text |
| Only as needed, without fixed times | No | tick box |
| Start | No | date and time |

The form has 2 more optional or less used fields.

**Order**

| Field | Required | Kind |
|---|---|---|
| Reason for cancelling | Yes | text |

**Decision Support Rules**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| First medicine | Yes | text |
| Second medicine | Yes | text |
| Medicines of the group, separated by commas | Yes | text |
| Laboratory test | Yes | choose from a list |
| Message shown to the clinician | Yes | text |
| Clinical source (guideline, formulary or policy, with edition) | Yes | text |
| Type | No | choose from a list |
| Severity | No | choose from a list |
| Vital sign | No | choose from a list |
| Alert below | No | number |
| Alert above | No | number |

## 10. Example

1. A nurse enters an order by telephone. It waits under **To authorise**.
2. The doctor authorises it. The laboratory sees it in its own list.
3. The laboratory enters a result outside the approved limits. The doctor gets a notification.
4. The doctor opens **Results to Review**, enters what was done and clicks **Reviewed**.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Clinical orders](../screenshots/clinical-orders.png)

*Clinical orders. Page `/Orders`, signed in as Doctor.*

![Writing an order](../screenshots/clinical-order-form.png)

*Writing an order. Page `/Orders/Create?patientId={id}`, signed in as Doctor.*

![An order with its history](../screenshots/order-details.png)

*An order with its history. Page `/Orders/Details/{id}`, signed in as Doctor.*

![Results waiting for review](../screenshots/results-review.png)

*Results waiting for review. Page `/Results`, signed in as Doctor.*

![Clinical alerts](../screenshots/clinical-alerts.png)

*Clinical alerts. Page `/DecisionSupport`, signed in as Doctor.*

![Alert rules of the hospital](../screenshots/alert-rules.png)

*Alert rules of the hospital. Page `/DecisionSupport/Rules`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "An alert needs your decision" | An allergy or a critical rule applies. Choose another medicine, or as a doctor enter the reason for continuing. |
| "… is already ordered for this patient and not finished" | The same test is open. Use that order. |
| "This order is not waiting for authorisation" | Somebody already decided. Reload the page. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Why are there no interaction alerts?**

MedyxHMS is delivered without medical rules. Your hospital enters rules from its formulary or a licensed source, and a second doctor validates them.

**Can I switch an alert off?**

A doctor can switch a rule off. Allergy checks always run.

> **Safety:** Alerts support the clinician. No alert does not mean that an order is safe.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Laboratory (pathology)](module-laboratory.md)
- [Radiology and imaging](module-radiology.md)
- [Medication administration (eMAR)](module-medication-chart.md)
