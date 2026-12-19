# Specialist services

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Cases in oncology, maternity, mental health, chronic disease, cardiology, dialysis, rehabilitation, physiotherapy and specialist outpatients.

## 2. Purpose

Follow a patient over months with the forms that fit the specialty.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Specialist Services | Specialist Services > Specialist Services | SuperAdmin, Admin, Doctor, Nurse |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Specialist Services**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The page of a service lists open cases, with overdue reviews marked.
- A case shows its forms, earlier entries, next review and charges.

## 7. Step by step

### How do I open a case in a specialist service?

1. Open **Specialist Services** and choose the service: oncology, maternity, mental health, chronic disease, cardiology, dialysis, rehabilitation, physiotherapy or specialist outpatients.
2. Open the form for a new case, find the patient, choose the doctor and enter the reason.
3. Click **Open case**.

The case has the forms of that service, the next review date and all earlier entries. Everything is also in the patient's chart. The forms only record care: they do not recommend treatment.

### How do I record a visit or session in a specialist case?

1. Open **Specialist Services**, choose the service and open the case.
2. Choose the form you need, fill it in and click **Save form**.
3. Enter the next review date and save it.

When the treatment is over, enter a summary and click **Close case**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open case** | Specialist Services: oncology | Opens the entry. |
| **All cases** | Oncology | Goes to the list. |

## 9. Important form fields

**Specialist Services: oncology**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Find a patient | No | text |
| Doctor | No | choose from a list |
| Next review | No | date |

**Specialist Services: maternity**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Find a patient | No | text |
| Doctor | No | choose from a list |
| Next review | No | date |

**Specialist Services: mental health**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Find a patient | No | text |
| Doctor | No | choose from a list |
| Next review | No | date |

**Specialist Services: chronic disease**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Find a patient | No | text |
| Doctor | No | choose from a list |
| Next review | No | date |

**Specialist Services: cardiology**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |
| Find a patient | No | text |
| Doctor | No | choose from a list |
| Next review | No | date |

## 10. Example

1. The cardiologist opens a case for a patient with heart failure.
2. At each visit the cardiologist fills in the cardiology form and sets the next review.
3. The physiotherapist works in their own case for the same patient. Both see all entries in the chart.
4. When treatment ends the case is closed with a summary.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Specialist services](../screenshots/specialist-services.png)

*Specialist services. Page `/Specialty`, signed in as Doctor.*

![Oncology cases](../screenshots/specialist-oncology.png)

*Oncology cases. Page `/Specialty?service=oncology`, signed in as Doctor.*

![Maternity cases](../screenshots/specialist-maternity.png)

*Maternity cases. Page `/Specialty?service=maternity`, signed in as Doctor.*

![A specialist case with its forms](../screenshots/specialist-case.png)

*A specialist case with its forms. Page `/Specialty/Case/{id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "This patient already has an active … case." | Continue that case. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the oncology form calculate doses?**

No. It records what the team decided.

> **Safety:** The forms record care. They contain no treatment protocols, dose calculation or scoring. Have them reviewed by each department before use.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Orders, results and clinical alerts](module-orders-results.md)
- [Telemedicine (live consultation)](module-telemedicine.md)
