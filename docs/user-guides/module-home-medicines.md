# Home medicines and medicine comparison

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

The list of medicines a patient takes at home, and the comparison with the hospital orders at admission, after a move and before going home.

## 2. Purpose

No medicine gets lost or is taken twice when a patient comes, moves or goes.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Medicine Comparison | Patient Charts > Medicine Comparison | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Writing the home list: doctors, nurses and pharmacists. Administrators can look.
- Deciding about medicines: doctors.
- Ordering: doctors; an order entered by a nurse waits for a doctor.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Medicine Comparison** lists the patients in the hospital. **To do** shows those whose comparison is missing.
- The page of a patient has the home list, medicines from the own pharmacy to take over, and earlier comparisons.
- The comparison shows home and hospital side by side. **Differs** marks another dose, route or time.
- The stay, the medication chart and the discharge page show in one line whether something is due.

## 7. Step by step

### How do I record the medicines a patient takes at home?

1. Open **Patient Charts > Medicine Comparison** and click the patient. **All patients in the hospital** also shows those with nothing to do. For other patients open the chart, tab **Medicines**, and click **Open list**.
2. Under **Add a medicine** enter the name and strength, the dose, how often it is taken, when it was last taken and who says so. Click **Add**.
3. Medicines from your own pharmacy of the last six months are offered below the form. Click **The patient takes it: add** when that is true.

Use **Change** in the row to correct a dose or to close an entry. A reason is needed. Doctors, nurses and pharmacists can do this. An allergy to the medicine is shown at once.

### How do I compare home medicines with the hospital orders?

1. As a doctor open **Patient Charts > Medicine Comparison** and click **Compare** in the row of the patient.
2. Choose for each medicine: continue, change, pause or stop. A reason is needed unless it goes on as before, and always when a critical alert is shown.
3. Choose with whom the home list was checked and click **Save decisions**.
4. The next page shows which medicines are **Not ordered** yet. Click **Order now** to order them.

**Pause** and **Stop** end the hospital order at once. Nothing is ordered by itself. The comparison is due at admission, after a move to another ward and before discharge. If it was not done 24 hours after the admission, a clinical alert reminds the care team; the hospital can change this time.

### How do I decide which medicines a patient takes after discharge?

1. On the page **Discharge Patient** click **Decide now** in the line about the medicines.
2. Decide for each medicine: as before, change, pause or stop. A medicine that was new in the hospital can be taken on at home or marked **Only in the hospital**.
3. Click **Save decisions**, then **Discharge patient**.

The discharge report prints the list with the words new, changed, unchanged, paused and stopped. At the discharge the home list is brought up to date and all hospital orders end. You can discharge without this list, but the report then has only the free text.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **All patients in the hospital** | Medicine Comparison | Goes to the list. |
| **Save** | Home Medicines | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Close entry** | Home Medicines | Saves this step with your name and the time. |
| **Add** | Home Medicines | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save decisions** | Compare Medicines | Saves this step with your name and the time. |
| **Order now** | Compared Medicines | Opens the form for a new entry, or saves it when you are already on the form. |
| **Discharge patient** | Compared Medicines | Saves this step with your name and the time. |

## 9. Important form fields

**Home Medicines**

| Field | Required | Kind |
|---|---|---|
| Reason for the change | Yes | text |
| Why the entry ends | Yes | text |
| Medicine and strength | Yes | text |
| Dose | No | text |
| Route | No | choose from a list |
| How often | No | text |
| Last taken | No | text |
| What happened | No | choose from a list |
| Taken for | No | text |
| Who or what says so? | No | choose from a list |

**Compare Medicines**

| Field | Required | Kind |
|---|---|---|
| Decision | Yes | choose from a list |
| The home list was checked with | Yes | choose from a list |
| New dose | No | text |
| New route | No | choose from a list |
| How often | No | text |
| Reason | No | text |
| Notes | No | text |

## 10. Example

1. A patient is admitted with a bag of medicine packs. The nurse enters them under **Home medicines**.
2. The doctor compares: the blood pressure tablet goes on, the diabetes tablet is paused because of an examination.
3. The next page shows that the blood pressure tablet is not ordered yet. The doctor clicks **Order now**.
4. Before the discharge the doctor decides about each medicine again. The report tells the patient and the family doctor what is new, changed and stopped.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Medicine comparison: who still needs one](../screenshots/medicine-comparison.png)

*Medicine comparison: who still needs one. Page `/MedicineReconciliation?show=all`, signed in as Doctor.*

![Home medicines of a patient](../screenshots/home-medicines.png)

*Home medicines of a patient. Page `/MedicineReconciliation/Patient/{id}`, signed in as Nurse.*

![Deciding about the medicines for home](../screenshots/medicine-compare.png)

*Deciding about the medicines for home. Page `/MedicineReconciliation/Compare?stage=Discharge&admissionId={id}`, signed in as Doctor.*

![Decisions at admission and what is ordered](../screenshots/medicine-decisions.png)

*Decisions at admission and what is ordered. Page `/MedicineReconciliation/Details/{id}`, signed in as Doctor.*

![The discharge page says whether the medicines are decided](../screenshots/discharge-medicines.png)

*The discharge page says whether the medicines are decided. Page `/Discharge/Patient?admissionId={id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Decide about" | A medicine has no decision yet. Every row needs one. |
| "is on the list already" | The medicine or its substance is there. Use **Change** in that row. |
| "were changed by somebody else" | The page shows the present state again. Check it and save once more. |
| "The home list is empty" | Ask the patient, then tick that no medicines are taken, or complete the list. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the program order the medicines?**

No. It shows what is not ordered and fills in the order form. A person orders.

**When does the home list change?**

At the discharge, not before. The patient takes other medicines in the hospital only for a time.

**What if a patient leaves without a comparison?**

The home list stays as it was. The hospital orders end.

**Can I correct a saved comparison?**

Do the step again. It becomes a new version and the old one stays readable.

**When does the reminder come?**

24 hours after the admission, unless the hospital changed the setting `Clinical:ReconciliationHours` (0 = no reminder).

> **Safety:** The program compares names and substances, not effects. Two different medicines of one kind are shown as two rows. Look at the packs and ask; a list from memory is often incomplete.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Orders, results and clinical alerts](module-orders-results.md)
- [Medication administration (eMAR)](module-medication-chart.md)
- [Inpatients, beds and discharge](module-inpatients.md)
