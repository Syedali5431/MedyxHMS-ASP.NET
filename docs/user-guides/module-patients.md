# Patients and registration

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

One record per patient: personal details, insurance, uploaded documents, births and deaths.

## 2. Purpose

Every other module needs the patient first. A correct, single record prevents mix-ups.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Patient Management | Patients > Patient List | All staff |
| Add New Patient | Patients > Add Patient | SuperAdmin, Admin, Nurse, Receptionist, Accountant, Pharmacist, Lab Technician, Pathologist, Radiologist |
| Birth Records | Birth / Death > Birth Records | All staff |
| New Birth Record | Birth / Death > New Birth | All staff |
| Death Records | Birth / Death > Death Records | All staff |
| New Death Record | Birth / Death > New Death | All staff |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Insurance and Australian details: Receptionist, Admin or SuperAdmin. Doctors and nurses see the answers and the last four digits of the numbers on the patient page.
- Registering and editing patients needs the patient permission of your role. Without it the buttons are hidden.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patients**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- Long lists come in pages of 25 or 50: use **Previous** and **Next** at the bottom.
- Where a form asks for a patient, type a name, number or phone in the search box above the list.
- **Patient List** has a search box for name, email, phone or patient ID.
- Opening a patient shows the details with buttons for **Insurance**, **Records & Documents**, the discharge reports and, for clinical staff, the **Patient chart**.

## 7. Step by step

### How do I register a patient?

1. Open **Patients > Add Patient**, or click **Add New Patient** on the patient list.
2. Enter first name, last name, email, phone, date of birth and gender. These are required.
3. Add address, blood group, allergies, medical history and the emergency contact if you know them.
4. Click **Create Patient**.

The system gives the patient an ID. Search the patient list first, so that nobody is registered twice. For someone who arrives in an emergency, use **Emergency > Register Arrival** instead.

### How do I find a patient?

1. Open **Patients > Patient List**.
2. Type a name, email, phone number or patient ID in the search box and click **Search**.
3. Click **View Details** to open the patient.

### How do I change a patient's details?

1. Find the patient under **Patients > Patient List**.
2. Click **Edit Patient**.
3. Change the details and click **Update Patient**.

Untick **Active Patient** to stop using a record without deleting it.

### How do I add a patient's insurance?

1. Open the patient and click **Insurance**.
2. Click **Add Insurance**.
3. Enter provider, policy number, plan, holder and the dates, then click **Save**.

### How do I record Medicare, IHI, DVA number, Indigenous status or pronouns?

1. Open the patient and click **Australian details**. Receptionist, Admin and SuperAdmin have this button.
2. Enter the numbers from the cards. Spaces do not matter; a mistyped number is refused.
3. Ask the person the questions under **About the person** and choose their own answer. Leave **Not recorded** when nobody has asked.
4. Click **Save**.

The program checks the form of a number only. It does not ask the Healthcare Identifiers Service.

### How do I add a document to a patient's record?

1. Open the patient and click **Records & Documents**.
2. Choose the category, enter a title and choose the file (PDF, JPG, PNG or DOCX, at most 10 MB).
3. Tick **Show to the patient in the portal** only if the patient may see it.
4. Click **Upload**.

### How do I record a birth or a death?

1. Open **Birth / Death** and choose **New Birth** or **New Death**.
2. Fill in the required fields. Tick the certificate box if a certificate is needed.
3. Click **Save Birth Record** or **Save Death Record**. Open the record to print it.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Add New Patient** | Patient Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Search** | Patient Management | Shows only the rows that match your choice. Nothing is changed. |
| **Export CSV** | Patient Management | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Export PDF** | Patient Management | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **View Details** | Patient Management | Opens the entry. |
| **Edit Patient** | Patient Management | Opens the entry so that you can change it, or saves the change. |
| **Back to Patients** | Add New Patient | Goes to the list. |
| **Create Patient** | Add New Patient | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Add New Patient | Leaves the page without saving. |
| **Delete** | Patient Details | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Update Patient** | Edit Patient | Opens the entry so that you can change it, or saves the change. |
| **All** | Records | Goes to the list. |
| **Upload** | Records | Sends a file to the system. |
| **Add Insurance** | Insurance | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back to Patient** | Insurance | Goes to the list. |
| **Save** | Add Insurance | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **New Birth Record** | Birth Records | Opens the form for a new entry, or saves it when you are already on the form. |
| **View** | Birth Records | Opens the entry. |
| **Save Birth Record** | New Birth Record | Saves this step with your name and the time. |
| **New Death Record** | Death Records | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save Death Record** | New Death Record | Saves this step with your name and the time. |

