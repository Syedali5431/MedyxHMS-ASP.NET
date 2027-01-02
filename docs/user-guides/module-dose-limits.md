# Dose limits and kidney values

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

The highest doses of the hospital by age, weight and kidney value, and the comparison of every medicine order with them.

## 2. Purpose

A dose that is too high is noticed before it is given.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Dose Limits | Patient Charts > Dose Limits | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reading: doctors, nurses, pharmacists and administrators.
- Entering, approving and ending limits: pharmacists and doctors, and never approval by the one who entered it.
- Kidney values: doctors, nurses and pharmacists.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Dose Limits** shows the limits and says how many medicines have none.
- The page of a **limit** has a trial that compares like a real order.
- **Dose check** in the chart shows weight, kidney value and every present medicine of a patient.

## 7. Step by step

### How do I set the highest dose of a medicine?

1. Open **Patient Charts > Dose Limits** and click **New limit**.
2. Enter the substance, for which ages it is, and the highest dose at once and in 24 hours. Limits for each kilogram and for weak kidneys are possible. Enter the source with its page.
3. Click **Save as draft**.
4. Another pharmacist or doctor opens the limit, compares it with the source, tries it under **Try this limit** and clicks **Approve**.

MedyxHMS brings no dose limits. Until one is approved, no dose is checked. An approved limit is not edited: **Change this limit** makes a new draft.

### What does "Dose not checked" mean?

There is a limit for the medicine, but the program could not compare the dose. The reason stands in the message: the dose is not a number with a unit, the strength of the tablet is missing, the medicine has two substances, there is no recent weight or kidney value, or the frequency of a prescription does not say how often a day. A limit for one route is not compared with a prescription, because a prescription has no route. Check the dose yourself. A medicine without a limit gets no message: the page **Dose Limits** lists these medicines.

### How do I check the doses of a patient and enter a kidney value?

1. Open the chart of the patient and click **Dose check**. It compares every present medicine with the limits.
2. To add a kidney value enter it in mL/min with the day and the method, and click **Add**. Do not enter the creatinine.

If a dose is above a limit with the new value, an alert appears in the chart. A pharmacist or a doctor can choose a laboratory test under **Dose Limits**, whose result is then used as the kidney value.

### Why can I not record an as-needed dose?

The doses of the last 24 hours together with this one are above the limit of your hospital. Call the prescriber. If the dose was agreed, tick that the prescriber agreed and write with whom and why.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **New limit** | Dose Limits | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save** | Dose Limits | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Save as draft** | New Dose Limit | It stores your work without finishing it. You can open it again and change it. Others see that it is a draft. |
| **Cancel** | New Dose Limit | Leaves the page without saving. |
| **All limits** | Dose Limit | Goes to the list. |
| **Change this limit** | Dose Limit | Opens the entry so that you can change it, or saves the change. |
| **Add** | Dose Check | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**New Dose Limit**

| Field | Required | Kind |
|---|---|---|
| Substance | Yes | text |
| Source with edition and page | Yes | text |
| Route | No | choose from a list |
| Unit | No | choose from a list |
| From age (months) | No | number |
| Under age (months) | No | number |
| Kidney value below (mL/min) | No | number |
| One dose | No | number |
| In 24 hours | No | number |
| One dose for each kg | No | number |
| 24 hours for each kg | No | number |
| This medicine should not be used at all for these patients | No | tick box |
| Kind of alert | No | choose from a list |
| Advice for the prescriber | No | text |

**Dose Limit**

| Field | Required | Kind |
|---|---|---|
| Dose | Yes | text |
| Reason for ending | Yes | text |
| Strength | No | text |
| Doses a day | No | number |
| Years | No | number |
| and months | No | number |
| Weight (kg) | No | number |
| Kidney value | No | number |

**Dose Check**

| Field | Required | Kind |
|---|---|---|
| Value (mL/min) | Yes | number |
| Day | Yes | date |
| Reason | Yes | text |
| Method | No | choose from a list |

## 10. Example

1. The pharmacist enters the highest dose of a medicine with the page of the source.
2. A doctor compares the numbers, tries three doses and approves.
3. The next day a colleague orders twice the dose. The order stops and shows the limit.
4. The colleague corrects the dose.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Dose limits of the hospital](../screenshots/dose-limits.png)

*Dose limits of the hospital. Page `/DoseLimits`, signed in as Pharmacist.*

![A dose limit with a trial](../screenshots/dose-limit.png)

*A dose limit with a trial. Page `/DoseLimits/Limit/{id}?dose=2%20tablets&strength=10%20mg&times=3`, signed in as Doctor.*

![Entering a dose limit](../screenshots/dose-limit-new.png)

*Entering a dose limit. Page `/DoseLimits/Propose`, signed in as Pharmacist.*

![Weight, kidney value and medicines of a patient](../screenshots/dose-check.png)

*Weight, kidney value and medicines of a patient. Page `/DoseLimits/Patient/{id}`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Another pharmacist or doctor must approve a limit you entered." | Ask a colleague to compare it with the source. |
| "… is already in use for the same patients" | Open the other limit and click Change this limit, or end it first. |
| "The dose … could not be read" | Write a number and a unit, for example 500 mg. |
| "Dose not checked" | The reason stands in the message. Check the dose yourself. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which limits come with the program?**

None. The hospital takes them from a source it has approved.

**Is every medicine checked?**

No. Only medicines with an approved limit. The page lists the others.

**Are prescriptions of outpatients checked?**

Yes, when they are written. A prescription has no route, so a limit for one route is shown as not checked.

**Does the program calculate the kidney function?**

No. It uses the value a laboratory reports or a person enters.

> **Safety:** A dose without an alert is not a safe dose. The limits, their sources and the days for which a weight or a kidney value counts need the approval of the hospital.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Medication administration (eMAR)](module-medication-chart.md)
- [Pharmacy](module-pharmacy.md)
