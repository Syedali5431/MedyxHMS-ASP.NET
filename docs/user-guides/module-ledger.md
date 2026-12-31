# Ledger

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

The books of each hospital with accounts, postings in debit and credit, statements and the balance.

## 2. Purpose

Bills, payments, purchases and salaries come together in one place, without typing them twice.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Ledger | Billing > Ledger | SuperAdmin, Admin, Accountant |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Accountants and administrators.
- Opening closed days again: administrators only.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Billing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Balance**: income and expenses, balance sheet, comparison with the bills, all accounts.
- **Postings**: every posting with its number and where it comes from.
- **Accounts**: number, name and kind. Those marked program are used by the program.
- **New posting**: for everything that no bill covers.

## 7. Step by step

### How do I open the ledger of the hospital?

1. Choose one hospital at the top of the page. Every hospital has its own books.
2. Open **Billing > Ledger**, enter the first day and click **Open the books**. The first day cannot be changed later.
3. Click **Post bills and payments**.
4. Enter the money in cash and at the bank with **New posting**: debit the cash or bank account, credit **Opening balances**.

### How do bills and payments get into the ledger?

Click **Post bills and payments** in the ledger. Bills, payments, pharmacy bills, supplier bills and salaries that are new are posted. If one was changed or cancelled, only the difference is posted. Pressing the button twice posts nothing twice.

The page shows income and expenses, the balance sheet, all accounts, and whether the books agree with the bills. **Excel** saves the accounts and postings of the chosen days.

### How do I make a posting by hand?

1. Open **Billing > Ledger** and click **New posting**.
2. Enter the day and the text. Choose the accounts and enter each amount in debit or credit.
3. Click **Post**. Debit and credit must have the same sum.

A posting cannot be changed. Open it under **Postings**, enter a reason and click **Reverse**. Postings of bills and payments are corrected at the bill or payment itself.

### How do I close a month in the ledger?

1. Click **Post bills and payments** first.
2. Under **Closed days** enter the last day of the month and click **Close until this day**.

Nothing more is posted on closed days. If an older bill changes, the difference comes on the first open day. Only an administrator can open closed days again, with a reason.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open the books** | Ledger | Opens the entry. |
| **Show** | Ledger | Shows only the rows that match your choice. Nothing is changed. |
| **Excel** | Ledger | They save the list or report you see as a file on your computer. CSV opens in Excel. The file may contain patient data, so keep it safe. |
| **Close until this day** | Ledger | Saves this step with your name and the time. |
| **Open the days after it** | Ledger | Opens the entry. |
| **New posting** | Ledger | Opens the form for a new entry, or saves it when you are already on the form. |
| **Change** | Ledger Accounts | Opens the entry so that you can change it, or saves the change. |
| **Save** | Ledger Accounts | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Add** | Ledger Accounts | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**Ledger**

| Field | Required | Kind |
|---|---|---|
| First day | Yes | date |
| From | No | date |
| Until | No | date |

**Posting**

| Field | Required | Kind |
|---|---|---|
| Reason | Yes | text |

**New Posting**

| Field | Required | Kind |
|---|---|---|
| Day | Yes | date |
| Text | Yes | text |
| Account | Yes | choose from a list |
| Debit | No | number |
| Credit | No | number |

**Ledger Accounts**

| Field | Required | Kind |
|---|---|---|
| Number | Yes | text |
| Name | Yes | text |
| Kind | No | choose from a list |
| in use | No | tick box |

## 10. Example

1. The accountant opens the books from the first of July.
2. One press posts all bills and payments since then. What was unpaid before is one opening posting.
3. She enters the rent by hand: other expenses in debit, bank in credit.
4. Books and bills agree. She closes the month and saves the Excel file for the tax adviser.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Ledger with income, balance sheet and accounts](../screenshots/ledger.png)

*Ledger with income, balance sheet and accounts. Page `/Ledger`, signed in as Accountant.*

![Postings](../screenshots/ledger-postings.png)

*Postings. Page `/Ledger/Entries`, signed in as Accountant.*

![A posting by hand](../screenshots/ledger-new-posting.png)

*A posting by hand. Page `/Ledger/Create`, signed in as Accountant.*

![Statement of an account](../screenshots/ledger-account.png)

*Statement of an account. Page `/Ledger/Account/{id}`, signed in as Accountant.*

![Accounts of the ledger](../screenshots/ledger-accounts.png)

*Accounts of the ledger. Page `/Ledger/Accounts`, signed in as Accountant.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Debit … and credit … are not the same." | Correct the amounts. What you typed is still there. |
| "… are not posted yet. Post them first." | Click Post bills and payments, then close the days. |
| "Choose one hospital at the top of the page." | All hospitals together have no books. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**A bill was cancelled after it was posted. What now?**

Nothing by hand. The next press posts the difference.

**Where is the use of stock?**

It is not posted. Medicines and supplies are an expense when they arrive.

**Is this enough for the tax office?**

Ask your accountant. The ledger makes no tax returns and does not split the tax on sales.

> **Safety:** Postings are never changed or deleted, so every number can be followed. The ledger does not replace the advice of an accountant.

## 15. Related modules

- [Billing and finance](module-billing.md)
- [Inventory and purchasing](module-inventory-purchasing.md)
- [Payroll](module-payroll.md)