## 9. Important form fields

**Add New Patient**

| Field | Required | Kind |
|---|---|---|
| First name | Yes | text |
| Last name | Yes | text |
| Email | Yes | e-mail address |
| Phone | Yes | phone number |
| Date of Birth | Yes | date |
| Gender | Yes | choose from a list |
| Address | No | text |
| City | No | text |
| State | No | text |
| Country | No | choose from a list |
| Postal Code | No | text |
| Blood Group | No | choose from a list |
| Medical History | No | text |
| Allergies | No | text |

The form has 2 more optional or less used fields.

**Edit Patient**

| Field | Required | Kind |
|---|---|---|
| First name | Yes | text |
| Last name | Yes | text |
| Email | Yes | e-mail address |
| Phone | Yes | phone number |
| Date of Birth | Yes | date |
| Gender | Yes | choose from a list |
| Address | No | text |
| City | No | text |
| State | No | text |
| Country | No | choose from a list |
| Postal Code | No | text |
| Blood Group | No | choose from a list |
| Medical History | No | text |
| Allergies | No | text |

The form has 3 more optional or less used fields.

**Records**

| Field | Required | Kind |
|---|---|---|
| Title | Yes | text |
| File (.pdf, .jpg, .jpeg, .png, .docx; max 10 MB) | Yes | file |
| Category | No | choose from a list |
| Document date | No | date |
| Description | No | text |
| Show to the patient in the portal | No | tick box |

**New Birth Record**

| Field | Required | Kind |
|---|---|---|
| Baby Name | Yes | text |
| Gender | Yes | choose from a list |
| Weight (kg) | Yes | number |
| Date of Birth | Yes | date |
| Mother's Name | Yes | text |
| Time of Birth | No | time |
| Father's Name | No | text |
| Guardian Contact | No | text |
| Delivery Type | No | choose from a list |
| Attending Doctor | No | text |
| Yes, issue certificate | No | tick box |
| Notes | No | text |

**New Death Record**

| Field | Required | Kind |
|---|---|---|
| Patient Name | Yes | text |
| Date of Death | Yes | date |
| Cause of Death | Yes | text |
| Gender | No | choose from a list |
| Time of Death | No | time |
| Attending Doctor | No | text |
| Next of Kin Name | No | text |
| Next of Kin Contact | No | text |
| Yes, issue death certificate | No | tick box |
| Notes | No | text |

## 10. Example

1. A patient comes to the desk. The receptionist searches the phone number: no match.
2. The receptionist opens **Patients > Add Patient** and enters the required details and the allergies the patient reports.
3. After **Create Patient** the system gives the patient ID.
4. Under **Insurance** the policy is added.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Patient list with search](../screenshots/patient-list.png)

*Patient list with search. Page `/Patient`, signed in as Receptionist.*

![Registering a patient](../screenshots/patient-registration-form.png)

*Registering a patient. Page `/Patient/Create`, signed in as Receptionist.*

![Details of a patient](../screenshots/patient-details.png)

*Details of a patient. Page `/Patient/Details/{id}`, signed in as Doctor.*

![Australian details of a patient](../screenshots/australian-details.png)

*Australian details of a patient. Page `/NationalData/Patient/{id}`, signed in as Admin.*

![Documents of a patient](../screenshots/patient-records.png)

*Documents of a patient. Page `/PatientRecords/Index/{id}`, signed in as Receptionist.*

![Birth records](../screenshots/birth-records.png)

*Birth records. Page `/BirthDeath`, signed in as Receptionist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| A field is marked red | It is required or not valid. Nothing is saved until it is corrected. |
| The patient is not found | Check the hospital at the top of the page and search by phone or ID. |
| The file was refused | Only PDF, JPG, PNG and DOCX up to 10 MB can be uploaded. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Can I delete a patient?**

Prefer unticking **Active Patient**. The record then stays for the history.

**Where do I enter allergies properly?**

Text at registration already raises alerts. Clinical staff should also record each allergy on the patient chart, with reaction and severity.

> **Safety:** Two records for one person are dangerous: allergies may be on the record nobody opens. Always search first.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Billing and finance](module-billing.md)
