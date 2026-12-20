# Billing and finance

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Bills, payments, receipts and the financial report.

## 2. Purpose

Charge every service once and know what is unpaid.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Billing Overview | Billing > Bills | SuperAdmin, Admin, Receptionist, Accountant |
| Create Bill | Billing > New Bill | SuperAdmin, Admin, Receptionist, Accountant |
| Financial Report | Finance | SuperAdmin, Admin, Accountant |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Payment provider settings: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Billing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Bills** lists all bills with amount, paid and pending. Filter by status.
- A bill shows items, payments and the print buttons.

## 7. Step by step

### How do I create an invoice?

1. Open **Billing > New Bill**.
2. Choose the patient and the bill date. Add the due date if there is one.
3. Click **Add Item** for each charge and enter description, quantity and price.
4. Click **Create Bill**.

Some bills are made by the system: an admission, an operation, issued blood and charged stock items create or add to a bill.

### How do I take a payment?

1. Open **Billing > Bills** and open the bill.
2. Click **Pay Bill**.
3. Enter the amount and the payment method and click **Pay Now**.

You can take part of the amount. The bill then shows what is still pending.

### How do I print a receipt or invoice?

Open **Billing > Bills** and open the bill. **Download Invoice** gives a PDF, **Thermal Receipt** prints on a receipt printer.

### Where can I see unpaid bills?

Open **Billing > Bills**, choose the status under **Filter Status** and click **Apply Filter**. **Export CSV** and **Export PDF** save the list.

### Where is the financial report?

Open **Finance** in the menu. Choose the period and click **Generate**. Use **PDF**, **Excel** or **Print** to keep it.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Create Bill** | Billing Overview | Opens the form for a new entry, or saves it when you are already on the form. |
| **Export CSV** | Billing Overview | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Export PDF** | Billing Overview | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Apply Filter** | Billing Overview | Shows only the rows that match your choice. Nothing is changed. |
| **Thermal receipt** | Billing Overview | Opens a version for the printer. |
| **Download Receipt PDF** | Billing Overview | Opens a version for the printer. |
| **Add Item** | Create Bill | Opens the form for a new entry, or saves it when you are already on the form. |
| **Download Invoice** | Bill Details | Opens a version for the printer. |
| **Pay Bill** | Bill Details | Saves this step with your name and the time. |
| **Pay Now** | Pay Bill | Saves this step with your name and the time. |
| **All reports** | Financial Report | Goes to the list. |
| **Generate** | Financial Report | Opens the form for a new entry, or saves it when you are already on the form. |
| **PDF** | Financial Report | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Excel** | Financial Report | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Print** | Financial Report | Opens a version for the printer. |

## 9. Important form fields

**Create Bill**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | choose from a list |
| Bill date | Yes | date |
| Due date | No | date |
| Appointment ID | No | number |
| Notes | No | text |

**Pay Bill**

| Field | Required | Kind |
|---|---|---|
| Amount | Yes | text |
| Payment method | Yes | choose from a list |
| Bill Number | No | text |
| Patient Name | No | text |
| Bill Amount | No | text |
| Pending Amount | No | text |
| Notes | No | text |

## 10. Example

1. The accountant opens **New Bill**, chooses the patient and adds the items.
2. The patient pays half in cash. The bill shows the pending amount.
3. The accountant prints the receipt. The next day the rest is paid by card and the bill is paid.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Bills](../screenshots/billing-list.png)

*Bills. Page `/Billing`, signed in as Accountant.*

![Creating a bill](../screenshots/billing-create.png)

*Creating a bill. Page `/Billing/Create`, signed in as Accountant.*

![A bill with items and payments](../screenshots/billing-details.png)

*A bill with items and payments. Page `/Billing/Details/{id}`, signed in as Accountant.*

![Financial report](../screenshots/financial-report.png)

*Financial report. Page `/Report/FinancialReport`, signed in as Accountant.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The amount is more than the balance" | Enter at most what is still open. |
| A bill cannot be changed | Paid bills are closed. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Why is there a bill I did not create?**

Admissions, operations, blood and charged supplies create bills or items automatically.

**Are card payments processed?**

Online payment needs a payment provider account, which an administrator configures. Without it payments are recorded by hand.

## 15. Related modules

- [Insurance claims (TPA)](module-insurance.md)
- [Inpatients, beds and discharge](module-inpatients.md)
- [Reports, messages and files](module-reports.md)
