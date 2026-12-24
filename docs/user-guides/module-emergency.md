# Emergency department

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Arrival, triage, live board, treatment, observation, and the way out: home, ward or another hospital.

## 2. Purpose

See the most urgent patients first and lose nobody in the waiting room.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Emergency Department | Emergency > Emergency Board | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Register Emergency Arrival | Emergency > Register Arrival | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Emergency Visits Report | Emergency > Visits and Report | SuperAdmin, Admin, Doctor, Nurse |
| Triage Scale | Emergency > Triage Scale | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Admission, discharge and transfer out of the emergency department: doctors.
- Writing a triage scale: doctors and administrators. Approving it: a second doctor.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Emergency**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The **Emergency Board** lists all open visits, most urgent first. Patients who wait longer than their category allows are marked.
- A visit shows the steps in order: triage, treatment, observations, decision.

## 7. Step by step

### How do I register an emergency patient?

1. Open **Emergency > Register Arrival**.
2. Find the patient. If the patient is not registered yet, or cannot be identified, use the part for a new or unknown patient.
3. Choose how the patient arrived and enter **What is the problem?**
4. Click **Register arrival**.

The patient appears on the emergency board as waiting for triage. One patient can have one open emergency visit at a time.

### How do I triage an emergency patient?

1. Open **Emergency > Emergency Board** and click the patient.
2. Choose the triage category and enter the triage findings.
3. Click **Save**. Record the vital signs below and click **Save observations**.

The category is always chosen by the nurse or doctor. The system does not calculate it. The board then shows how long the patient may wait and marks patients who wait too long.

### How do I admit, discharge or transfer an emergency patient?

A doctor does this on the emergency visit:
1. Open **Emergency > Emergency Board** and click the patient.
2. Choose **Admit to a ward** (with bed, diagnosis and plan for the ward), **Discharge home** (with diagnosis and instructions) or **Transfer to another facility** (with destination and handover).
3. If the patient left without being seen, use **Left before treatment** and describe what is known.

**Keep under observation** keeps the visit open and shows the patient as being observed.

### What does the emergency board show?

Every open emergency visit of your hospital: category, waiting time, problem, doctor and status. The most urgent patients come first. Patients who wait longer than their category allows are marked. The board refreshes by itself.

### How do I change the triage scale?

1. An administrator or a doctor opens **Emergency > Triage Scale** and then **Propose a change**.
2. Enter the levels with name, colour and the time within which a patient must be seen, the source of the scale and the reason, and click **Save the draft**. Nothing changes yet.
3. A doctor who did not write the draft enters the approving authority and the date of the next review and clicks **Approve**, or rejects it with a reason.

The new scale is used from that moment. Patients triaged before keep their category and target time. Under **History** a doctor can use an earlier approved version again.

### Why does the emergency board say that the triage scale has not been approved?

The scale delivered with MedyxHMS consists of starting values. The warning stays until a doctor of the hospital has approved a scale. It also appears when the date of the next review has passed. Triage keeps working in the meantime.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Register arrival** | Emergency Department | Opens the form for a new entry, or saves it when you are already on the form. |
| **Cancel** | Register Emergency Arrival | Leaves the page without saving. |
| **Back to the board** | Emergency Visit | Goes to the list. |
| **Strike out** | Emergency Visit | It marks a wrong entry as entered in error. The entry stays visible, crossed out, with your reason. Clinical entries are never deleted. |
| **Save note** | Emergency Visit | Saves this step with your name and the time. |
| **Show** | Emergency Visits Report | Shows only the rows that match your choice. Nothing is changed. |
| **Print** | Emergency Visits Report | Opens a version for the printer. |
| **Save the draft** | Triage Scale | Saves this step with your name and the time. |

## 9. Important form fields

**Register Emergency Arrival**

| Field | Required | Kind |
|---|---|---|
| What is the problem? | Yes | text |
| Find a patient | No | text |
| Arrived by | No | choose from a list |
| Accompanied by | No | text |

**Emergency Visit**

| Field | Required | Kind |
|---|---|---|
| Reason for striking out | Yes | text |
| Title | Yes | text |
| Note | Yes | text |
| Note type | No | choose from a list |

**Triage Scale**

| Field | Required | Kind |
|---|---|---|
| Level, line 1 | Yes | number |
| See within minutes, line 1 | Yes | number |
| Level, line 2 | Yes | number |
| See within minutes, line 2 | Yes | number |
| Level, line 3 | Yes | number |
| See within minutes, line 3 | Yes | number |
| Level, line 4 | Yes | number |
| See within minutes, line 4 | Yes | number |
| Level, line 5 | Yes | number |
| See within minutes, line 5 | Yes | number |
| Level, line 6 | Yes | number |
| See within minutes, line 6 | Yes | number |
| Level, line 7 | Yes | number |
| See within minutes, line 7 | Yes | number |

The form has 33 more optional or less used fields.

## 10. Example

1. An ambulance brings an unconscious patient without papers. The nurse uses the part for an unknown patient and clicks **Register arrival**.
2. The nurse chooses the triage category and saves the vital signs.
3. The doctor starts the treatment and orders tests.
4. The doctor clicks **Admit**, chooses ward and bed. The patient appears in the ward list with the same history.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Live emergency board](../screenshots/emergency-board.png)

*Live emergency board. Page `/Emergency`, signed in as Nurse.*

![Registering an arrival](../screenshots/emergency-registration.png)

*Registering an arrival. Page `/Emergency/Register`, signed in as Receptionist.*

![An emergency visit with triage, treatment and decision](../screenshots/emergency-visit.png)

*An emergency visit with triage, treatment and decision. Page `/Emergency/Details/{id}`, signed in as Doctor.*

![Emergency visits and waiting times](../screenshots/emergency-report.png)

*Emergency visits and waiting times. Page `/Emergency/Report`, signed in as Admin.*

![The triage scale with its versions and approval](../screenshots/triage-scale.png)

*The triage scale with its versions and approval. Page `/Emergency/Categories`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "This patient already has an open emergency visit" | Open it from the board. |
| Only a doctor can do this | Admission, discharge and transfer are decided by a doctor. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the system calculate the triage category?**

No. The nurse or doctor chooses it.

**Can we use our own triage scale?**

Yes. Under **Triage Scale** a doctor writes it with its source, and another doctor approves it. Earlier patients keep their category.

**What if the patient is identified later?**

Change the name and details on the patient record.

> **Safety:** Treat first, type later. The categories and waiting times are examples until your hospital has confirmed them against its own triage policy.

## 15. Related modules

- [Inpatients, beds and discharge](module-inpatients.md)
- [Orders, results and clinical alerts](module-orders-results.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
