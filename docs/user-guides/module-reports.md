# Reports, messages and files

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Standard and own reports, internal messages, shared files, certificates and the front office lists.

## 2. Purpose

Get figures out of the system and reach colleagues inside it.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Reports Workspace | Reports > Reports Workspace | SuperAdmin, Admin, Doctor, Nurse, Accountant |
| System Management | Reports > Report Details | All staff |
| Inbox | Messaging > Inbox | All staff |
| Compose Message | Messaging > Compose | All staff |
| Download Center | Download Center > Files | All staff |
| Certificates and ID Cards | Certificates > Overview | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, Lab Technician, Radiologist |
| Front Office | Front Office > Overview | SuperAdmin, Admin, Receptionist |
| Visitor Tracking | Front Office > Visitors | SuperAdmin, Admin, Receptionist |
| Complaints Management | Front Office > Complaints | SuperAdmin, Admin, Receptionist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Each report has its own list of roles.
- Building reports: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Reports**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Reports Workspace** lists the reports of your role by area.
- **Messaging** works like a mailbox.

## 7. Step by step

### How do I run a report?

1. Open **Reports > Reports Workspace** and choose the report.
2. The report shows all records at first. Choose dates or filters and click **Generate** to narrow it; **All dates** shows everything again. The Occupancy Report always shows one day, at first today.
3. Save it as PDF or Excel, or print it.

You see only the reports your role may open.

### How do I make my own report?

An administrator opens **Reports & Audit > Generate Report** at the top of the page. Enter a template name and report type and click **Create**. Click **Design** to choose the fields, then **Preview**.

### How do I export a list?

Many lists have **Export CSV** and **Export PDF** buttons above the table. The file contains the rows that match your filter. Exported patient data is confidential: keep it safe and delete it when you no longer need it.

### How do I send a message to a colleague?

Open **Messaging > Compose**, choose the person, enter subject and message and click **Send**. **Broadcast** sends a message to everyone; only administrators have it. Replies arrive in the **Inbox**. Deleting a message removes it from your own list only.

### Where can I download forms and files?

Open **Download Center > Files**. Those who may share files use **Upload**.

### How do I print certificates and ID cards?

Open **Certificates** and choose **Generate Certificate** or **Patient / Staff ID Card**. Fill in the form and generate it. The list then offers printing.

### How do I record visitors, complaints or post?

Open **Front Office** and choose **Visitors**, **Complaints** or **Dispatch/Receive**. Fill in the line at the top and click **Add**.

### How do I get a report automatically every week or month?

1. An administrator opens **Reports > Report Scheduler**.
2. Enter a name and choose the report, how often it is needed and the time. Click **Create Schedule**.
3. When it is ready you get a notification. Open **Generated Reports** and click **Download**.

The report covers the last completed day, week, month, quarter or year of your hospital. People listed under **Email Recipients** only get a notice, without figures.

### How do I answer a message from a patient?

1. Open **Patient Portal > Patient Messages**. The list shows what waits for an answer, the oldest first.
2. Open the conversation. **Take it** tells your colleagues that you look after it.
3. Write the answer and click **Send the answer**. The patient gets a notice without the content.
4. For something only colleagues should read use **Note for the staff**. If somebody else must answer, choose the subject area at **Pass on to**.
5. Click **Finish** when nothing is open. If you called instead of writing, enter that as the reason.

Questions about health, medicines and test results are answered by clinical staff only. If a yellow box says that you write with a parent or carer, the answer does not go to the patient. Do not send urgent or upsetting news in a message: call.

### How do I write to a patient in the portal?

1. Open **Patient Portal > Patient Messages** and click **Write to a patient**.
2. Choose the patient, then who gets the message: the patient, or a parent or carer.
3. Choose the subject area, enter the subject and the message, and click **Send**.

The person needs an active account in the portal. Without one the page shows the phone number.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Back to Reports** | Report Builder | Goes to the list. |
| **Create** | Report Builder | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Filter** | Report Builder | Shows only the rows that match your choice. Nothing is changed. |
| **Delete** | Report Builder | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Create Report** | System Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit Report** | System Management | Opens the entry so that you can change it, or saves the change. |
| **Download Report** | System Management | Saves the data as a file on your computer. |
| **Search** | System Management | Shows only the rows that match your choice. Nothing is changed. |
| **Reset** | System Management | Removes the filters and shows everything again. |
| **Save Roles** | System Management | Saves this step with your name and the time. |
| **Save Status** | System Management | Saves this step with your name and the time. |
| **Compose** | Inbox | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Compose Message | Leaves the page without saving. |
| **Upload File** | Download Center | Sends a file to the system. |
| **All** | Download Center | Goes to the list. |
| **Report** | Download Center | Opens the form for a new entry, or saves it when you are already on the form. |
| **All discharge reports · find a patient** | Download Center | Goes to the list. |
| **PDF** | Download Center | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Generate Certificate** | Certificates and ID Cards | Opens the form for a new entry, or saves it when you are already on the form. |
| **Generate ID Card** | Certificates and ID Cards | Opens the form for a new entry, or saves it when you are already on the form. |
| **Apply** | Certificates and ID Cards | Shows only the rows that match your choice. Nothing is changed. |
| **Back** | Visitor Tracking | Leaves the page without saving. |

## 9. Important form fields

**Report Builder**

| Field | Required | Kind |
|---|---|---|
| Template name | Yes | text |
| Report type | Yes | text |
| Description | No | text |
| All types | No | choose from a list |
| Clone name | No | text |

**Compose Message**

| Field | Required | Kind |
|---|---|---|
| To | Yes | choose from a list |
| Subject | Yes | text |
| Message | Yes | text |

**Visitor Tracking**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| Visit Date | Yes | date |
| Phone | No | text |
| Purpose | No | text |
| Meet | No | text |

**Complaints Management**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| Subject | Yes | text |
| Phone | No | text |
| Description | No | text |
| Open | No | choose from a list |
| Resolution notes | No | text |

## 10. Example

1. The manager opens **Reports Workspace** and chooses a report.
2. The manager sets the period, checks the preview and saves it as Excel.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Reports workspace](../screenshots/reports-workspace.png)

*Reports workspace. Page `/Report`, signed in as Admin.*

![A report](../screenshots/report-example.png)

*A report. Page `/Report?reportKey=R6`, signed in as Admin.*

![Internal messages](../screenshots/messaging.png)

*Internal messages. Page `/Messaging`, signed in as Nurse.*

![Front office](../screenshots/front-office.png)

*Front office. Page `/FrontOffice`, signed in as Receptionist.*

![Certificates and ID cards](../screenshots/certificates.png)

*Certificates and ID cards. Page `/Certificate`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| No data for this period | Choose a longer period and check the hospital at the top. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Why do I not see a report?**

Each report is open to certain roles only.

> **Safety:** Exports contain confidential data. Delete them when you no longer need them.

## 15. Related modules

- [Billing and finance](module-billing.md)
- [Quality, safety and infection control](module-quality-safety.md)
