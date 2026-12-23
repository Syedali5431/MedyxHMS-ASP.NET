# Billing guide

[All guides](INDEX.md)

You create bills, take payments, follow insurance claims and prepare financial reports.

## Your first day

1. Sign in and open **Billing > Bills**. Filter by **Unpaid**.
2. Open **Insurance Claims > Claims** and look at the oldest ones.

## Your work, step by step

### Create a bill and take a payment

1. Open **Billing > New Bill**, choose the patient and add the items.
2. Click **Create Bill**.
3. Open the bill, record the payment and print the receipt.

![Creating a bill](../screenshots/billing-create.png)

*Creating a bill. Page `/Billing/Create`, signed in as Accountant.*

More: [Billing and finance](module-billing.md)

### Follow a claim

1. Open **Insurance Claims > Claims** and open the claim.
2. Choose the next step. Only allowed steps are offered.
3. Write the reason for a rejection. Correct the claim and submit it again.

![Insurance claims by status](../screenshots/insurance-claims.png)

*Insurance claims by status. Page `/Claims`, signed in as Accountant.*

More: [Insurance claims (TPA)](module-insurance.md)

### Approve a purchase

1. Open **Purchasing > Requests and Orders**.
2. Check the request and click **Approve**, or reject it with a reason.
3. Enter the invoice as a purchase bill and record the payment.

![Purchase requests and orders](../screenshots/purchasing.png)

*Purchase requests and orders. Page `/Procurement`, signed in as Admin.*

More: [Inventory and purchasing](module-inventory-purchasing.md)

### Make a financial report

1. Open **Finance** or **Reports > Reports Workspace**.
2. Choose the period and check the preview.
3. Save it as PDF or Excel.

![Financial report](../screenshots/financial-report.png)

*Financial report. Page `/Report/FinancialReport`, signed in as Accountant.*

More: [Reports, messages and files](module-reports.md)

### Look after online payments

1. Open **Billing > Online Payments**.
2. For a payment that still waits click **Ask the provider**.
3. Decide on payments that do not fit the bill, and record refunds that you made at the provider.
4. Compare the list with the statement of the provider.

![Payments of patients in the portal](../screenshots/online-payments.png)

*Payments of patients in the portal. Page `/Billing/OnlinePayments`, signed in as Accountant.*

More: [Billing and finance](module-billing.md)

### Send claims to an insurer

1. Open **Insurance Claims > Files for Insurers** and choose the insurer.
2. Tick the claims, click **Make the file**, download it and send it.
3. Click **I have sent it**. Read the answer file when it arrives.

![Claim files for insurers and their answers](../screenshots/insurance-claim-files.png)

*Claim files for insurers and their answers. Page `/Claims/Exchange`, signed in as Accountant.*

More: [Insurance claims (TPA)](module-insurance.md)

## Your menu

These pages are open to Accountant. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Finance, Notifications |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates, Stock Transfers |
| Insurance Claims | Claims, Files for Insurers |
| Billing | Bills, Online Payments, New Bill |
| Patients | Patient List, Add Patient |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Human Resource | Payroll |
| Certificates | Overview, Birth Certificate, Death Certificate |
| Reports | Reports Workspace, Report Details, R1 - Daily Transaction Report, R2 - All Transaction Report, R6 - OPD Balance Report, R7 - IPD Balance Report, R20 - TPA Report, R21 - Income Report, R22 - Income Group Report, R23 - Expense Report, R24 - Expense Group Report, R39 - Patient Bill Report, R41 - Department Report, R42 - Financial Report, R43 - Occupancy Report, R3 - Appointment Report, R4 - OPD Report, R5 - IPD Report, R8 - OPD Discharged Patient Report, R9 - IPD Discharged Patient Report, R14 - Operation Theatre (OT) Report, R18 - Live Consultation Report, R19 - Live Meeting Report, R38 - Patient Visit Report, R40 - Referral Report, R12 - Pathology Patient Report, R13 - Radiology Patient Report, R10 - Pharmacy Balance Report, R11 - Expiry Medicine Report, R15 - Blood Issue Report, R16 - Blood Component Issue Report, R17 - Blood Donor Report, R34 - Inventory Stock Report, R35 - Inventory Item Report, R36 - Inventory Issue Report, R28 - Payroll Month Report, R29 - Payroll Report, R30 - Staff Attendance Report, R44 - Staff Report, R26 - Birth Report, R27 - Death Report, R25 - Ambulance Report, R31 - User Log Report, R32 - Patient Login Credential Report, R33 - Email / SMS Log Report, R37 - Audit Trail Report, R47 - Generated Reports Archive |
| Inventory | Items, Transactions, Low Stock, Vendors, Purchase Bills, Record Consumption, Consumption Report |
| Messaging | Inbox, Sent, Compose |
| Download Center | Files |
| Bed Management | Bed Overview |
| Quality & Compliance | Report Incident, Incidents, Corrective Actions, Controlled Documents, Training Records, Equipment Register |
| System Management | Report List, Download Report, Theme Management |

## Not possible with this role

- You do not see clinical charts.
- You can look at payroll, but an administrator generates it.
- MedyxHMS makes the claim file, but you send it. It moves no money: refunds are made at the payment provider.

## Rules to remember

- Give a receipt for every payment.
- Never correct a payment by creating a second bill.

## Questions

**Why is there a bill nobody created?**

Admissions, operations, blood and supplies create charges automatically.

**Why can the amount not be saved?**

It is more than what is still open. The message names the open amount.
