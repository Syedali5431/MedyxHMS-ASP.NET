# Medication administration (eMAR)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Medicine round, medication chart, barcode check of patient and dose, pharmacist check, labels.

## 2. Purpose

The right patient gets the right medicine, dose, route and time, and it is recorded once.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Medicine Round | Nursing > Medicine Round | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Recording a dose: nurses and doctors. Others can look.
- The pharmacist check: pharmacists.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Nursing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Medicine Round** lists doses that are due or overdue.
- The chart of a patient shows the medicines as rows and the due times of the day. Colours and words show charted, due and overdue doses.

## 7. Step by step

### How do I record that a medicine was given?

1. Open **Nursing > Medicine Round** and click **Open chart** of the patient. Today's chart also shows doses of the last 24 hours that nobody has recorded, and doses shortly after midnight; these have their date below the time.
2. Choose the dose that is due.
3. Scan the patient's wristband and the medicine label. If you cannot scan, confirm by hand that you checked patient, medicine, dose, route and time, and give the reason.
4. Record the dose as given. If it was not given, choose held, refused or missed and give the reason.

A dose can be recorded once. A scan of the wrong patient or medicine is refused. Wristbands and dose labels are printed with **Labels**.

### How do I check a medicine order as a pharmacist?

Open **Nursing > Medicine Round**. Orders that no pharmacist has checked yet are listed with a **Checked** button. Compare the order with the patient's allergies and other medicines, then click **Checked**. Your name and the time are stored with the order.

### How do I authorise or cancel an order?

Open **Patient Charts > Orders**. **To authorise** lists orders that wait for a doctor. Open one with a click and authorise or reject it. To cancel an open order, open it, enter the reason and click **Cancel order**. A running medicine is stopped on the medication chart with **Stop** and a reason.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open chart** | Medicine Round | Opens the entry. |
| **Labels** | Medication Chart | Opens a version for the printer. |
| **Order medicine** | Medication Chart | Opens the form for a new entry, or saves it when you are already on the form. |
| **Print** | Wristband and Dose Labels | Opens a version for the printer. |

## 9. Important form fields

The pages of this module only have search and filter fields. None of them is required.

## 10. Example

1. The doctor orders a medicine. The pharmacist clicks **Checked**.
2. At the due time the nurse opens the chart and scans wristband and dose label.
3. The nurse records the dose as given.
4. The patient refuses the next dose. The nurse chooses refused and enters the reason.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Medicine round](../screenshots/medicine-round.png)

*Medicine round. Page `/Emar`, signed in as Nurse.*

![Medication chart of a patient](../screenshots/medication-chart.png)

*Medication chart of a patient. Page `/Emar/Chart/{id}`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Wrong patient: the wristband does not belong to this chart" | Nothing was recorded. Stop and check the patient. |
| "Wrong medicine" | The label belongs to another order. Do not give it. |
| "This dose has already been recorded" | A colleague charted it. Reload the chart. |
| "Do not give this dose" | An allergy was recorded after the order. Call the prescriber. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**We have no scanner.**

Confirm the checks by hand. The chart then shows Manual instead of Barcode.

**How early may a dose be given?**

From 60 minutes before it is due, unless the hospital changed the setting `Clinical:DoseWindowMinutes`.

> **Safety:** The chart supports your own check at the bedside. It does not replace it.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Nursing](module-nursing.md)
- [Pharmacy](module-pharmacy.md)
