# Resuscitation and care plans

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Whether a patient is resuscitated, which treatment is given, and who decides when the patient cannot.

## 2. Purpose

In an emergency everybody sees the same decision at the top of every page, with its doctor and its day.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Care Decisions | Patient Charts > Care Decisions | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Lab Technician, Pathologist, Radiologist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reading: everybody who may read charts. The front desk does not see it.
- Deciding and withdrawing: doctors.
- Documents of the advance care plan: doctors and nurses.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Care Decisions** lists the patients in the wards; those a doctor must look at come first.
- The page of a patient shows **what counts now**, the **advance care plan** and the **earlier decisions**.
- The line at the top of a patient page is violet for **NOT FOR RESUSCITATION**.

## 7. Step by step

### How do I record a resuscitation decision?

1. Open **Patient Charts > Care Decisions** and choose the patient, or click **Care decisions** in the chart.
2. Choose the resuscitation and the treatment. Write the reason, what is given and what is not.
3. Choose with whom it was discussed. If it was not discussed, write why.
4. Enter the day of the next review and click **Save decision**.

The decision stands at the top of every page of this patient. Only a doctor can record or withdraw it. A new decision replaces the one before, which stays readable. If nothing is recorded, the rules of your hospital apply.

### Why does the page say that a doctor must check the resuscitation decision?

The day of the review has passed, the decision was made before this stay, or two records of the patient were put together and their decisions differ. The newest decision still counts until a doctor records it again or changes it. A decision never ends by itself.

### Where do I record an advance care directive or who decides for the patient?

1. Open **Patient Charts > Care Decisions** and choose the patient.
2. Under **Advance care plan** choose the kind. For a decision maker enter the name and the phone number, for a directive what it says and where the original is kept.
3. Click **Add to the plan**.

If a document does not count any more, open **Does not count any more** and write why. It stays readable.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Show** | Care Decisions | Shows only the rows that match your choice. Nothing is changed. |
| **Ward list** | Care Decisions of a Patient | Goes to the list. |
| **Save decision** | Care Decisions of a Patient | Saves this step with your name and the time. |
| **Save** | Care Decisions of a Patient | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Add to the plan** | Care Decisions of a Patient | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**Care Decisions of a Patient**

| Field | Required | Kind |
|---|---|---|
| Reason for withdrawing | Yes | text |
| Resuscitation | Yes | choose from a list |
| Treatment | Yes | choose from a list |
| Reason | Yes | text |
| Discussed with | Yes | choose from a list |
| What is given and what is not | No | text |
| Next review | No | date |
| Who was there and what was said | No | text |
| Kind | No | choose from a list |
| Signed on | No | date |
| Name of the person | No | text |
| Relationship | No | text |
| Phone | No | text |
| What it says | No | text |

The form has 1 more optional or less used fields.

## 10. Example

1. A patient with an advanced illness tells the doctor that he does not want to be resuscitated.
2. The doctor records the decision, the reason, who was there and a review in seven days.
3. A nurse adds the daughter as the person who decides, with her phone number.
4. At night the nurse on duty sees the line at the top of the medication chart.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Care decisions of the patients in the wards](../screenshots/care-list.png)

*Care decisions of the patients in the wards. Page `/CareDecisions`, signed in as Nurse.*

![Resuscitation decision and advance care plan of a patient](../screenshots/care-patient.png)

*Resuscitation decision and advance care plan of a patient. Page `/CareDecisions/Patient/{id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Enter the day of the next review." | Every limit of treatment needs a day on which a doctor looks at it again. |
| "Write why it was not discussed." | For example: the patient is unconscious and no relative could be reached. |
| "A doctor must check this decision" | The review is late, or the decision is older than this stay. Record it again to confirm it. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**What counts when nothing is recorded?**

The rules of your hospital. The program does not assume anything.

**Does a decision end at discharge?**

No. At the next stay it is marked as from before this stay, and a doctor confirms or changes it.

**Can a decision be deleted?**

No. It is withdrawn with a reason and stays readable.

> **Safety:** The words of the decisions and the rules for reviews need the approval of your hospital. The program does not replace the signed form where the law asks for one.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Nursing](module-nursing.md)
