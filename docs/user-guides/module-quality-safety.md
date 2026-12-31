# Quality, safety and infection control

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Incidents, corrective actions, infections, indicators, controlled documents, audits, training and equipment.

## 2. Purpose

Learn from what went wrong and show that the hospital follows its rules.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Quality Dashboard | Quality & Compliance > Quality Dashboard | SuperAdmin, Admin |
| Report Incident | Quality & Compliance > Report Incident | All staff |
| Incidents | Quality & Compliance > Incidents | All staff |
| Corrective & Preventive Actions | Quality & Compliance > Corrective Actions | All staff |
| Controlled Documents | Quality & Compliance > Controlled Documents | All staff |
| Internal Audits | Quality & Compliance > Internal Audits | SuperAdmin, Admin |
| Training Records | Quality & Compliance > Training Records | All staff |
| Equipment Register | Quality & Compliance > Equipment Register | All staff |
| Infection Control | Infection and Quality > Infection Control | SuperAdmin, Admin, Doctor, Nurse, Lab Technician, Pathologist |
| Quality Indicators | Infection and Quality > Quality Indicators | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reporting an incident: all staff.
- Investigating, audits and new documents: quality managers (Admin, SuperAdmin).

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Quality & Compliance**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Quality Dashboard** shows open incidents, overdue actions and expiring certificates.
- **Quality Indicators** shows rates with the counts behind them.

## 7. Step by step

### How do I report an incident?

1. Open **Quality & Compliance > Report Incident**.
2. Enter a short title, category, severity, when it happened and a description. Add the patient's record number if a patient was involved.
3. Click **Submit report**.

First make sure the patient is safe and inform the person in charge. The report comes after that.

### How do I investigate an incident and follow up actions?

1. Open **Quality & Compliance > Incidents** and open the incident.
2. Write down the findings and the root cause and click **Save investigation**.
3. Add each corrective or preventive action with a due date. **Corrective Actions** lists them all.
4. Close the incident when all actions are verified.

### How do I report an infection?

1. Open **Infection and Quality > Infection Control** and open **Report an infection**.
2. Find the patient and enter type, organism, date and where it was acquired. Tick **Isolation needed** if it applies.
3. Click **Report infection**. Close the case when it is over.

### How do I decide about an organism found by a culture?

Open **Infection and Quality > Infection Control**. **Cultures that need a decision** stands at the top. Click **Open a case**, join an open case of the patient, or write the reason and click **No case**.

### Where are the quality indicators?

Open **Infection and Quality > Quality Indicators** and choose the period. Every figure shows the counts it is made of. **Quality Dashboard** gives an overview of incidents and actions.

### How do I manage policies, audits, training and equipment?

Use the pages under **Quality & Compliance**: **Controlled Documents** for policies with versions, **Internal Audits** to plan audits and record findings, **Training Records** for courses and certificates with expiry, and **Equipment Register** for maintenance, calibration and faults.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Report Incident** | Quality Dashboard | Opens the form for a new entry, or saves it when you are already on the form. |
| **Submit report** | Report Incident | Saves this step with your name and the time. |
| **Cancel** | Report Incident | Leaves the page without saving. |
| **Filter** | Incidents | Shows only the rows that match your choice. Nothing is changed. |
| **Save investigation** | Incident details | Saves this step with your name and the time. |
| **Add action** | Incident details | Opens the form for a new entry, or saves it when you are already on the form. |
| **Close incident** | Incident details | Saves this step with your name and the time. |
| **Update** | Corrective & Preventive Actions | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **New Document** | Controlled Documents | Opens the form for a new entry, or saves it when you are already on the form. |
| **Search** | Controlled Documents | Shows only the rows that match your choice. Nothing is changed. |
| **Plan Audit** | Internal Audits | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add Training** | Training Records | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit** | Training Records | Opens the entry so that you can change it, or saves the change. |
| **Delete** | Training Records | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Add Equipment** | Equipment Register | Opens the form for a new entry, or saves it when you are already on the form. |
| **Report infection** | Infection Control | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save** | Infection Control | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Close** | Infection Control | Leaves the page without saving. |
| **Show** | Quality Indicators | Shows only the rows that match your choice. Nothing is changed. |

## 9. Important form fields

**Report Incident**

| Field | Required | Kind |
|---|---|---|
| What happened? (short title) | Yes | text |
| Category | Yes | choose from a list |
| Severity | Yes | choose from a list |
| Date and time it happened | Yes | date and time |
| Description | Yes | text |
| Location / department | No | text |
| Patient (record no., optional) | No | number |
| Immediate action taken | No | text |

**Infection Control**

| Field | Required | Kind |
|---|---|---|
| Detected on | Yes | date |
| Find a patient | No | text |
| Type | No | choose from a list |
| Organism, if known | No | text |
| Origin | No | choose from a list |
| Notes | No | text |
| Isolation needed | No | tick box |
| Organism | No | text |

## 10. Example

1. A nurse reports that a patient fell.
2. The quality manager investigates, writes the root cause and adds an action with a due date.
3. When the action is verified, the incident is closed.
4. The falls rate appears under **Quality Indicators**.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Quality dashboard](../screenshots/quality-dashboard.png)

*Quality dashboard. Page `/Quality`, signed in as Admin.*

![Reporting an incident](../screenshots/incident-report-form.png)

*Reporting an incident. Page `/Quality/ReportIncident`, signed in as Nurse.*

![Infection control; a culture that needs a decision stands at the top](../screenshots/infection-control.png)

*Infection control; a culture that needs a decision stands at the top. Page `/InfectionControl`, signed in as Nurse.*

![Quality indicators](../screenshots/quality-indicators.png)

*Quality indicators. Page `/InfectionControl/Indicators`, signed in as Admin.*

![Equipment register](../screenshots/equipment-register.png)

*Equipment register. Page `/Equipment`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "action(s) are not verified yet." | Verify every action first, then close the incident. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Who can report?**

All staff.

**Is the report part of the patient record?**

No, it is a quality record.

## 15. Related modules

- [Nursing](module-nursing.md)
- [Laboratory (pathology)](module-laboratory.md)
- [Reports, messages and files](module-reports.md)
