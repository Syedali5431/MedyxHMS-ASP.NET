# Telemedicine (live consultation)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Planning online consultations and holding them in the video room of MedyxHMS or in another service.

> **Not included:** Recording of calls, and calls with more than two sides. Outside the hospital network a TURN server of the hospital may be needed.

## 2. Purpose

See a patient by video without another program.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Video Consultations | Live Consultation > Sessions | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Plan a Video Consultation | Live Consultation > Schedule | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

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
- The page of a session shows consent, waiting room and history. **Open the room** starts the video.
- Patients find their visits in the portal under **Video Visits**.

## 7. Step by step

### How do I hold an online consultation (telemedicine)?

1. Open **Live Consultation > Schedule**.
2. Choose the patient, the doctor, the date and time and the duration.
3. Leave the platform on **Built in** to use the video room of MedyxHMS. For another service choose it and enter the **Meeting link**.
4. Click **Plan consultation**. The patient sees the visit in the portal under **Video Visits** and agrees to it there.
5. At the time of the visit open the consultation and click **Open the room**. The patient waits until you click **Let the patient in**.
6. Click **Finish**, write the summary and click **Finish and save**.

The room opens only a short time before the visit. The call is not recorded.

### Why does my camera or microphone not work in the video room?

1. Allow the camera and the microphone when the browser asks. If you refused before, change it at the lock symbol next to the address.
2. Close other programs that use the camera.
3. Check that the address starts with https. Browsers block the camera on other addresses.
4. Click **Connect again** in the room.

If both people see the room but no picture arrives, the network needs a TURN server. An administrator sets it up under **Connections > Video consultations**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open** | Video Consultations | Opens the entry. |
| **All** | Video Consultations | Goes to the list. |
| **Plan a consultation** | Video Consultations | Opens the form for a new entry, or saves it when you are already on the form. |
| **Plan consultation** | Plan a Video Consultation | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Plan a Video Consultation | Leaves the page without saving. |
| **All consultations** | Video Consultation | Goes to the list. |
| **Cancel consultation** | Video Consultation | Stops the entry. A reason is usually required. |

## 9. Important form fields

**Plan a Video Consultation**

| Field | Required | Kind |
|---|---|---|
| Doctor | Yes | choose from a list |
| Date and time | Yes | date and time |
| Duration (minutes) | Yes | number |
| Find a patient | No | text |
| Platform | No | choose from a list |
| Meeting link | No | text |
| Meeting number | No | text |
| Meeting password | No | text |
| Notes for staff | No | text |

**Video Consultation**

| Field | Required | Kind |
|---|---|---|
| Reason for cancelling | Yes | text |

## 10. Example

1. The receptionist plans the session and leaves the platform on **Built in**.
2. The patient opens **Video Visits** in the portal, agrees and enters the waiting room at the time of the visit.
3. The doctor clicks **Open the room** and **Let the patient in**.
4. Afterwards the doctor clicks **Finish** and writes the summary. It is kept with the visit.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Video consultations](../screenshots/telemedicine-sessions.png)

*Video consultations. Page `/LiveConsultation?show=all`, signed in as Doctor.*

![Planning an online consultation](../screenshots/telemedicine-schedule.png)

*Planning an online consultation. Page `/LiveConsultation/Schedule`, signed in as Doctor.*

![A video consultation with consent and history](../screenshots/telemedicine-session.png)

*A video consultation with consent and history. Page `/LiveConsultation/Details/{id}`, signed in as Doctor.*

![Video visits in the patient portal](../screenshots/patient-portal-video-visits.png)

*Video visits in the patient portal. Page `/PatientPortal/VideoVisits`, signed in as patient.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| Meeting link must start with https:// | Copy the complete link from the video service. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Is a video service included?**

Yes, a video room for two sides. Another service can be used by pasting its link.

**Is the call recorded?**

No.

> **Safety:** Not for emergencies. If you use another service, it must be approved by your hospital for patient data.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
