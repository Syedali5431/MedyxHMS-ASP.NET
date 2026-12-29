# Blood bank and ambulance

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Bags of blood, blood groups, cross-match, issue, transfusions and reactions; vehicles and trips.

## 2. Purpose

Give the right blood to the right patient, and know where the ambulances are.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Blood Bank | Blood Bank > Inventory | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
| Blood Bags | Blood Bank > Bags | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
| Blood Groups and Cross-match | Blood Bank > Groups and Cross-match | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
| Issue Blood | Blood Bank > Issue Blood | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
| Transfusions | Blood Bank > Transfusions | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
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
- **Bags** lists every bag, the one that expires first at the top.
- **Groups and Cross-match** shows what still waits for a second person.
- **Transfusions** shows running and issued bags first, and the reactions below.
- **Dispatch Log** lists trips with status.

## 7. Step by step

### How do I issue blood?

1. Open **Blood Bank > Issue Blood** and choose the patient.
2. Tick the bags. Only bags that suit the tested blood group, are not expired and, for red cells and whole blood, have a valid cross-match are marked **Ready**.
3. Click **Issue and Bill**.

The bags leave the stock and are added to the patient's bill. No bag is ready? Then the blood group is not confirmed or the cross-match is missing: see **Groups and Cross-match**.

### How do I release blood in an emergency?

Only a doctor can do this.
1. Open **Blood Bank > Issue Blood** and choose the patient.
2. Tick the bag. Without a confirmed blood group only bags that suit every patient are offered.
3. Tick **Emergency release without the usual tests**, enter the reason and click **Issue and Bill**.

The laboratory gets a notice and completes the tests. A bag of the wrong group, an expired bag and a bag found incompatible stay refused.

### How do I add a bag of blood?

1. Open **Blood Bank > Bags** and then **Add a bag**.
2. Enter bag number, blood group, component and the use-by date.
3. Tick **This unit is in the counted stock already** when the unit was counted before, and click **Add bag**.

To take a damaged or expired bag out, enter the reason in its row and click **Discard**.

### How do I enter the blood group of a patient?

1. The laboratory opens **Blood Bank > Groups and Cross-match** and chooses the patient.
2. The first person enters sample number and blood group and clicks **Save blood group**.
3. A second person of the laboratory enters the own result in the list and clicks **Confirm**.

If the two results differ, no blood may be given by group. Take a new sample; a pathologist withdraws the wrong test.

### How do I enter a cross-match?

1. Open **Blood Bank > Groups and Cross-match** and choose the patient. The blood group must be confirmed.
2. Choose the bag, enter sample number, time of the sample and the result, and click **Save cross-match**.

A compatible bag is kept for this patient until the cross-match runs out.

### How do I start and end a transfusion?

1. Open **Blood Bank > Transfusions** and click **Check at the bedside and start** in the row of the bag.
2. Read the patient number from the wristband and the number from the bag, and enter or scan both.
3. Choose the second person who checked with you and click **Start transfusion**.
4. At the end enter the volume and click **End**, or **Stop early** with the reason.

When a number does not fit, the page says STOP. Do not give the blood and ask the blood bank.

### How do I report a transfusion reaction?

Look after the patient first and follow your hospital's procedure.
1. Open **Blood Bank > Transfusions** and click **Report a reaction** in the row of the bag.
2. Enter severity, signs and what was done, and click **Stop and report**.

The care team and the laboratory get a notice. Until a doctor or pathologist closes the investigation, no further bag is issued in the usual way.

### What do I do with a bag that was not used?

The blood bank opens **Transfusions**, clicks **Take the bag back** in the row and enters the reason. The bag goes back into the stock only with the tick that it was kept at the prescribed temperature; otherwise it is discarded. Billing corrects the charge.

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
| **Add bag** | Blood Bags | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back** | Issue Blood | Leaves the page without saving. |
| **Report** | Transfusions | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add Vehicle** | Ambulance Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit** | Ambulance Management | Opens the entry so that you can change it, or saves the change. |
| **Cancel** | Dispatch Ambulance | Leaves the page without saving. |
| **New Dispatch** | Ambulance Dispatches | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | Ambulance Dispatches | Shows only the rows that match your choice. Nothing is changed. |
| **Clear** | Ambulance Dispatches | Removes the filters and shows everything again. |
| **Mark Returned** | Ambulance Dispatches | Saves this step with your name and the time. |

