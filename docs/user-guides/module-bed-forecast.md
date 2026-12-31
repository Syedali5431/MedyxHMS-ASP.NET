# Free beds ahead

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Free beds of every ward for the coming 7, 14 or 28 days, from expected discharges and planned admissions.

## 2. Purpose

The ward sees early when beds run out, and what the discharges wait for.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Free Beds Ahead | Bed Flow > Free Beds Ahead | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Looking: everybody who sees Bed Flow.
- Expected days and planned admissions: doctors and nurses.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Bed Flow**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The **table** shows the free beds in the evening of each day, with who goes and who comes.
- **Planned admissions** with day, ward and nights.
- **Patients in the hospital** with the expected day and what it waits for.

## 7. Step by step

### How do I see how many beds will be free?

1. Open **Bed Flow > Free Beds Ahead**. The table shows the free beds of every ward for the evening of each day.
2. Choose 7, 14 or 28 days.

The numbers come only from what was entered: beds that can be used, expected days, planned admissions and reservations for today. A patient without an expected day, or whose day has passed, counts as staying. A red field means that more patients are planned than there are beds.

### How do I enter the expected day of discharge?

1. Open the admission, or **Bed Flow > Free Beds Ahead** and the row of the patient.
2. Enter the day, and what the discharge waits for, for example transport.
3. Click **Save**. A new day replaces the old one.

This does not discharge the patient.

### How do I plan an admission?

1. Open **Bed Flow > Free Beds Ahead**.
2. Choose the patient and the ward, enter the day, the nights and the reason, and click **Plan**.
3. When the patient has come and is admitted, click **Arrived**. If the patient does not come, click **Cancel** and enter the reason.

A plan keeps no bed. On the day itself reserve a bed under **Reservations and History**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Plan** | Free Beds Ahead | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Free Beds Ahead | Leaves the page without saving. |
| **Save** | Free Beds Ahead | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |

## 9. Important form fields

**Free Beds Ahead**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Ward | Yes | choose from a list |
| Day | Yes | date |
| Nights | Yes | number |
| Reason | Yes | text |
| Expected day | Yes | date |
| What the discharge waits for | No | text |

## 10. Example

1. On Monday the ward has one free bed, and two operations are planned for Wednesday.
2. The table shows Wednesday in red: too few.
3. The nurse sees that one patient only waits for transport, orders it and enters Tuesday.
4. Wednesday is no longer red.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Free beds of the coming days](../screenshots/bed-forecast.png)

*Free beds of the coming days. Page `/BedFlow/Forecast`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The patient has no open admission yet. Admit the patient first." | Create the admission under IPD, then click Arrived. |
| "An admission is already planned for this patient. Cancel it first." | Cancel the old plan with a reason and enter the new one. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the program guess when a patient goes home?**

No. It counts only the days that people entered.

**Does a plan keep a bed?**

No. Reserve one on the day.

**Why is a patient counted whose day has passed?**

The bed is still used. Enter a new day.

> **Safety:** The numbers are as good as the days that were entered. They do not replace the talk between the wards.

## 15. Related modules

- [Inpatients, beds and discharge](module-inpatients.md)
