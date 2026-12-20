# Telemedicine (live consultation)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Planning online consultations and opening the meeting.

> **Not included:** Video itself. You need a video service; MedyxHMS stores the link and the plan.

## 2. Purpose

See a patient by video through the video service your hospital uses.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Live Consultations | Live Consultation > Sessions | All staff |
| Schedule Consultation | Live Consultation > Schedule | All staff |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Live Consultation**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Sessions** lists planned and finished sessions.

## 7. Step by step

### How do I hold an online consultation (telemedicine)?

1. Open **Live Consultation > Schedule**.
2. Choose the doctor, enter the patient, date, time and length.
3. Paste the **Meeting Link** of your video service and click **Schedule**.
4. At the time of the visit, open the session with **Details** and join from there.

MedyxHMS does not make the video call itself. It stores the link of the service your hospital uses.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Schedule Session** | Live Consultations | Opens the form for a new entry, or saves it when you are already on the form. |
| **Details** | Live Consultations | Opens the entry. |
| **Schedule** | Schedule Consultation | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Schedule Consultation | Leaves the page without saving. |
| **All Sessions** | Session Details | Goes to the list. |
| **Mark In Progress** | Session Details | Saves this step with your name and the time. |
| **Mark Completed** | Session Details | Saves this step with your name and the time. |
| **Cancel Session** | Session Details | Stops the entry. A reason is usually required. |

## 9. Important form fields

**Schedule Consultation**

| Field | Required | Kind |
|---|---|---|
| Doctor User | Yes | choose from a list |
| Doctor Name | Yes | text |
| Patient Name | Yes | text |
| Scheduled At | Yes | date and time |
| Duration (minutes) | Yes | number |
| Meeting Link | Yes | text |
| Patient Record | No | choose from a list |
| Platform | No | choose from a list |
| Meeting ID | No | text |
| Meeting Password | No | text |
| Notes | No | text |

## 10. Example

1. The receptionist creates the meeting in the hospital's video service and copies the link.
2. The receptionist plans the session and pastes the link.
3. The doctor opens the session, joins, and records the consultation as an OPD visit or chart note.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Online consultations](../screenshots/telemedicine-sessions.png)

*Online consultations. Page `/LiveConsultation`, signed in as Doctor.*

![Planning an online consultation](../screenshots/telemedicine-schedule.png)

*Planning an online consultation. Page `/LiveConsultation/Schedule`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Meeting link must start with https://" | Copy the complete link from the video service. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Is a video service included?**

No. MedyxHMS stores the link only.

> **Safety:** Use a video service your hospital has approved for patient data.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