## 9. Important form fields

**Blood Bags**

| Field | Required | Kind |
|---|---|---|
| Bag number | Yes | text |
| Blood group | Yes | choose from a list |
| Use by | Yes | date |
| Reason for discarding bag DEMO-1-1 | Yes | text |
| Reason for discarding bag DEMO-2-1 | Yes | text |
| Reason for discarding bag DEMO-3-1 | Yes | text |
| Reason for discarding bag DEMO-4-1 | Yes | text |
| Reason for discarding bag DEMO-5-1 | Yes | text |
| Reason for discarding bag DEMO-6-1 | Yes | text |
| Reason for discarding bag DEMO-7-1 | Yes | text |
| Reason for discarding bag DEMO-8-1 | Yes | text |
| Reason for discarding bag DEMO-1-2 | Yes | text |
| Reason for discarding bag DEMO-2-2 | Yes | text |
| Reason for discarding bag DEMO-3-2 | Yes | text |

The form has 26 more optional or less used fields.

**Blood Groups and Cross-match**

| Field | Required | Kind |
|---|---|---|
| Reason for withdrawing | Yes | text |
| Find a patient | No | text |

**Transfusions**

| Field | Required | Kind |
|---|---|---|
| Severity | Yes | choose from a list |
| Signs | Yes | text |
| Action taken | Yes | text |
| Noticed at | Yes | date and time |

**Dispatch Ambulance**

| Field | Required | Kind |
|---|---|---|
| Vehicle | Yes | choose from a list |
| Contact Number | Yes | text |
| Pickup Address | Yes | text |
| Patient (optional) | No | text |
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

1. The ward asks for a unit of red cells. The laboratory tests the blood group; a colleague tests it again and confirms A+.
2. The laboratory cross-matches a bag. It is compatible and kept for the patient.
3. Under **Issue Blood** the bag is **Ready**. After **Issue and Bill** the stock falls by one and the unit is on the bill.
4. At the bedside the nurse and a doctor compare wristband and bag. The numbers fit and the transfusion starts.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Blood stock](../screenshots/blood-bank.png)

*Blood stock. Page `/BloodBank`, signed in as Nurse.*

![Bags of blood](../screenshots/blood-bags.png)

*Bags of blood. Page `/BloodBank/Units`, signed in as Lab Technician.*

![Blood group and cross-match of a patient](../screenshots/blood-tests.png)

*Blood group and cross-match of a patient. Page `/BloodBank/Tests?patientId={id}`, signed in as Lab Technician.*

![Issuing blood](../screenshots/blood-issue.png)

*Issuing blood. Page `/BloodBank/Issue?patientId={id}`, signed in as Doctor.*

![Transfusions and reactions](../screenshots/blood-transfusions.png)

*Transfusions and reactions. Page `/BloodBank/Transfusions`, signed in as Nurse.*

![Ambulance trips](../screenshots/ambulance-dispatches.png)

*Ambulance trips. Page `/Ambulance/Dispatches`, signed in as Receptionist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "has no valid cross-match with this patient" | The laboratory enters a cross-match with a fresh sample. |
| "The results differ" | Take a new sample. A pathologist withdraws the wrong test. |
| "STOP: the patient number does not belong to this bag" | Do not give the blood. Call the blood bank. |
| "bag(s) of this group are in the list" | The count cannot be lower than the numbered bags. Issue or discard bags. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the system check compatibility?**

Yes. It compares the tested blood groups (ABO and Rh D) and needs a valid cross-match for red cells and whole blood. Other antibodies and the test itself remain the task of the laboratory.

**Does the blood group of the registration count?**

No. It is shown as told, not tested. Only a group confirmed by two people of the laboratory counts.

**How long is a cross-match valid?**

72 hours after the sample, unless your hospital has set another time.

> **Safety:** The program does not replace the bedside check of patient and unit. The transfusion lead of the hospital approves the rules before use with patients.

## 15. Related modules

- [Operation theatre](module-operation-theatre.md)
- [Billing and finance](module-billing.md)
- [Emergency department](module-emergency.md)
