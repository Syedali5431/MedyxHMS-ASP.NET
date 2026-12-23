# Administration

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Hospitals, accounts, passwords, roles, modules, printers, website, audit log, security, privacy, backups and licence.

## 2. Purpose

Keep the system safe, correct and available.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Hospitals / Branches | Setup / Settings > Hospitals / Branches | SuperAdmin, Admin |
| Accounts Approval | Setup / Settings > Accounts Approval | SuperAdmin, Admin |
| Password Management | Setup / Settings > Password Mgmt | SuperAdmin, Admin |
| User Management | System Management > User Management | SuperAdmin, Admin |
| Printers | Setup / Settings > Printers | SuperAdmin, Admin |
| Audit Logs | Audit Logs | SuperAdmin, Admin |
| CMS Pages | Website CMS > Pages | SuperAdmin, Admin |
| CMS Notices | Website CMS > Notices | SuperAdmin, Admin |
| System Modules | Setup / Settings > Module Management | SuperAdmin |
| Users | Setup / Settings > User Module Access | SuperAdmin |
| Security & Backups | Setup / Settings > Security & Backups | SuperAdmin |
| Privacy | Setup / Settings > Privacy | SuperAdmin, Admin |
| License Management | Setup / Settings > License | SuperAdmin |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Modules, security, backups and licence: SuperAdmin.
- Everything else here: Admin or SuperAdmin.
- Two-step sign-in is required for administrators; a SuperAdmin can require it for all staff.
- Privacy requests and the breach register: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Setup / Settings**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Setup / Settings** holds hospitals, printers, accounts and passwords. SuperAdmins also see modules, security, backups and licence.
- **Connections** holds the interfaces: other programs (FHIR), image archive and video.
- **Audit Logs** and **User Actions** show who did what.

## 7. Step by step

### How do I change a user's permissions?

What a person can open depends on three things:
1. **Role.** Open **Human Resource > Staff**, click **Edit Staff** and tick the roles the person needs.
2. **Modules.** A SuperAdmin opens **Setup / Settings > User Module Access**, chooses the person and turns modules on or off for them.
3. **Hospitals.** Open **Setup / Settings > Hospitals / Branches** and click **Staff Access** to choose in which hospitals the person works.

The person has to sign in again for a new role to apply. Give people only what they need for their work.

### How do I turn a module on or off?

A SuperAdmin opens **Setup / Settings > Module Management** and switches the module. A module that is off is hidden from everyone except SuperAdmins. Use **User Module Access** to switch it for one person. A module that is not in the hospital's licence cannot be used.

### How do I change the hospital settings?

1. Open **Setup / Settings > Hospitals / Branches** and click **Edit** for the hospital.
2. Change name, code, address, phone, email or registration number and click **Save**.

Other settings: **Printers** (currency and receipt footer), **App Config** (public website), **Security & Backups** (two-step sign-in for administrators or all staff, backups; SuperAdmin only), **Privacy** (requests from patients, data breaches, contact for the privacy policy).

### How do I add a hospital or branch?

Open **Setup / Settings > Hospitals / Branches** and click **Add Hospital**. Enter name and code and click **Save**. Then give staff access with **Staff Access**. Each hospital sees only its own records.

### How do I make a backup?

A SuperAdmin opens **Setup / Settings > Security & Backups**. The page shows the backups and the settings for them. Test regularly that a backup can be restored, and keep a copy outside the server. Also back up the folder `App_Data\keys` of the program, kept apart from the database copies: without it the stored two-step keys and the passwords of mail, SMS and payment services cannot be read.

### How do I make two-step sign-in compulsory for all staff?

A SuperAdmin opens **Setup / Settings > Security & Backups**, ticks **Require two-step login for all staff** and saves. Each person sets it up at the next sign-in. Test accounts are excused only inside the hospital's own network.

### How do I answer a privacy request or record a data breach?

1. Open **Setup / Settings > Privacy**. Requests from patients are listed with the day by which they must be answered (30 days).
2. Open a request, write the answer and set the status. A copy of the patient's whole record can be made from there.
3. **Record a breach** when personal information may have been lost or seen by the wrong people. The page shows the last day for the assessment. If serious harm is likely, tell the regulator and the people concerned, and note it.
4. Under **Privacy policy** enter the contact person shown to patients.

### How do I see who changed what (audit log)?

Open **Audit Logs** or **User Actions**. Filter by date, entity or user. The log shows who created, changed or opened what and when.

### How do I set up receipt and label printers?

Open **Setup / Settings > Printers**. Set currency symbol and footer text and click **Save settings**. Use **Add printer** for a network printer and **Open test receipt** to test it.

