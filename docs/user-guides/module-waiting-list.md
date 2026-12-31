# Waiting list and SMS

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

A list of patients who wait for an appointment, free times that are offered to the next one, and SMS to patients who agreed.

## 2. Purpose

A cancelled time does not stay empty, the most urgent patient is asked first, and fewer patients forget their appointment.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Waiting List | Appointments > Waiting List | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Free Times | Appointments > Free Times | SuperAdmin, Admin, Doctor, Receptionist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reading the list: users who may view appointments, among them doctors and nurses.
- Adding a patient: users who may add appointments.
- Offering times, answers, changes and the SMS choice: users who may edit appointments, for example reception.
- SMS settings: administrators.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Appointments**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Waiting List** shows the place, the urgency, the latest day and the days waited.
- **Free Times** lists times of cancelled appointments and the offers that wait for an answer.
- The page of an offer shows the patients in their order. **Next** marks the first who can come.
- An **entry** holds the open offer, the SMS choice and the history.
- Patients see their entries and offers in the portal under **Appointments**.

## 7. Step by step

### How do I put a patient on the waiting list?

1. Open **Appointments > Waiting List** and click **Add a patient**. On the page of a patient the button is **Add to the waiting list**.
2. Choose the patient, the department and, if the patient wants one doctor only, the doctor.
3. Enter the reason and the urgency that the doctor has given: **Urgent**, **Soon** or **Routine**. Enter the **Latest day** if the doctor named one.
4. Write down when the patient can come, and tick **Can come at short notice** if that is so.
5. Click **Add to the list**.

The order is: urgency, then patients whose latest day has passed, then the longest wait. The program does not judge how urgent somebody is. A change of the urgency or the latest day needs a reason.

### How do I offer a free time to the next patient on the waiting list?

1. Open **Appointments > Free Times**. Times of cancelled appointments are listed there. For another time choose the doctor, the date and the time and click **Who is next?**. A cancelled appointment has the button **Offer This Time to the Waiting List**.
2. The patient marked **Next** fits best. Check **Answer until** and click **Offer the time**. For another patient you must write why.
3. The message says whether the patient was told by SMS or whether you must call.
4. When the patient answers on the phone, open the entry and click **Accepts: book it** or **Declines**. Patients with a portal account can answer there.

The time is kept until the answer is due, and nobody else can book it. Without an answer it is free again and reception gets a notice. A patient who declines keeps the place on the list. A time in less than two days is offered first to patients who can come at short notice.

### How does a patient get SMS reminders about appointments?

1. Ask the patient. Other people who see the phone can read the message.
2. Open the patient and click **Patient agrees** or **Patient does not want it** at **SMS about appointments**. The choice is also on the entry of the waiting list, and patients can set it in the portal.

A patient who agreed gets one SMS on the day before the appointment, between 8:00 and 20:00, and one when a free time is offered. The text names the hospital, the date and the time, not the doctor or the reason. Without an answer from the patient no SMS is sent. Answers to an SMS are not read.

An administrator must have switched the messages on. The entry of the waiting list says why a patient gets no SMS.

### How do I switch on SMS reminders for appointments?

1. You need an account with one of the two SMS providers. Enter it on **Notification Settings**, switch on SMS and live sending and send a test SMS.
2. At **SMS About Appointments** switch on **Send SMS about appointments to patients who agreed**.
3. Enter the **Country code**, for example +61. Without it numbers that begin with 0 cannot be used.
4. Check both texts. Leave the doctor, the department and the reason out of them.
5. Click **Save Settings**.

Each SMS costs money at your provider. A failed SMS is tried three times. The delivery log shows every attempt.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Show** | Waiting List | Shows only the rows that match your choice. Nothing is changed. |
| **Add a patient** | Waiting List | Opens the form for a new entry, or saves it when you are already on the form. |
| **Open** | Waiting List | Opens the entry. |
| **Change** | Waiting List Entry | Opens the entry so that you can change it, or saves the change. |
| **Accepts: book it** | Waiting List Entry | Records your decision with your name and the time. |
| **Take off the list** | Waiting List Entry | Goes to the list. |
| **Add to the list** | Add to the Waiting List | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back** | Add to the Waiting List | Leaves the page without saving. |
| **Save** | Change a Waiting List Entry | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |

