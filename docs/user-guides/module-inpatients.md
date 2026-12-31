# Inpatients, beds and discharge

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Admission to a ward, bed status, transfers, reservations and the discharge report.

## 2. Purpose

Know at any time who lies where, which beds are free, and send patients home with a complete report.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| IPD | IPD > Admissions | SuperAdmin, Admin, Doctor, Nurse |
| Create IPD Admission | IPD > New Admission | SuperAdmin, Admin, Doctor, Nurse |
| Bed Management | Bed Management > Bed Overview | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, Lab Technician, Radiologist |
| Add New Bed | Bed Management > Add Bed | SuperAdmin, Admin, Nurse |
| Bed Reservations and History | Bed Flow > Reservations and History | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Discharge Reports | IPD > Discharge Reports | SuperAdmin, Admin, Doctor, Nurse |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Changing beds and wards: the roles that manage beds. Others can only look.
- Reopening a completed discharge report: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **IPD**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Admissions** lists current and earlier admissions.
- **Bed Overview** shows every bed with its status. The menu of a bed offers the actions that are possible for it.
- **Reservations and History** shows reserved beds and what happened to each bed.

## 7. Step by step

### How do I admit a patient?

1. Open **IPD > New Admission**.
2. Choose the patient, the doctor and the admission type.
3. Choose the ward. The list of beds then shows the free beds of that ward. Choose the bed.
4. Enter daily charges and diagnosis. Treatment and notes are optional.
5. Click **Create Admission**.

The bed is then shown as occupied. A patient can have one open admission at a time. To admit someone from the emergency department, use **Admit** on the emergency visit.

### How do I discharge a patient?

1. Open **IPD > Admissions** and find the patient.
2. Click **Discharge Patient**.
3. Enter the discharge date and time, the condition at discharge and the final diagnosis. These are required.
4. If the line about the medicines says that they are not decided yet, click **Decide now** first. Then add the course in hospital, remarks on medicines, advice and follow-up.
5. Click **Discharge and save draft** if the report needs more work, or **Discharge and complete report** when it is finished.

The bed is freed and set to Cleaning, the IPD bill is completed and open hospital medicine orders end. A completed report is locked. Only an administrator can reopen it.

### Where do I find a discharge report?

Open **IPD > Discharge Reports**. Filter by patient, dates or status and click **Show reports**. Use **View** to read and print it, or **Download PDF**. Drafts have a **Complete** button.

### How do I see which beds are free?

Open **Bed Management > Bed Overview**. Every bed shows its status: available, occupied, reserved, cleaning or maintenance. Filter by block, floor, ward or room number.

### How do I move a patient to another bed?

1. Open **Bed Management > Bed Overview** and find the patient's bed.
2. Choose **Transfer**.
3. Choose the target bed. Only available beds are offered. A bed that needs an administrator's approval, such as intensive care, can be chosen only by an administrator.
4. Click **Transfer**.

### How do I reserve a bed?

1. Open **Bed Flow > Reservations and History** and open **Reserve a bed**.
2. Find the patient and choose the bed.
3. Enter until when the bed is kept and the reason, then click **Reserve**.

The reserved bed can only be given to that patient. The same page shows the history of every bed. A reservation ends by itself when its time is over.

### How do I add beds or wards?

1. For a new ward: open **Bed Management > Bed Overview**, click **Wards**, then **Add Ward**.
2. For beds: open **Bed Management > Add Bed**, choose the ward, enter block, floor, room number, how many beds, type and daily charges, and click **Create Beds**.

### A bed stays on Cleaning. How do I free it?

