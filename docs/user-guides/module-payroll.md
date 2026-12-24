# Payroll

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Monthly salary records, allowances, deductions and payment.

> **Not included:** Tax rules and bank transfers.

## 2. Purpose

Record what each person is paid and when.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Payroll | Human Resource > Payroll | SuperAdmin, Admin, Accountant |
| Generate Payroll | Human Resource > Generate Payroll | SuperAdmin, Admin |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Generating payroll and marking it paid: Admin or SuperAdmin. Accountants can look. Everybody else sees only the own salary.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Human Resource**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The list shows month, salary, allowances, deductions, net amount and status.

## 7. Step by step

### How do I generate payroll?

1. Open **Human Resource > Generate Payroll**.
2. Choose the staff member and the month and enter allowances and deductions.
3. Click **Generate Payroll**.
4. When the salary is paid, click **Mark Paid** in the payroll list.

### How do I generate a payroll report?

1. Open **Reports > Reports Workspace**.
2. Choose **Payroll Month Report** or **Payroll Report**.
3. Choose the period and generate the report. Save it as PDF or Excel, or print it.

The list of payroll records itself is under **Human Resource > Payroll**. Administrators and accountants see all salaries, other staff only their own.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Generate Payroll** | Payroll | Opens the form for a new entry, or saves it when you are already on the form. |
| **Apply** | Payroll | Shows only the rows that match your choice. Nothing is changed. |
| **Reset** | Payroll | Removes the filters and shows everything again. |
| **Mark Paid** | Payroll | Saves this step with your name and the time. |
| **Back** | Generate Payroll | Leaves the page without saving. |

## 9. Important form fields

**Generate Payroll**

| Field | Required | Kind |
|---|---|---|
| Staff | Yes | choose from a list |
| Payroll Month | Yes | month |
| Allowances | Yes | number |
| Deductions | Yes | number |
| Notes | No | text |

## 10. Example

1. At the end of the month the administrator opens **Generate Payroll**, chooses the person and month and enters allowances and deductions.
2. After the bank transfer the administrator clicks **Mark Paid**.
3. The administrator saves the **Payroll Month Report** as PDF.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Payroll records](../screenshots/payroll.png)

*Payroll records. Page `/Payroll`, signed in as Admin.*

![Generating payroll](../screenshots/payroll-generate.png)

*Generating payroll. Page `/Payroll/Generate`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Payroll already exists for this staff and month." | Open the existing record. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does the system calculate tax?**

No. Enter deductions as your accountant tells you.

**Does it transfer money?**

No. It records the payment.

## 15. Related modules

- [Staff, roster, attendance and leave](module-staff-roster.md)
- [Reports, messages and files](module-reports.md)
