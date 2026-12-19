# Radiology and imaging

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Examination catalogue, requests, worklist, report, authorisation and the link to the image archive.

> **Not included:** A direct connection to imaging devices. Images stay in the image archive (PACS) of the hospital; MedyxHMS opens them there when an administrator has entered its address.

## 2. Purpose

Plan examinations, write reports and have them authorised.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Radiology Test Catalog | Radiology > Tests | SuperAdmin, Admin, Doctor, Radiologist |
| Radiology Results | Radiology > Results | SuperAdmin, Admin, Doctor, Radiologist |
| Imaging Worklist | Imaging Worklist > Imaging Worklist | SuperAdmin, Admin, Doctor, Radiologist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Authorising a report: radiologists.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Radiology**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Tests** is the catalogue; **Results** lists requests and reports.
- **Imaging Worklist** shows planned examinations and the step each has reached.

## 7. Step by step

### How do I order an X-ray or scan?

Doctors: open **Patient Charts > Orders**, click **New order** and choose Imaging. In the radiology department: open **Radiology > Tests**, click **Order Test**, choose patient and examination and click **Place Order**.

### How do I plan an imaging examination and write the report?

1. Open **Imaging Worklist** and open the examination.
2. Enter date, time and room and click **Plan**.
3. Click **Arrived**, **In progress** and **Images acquired** as the examination goes on.
4. Click **Write or complete the report**, enter findings and impression, set the status to Completed and click **Save**.
5. A radiologist then clicks **Authorise report**.

### How do I see the images of an examination (PACS)?

Open the examination in the **Imaging Worklist**. If your hospital's image archive (PACS) is connected, enter the DICOM study UID, click **Link images** and open them in the viewer. If no archive is connected the page says so. An administrator sets the address in the configuration of the server.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **New Test** | Radiology Test Catalog | Opens the form for a new entry, or saves it when you are already on the form. |
| **Order Test** | Radiology Test Catalog | Opens the form for a new entry, or saves it when you are already on the form. |
| **View Results** | Radiology Test Catalog | Opens the entry. |
| **Back to Results** | Order Radiology Test | Goes to the list. |
| **Cancel** | Order Radiology Test | Leaves the page without saving. |
| **Completed** | Radiology Results | Saves this step with your name and the time. |
| **Edit Result** | Radiology Result Details | Opens the entry so that you can change it, or saves the change. |
| **Save** | Edit Radiology Result | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Back to Tests** | Create Radiology Test | Goes to the list. |
| **Create Test** | Create Radiology Test | Opens the form for a new entry, or saves it when you are already on the form. |
| **Open** | Imaging Worklist | Opens the entry. |
| **All** | Imaging Worklist | Goes to the list. |
| **Plan** | Imaging Examination | Opens the form for a new entry, or saves it when you are already on the form. |
| **Authorise report** | Imaging Examination | It finishes the document in your name and locks it. Later corrections need a new version, a reopening or a reason, depending on the page. |

## 9. Important form fields

**Order Radiology Test**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | choose from a list |
| Radiology Test | Yes | choose from a list |
| Preparation Time | No | text |
| Contrast Required | No | text |
| Special Instructions | No | text |
| Order Number (Optional) | No | text |

**Create Radiology Test**

| Field | Required | Kind |
|---|---|---|
| Test Name | Yes | text |
| Test Code | Yes | text |
| Category | Yes | choose from a list |
| Price (PKR) | Yes | number |
| Preparation Time (Hours) | Yes | number |
| Requires Contrast | No | tick box |
| Special Instructions | No | text |
| Description | No | text |
| Active | No | tick box |

**Imaging Examination**

| Field | Required | Kind |
|---|---|---|
| Date and time | Yes | date and time |
| Room | Yes | text |
| DICOM study UID | No | text |

## 10. Example

1. The doctor orders a chest X-ray. It appears in the worklist.
2. The radiology department plans date and room and marks the patient as arrived.
3. After the images are acquired the radiologist writes findings and impression.
4. The radiologist clicks **Authorise report**. The doctor finds it under **Results to Review**.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Catalogue of examinations](../screenshots/radiology-tests.png)

*Catalogue of examinations. Page `/Radiology`, signed in as Radiologist.*

![Radiology results](../screenshots/radiology-results.png)

*Radiology results. Page `/Radiology/Results`, signed in as Radiologist.*

![Imaging worklist](../screenshots/imaging-worklist.png)

*Imaging worklist. Page `/Imaging`, signed in as Radiologist.*

![One examination with its steps](../screenshots/imaging-study.png)

*One examination with its steps. Page `/Imaging/Study/{id}`, signed in as Radiologist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| No image archive is connected | The administrator has to enter the address of the PACS. Reports work without it. |
| "Only a radiologist can authorise a report." | Ask the radiologist on duty. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does MedyxHMS store DICOM images?**

No. It links to the hospital's PACS by study UID. Single pictures can be attached to a report.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
