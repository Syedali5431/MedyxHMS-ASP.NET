# Billing, insurance and finance

## How do I create an invoice?
> url: /Billing/Create | keywords: new bill, generate invoice, invoice, charge patient, create bill, billing, charge for a consultation, write a bill
1. Open **Billing > New Bill**.
2. Choose the patient and the bill date. Add the due date if there is one.
3. Click **Add Item** for each charge and enter description, quantity and price.
4. Click **Create Bill**.

Some bills are made by the system: an admission, an operation, a laboratory test, an imaging examination, issued blood and charged stock items create or add to a bill.

## How do I take a payment?
> url: /Billing/Pay | open: /Billing | keywords: pay bill, payment, receive money, cash, card, collect, settle bill
1. Open **Billing > Bills** and open the bill.
2. Click **Pay Bill**.
3. Enter the amount and the payment method and click **Pay Now**.

You can take part of the amount. The bill then shows what is still pending.

## How do I print a receipt or invoice?
> url: /Billing/Details | open: /Billing | keywords: receipt, print bill, download invoice, pdf, thermal receipt
Open **Billing > Bills** and open the bill. **Download Invoice** gives a PDF, **Thermal Receipt** prints on a receipt printer.

## How do laboratory tests and imaging get on the bill?
> url: /Billing/TestCharges | open: Billing > Charges for Tests | for: Accountant, Admin | keywords: lab test bill, charge for test, x-ray bill, imaging charge, automatic charge, test price, test not billed, test without price
An ordered test goes on the patient's bill by itself, at the price of the list on that day. Tests of one day share a bill until money is paid on it. If the test is cancelled, it comes off. Do not add it under **New Bill** as well.

**Billing > Charges for Tests** shows every test with its bill. **Needs a decision** lists tests that had no price: enter it and click **Put on the bill**, or give a reason and click **Do not charge**. To take a test off an unpaid bill, open **Do not charge** in its line.

An administrator can switch this off there. Then tests are added by hand.

## What if a paid test is cancelled?
> url: /Billing/TestCharges | open: Billing > Charges for Tests | for: Accountant, Admin | keywords: cancelled test paid, refund test, money back for test, refund laboratory
The bill stays as it is, and the office gets a message.
1. Give the money back to the patient. MedyxHMS does not move money.
2. Open **Billing > Charges for Tests**. Under **Needs a decision** choose how you gave it back and write the reason.
3. Click **I have given the money back**. The refund is recorded and the test comes off the bill.

Was it paid online? Record the refund under **Billing > Online Payments** first. Step 3 then only takes the test off the bill.

## Where can I see unpaid bills?
> url: /Billing | keywords: pending bills, outstanding, unpaid, overdue, debt
Open **Billing > Bills**, choose the status under **Filter Status** and click **Apply Filter**. **Export CSV** and **Export PDF** save the list.

## How do I make an insurance claim?
> url: /Tpa/CreateClaim | keywords: tpa claim, insurance claim, new claim, reimbursement, insurer should pay
1. Open **TPA Management > New Claim**.
2. Choose the TPA provider and the patient, and enter claim date and amount. Choose the bill the claim belongs to.
3. Click **Submit Claim**.

## How do I follow up an insurance claim?
> url: /Claims | keywords: claim status, approve claim, settle claim, rejected claim, denied claim, resubmit
1. Open **Insurance Claims > Claims** and open the claim.
2. Choose the next step: submitted, under review, approved, rejected, settled or cancelled. Enter the amount or details the step asks for.

A claim only moves one step at a time. The approved amount cannot be higher than the claimed amount. A rejected claim can be corrected and submitted again. The page keeps the history of every step.

## Where is the financial report?
> url: /Report/FinancialReport | keywords: income, expense, revenue, finance, profit, money report
Open **Finance** in the menu. Choose the period and click **Generate**. Use **PDF**, **Excel** or **Print** to keep it.

## How does a patient pay online at the desk?
> url: /Billing/OnlinePayments | keywords: pay online, card payment, payment gateway, online payment, payment link, stripe, paypal, payment not arrived, waiting payment
1. Open the bill under **Billing > Bills** and click **Pay online**.
2. The payment is made on the page of the payment provider. MedyxHMS never asks for card details.
3. The bill changes only after the provider has confirmed the payment.

