# Early warning score

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

A score from the vital signs that shows early when a patient gets worse, with the steps that follow from it.

## 2. Purpose

Nobody overlooks a patient whose condition gets worse, and an alert is answered in time.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Early Warning | Nursing > Early Warning | SuperAdmin, Admin, Doctor, Nurse |
| Early Warning Scales | Nursing > Warning Scales | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Seeing the score: doctors, nurses and administrators.
- Answering an alert: doctors and nurses; a doctor where the scale asks for one.
- Entering a scale: doctors and administrators. Approving, rejecting, going back and ending: doctors; the author cannot approve.
- Choosing another scale or no score for one patient: doctors.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Nursing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Early Warning** lists all patients on the wards and in the emergency department, the most urgent first.
- The box **Early warning** on the page of a patient shows score, points, what to do, the next observations and the course.
- **Warning Scales** holds the scales with all versions. The page of a scale has **Try it**, which saves nothing.
- The chart shows the score beside each set of observations.

## 7. Step by step

### What does the early warning score show?

1. Open **Nursing > Early Warning**. Patients with an unanswered alert and with high scores are at the top.
2. Click the patient. The box **Early warning** shows the score, the points of each value, what to do and when to repeat the observations.
3. When an alert is shown, write what was done and click **Answer**. Some steps need the answer of a doctor.

The score is calculated when observations are saved. **At least** means that a value is missing: measure it, because the real score may be higher. If nobody answers in time, the care team gets a reminder, and from the second one also the managers. No score appears when the hospital has no approved scale. The score never replaces looking at the patient.

### How do I set up the early warning scale?

1. As a doctor or administrator open **Nursing > Warning Scales** and click **New scale**.
2. Enter the ages, the points for each value and the steps of the scale your hospital has adopted. Click **Save the draft**.
3. Check the draft under **Try it** with some values.
4. A second doctor opens the draft, enters the approving authority and the date of the next review and clicks **Approve**.

MedyxHMS brings no scale of its own. From then on new observations get a score. A doctor can go back to an earlier version or take a scale out of use, with a reason. For one patient a doctor can choose another scale, or none, in the box **Early warning** on the page of the patient.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Show** | Early Warning | Shows only the rows that match your choice. Nothing is changed. |
| **New scale** | Early Warning Scales | Opens the form for a new entry, or saves it when you are already on the form. |
| **All scales** | Early Warning Scale | Goes to the list. |
| **Approve** | Early Warning Scale | Records your decision with your name and the time. |
| **Reject** | Early Warning Scale | Stops the entry. A reason is usually required. |
| **Save the draft** | New Early Warning Scale | Saves this step with your name and the time. |

## 9. Important form fields

**Early Warning Scale**

| Field | Required | Kind |
|---|---|---|
| Approving authority | Yes | text |
| Next review | Yes | date |
| Reason for the rejection | Yes | text |
| Respirations | No | number |
| Oxygen % | No | number |
| Systolic BP | No | number |
| Pulse | No | number |
| Temperature | No | number |
| Consciousness | No | choose from a list |
| On oxygen | No | tick box |
| Note | No | text |

**New Early Warning Scale**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| From age (years) | Yes | number |
| Source (published scale or policy, with its edition) | Yes | text |
| Reason | Yes | text |
| Under age (years) | No | number |
| Only when a doctor chooses it for a patient | No | tick box |
| Respirations (/min) | No | text |
| Oxygen saturation (%) | No | text |
| Oxygen saturation while on oxygen (%) | No | text |
| Systolic BP (mmHg) | No | text |
| Pulse (/min) | No | text |
| Temperature (°C) | No | text |
| Points for being on oxygen | No | number |
| Alert | No | number |

The form has 19 more optional or less used fields.

## 10. Example

1. A nurse saves the observations of a patient. The pulse and the respirations are high.
2. The score is 5. The page says what to do, an alert is raised, and a task to repeat the observations appears.
3. The doctor sees the patient, writes what was done and clicks **Answer**.
4. The next observations give a lower score. The course shows it.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Early warning: the most urgent patients first](../screenshots/early-warning.png)

*Early warning: the most urgent patients first. Page `/EarlyWarning`, signed in as Doctor.*

![Score of a patient with its points, the alert and the course](../screenshots/early-warning-patient.png)

*Score of a patient with its points, the alert and the course. Page `/Nursing/Patient/{id}`, signed in as Nurse.*

![The scales of the hospital with their versions](../screenshots/early-warning-scales.png)

*The scales of the hospital with their versions. Page `/EarlyWarning/Scales`, signed in as Doctor.*

![A draft: try it, then a second doctor decides (invented values)](../screenshots/early-warning-scale.png)

*A draft: try it, then a second doctor decides (invented values). Page `/EarlyWarning/Scale/{id}?tried=true&Pulse=134&RespiratoryRate=28`, signed in as Doctor.*

![Entering a scale (invented values)](../screenshots/early-warning-new.png)

*Entering a scale (invented values). Page `/EarlyWarning/Propose?from=2`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "have no points" | There is a gap between two ranges of the scale. Every value needs points. |
| "A different doctor must approve" | The author of a draft cannot approve it. |
| "is in use for some of these ages" | Two scales cannot count for the same age. Change the ages, or end the other scale first. |
| "asks for a doctor's answer" | A doctor has to answer this alert. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which scale does the program use?**

The one your hospital enters and a second doctor approves. After the installation there is none, and no score is shown.

**Why does it say "at least"?**

A value the scale needs was not measured. It is never counted as normal.

**What happens to old scores when the scale changes?**

They stay as they were, with the points of that time.

**Does a low score close an earlier alert?**

No. Somebody has to answer it.

**What if the observations were entered for the wrong patient?**

Strike them out. Their score and alert end, and the alert before them counts again.

**Do observations entered later raise an alert?**

Not when newer ones exist or when they are more than a day old. They only complete the course.

> **Safety:** The score supports a decision and never replaces looking at the patient. The hospital is responsible for the scale and must check that it may use it. Reminders work only while the program runs.

## 15. Related modules

- [Nursing](module-nursing.md)
- [Emergency department](module-emergency.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Orders, results and clinical alerts](module-orders-results.md)