### What happens when the licence expires?

Clinical staff keep access to the pages they need to care for patients: charts, orders, medicines, results, emergency, nursing, wards and theatre. A red notice is shown on every page. Administrative pages are closed until the licence is renewed. A SuperAdmin renews it under **Setup / Settings > License**.

### How do I change the public website?

Open **Website CMS**. **Pages** edits pages, **Notices** edits news, **Menu** the navigation and **Site Settings** contact details, texts and colours. Booking requests from the website are listed under **Booking Requests**.

### How do I see what people ask the assistant?

Open **Chatbot Admin**. **Settings** chooses the model and limits and can rebuild the help index. **Analytics** shows numbers and the questions that had no answer. **Escalations** lists requests for a person to help.

### How do I reset another user's password?

1. Open **Setup / Settings > Password Mgmt**.
2. Search for the person by name, email or employee ID.
3. Click **Reset Password**, enter the new password twice and click **Update Password**.
4. Give the password to the person directly, not by email or chat.

### How do I approve a new account?

Open **Setup / Settings > Accounts Approval**. Check who the person is, then approve the request. To reject it you must enter a reason.

### How do I set up the image archive (PACS)?

Open **Connections** and then the image archive. Tick **Connected**, enter the **DICOMweb address**, the **Viewer address** and the sign-in, and click **Save**. **Test the connection** shows whether the archive answers.

### How do I give another program access with FHIR?

1. Open **Connections > FHIR**.
2. Enter the name of the program, the hospital, how long the access is valid, the purpose and the responsible person.
3. Tick only the data the program needs and click **Create access**.
4. Copy the secret at once: it is shown only one time.

**Switch off** ends an access immediately. Every request of a program is recorded.

### How do I set up video consultations?

Open **Connections > Video consultations**. Enter how many minutes before and after the visit the room is open, and the **TURN server** with its secret if people connect from outside the hospital's network. Click **Save**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Add Hospital** | Hospitals / Branches | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit** | Hospitals / Branches | Opens the entry so that you can change it, or saves the change. |
| **Save** | Edit Hospital | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Cancel** | Edit Hospital | Leaves the page without saving. |
| **Save Access** | Staff Access | Saves this step with your name and the time. |
| **Filter** | Accounts Approval | Shows only the rows that match your choice. Nothing is changed. |
| **Search** | Password Management | Shows only the rows that match your choice. Nothing is changed. |
| **View Details** | User Management | Opens the entry. |
| **Close** | User Management | Leaves the page without saving. |
| **Open test receipt** | Printers | Opens a version for the printer. |
| **Add printer** | Printers | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save settings** | Printers | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **CSV** | Audit Logs | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Apply** | Audit Logs | Shows only the rows that match your choice. Nothing is changed. |
| **Reset** | Audit Logs | Removes the filters and shows everything again. |
| **Export CSV** | CMS Pages | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Export PDF** | CMS Pages | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Clear** | CMS Pages | Removes the filters and shows everything again. |
| **View** | CMS Pages | Opens the entry. |
| **Delete** | CMS Pages | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Back** | Record a data breach | Leaves the page without saving. |
| **Save Verification Key** | License Management | Saves this step with your name and the time. |

## 9. Important form fields

**Edit Hospital**

| Field | Required | Kind |
|---|---|---|
| Hospital name | Yes | text |
| Code | Yes | text |
| Address | No | text |
| City | No | text |
| Phone | No | text |
| Email | No | e-mail address |
| Registration / licence no. | No | text |
| Active | No | tick box |
| Default hospital | No | tick box |

**Security & Backups**

| Field | Required | Kind |
|---|---|---|
| Sign-in timeout (minutes of inactivity) | Yes | choose from a list |
| Keep audit logs for (days) | Yes | number |
| Require two-step login for Admin and SuperAdmin | No | tick box |
| Require two-step login for all staff | No | tick box |
| Test accounts without two-step login | No | text |
| Backup folder (on the database server) | No | text |

**Record a data breach**

| Field | Required | Kind |
|---|---|---|
| Short title | Yes | text |
| Found on | Yes | date and time |
| What happened | Yes | text |
| Number of people concerned (0 = not known) | Yes | number |
| Assessment | Yes | choose from a list |
| Which information is concerned | No | text |
| What was done to stop it and to limit the harm | No | text |
| Reasons for the assessment | No | text |
| Regulator told on | No | date |
| People concerned told on | No | date |
| What will prevent it from happening again | No | text |

**License Management**