Open **Bed Management > Bed Overview**, open the menu of the bed and set it to Available once it is clean. An occupied bed cannot be changed this way: discharge or transfer the patient first.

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
| **New Admission** | IPD | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | IPD | Shows only the rows that match your choice. Nothing is changed. |
| **View** | IPD | Opens the entry. |
| **Edit** | IPD | Opens the entry so that you can change it, or saves the change. |
| **Discharge report** | IPD | Saves this step with your name and the time. |
| **Discharge Patient** | IPD | Saves this step with your name and the time. |
| **Cancel** | Create IPD Admission | Leaves the page without saving. |
| **Create Admission** | Create IPD Admission | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back to List** | IPD Admission Details | It leaves the page without saving what you entered. Buttons that cancel a record say so, for example **Cancel order** or **Cancel booking**, and usually ask for a reason. |
| **Save** | IPD Admission Details | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Add Beds** | Bed Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Clear Filters** | Bed Management | Removes the filters and shows everything again. |
| **Mark Occupied** | Bed Management | Saves this step with your name and the time. |
| **Confirm Release** | Bed Management | Records your decision with your name and the time. |
| **Transfer** | Bed Management | Saves this step with your name and the time. |
| **Add Ward** | Wards | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back to Beds** | Add New Bed | Goes to the list. |
| **Create Beds** | Add New Bed | Opens the form for a new entry, or saves it when you are already on the form. |
| **Reserve** | Bed Reservations and History | Saves this step with your name and the time. |
| **Clear** | Discharge Reports | Removes the filters and shows everything again. |
| **Show reports** | Discharge Reports | Opens the entry. |
| **Download PDF** | Discharge Reports | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |

## 9. Important form fields

**Create IPD Admission**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Doctor | Yes | choose from a list |
| Admission Type | Yes | choose from a list |
| Ward | Yes | choose from a list |
| Bed | Yes | choose from a list |
| Daily Charges | Yes | number |
| Diagnosis | Yes | text |
| Treatment | No | text |
| Notes | No | text |

**IPD Admission Details**

| Field | Required | Kind |
|---|---|---|
| Expected day | Yes | date |
| What the discharge waits for | No | text |

**Bed Management**

| Field | Required | Kind |
|---|---|---|
| Target Bed (Available only) | Yes | choose from a list |
| Block Name | No | choose from a list |
| Floor No | No | choose from a list |
| Ward Name | No | choose from a list |
| Room Number | No | choose from a list |
| Select Patient | No | text |

**Add New Bed**

| Field | Required | Kind |
|---|---|---|
| Ward | Yes | choose from a list |
| Block Name | Yes | text |
| Floor No | Yes | text |
| Room Number | Yes | text |
| Number of Beds to Add | Yes | number |
| Bed Type | Yes | choose from a list |
| Daily Charges | Yes | number |
| Active | No | tick box |

**Bed Reservations and History**

| Field | Required | Kind |
|---|---|---|
| Bed | Yes | choose from a list |
| Keep until | Yes | date and time |
| Reason | Yes | text |
| Find a patient | No | text |

## 10. Example

1. The doctor decides to admit. The nurse opens **New Admission** and chooses patient, doctor, ward and a free bed.
2. The bed turns to occupied. The nurse is assigned under **Nursing**.
3. During the stay orders, medicines and notes are recorded on the patient chart.
4. The doctor decides about the medicines for home, clicks **Discharge Patient** and completes the report. The bed turns to cleaning and the bill is completed.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Admissions](../screenshots/ipd-admissions.png)

*Admissions. Page `/IPD`, signed in as Doctor.*

![Admitting a patient](../screenshots/ipd-admission-form.png)

*Admitting a patient. Page `/IPD/Create`, signed in as Doctor.*

![Bed overview with the status of every bed](../screenshots/bed-overview.png)

*Bed overview with the status of every bed. Page `/BedManagement`, signed in as Nurse.*

![Bed reservations and history](../screenshots/bed-reservations.png)

*Bed reservations and history. Page `/BedFlow`, signed in as Nurse.*

![Discharge reports](../screenshots/discharge-reports.png)

*Discharge reports. Page `/Discharge`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "is no longer free" | Somebody else used it meanwhile. Choose another bed. |
| "This patient is already admitted." | Discharge or continue the open admission. |
| "The bed is reserved for a patient." | End the reservation under **Bed Flow** first, or admit the patient it is reserved for. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Can I delete an admission?**

Admissions are not removed, so that the history stays complete.

**Who can reopen a completed discharge report?**

An administrator.

## 15. Related modules

- [Home medicines and medicine comparison](module-home-medicines.md)
- [Nursing](module-nursing.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Billing and finance](module-billing.md)
- [Emergency department](module-emergency.md)
