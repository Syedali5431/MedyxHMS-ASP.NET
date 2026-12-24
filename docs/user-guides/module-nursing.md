# Nursing

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Ward list, nurse assignment, tasks, observations, fluid balance, care plans, assessments and handover.

## 2. Purpose

Everything a nurse needs for the assigned patients on one page per patient.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Ward Nursing | Nursing > Ward Nursing | SuperAdmin, Admin, Doctor, Nurse |
| My Shifts | Staff Roster > My Shifts | All staff |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Validating alert limits for observations: doctors.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Nursing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Ward Nursing** lists the patients of a ward with overdue tasks and doses.
- The page of a patient has tabs: Tasks, Observations, Fluid balance, Care plans, Assessments and wound care, Notes, Handover.

## 7. Step by step

### How do I assign a nurse to a patient?

1. Open **Nursing > Ward Nursing** and choose the ward.
2. Open **Assign**, tick the patients and choose the nurse, the date and the shift.
3. Click **Assign**.

The nurse then finds these patients in the ward list. To plan who works when, use **Staff Roster** instead.

### How do I record vital signs?

1. Open **Nursing > Ward Nursing** and click the patient.
2. Open the **Observations** tab, enter the time and the values you measured.
3. Click **Save observations**.

Impossible values are refused. A wrong entry is not deleted: click **Strike out** and give the reason. Doctors can also record vital signs on the patient chart.

### How do I add and finish nursing tasks?

1. Open the patient under **Nursing > Ward Nursing** and choose the **Tasks** tab.
2. Enter the task, when it is due and the priority, and click **Add**.
3. When it is done, mark it as done there. Overdue tasks are marked, and the nurse gets a notification.

### How do I record fluid balance?

Open the patient under **Nursing > Ward Nursing** and choose the **Fluid balance** tab. Enter intake or output, the type and the volume in ml and add it. The page shows the total of intake, output and balance.

### How do I write a care plan?

Open the patient under **Nursing > Ward Nursing** and choose the **Care plans** tab. Open **New care plan**, enter the problem, the goal, what will be done and the review date, and click **Add plan**. Review the plan there and close it when the goal is reached.

### How do I hand over my patients at the end of the shift?

1. Open the patient under **Nursing > Ward Nursing** and choose the **Handover** tab.
2. Open **Write a handover**, fill it in and save it.
3. The nurse of the next shift opens it and accepts it. You cannot accept your own handover.

### How do I record a wound or another assessment?

Open the patient under **Nursing > Ward Nursing**, choose the **Assessments and wound care** tab and open the form you need. Fill it in and click **Save form**. Earlier forms stay listed there.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Show** | Ward Nursing | Shows only the rows that match your choice. Nothing is changed. |
| **Assign** | Ward Nursing | Saves this step with your name and the time. |
| **Ward list** | Nursing | Goes to the list. |
| **New order** | Nursing | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add** | Nursing | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save observations** | Nursing | Saves this step with your name and the time. |
| **Add plan** | Nursing | Opens the form for a new entry, or saves it when you are already on the form. |
| **Complete form** | Nursing | Saves this step with your name and the time. |
| **Save note** | Nursing | Saves this step with your name and the time. |
| **Save handover** | Nursing | Saves this step with your name and the time. |

## 9. Important form fields

**Ward Nursing**

| Field | Required | Kind |
|---|---|---|
| Nurse | Yes | choose from a list |
| Date | Yes | date |
| Ward | No | choose from a list |
| Patients | No | choose from a list |
| Shift | No | choose from a list |

**Nursing**

| Field | Required | Kind |
|---|---|---|
| Task | Yes | text |
| Due | Yes | date and time |
| Time taken | Yes | date and time |
| Type | Yes | text |
| Volume in ml | Yes | number |
| Time | Yes | date and time |
| Problem | Yes | text |
| Goal | Yes | text |
| What will be done | Yes | text |
| Title | Yes | text |
| Note | Yes | text |
| Situation: what is happening now | Yes | text |
| Background: why the patient is here | Yes | text |
| Assessment: how the patient is doing | Yes | text |

The form has 19 more optional or less used fields.

## 10. Example

1. At the start of the shift the nurse opens **Ward Nursing** and shows only the assigned patients.
2. The nurse accepts the handover of the night shift.
3. The nurse records observations and fluid balance and finishes the tasks that are due.
4. Before leaving, the nurse writes the handover for the next shift.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Ward nursing: patients with tasks and doses](../screenshots/nursing-dashboard.png)

*Ward nursing: patients with tasks and doses. Page `/Nursing`, signed in as Nurse.*

![Nursing page of one patient](../screenshots/nursing-patient.png)

*Nursing page of one patient. Page `/Nursing/Patient/{id}`, signed in as Nurse.*

![App: finding a patient](../screenshots/mobile-staff-search.png)

*App: finding a patient. Page `Mobile app`, signed in as Nurse.*

![App: short view of a patient](../screenshots/mobile-staff-patient.png)

*App: short view of a patient. Page `Mobile app`, signed in as Nurse.*

![App: finishing a nursing task](../screenshots/mobile-staff-task.png)

*App: finishing a nursing task. Page `Mobile app`, signed in as Nurse.*

![App: writing to a colleague](../screenshots/mobile-staff-message.png)

*App: writing to a colleague. Page `Mobile app`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| The value is not possible | Measured values outside the possible range are refused. Check the unit. |
| "The person taking over must accept the handover." | The nurse of the next shift accepts it. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**I made a typing mistake in an observation.**

Click **Strike out**, give the reason and enter the right value.

> **Safety:** Limits that raise alerts apply only after a doctor has validated them under **Alert Rules**. Without them the system does not judge vital signs.

## 15. Related modules

- [Medication administration (eMAR)](module-medication-chart.md)
- [Patient chart (electronic health record)](module-patient-chart.md)
- [Inpatients, beds and discharge](module-inpatients.md)
- [Staff, roster, attendance and leave](module-staff-roster.md)
