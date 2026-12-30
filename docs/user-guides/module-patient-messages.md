# Patient messages, parents and carers

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Questions that patients send through the portal, the answers of the hospital, and the access of parents and carers to the portal of a patient.

## 2. Purpose

Simple questions do not need a call, no question is forgotten, and a parent uses an own account instead of the password of somebody else.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Patient Messages | Patient Portal > Patient Messages | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist |
| Parents and Carers | Patient Portal > Parents and Carers | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- My health, Medicines, Test results: doctors, nurses, and pharmacists for medicines. Administrators can read them but not answer.
- Appointments, Bills, Something else: reception, for bills also accountants.
- Giving access and the rules: administrators.
- Ending an access: also doctors, nurses and reception.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Portal**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Patient Messages** shows what waits, the oldest first. Overdue ones are red.
- A **conversation** shows the messages, the notes of the staff in yellow, and who looks after it.
- **Parents and Carers** shows who can open which record, on what basis and until when.
- The **rules of the hospital** are below that list, for administrators.

## 7. Step by step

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
| **Show** | Patient Messages | Shows only the rows that match your choice. Nothing is changed. |
| **Open** | Patient Messages | Opens the entry. |
| **Open the chart** | Conversation | Opens the entry. |
| **Save the note** | Conversation | Saves this step with your name and the time. |
| **Open again** | Conversation | Opens the entry. |
| **Back** | Write to a Patient | Leaves the page without saving. |
| **Save** | Parents and Carers | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |

## 9. Important form fields

**Conversation**

| Field | Required | Kind |
|---|---|---|
| Answer | Yes | text |
| Note for the staff | Yes | text |
| Pass on to | No | choose from a list |
| Reason (optional) | No | text |
| Finish (remark optional) | No | text |

**Write to a Patient**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Subject area | Yes | choose from a list |
| Subject | Yes | text |
| Message | Yes | text |
| To | No | choose from a list |

**Parents and Carers**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Access of parents ends at the age of | Yes | number |
| Longest access of other carers (months) | Yes | number |
| Report messages without an answer after (hours) | Yes | number |
| Emergency number shown to patients | Yes | text |

**Give Access to the Portal**

| Field | Required | Kind |
|---|---|---|
| Patient whose record is opened | Yes | text |
| Parent or carer | Yes | text |
| Basis | Yes | choose from a list |
| What was checked? | Yes | text |
| I checked the identity of this person and the right to see this record. I know of no court order or danger against it. | Yes | tick box |
| Last day | No | date |
| Appointments and video visits | No | tick box |
| Medical records, results, documents and discharge reports | No | tick box |
| Bills | No | tick box |
| Messages with the hospital | No | tick box |

## 10. Example

1. A father registers in the portal and brings his identity card and the birth certificate of his daughter.
2. The administrator gives him access to appointments and messages. It ends by itself at the age the hospital has set.
3. He opens her record, sees the blue line with her name and asks about the next vaccination.
4. The nurse sees that a parent writes, answers and finishes the conversation.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Messages of patients that wait for an answer](../screenshots/patient-messages.png)

*Messages of patients that wait for an answer. Page `/PatientMessages`, signed in as Nurse.*

![A conversation with a parent, with a note for the staff](../screenshots/patient-conversation.png)

*A conversation with a parent, with a note for the staff. Page `/PatientMessages/Conversation/{id}`, signed in as Nurse.*

![Writing to a parent](../screenshots/patient-message-new.png)

*Writing to a parent. Page `/PatientMessages/Create?patientId={id}`, signed in as Nurse.*

![Parents and carers with access to the portal, and the rules](../screenshots/portal-access.png)

*Parents and carers with access to the portal, and the rules. Page `/PortalAccess`, signed in as Admin.*

![Giving a parent or carer access](../screenshots/portal-access-give.png)

*Giving a parent or carer access. Page `/PortalAccess/Create`, signed in as Admin.*

![Messages in the patient portal](../screenshots/portal-messages.png)

*Messages in the patient portal. Page `/PatientPortal/Messages`, signed in as patient.*

![Writing to the hospital](../screenshots/portal-message-write.png)

*Writing to the hospital. Page `/PatientPortal/Messages/Create`, signed in as patient.*

![People you care for](../screenshots/portal-people.png)

*People you care for. Page `/PatientPortal/People`, signed in as patient.*

![The record of a child is open](../screenshots/portal-acting.png)

*The record of a child is open. Page `/PatientPortal/People`, signed in as patient.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "There is a newer message or note" | Somebody wrote while the page was open. Read it. Your text is still there; send it again. |
| "The access of … has ended or is paused" | An answer would go to a person who may not see the record any more. Talk to the patient. |
| "The parent or carer has no active portal account yet" | The person registers in the portal first, and an administrator approves the account. |
| The patient is 14 or older | Parents need the agreement of the patient or an order. The age is a rule of your hospital. |
| "You have changed to another person in the meantime" | Two windows were open. Nothing was saved. Check whose record is open and write again. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the patient see our notes?**

No, not in the portal and not in the copy that the patient downloads. They are part of the record, and a patient can ask the hospital for them.

**What happens when nobody answers?**

After the time set by the hospital the responsible people and the administrators get a notice, once.

**Can both parents have access?**

Yes, each with an own account. One does not see the messages of the other.

**Can a message be deleted?**

No. It belongs to the record.

**Is there a trace of what a carer opened?**

Yes. Every page opened is in the audit trail with the account of the carer.

> **Safety:** Messages are not for emergencies, and an answer does not replace an examination. Before giving access ask yourself whether it could put the patient in danger.

## 15. Related modules

- [Patient portal](module-patient-portal.md)
- [Reports, messages and files](module-reports.md)
- [Patients and registration](module-patients.md)