## 9. Important form fields

**Waiting List Entry**

| Field | Required | Kind |
|---|---|---|
| Take off the list, because | Yes | text |
| Put back on the list, because | Yes | text |
| Note (optional) | No | text |

**Add to the Waiting List**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Department | Yes | choose from a list |
| Reason for the appointment | Yes | text |
| Doctor | No | choose from a list |
| Urgency | No | choose from a list |
| Latest day (optional) | No | date |
| Can come at short notice | No | tick box |
| When can the patient come? (optional) | No | text |

**Change a Waiting List Entry**

| Field | Required | Kind |
|---|---|---|
| Department | Yes | choose from a list |
| Reason for the appointment | Yes | text |
| Doctor | No | choose from a list |
| Urgency | No | choose from a list |
| Latest day (optional) | No | date |
| Can come at short notice | No | tick box |
| When can the patient come? (optional) | No | text |
| Reason for the change (needed for the urgency and the latest day) | No | text |

**Free Times**

| Field | Required | Kind |
|---|---|---|
| Doctor | Yes | choose from a list |
| Date and time | Yes | date and time |

**Offer a Free Time**

| Field | Required | Kind |
|---|---|---|
| Answer until | Yes | date and time |
| Why not the next patient? | Yes | text |

## 10. Example

1. A patient cancels an appointment for next week.
2. The receptionist opens Free Times and clicks Offer. The urgent patient, who has waited four days, is marked as next.
3. The time is kept until the next day. The patient gets an SMS, opens the portal and takes the time.
4. The appointment is booked and the entry leaves the list.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Patients who wait for an appointment](../screenshots/waiting-list.png)

*Patients who wait for an appointment. Page `/WaitingList`, signed in as Receptionist.*

![Adding a patient to the waiting list](../screenshots/waiting-list-add.png)

*Adding a patient to the waiting list. Page `/WaitingList/Create`, signed in as Receptionist.*

![Free times and open offers](../screenshots/free-times.png)

*Free times and open offers. Page `/WaitingList/Free`, signed in as Receptionist.*

![Who is next for this time?](../screenshots/waiting-list-offer.png)

*Who is next for this time?. Page `/WaitingList/Offer?doctorId={id}&startsAt={id}T16:40`, signed in as Receptionist.*

![An entry with SMS choice and history](../screenshots/waiting-list-entry.png)

*An entry with SMS choice and history. Page `/WaitingList/Details/{id}`, signed in as Receptionist.*

![SMS about appointments in the notification settings](../screenshots/sms-settings.png)

*SMS about appointments in the notification settings. Page `/Cms/NotificationSettings`, signed in as Admin.*

![A free time offered in the portal](../screenshots/portal-offer.png)

*A free time offered in the portal. Page `/PatientPortal/Appointments`, signed in as patient.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "… is before this patient" | Another patient is first in the order. Offer the time to that patient, or write down why not. |
| "This time is offered to a patient of the waiting list at the moment" | The time is kept for somebody. Wait for the answer, or withdraw the offer. |
| "This offer has ended" | The answer came too late. Offer another time. |
| "The phone number cannot be used for SMS" | Enter the number with its country code, or ask an administrator to set the country code of the hospital. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Are the three urgencies an official classification?**

No. They are plain words. The doctor decides, and your hospital writes down what they mean.

**Does a patient who declines lose the place?**

No. The place and the days waited stay.

**Who gets an SMS?**

Only a patient whose agreement is recorded, and only if an administrator has switched the messages on.

**Can a patient stop the SMS by answering STOP?**

The program does not read answers. The patient switches it off in the portal or tells the reception. Some providers block a number themselves.

**Is a moved appointment reminded again?**

Yes, on the day before the new date.

> **Safety:** A place on the list is no treatment. Whoever adds a patient makes sure that the patient knows what to do when the complaint gets worse. An SMS can fail or be read by others.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Patient portal](module-patient-portal.md)