| Field | Required | Kind |
|---|---|---|
| Signed License File | Yes | file |
| Public Key Modulus (Hex) | No | text |
| Public Key Exponent (Hex) | No | text |
| Verification Key | No | text |
| Public Key File (.json) (Optional for key rotation) | No | file |

**FHIR Access**

| Field | Required | Kind |
|---|---|---|
| Name of the program | Yes | text |
| Valid until | Yes | date |
| Purpose and responsible person | Yes | text |
| Hospital | No | choose from a list |
| Patient | No | tick box |
| Practitioner | No | tick box |
| Organization | No | tick box |
| Encounter | No | tick box |
| Appointment | No | tick box |
| Observation | No | tick box |
| Condition | No | tick box |
| AllergyIntolerance | No | tick box |
| MedicationRequest | No | tick box |
| MedicationAdministration | No | tick box |

The form has 4 more optional or less used fields.

## 10. Example

1. Someone asks for access to a second hospital.
2. The administrator opens **Hospitals / Branches > Staff Access** and ticks it.
3. The audit log records the change. The person signs in again.

## 11. Screenshots

All pictures come from the running application with invented patients.

![User management](../screenshots/administration-user-management.png)

*User management. Page `/SystemManagement/UserManagement`, signed in as Admin.*

![Roles of a staff member](../screenshots/roles-and-permissions.png)

*Roles of a staff member. Page `/Staff/Edit/{id}`, signed in as Admin.*

![Hospitals in which a person works](../screenshots/staff-hospital-access.png)

*Hospitals in which a person works. Page `/Hospital/Access/{id}`, signed in as Admin.*

![Switching modules on and off](../screenshots/module-management.png)

*Switching modules on and off. Page `/ModuleManagement`, signed in as SuperAdmin.*

![Modules of one person](../screenshots/user-module-access.png)

*Modules of one person. Page `/ModuleManagement/UserAccess?userId={id}`, signed in as SuperAdmin.*

![Security settings, with two-step sign-in for all staff](../screenshots/security-and-backups.png)

*Security settings, with two-step sign-in for all staff. Page `/SecuritySettings`, signed in as SuperAdmin.*

![Privacy requests of patients and the data-breach register](../screenshots/privacy-requests.png)

*Privacy requests of patients and the data-breach register. Page `/Privacy`, signed in as Admin.*

![Recording a possible data breach](../screenshots/data-breach-form.png)

*Recording a possible data breach. Page `/Privacy/Breach`, signed in as Admin.*

![The privacy policy for patients and visitors](../screenshots/privacy-policy.png)

*The privacy policy for patients and visitors. Page `/Home/Privacy`, signed in as visitor.*

![Printers, currency and receipt footer](../screenshots/system-configuration.png)

*Printers, currency and receipt footer. Page `/PrintSettings`, signed in as Admin.*

![Licence status](../screenshots/licence.png)

*Licence status. Page `/License`, signed in as SuperAdmin.*

![Audit log](../screenshots/audit-log.png)

*Audit log. Page `/Audit`, signed in as Admin.*

![Pages of the public website](../screenshots/website-cms.png)

*Pages of the public website. Page `/Cms`, signed in as Admin.*

![Programs that may read data with FHIR](../screenshots/connections-fhir.png)

*Programs that may read data with FHIR. Page `/Integrations/Fhir`, signed in as Admin.*

![Connection to the image archive](../screenshots/connections-pacs.png)

*Connection to the image archive. Page `/Integrations/Pacs`, signed in as Admin.*

![Settings for video consultations](../screenshots/connections-video.png)

*Settings for video consultations. Page `/Integrations/Telemedicine`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| Access denied on a setup page | Module, security and licence pages are for SuperAdmins. |
| The licence file is not accepted | Its signature or hospital does not match. Ask the vendor for a new file. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**What happens when I approve a request for an account?**

The person can sign in with the role asked for and appears in the staff list. Complete department and salary there.

**What works when the licence has expired?**

Everything needed to care for patients. Administrative pages are closed until it is renewed.

**Must I use two-step sign-in?**

Yes, administrators must, and all staff when the hospital requires it.

**How quickly must a privacy request be answered?**

Within 30 days. The list shows the date.

**What must be backed up?**

The database and the folder App_Data\keys, kept apart. Without the keys, two-step keys and service passwords must be set up again.

> **Safety:** Restore a backup on a test server regularly. A backup that was never restored is not a backup.

## 15. Related modules

- [Staff, roster, attendance and leave](module-staff-roster.md)
- [Help assistant (AI chatbot)](module-assistant.md)
