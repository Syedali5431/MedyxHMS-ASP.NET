# Blood bank and ambulance

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Blood stock and issue; vehicles and trips.

## 2. Purpose

Know which blood is available and where the ambulances are.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Blood Bank | Blood Bank > Inventory | SuperAdmin, Admin, Doctor, Nurse |
| Issue Blood | Blood Bank > Issue Blood | SuperAdmin, Admin, Doctor, Nurse |
| Ambulance Management | Ambulance > Vehicles | All staff |
| Dispatch Ambulance | Ambulance > New Dispatch | All staff |
| Ambulance Dispatches | Ambulance > Dispatch Log | All staff |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Blood Bank**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Inventory** shows units per blood group with the minimum level.
- **Dispatch Log** lists trips with status.

## 7. Step by step

### How do I issue blood?

1. Open **Blood Bank > Issue Blood**.
2. Choose the patient, the blood group and the number of units, and enter the cross match status.
3. Click **Issue and Bill**.

The units are taken from the stock and added to the patient's bill. Follow your hospital's own transfusion checks.

### How do I update the blood stock?

Open **Blood Bank > Inventory**. Change **Units available** and **Minimum level** of the blood group and click **Save**.

### How do I send an ambulance?

1. Open **Ambulance > New Dispatch**.
2. Choose the vehicle and the patient, or type the name of an external patient.
3. Enter contact number and pickup address and click **Dispatch**.

**Dispatch Log** lists all trips. Vehicles and drivers are kept under **Ambulance > Vehicles**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Issue Blood** | Blood Bank | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save** | Blood Bank | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Back** | Issue Blood | Leaves the page without saving. |
| **Issue and Bill** | Issue Blood | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add Vehicle** | Ambulance Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit** | Ambulance Management | Opens the entry so that you can change it, or saves the change. |
| **Cancel** | Dispatch Ambulance | Leaves the page without saving. |
| **New Dispatch** | Ambulance Dispatches | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | Ambulance Dispatches | Shows only the rows that match your choice. Nothing is changed. |
| **Clear** | Ambulance Dispatches | Removes the filters and shows everything again. |
| **Mark Returned** | Ambulance Dispatches | Saves this step with your name and the time. |

## 9. Important form fields

**Issue Blood**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | choose from a list |
| Blood Group | Yes | choose from a list |
| Units issued | Yes | number |
| Cross match status | No | choose from a list |
| Requested by | No | text |
| Notes | No | text |

**Dispatch Ambulance**

| Field | Required | Kind |
|---|---|---|
| Vehicle | Yes | choose from a list |
| Contact Number | Yes | text |
| Pickup Address | Yes | text |
| Patient (optional) | No | choose from a list |
| Patient Name (if external) | No | text |
| Purpose | No | choose from a list |
| Charges (optional) | No | number |
| Notes | No | text |

**Add Ambulance Vehicle**

| Field | Required | Kind |
|---|---|---|
| Vehicle Number | Yes | text |
| Model | No | text |
| Status | No | choose from a list |
| Driver Name | No | text |
| Driver Contact | No | text |
| Notes | No | text |

## 10. Example

1. The ward asks for two units. The blood bank opens **Issue Blood**, chooses the patient and group and enters the cross match status.
2. The stock falls by two and the units are on the patient's bill.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Blood stock](../screenshots/blood-bank.png)

*Blood stock. Page `/BloodBank`, signed in as Nurse.*

![Issuing blood](../screenshots/blood-issue.png)

*Issuing blood. Page `/BloodBank/Issue`, signed in as Nurse.*

![Ambulance trips](../screenshots/ambulance-dispatches.png)

*Ambulance trips. Page `/Ambulance/Dispatches`, signed in as Receptionist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Insufficient blood units available." | The stock of this group is too low. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the system check compatibility?**

It records the cross match status you enter. The laboratory test decides.

> **Safety:** Issuing in the system does not replace the bedside check of patient and unit.

## 15. Related modules

- [Operation theatre](module-operation-theatre.md)
- [Billing and finance](module-billing.md)
- [Emergency department](module-emergency.md)
