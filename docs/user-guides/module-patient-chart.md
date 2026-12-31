# Patient chart (electronic health record)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Allergies, problems, history, immunisations, vital signs, notes, forms, consents, orders, results and visits of one patient.

## 2. Purpose

One place to understand a patient before deciding.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Patient Charts | Patient Charts > Charts | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Lab Technician, Pathologist, Radiologist |
| Emergency Access Review | Patient Charts > Emergency Access Review | SuperAdmin, Admin |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Diagnoses: doctors.
- A confidential chart opens only for the treating team, or in an emergency with a reason.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The **banner** at the top always shows name, age and allergies.
- Tabs: Overview, History, Vital signs, Notes and forms, Orders, Results, Visits and referrals, Consent.

## 7. Step by step

### How do I open a patient's chart?

1. Open **Patient Charts > Charts**.
2. Type the patient's name or ID and choose the patient.

The chart brings together problems, allergies, medicines, vital signs, notes, forms, orders, results and visits. The banner at the top always shows the allergies.

### How do I record an allergy?

1. Open the patient's chart under **Patient Charts > Charts**. The **Overview** tab opens.
2. Open **Add allergy**, enter the substance, the type, the reaction and the severity, and save it.

From then on the allergy is shown in the banner, and orders for that medicine raise an alert.

### How do I record a diagnosis or problem?

1. Open the patient's chart. The **Overview** tab opens.
2. Open **Add problem**, enter the problem, a code if your hospital uses one, the date it started and notes, and save it.
3. When it is over, change the status of the problem there.

Only doctors can add a diagnosis.

### How do I open another app for a patient?

1. As a doctor or nurse, open the patient's chart and click **Connected apps**.
2. Click the name of the app. It opens in a new tab and asks for permission.
3. Check the patient and the list of data, then click **Allow** or **Refuse**.

The app can read this one patient for an hour at most and cannot change anything. **End access** on the same page stops it at once. Confidential charts are never given to an app. If no app is listed, an administrator has to add it under **Connections**.

### How do I write a clinical note?

1. Open the patient's chart and choose the **Notes and forms** tab.
2. Open **Write a note**, choose the note type, enter a title and the text.
3. Save it as a draft, or sign it when it is finished.

A signed note cannot be changed. Corrections are added as a new version, and the earlier version stays readable.

### Why is a patient's chart closed to me?

The chart is marked confidential. It opens for the staff who treat the patient. If you need it in an emergency, enter the reason on the emergency access page and click **Open in an emergency**. You then get access for a limited time. Every use is recorded and reviewed by an administrator under **Patient Charts > Emergency Access Review**.

### How do I make a chart confidential?

A doctor or administrator opens the patient's chart, opens **Confidentiality**, enters the reason and saves it. **Open to all clinical staff** ends it again.

### Why does the growth chart show no percentiles?

There are four reasons. No growth reference has been approved. The approved one does not cover this age. The sex at birth is not recorded as male or female. Or the child was born early and has not reached the day it was due.

### How do I get a draft of a note?

1. Open **Write a note** in the chart, or the discharge form of the patient, and click **Prepare a draft**. It can take a minute or two. You can go on writing.
2. Compare each line with the entry of the record shown below it. A yellow remark names words or numbers that are not in the entry.
3. Mark the lines that are right and click **Put the marked lines into the text**.
4. Read **In the record but not in the draft** and add what is missing. Change the text as you need, then save it.

Nothing is saved until you save it, and it is then your own note. A language model on the hospital's own computer writes the lines. They can be wrong or incomplete.

### How do I allow or stop drafts of notes?

1. Open **Patient Charts > Drafts of Notes**.
2. Tick or untick **Doctors may use drafts**. To switch on, enter who approved the use in the hospital.
3. Click **Save**.

The setting counts everywhere and every change is recorded. Drafts can only be switched on when a language model runs on the hospital's own computer.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open to all clinical staff** | Chart | Opens the entry. |
| **New order** | Chart | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add to the list** | Chart | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add** | Chart | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add history** | Chart | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save observations** | Chart | Saves this step with your name and the time. |
| **Save note** | Chart | Saves this step with your name and the time. |
| **Save new version** | Clinical Note | Saves this step with your name and the time. |

## 9. Important form fields

**Chart**

| Field | Required | Kind |
|---|---|---|
| Substance | Yes | text |
| Description | Yes | text |
| Vaccine | Yes | text |
| Given on | Yes | date |
| Time taken | Yes | date and time |
| Title | Yes | text |
| Note | Yes | text |
| Type | No | choose from a list |
| Reaction | No | text |
| Responsible clinician | No | text |
| Severity | No | choose from a list |
| Category | No | choose from a list |
| When | No | text |
| Dose | No | text |

The form has 21 more optional or less used fields.

**Clinical Note**

| Field | Required | Kind |
|---|---|---|
| Title | Yes | text |

## 10. Example

1. The doctor opens the chart and reads the banner and the Overview tab.
2. The doctor adds a problem and writes a note, saves a draft, and signs it when finished.
3. Two days later the doctor corrects the note. The new version is shown; the earlier one can still be read.

## 11. Screenshots

All pictures come from the running application with invented patients.

![A nurse decides whether an app may read a record](../screenshots/connected-app-permission.png)

*A nurse decides whether an app may read a record. Page `/ConnectedApps/Authorize`, signed in as Nurse.*

![Patient chart: the banner always shows the allergies](../screenshots/patient-chart.png)

*Patient chart: the banner always shows the allergies. Page `/ClinicalChart/Chart/{id}`, signed in as Doctor.*

![Notes and forms in the chart](../screenshots/patient-chart-notes.png)

*Notes and forms in the chart. Page `/ClinicalChart/Chart/{id}`, signed in as Doctor.*

![Vital signs in the chart](../screenshots/chart-vital-signs.png)

*Vital signs in the chart. Page `/ClinicalChart/Chart/{id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "This chart is confidential" | You do not treat this patient at the moment. In an emergency enter a reason to open it for a limited time. |
| Only a doctor can add a diagnosis | Nurses record observations, notes and allergies. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Can a signed note be deleted?**

No. Correct it with a new version and a reason.

**Who sees that I opened a chart?**

Changes and emergency access are written to the audit log. Administrators review emergency access.

> **Safety:** An empty allergy list means nobody recorded an allergy. It does not mean there is none.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Nursing](module-nursing.md)
- [Specialist services](module-specialist-services.md)
