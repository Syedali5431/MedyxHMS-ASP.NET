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
| Double Records | Patients > Double Records | SuperAdmin, Admin |
| Birth Records | Birth / Death > Birth Records | All staff |
| New Birth Record | Birth / Death > New Birth | All staff |
| Death Records | Birth / Death > Death Records | All staff |
| New Death Record | Birth / Death > New Death | All staff |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- **Double Records** (compare, merge, take back): Admin and SuperAdmin.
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

The system gives the patient an ID. Search the patient list first, so that nobody is registered twice. When a similar patient exists, the page shows the record before anything is saved: click **Use this record**, or tick that it is another person. For someone who arrives in an emergency, use **Emergency > Register Arrival** instead.

### How do I find a patient?

1. Open **Patients > Patient List**.
2. Type a name, email, phone number or patient ID in the search box and click **Search**.
3. Click **View Details** to open the patient.

### How do I merge two records of the same patient?

Only an administrator can do this.
1. Open **Patients > Double Records**. The list shows similar records, the most likely first.
2. Click **Compare**. Look at every line marked **differs** and at the warnings.
3. Choose the record that stays. **Keep this one instead** exchanges the two.
4. Enter how you know that it is the same person, tick that you have compared both, and click **Merge**.

Visits, results, bills and documents move to the kept record. The old number still finds the patient. Is the patient in the hospital? Print a new wristband.

### The two records belong to different people. What do I do?

- **Before a merge:** open **Compare**, enter the reason under **Different people** and click **Do not show this pair again**.
- **After a wrong merge:** open **Double Records**, click **Open** in the row under **Merged records**, open **These are two people: take the merge back**, enter the reason and confirm. What was moved goes back. Entries written after the merge stay: look through them and tell the care team.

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

### How do I let a parent or carer use the portal for a patient?

1. The parent or carer needs an own account in the portal. Ask the person to register first.
2. Open **Patient Portal > Parents and Carers** and click **Give access**.
3. Choose the patient and the parent or carer.
4. Choose the **Basis**: parent, guardian, agreement of the patient, or an order. Enter the last day.
5. Tick what the person can open. Give no more than is needed.
6. Check the identity and the papers, write down the kind of document and click **Give access**.

The access of parents ends by itself on the birthday that the hospital has set. Access to the record of an adult has a last day. If the chart is confidential, the access is paused and no new one can be given.

### How do I end the access of a parent or carer?

1. Open **Patient Portal > Parents and Carers**, or **Parents and carers** on the page of the patient.
2. Open **End** in the row, enter the reason and click **End the access**.

It works at once, also when the person is signed in. If somebody is in danger, end the access first and talk about it afterwards. Ended ones stay on record: click **Also the ended ones**.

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
| **Add to the waiting list** | Patient Details | Opens the form for a new entry, or saves it when you are already on the form. |
| **Update Patient** | Edit Patient | Opens the entry so that you can change it, or saves the change. |
| **Back to the list** | Compare Two Records | Goes to the list. |
| **Open record** | Compare Two Records | Opens the entry. |
| **All** | Records | Goes to the list. |
| **Upload** | Records | Sends a file to the system. |
| **Add Insurance** | Insurance | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back to Patient** | Insurance | Goes to the list. |
| **Save** | Add Insurance | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **New Birth Record** | Birth Records | Opens the form for a new entry, or saves it when you are already on the form. |
| **View** | Birth Records | Opens the entry. |
| **Save Birth Record** | New Birth Record | Saves this step with your name and the time. |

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

**Compare Two Records**

| Field | Required | Kind |
|---|---|---|
| Reason: how do you know it is the same person? | Yes | text |
| Reason, for example twins | Yes | text |
| I have compared both records. They belong to the same person. | No | tick box |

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

![A similar patient exists already: nothing is saved yet](../screenshots/patient-similar.png)

*A similar patient exists already: nothing is saved yet. Page `/Patient/Create`, signed in as Receptionist.*

![Possible double records](../screenshots/double-records.png)

*Possible double records. Page `/DuplicatePatients`, signed in as Admin.*

![Comparing two records before a merge](../screenshots/double-records-compare.png)

*Comparing two records before a merge. Page `/DuplicatePatients`, signed in as Admin.*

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
| "This person may have a record already" | Compare the records shown. Open the right one, or tick that this is another person. |
| Not possible: ... different blood groups | The two records may belong to two people. A pathologist clears the blood group first. |
| "This record was merged into" | The page belongs to a closed record. Open the patient again. |
| The patient is not found | Check the hospital at the top of the page and search by phone or ID. |
| The file was refused | Only PDF, JPG, PNG and DOCX up to 10 MB can be uploaded. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the program merge records by itself?**

No. It only shows similar records. An administrator compares and decides.

**Can a merge be taken back?**

Yes, under **Merged records**. Entries written after the merge stay at the kept record.

**What happens to the portal account?**

The kept record has at most one. A second account is switched off; the comparison says which.

**Can I delete a patient?**

Prefer unticking **Active Patient**. The record then stays for the history.

**Where do I enter allergies properly?**

Text at registration already raises alerts. Clinical staff should also record each allergy on the patient chart, with reaction and severity.

> **Safety:** Two records for one person are dangerous: allergies may be on the record nobody opens. Always search first. A wrong merge is just as dangerous: compare birth date, address and identifiers, and ask the patient.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Billing and finance](module-billing.md)
