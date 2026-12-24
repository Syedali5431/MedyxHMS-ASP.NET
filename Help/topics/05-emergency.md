# Emergency department

## How do I register an emergency patient?
> url: /Emergency/Register | keywords: emergency arrival, casualty, ambulance arrival, unknown patient, accident, ed registration
1. Open **Emergency > Register Arrival**.
2. Find the patient. If the patient is not registered yet, or cannot be identified, use the part for a new or unknown patient.
3. Choose how the patient arrived and enter **What is the problem?**
4. Click **Register arrival**.

The patient appears on the emergency board as waiting for triage. One patient can have one open emergency visit at a time.

## How do I triage an emergency patient?
> url: /Emergency/Details | open: /Emergency | keywords: triage, category, urgency, level, priority
1. Open **Emergency > Emergency Board** and click the patient.
2. Choose the triage category and enter the triage findings.
3. Click **Save**. Record the vital signs below and click **Save observations**.

The category is always chosen by the nurse or doctor. The system does not calculate it. The board then shows how long the patient may wait and marks patients who wait too long.

## How do I admit, discharge or transfer an emergency patient?
> url: /Emergency/Details | open: /Emergency | keywords: emergency discharge, ed admission, leave emergency, disposition, left before treatment, close emergency case, finish emergency case
A doctor does this on the emergency visit:
1. Open **Emergency > Emergency Board** and click the patient.
2. Choose **Admit to a ward** (with bed, diagnosis and plan for the ward), **Discharge home** (with diagnosis and instructions) or **Transfer to another facility** (with destination and handover).
3. If the patient left without being seen, use **Left before treatment** and describe what is known.

**Keep under observation** keeps the visit open and shows the patient as being observed.

## What does the emergency board show?
> url: /Emergency | keywords: live board, waiting, overdue, emergency list, board
Every open emergency visit of your hospital: category, waiting time, problem, doctor and status. The most urgent patients come first. Patients who wait longer than their category allows are marked. The board refreshes by itself.

## How do I change the triage scale?
> url: /Emergency/Categories | keywords: triage scale, triage categories, colours, waiting time, target time, levels, approve triage
1. An administrator or a doctor opens **Emergency > Triage Scale** and then **Propose a change**.
2. Enter the levels with name, colour and the time within which a patient must be seen, the source of the scale and the reason, and click **Save the draft**. Nothing changes yet.
3. A doctor who did not write the draft enters the approving authority and the date of the next review and clicks **Approve**, or rejects it with a reason.

The new scale is used from that moment. Patients triaged before keep their category and target time. Under **History** a doctor can use an earlier approved version again.

## Why does the emergency board say that the triage scale has not been approved?
> url: /Emergency/Categories | keywords: triage warning, not approved, review due, starting values
The scale delivered with MedyxHMS consists of starting values. The warning stays until a doctor of the hospital has approved a scale. It also appears when the date of the next review has passed. Triage keeps working in the meantime.