**Billing > Online Payments** shows every attempt. Use **Ask the provider** when a payment is still waiting. If money arrived that does not fit the bill, it is listed there for a decision: **Put on the bill**, or **I have refunded it at the provider**.

## How do I record a refund of an online payment?
> url: /Billing/OnlinePayments | keywords: refund, give money back, return payment, reimburse patient, chargeback
1. Make the refund at the payment provider first. MedyxHMS does not move money.
2. Open **Billing > Online Payments**, find the payment and open **Record a refund**.
3. Enter amount, number of the refund at the provider and reason, and click **Record refund**.

## How do I compare online payments with the provider's statement?
> url: /Billing/OnlinePayments | keywords: reconcile, reconciliation, statement, settlement report, bank statement, missing payment, compare
Open **Billing > Online Payments**. Under **Compare with the statement of the provider** choose the provider and the dates, choose the CSV file and click **Compare**. The list shows payments that match, that are missing here and that are missing in the statement.

## How do I send claims to an insurer as a file?
> url: /Claims/Exchange | keywords: claim file, claim batch, export claims, send claims, electronic claim, submit claims to insurer, csv, xml
1. Open **Insurance Claims > Files for Insurers**, choose the insurer and click **Show**.
2. Tick the claims. A claim with missing data cannot be ticked; the column **Check** says what is missing.
3. Click **Make the file**, then **Download** it and send it to the insurer.
4. Click **I have sent it**. When the insurer confirms, enter its number and click **Received by insurer**.

An administrator sets up the **File layout** of each insurer once.

## How do I read the answer file of an insurer?
> url: /Claims/Exchange | keywords: insurer response, remittance, answer file, import claim status, insurer reply, paid claims file
1. Open **Insurance Claims > Files for Insurers** and choose the insurer.
2. Under **Answer of the insurer (CSV)** choose the file and click **Read answer**.
3. Lines that do not fit are listed under **Answers** and change nothing.

A settled claim is not put on the bill by itself: click **Put on the bill** under the open questions.

## How do I open the ledger of the hospital?
> url: /Ledger | open: Billing > Ledger | for: Accountant, Admin | keywords: ledger, bookkeeping, open books, accounting, general ledger, start accounting
1. Choose one hospital at the top of the page. Every hospital has its own books.
2. Open **Billing > Ledger**, enter the first day and click **Open the books**. The first day cannot be changed later.
3. Click **Post bills and payments**.
4. Enter the money in cash and at the bank with **New posting**: debit the cash or bank account, credit **Opening balances**.

## How do bills and payments get into the ledger?
> url: /Ledger | open: Billing > Ledger | for: Accountant, Admin | keywords: post bills, collect payments, ledger update, books and bills differ, trial balance, balance sheet, income and expenses
Click **Post bills and payments** in the ledger. Bills, payments, pharmacy bills, supplier bills and salaries that are new are posted. If one was changed or cancelled, only the difference is posted. Pressing the button twice posts nothing twice.

The page shows income and expenses, the balance sheet, all accounts, and whether the books agree with the bills. **Excel** saves the accounts and postings of the chosen days.

## How do I make a posting by hand?
> url: /Ledger/Create | open: Billing > Ledger | for: Accountant, Admin | keywords: manual posting, journal entry, rent, electricity, bank deposit, debit credit, reverse posting
1. Open **Billing > Ledger** and click **New posting**.
2. Enter the day and the text. Choose the accounts and enter each amount in debit or credit.
3. Click **Post**. Debit and credit must have the same sum.

A posting cannot be changed. Open it under **Postings**, enter a reason and click **Reverse**. Postings of bills and payments are corrected at the bill or payment itself.

## How do I close a month in the ledger?
> url: /Ledger | open: Billing > Ledger | for: Accountant, Admin | keywords: close month, close period, closed days, reopen month, year end
1. Click **Post bills and payments** first.
2. Under **Closed days** enter the last day of the month and click **Close until this day**.

Nothing more is posted on closed days. If an older bill changes, the difference comes on the first open day. Only an administrator can open closed days again, with a reason.
