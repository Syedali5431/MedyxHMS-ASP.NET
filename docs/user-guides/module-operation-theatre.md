# Operation theatre

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Booking, theatre availability, team, safety checklist, anaesthesia, procedure and recovery records.

## 2. Purpose

Avoid double bookings and keep the safety records of each operation together.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Operation Theatre | Operation Theatre > OT Schedule | SuperAdmin, Admin, Doctor, Nurse |
| Book OT | Operation Theatre > Add OT Case | SuperAdmin, Admin, Doctor, Nurse |
| Theatre Availability | Operation Theatre > Theatre Availability | SuperAdmin, Admin, Doctor, Nurse |
| Operation Theatres | Operation Theatre > Theatres | SuperAdmin, Admin, Doctor, Nurse |
| Theatre Records | Theatre Records > Theatre Records | SuperAdmin, Admin, Doctor, Nurse |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Operation Theatre**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **OT Schedule** lists operations by day.
- **Theatre Availability** shows free and blocked times.
- **Theatre Records** shows for each operation which forms are complete.

## 7. Step by step

### How do I book an operation?

1. Open **Operation Theatre > Add OT Case**.
2. Choose the patient, enter the procedure, and choose the surgeon and theatre.
3. Enter start and length. Tick **Emergency case** to book outside opening hours.
4. Click **Create Booking**.

A theatre or surgeon who is already booked at that time is refused. **Theatre Availability** shows free times.

### How do I reschedule or cancel an operation?

Open **Operation Theatre > OT Schedule** and open the booking. Use **Reschedule / change theatre**, or enter the reason and click **Cancel booking**. Only operations that have not started can be changed.

### How do I complete the surgical safety checklist and theatre records?

1. Open **Theatre Records** and open the operation.
2. Add the members of the team.
3. Fill in the forms with **Complete form**: pre-operative assessment, safety checklist, anaesthesia record, procedure record and recovery record.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Book OT** | Operation Theatre | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | Operation Theatre | Shows only the rows that match your choice. Nothing is changed. |
| **Open** | Operation Theatre | Opens the entry. |
| **Complete** | Operation Theatre | Saves this step with your name and the time. |
| **Back** | Book OT | Leaves the page without saving. |
| **Create Booking** | Book OT | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel booking** | OT Booking | Stops the entry. A reason is usually required. |
| **Show** | Theatre Availability | Shows only the rows that match your choice. Nothing is changed. |
| **Add Theatre** | Operation Theatres | Opens the form for a new entry, or saves it when you are already on the form. |
| **Complete form** | Operation Record | Saves this step with your name and the time. |
| **Add to the team** | Operation Record | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**Book OT**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | choose from a list |
| Procedure | Yes | text |
| Surgeon | Yes | choose from a list |
| Theatre | Yes | choose from a list |
| Start | Yes | date and time |
| Duration (min) | Yes | number |
| Visiting surgeon (not in the doctors list) | No | text |
| Emergency case (may be booked outside opening hours) | No | tick box |
| Notes | No | text |

**Operation Record**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| Role | No | choose from a list |

## 10. Example

1. The surgeon books the operation for Tuesday 09:00. The system refuses 10:00 in the same theatre, because the first operation still runs.
2. The team is entered under **Theatre Records**.
3. Sign in, time out and sign out are ticked in the safety checklist.
4. Anaesthesia, procedure and recovery records are completed. They appear in the patient's chart.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Operation schedule](../screenshots/operation-theatre-schedule.png)

*Operation schedule. Page `/OperationTheatre`, signed in as Doctor.*

![Booking an operation](../screenshots/operation-booking-form.png)

*Booking an operation. Page `/OperationTheatre/Create`, signed in as Doctor.*

![Free and booked theatre times](../screenshots/theatre-availability.png)

*Free and booked theatre times. Page `/OperationTheatre/Availability`, signed in as Doctor.*

![Theatre records](../screenshots/theatre-records.png)

*Theatre records. Page `/TheatreRecords`, signed in as Doctor.*

![Surgical safety checklist](../screenshots/surgical-safety-checklist.png)

*Surgical safety checklist. Page `/ClinicalChart/Form?key=ot-checklist&patientId={id}&otScheduleId={id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The surgeon is already booked" | Choose another time or surgeon. |
| The theatre is used or blocked at that time | Choose another time or theatre. Cleaning time between operations counts. |
| Outside opening hours | Tick **Emergency case** only if it is one. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Can a checklist item be answered No?**

Yes, but then you must write what was done about it.

> **Safety:** The checklist records what the team did aloud together. It must not be filled in afterwards.

## 15. Related modules

- [Inpatients, beds and discharge](module-inpatients.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Blood bank and ambulance](module-blood-ambulance.md)
