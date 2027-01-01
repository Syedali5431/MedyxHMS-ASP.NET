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
| Online Payments | Billing > Online Payments | SuperAdmin, Admin, Accountant |
| Charges for Tests | Billing > Charges for Tests | SuperAdmin, Admin, Accountant |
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

- **Bills** lists all bills with amount, paid and pending. Filter by status. **Previous** and **Next** at the bottom turn the pages.
- **Charges for Tests** shows every ordered test with its bill, and the tests that need a decision.
- **Online Payments** shows what patients paid in the portal and what needs a look.
- A bill shows items, payments and the print buttons.

## 7. Step by step

### How do I create an invoice?

1. Open **Billing > New Bill**.
2. Choose the patient and the bill date. Add the due date if there is one.
3. Click **Add Item** for each charge and enter description, quantity and price.
4. Click **Create Bill**.

Some bills are made by the system: an admission, an operation, a laboratory test, an imaging examination, issued blood and charged stock items create or add to a bill.

### How do I take a payment?

1. Open **Billing > Bills** and open the bill.
2. Click **Pay Bill**.
3. Enter the amount and the payment method and click **Pay Now**.

You can take part of the amount. The bill then shows what is still pending.

### How do I print a receipt or invoice?

Open **Billing > Bills** and open the bill. **Download Invoice** gives a PDF, **Thermal Receipt** prints on a receipt printer.

### How do laboratory tests and imaging get on the bill?

An ordered test goes on the patient's bill by itself, at the price of the list on that day. Tests of one day share a bill until money is paid on it. If the test is cancelled, it comes off. Do not add it under **New Bill** as well.

**Billing > Charges for Tests** shows every test with its bill. **Needs a decision** lists tests that had no price: enter it and click **Put on the bill**, or give a reason and click **Do not charge**. To take a test off an unpaid bill, open **Do not charge** in its line.

An administrator can switch this off there. Then tests are added by hand.

### What if a paid test is cancelled?

The bill stays as it is, and the office gets a message.
1. Give the money back to the patient. MedyxHMS does not move money.
2. Open **Billing > Charges for Tests**. Under **Needs a decision** choose how you gave it back and write the reason.
3. Click **I have given the money back**. The refund is recorded and the test comes off the bill.

Was it paid online? Record the refund under **Billing > Online Payments** first. Step 3 then only takes the test off the bill.

### Where can I see unpaid bills?

Open **Billing > Bills**, choose the status under **Filter Status** and click **Apply Filter**. **Export CSV** and **Export PDF** save the list.

### Where is the financial report?

Open **Finance** in the menu. Choose the period and click **Generate**. Use **PDF**, **Excel** or **Print** to keep it.

### How does a patient pay online at the desk?

1. Open the bill under **Billing > Bills** and click **Pay online**.
2. The payment is made on the page of the payment provider. MedyxHMS never asks for card details.
3. The bill changes only after the provider has confirmed the payment.

**Billing > Online Payments** shows every attempt. Use **Ask the provider** when a payment is still waiting. If money arrived that does not fit the bill, it is listed there for a decision: **Put on the bill**, or **I have refunded it at the provider**.

### How do I record a refund of an online payment?

1. Make the refund at the payment provider first. MedyxHMS does not move money.
2. Open **Billing > Online Payments**, find the payment and open **Record a refund**.
3. Enter amount, number of the refund at the provider and reason, and click **Record refund**.

### How do I compare online payments with the provider's statement?

Open **Billing > Online Payments**. Under **Compare with the statement of the provider** choose the provider and the dates, choose the CSV file and click **Compare**. The list shows payments that match, that are missing here and that are missing in the statement.

### How do bills and payments get into the ledger?

Click **Post bills and payments** in the ledger. Bills, payments, pharmacy bills, supplier bills and salaries that are new are posted. If one was changed or cancelled, only the difference is posted. Pressing the button twice posts nothing twice.

The page shows income and expenses, the balance sheet, all accounts, and whether the books agree with the bills. **Excel** saves the accounts and postings of the chosen days.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Create Bill** | Billing Overview | Opens the form for a new entry, or saves it when you are already on the form. |
| **Export CSV** | Billing Overview | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Export PDF** | Billing Overview | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Apply Filter** | Billing Overview | Shows only the rows that match your choice. Nothing is changed. |
| **View** | Billing Overview | Opens the entry. |
| **Thermal receipt** | Billing Overview | Opens a version for the printer. |
| **Download Receipt PDF** | Billing Overview | Opens a version for the printer. |
| **Pay** | Billing Overview | Saves this step with your name and the time. |
| **Add Item** | Create Bill | Opens the form for a new entry, or saves it when you are already on the form. |
| **Download Invoice** | Bill Details | Opens a version for the printer. |
| **Pay online** | Bill Details | Saves this step with your name and the time. |
| **Pay Bill** | Bill Details | Saves this step with your name and the time. |
| **Pay Now** | Pay Bill | Saves this step with your name and the time. |
| **Show** | Online Payments | Shows only the rows that match your choice. Nothing is changed. |
| **All reports** | Financial Report | Goes to the list. |
| **Generate** | Financial Report | Opens the form for a new entry, or saves it when you are already on the form. |
| **PDF** | Financial Report | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Excel** | Financial Report | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Print** | Financial Report | Opens a version for the printer. |

## 9. Important form fields

**Create Bill**

| Field | Required | Kind |
|---|---|---|
| Bill date | Yes | date |
| Patient | No | text |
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

**Online Payments**

| Field | Required | Kind |
|---|---|---|
| Amount | Yes | number |
| Refund number at the provider | Yes | text |
| Reason for the refund | Yes | text |
| CSV file | Yes | file |
| From | No | date |
| To | No | date |
| Provider | No | choose from a list |

**Charges for Tests**

| Field | Required | Kind |
|---|---|---|
| Price | Yes | number |
| Reason | Yes | text |
| From | No | date |
| To | No | date |
| How the money was given back | No | choose from a list |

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

![Taking a payment](../screenshots/billing-pay.png)

*Taking a payment. Page `/Billing/Pay/{id}`, signed in as Accountant.*

![Ordered tests and their bills](../screenshots/test-charges.png)

*Ordered tests and their bills. Page `/Billing/TestCharges`, signed in as Accountant.*

![Payments of patients in the portal](../screenshots/online-payments.png)

*Payments of patients in the portal. Page `/Billing/OnlinePayments`, signed in as Accountant.*

![Financial report](../screenshots/financial-report.png)

*Financial report. Page `/Report/FinancialReport`, signed in as Accountant.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Only … is owed on this bill." | The amount is higher than what is still open. Enter at most that. |
| "This bill is already paid." | Somebody else took the payment. Open the bill to see it. |
| A bill cannot be changed | Paid bills are closed. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Why is there a bill I did not create?**

Admissions, operations, laboratory tests, imaging, blood and charged supplies create bills or items automatically.

**Are card payments processed?**

Online payment needs a payment provider account, which an administrator configures. Without it payments are recorded by hand. Card numbers are entered at the provider and never stored here.

## 15. Related modules

- [Insurance claims (TPA)](module-insurance.md)
- [Inpatients, beds and discharge](module-inpatients.md)
- [Reports, messages and files](module-reports.md)
