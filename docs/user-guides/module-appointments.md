# Appointments

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Booking, calendar, changes, slips and status of appointments.

## 2. Purpose

Plan which patient sees which doctor, and when.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Appointment Management | Appointments > All Appointments | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Schedule Appointment | Appointments > Schedule New | SuperAdmin, Admin, Doctor, Receptionist |
| Appointment Calendar | Appointments > Calendar | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Appointments**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **All Appointments** is a list with filters and export.
- **Calendar** shows day, week or month. **Doctor Filter** and **Status Filter** narrow it.

## 7. Step by step

### How do I book an appointment?

1. Open **Appointments > Schedule New**.
2. Type the patient's name or ID and click **Search**, then choose the patient.
3. Choose the doctor, the appointment type, the date and the time.
4. Add symptoms or notes if needed and click **Schedule Appointment**.

### How do I reschedule or cancel an appointment?

1. Open **Appointments > All Appointments** and find the appointment.
2. To change doctor, date or time click **Edit Appointment**, then **Update Appointment**.
3. To cancel it, or mark it as confirmed or completed, click **Update Status**, choose the new status and click **Update Status** again.

### How do I see the appointments of a day?

Open **Appointments > Calendar** and choose day, week or month. Use **Doctor Filter** and **Status Filter** to narrow it. **All Appointments** shows the same as a list, which you can filter and export.

### How do I print an appointment slip?

Open the appointment with **View Details** and click **Print Slip**.

### How does a patient get SMS reminders about appointments?

1. Ask the patient. Other people who see the phone can read the message.
2. Open the patient and click **Patient agrees** or **Patient does not want it** at **SMS about appointments**. The choice is also on the entry of the waiting list, and patients can set it in the portal.

A patient who agreed gets one SMS on the day before the appointment, between 8:00 and 20:00, and one when a free time is offered. The text names the hospital, the date and the time, not the doctor or the reason. Without an answer from the patient no SMS is sent. Answers to an SMS are not read.

An administrator must have switched the messages on. The entry of the waiting list says why a patient gets no SMS.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Schedule Appointment** | Appointment Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | Appointment Management | Shows only the rows that match your choice. Nothing is changed. |
| **Export CSV** | Appointment Management | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Export PDF** | Appointment Management | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **View Details** | Appointment Management | Opens the entry. |
| **Update Status** | Appointment Management | Opens the entry so that you can change it, or saves the change. |
| **Edit Appointment** | Appointment Management | Opens the entry so that you can change it, or saves the change. |
| **Close** | Appointment Management | Leaves the page without saving. |
| **Cancel** | Appointment Management | Leaves the page without saving. |
| **Back to Appointments** | Schedule Appointment | Goes to the list. |
| **Search** | Schedule Appointment | Shows only the rows that match your choice. Nothing is changed. |
| **View All Appointments** | Schedule Appointment | Opens the entry. |
| **Edit Details** | Appointment Details | Opens the entry so that you can change it, or saves the change. |
| **Print Slip** | Appointment Details | Opens a version for the printer. |
| **View Patient** | Appointment Details | Opens the entry. |
| **New Appointment** | Appointment Details | Opens the form for a new entry, or saves it when you are already on the form. |
| **View Full Profile** | Appointment Details | Opens the entry. |
| **Offer This Time to the Waiting List** | Appointment Details | Goes to the list. |
| **Update Appointment** | Edit Appointment | Opens the entry so that you can change it, or saves the change. |

## 9. Important form fields

**Schedule Appointment**

| Field | Required | Kind |
|---|---|---|
| Doctor | Yes | choose from a list |
| Appointment Type | Yes | choose from a list |
| Appointment Date | Yes | date |
| Appointment Time | Yes | time |
| Search Patient | No | text |
| Symptoms | No | text |
| Notes | No | text |

**Edit Appointment**

| Field | Required | Kind |
|---|---|---|
| Doctor | Yes | choose from a list |
| Appointment Type | Yes | choose from a list |
| Appointment Date | Yes | date |
| Appointment Time | Yes | time |
| Symptoms | No | text |
| Notes | No | text |

**Update Appointment Status**

| Field | Required | Kind |
|---|---|---|
| Status Update Notes | Yes | text |
| Select New Status | No | choose from a list |

## 10. Example

1. The patient calls. The receptionist opens **Schedule New** and finds the patient by phone number.
2. The receptionist chooses doctor, date and time and clicks **Schedule Appointment**.
3. On the day the receptionist opens the appointment, prints the slip and sets the status.
4. The doctor records the consultation as an OPD visit.

## 11. Screenshots

All pictures come from the running application with invented patients.

![List of appointments](../screenshots/appointments.png)

*List of appointments. Page `/Appointment`, signed in as Receptionist.*

![Booking an appointment](../screenshots/appointment-creation.png)

*Booking an appointment. Page `/Appointment/Create`, signed in as Receptionist.*

![Appointment calendar](../screenshots/appointment-calendar.png)

*Appointment calendar. Page `/Appointment/Calendar`, signed in as Receptionist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "This doctor already has an appointment at the selected time." | The doctor has another appointment then. Choose another time. |
| "This doctor is already booked at that time. Please choose another time." | The same check in the patient portal. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Where are bookings from the website?**

Administrators find them under **Website CMS > Booking Requests**.

**Can patients book themselves?**

Yes, in the patient portal.

## 15. Related modules

- [Patients and registration](module-patients.md)
- [Outpatients (OPD) and referrals](module-outpatients.md)
- [Patient portal](module-patient-portal.md)
- [Telemedicine (live consultation)](module-telemedicine.md)
