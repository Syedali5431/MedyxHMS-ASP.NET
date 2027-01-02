# Administrator guide

[All guides](INDEX.md)

You set up hospitals, accounts, wards and prices, and you keep the system safe. Some pages (modules, security, backups, licence) belong to the **SuperAdmin** only.

## Your first day

1. Sign in and set up two-step sign-in. It is required for administrators.
2. Check the hospital details under **Setup / Settings > Hospitals / Branches**.
3. Create wards and beds under **Bed Management**, then tests, medicines and theatres.
4. Add staff under **Human Resource > Staff** and give each person only the roles they need.

## Your work, step by step

### Give a new person access

1. Open **Human Resource > Staff** and click **Add Staff Member**.
2. Fill in the form, tick the roles and click **Create Staff Member**.
3. Open **Hospitals / Branches > Staff Access** and tick the hospitals of this person.
4. Hand over the first password in person.

![Adding a staff member](../screenshots/hr-staff-form.png)

*Adding a staff member. Page `/Staff/Create`, signed in as Admin.*

More: [Staff, roster, attendance and leave](module-staff-roster.md), [Administration](module-administration.md)

### Change what a person may do

1. Open the person under **Human Resource > Staff** and click **Edit Staff**.
2. Tick or untick roles and save.
3. Ask the person to sign out and in again.

![Roles of a staff member](../screenshots/roles-and-permissions.png)

*Roles of a staff member. Page `/Staff/Edit/{id}`, signed in as Admin.*

More: [Administration](module-administration.md)

### Plan shifts and answer leave requests

1. Open **Human Resource > Leave** and approve or reject the open requests.
2. Open **Staff Roster > Roster**, choose person, shift and dates and click **Plan**.
3. Read the message: days on leave are left out.

![Staff roster of a week](../screenshots/staff-roster.png)

*Staff roster of a week. Page `/Roster`, signed in as Admin.*

More: [Staff, roster, attendance and leave](module-staff-roster.md)

### Switch a module on or off (SuperAdmin)

1. Open **Setup / Settings > Module Management** and use the switch of the module.
2. For one person only, use **User Module Access**.
3. The change is written to the audit log.

![Switching modules on and off](../screenshots/module-management.png)

*Switching modules on and off. Page `/ModuleManagement`, signed in as SuperAdmin.*

More: [Administration](module-administration.md)

### Make a backup (SuperAdmin)

1. Open **Setup / Settings > Security & Backups** and click **Database Backups**.
2. Click **Back up now** and wait for the status **Succeeded**.
3. Copy the file to another place. Test a restore regularly on a test server.

![Backups](../screenshots/database-backups.png)

*Backups. Page `/SecuritySettings/Backups`, signed in as SuperAdmin.*

More: [Administration](module-administration.md)

### Find out who changed something

1. Open **Audit Logs**.
2. Filter by date, entity or user and open the entry.

![Audit log](../screenshots/audit-log.png)

*Audit log. Page `/Audit`, signed in as Admin.*

More: [Administration](module-administration.md)

### Approve a request for an account

1. Open **Setup / Settings > Accounts Approval**. Check that you know the person and that the role fits.
2. Click **Approve**. The person can sign in and appears in the staff list.
3. Complete department and salary under **Human Resource > Staff**, and tick the hospitals.

More: [Administration](module-administration.md), [Staff, roster, attendance and leave](module-staff-roster.md)

### Connect other systems

1. Open **Connections** and choose programs (FHIR), image archive or video.
2. Enter the address and the access data that you got from the other system.
3. Click **Test the connection** where it is offered. Every access is recorded.

![Programs that may read data with FHIR](../screenshots/connections-fhir.png)

*Programs that may read data with FHIR. Page `/Integrations/Fhir`, signed in as Admin.*

More: [Administration](module-administration.md), [Radiology and imaging](module-radiology.md), [Telemedicine (live consultation)](module-telemedicine.md)

## Your menu

These pages are open to Admin. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Finance, Notifications, Audit Logs |
| Patient Charts | Charts, Care Decisions, Growth Charts, Growth References, Drafts of Notes, Orders, Order Sets, Medicine Comparison, Results to Review, Clinical Alerts, Alert Rules, Dose Limits, Medicine Reference, Emergency Access Review, Languages |
| Patient Portal | Patient Messages, Parents and Carers |
| Emergency | Emergency Board, Register Arrival, Visits and Report, Triage Scale |
| Nursing | Ward Nursing, Early Warning, Medicine Round, Diets and Kitchen List, Warning Scales |
| Specialist Services | Specialist Services |
| Bed Flow | Reservations and History, Free Beds Ahead |
| Microbiology | Cultures, Resistance, Organisms and Antibiotics |
| Laboratory Quality | Quality Control and Import, Analysers |
| Imaging Worklist | Imaging Worklist |
| Theatre Records | Theatre Records |
| Infection and Quality | Infection Control, Quality Indicators |
| Appointments | All Appointments, Calendar, Schedule New, Waiting List, Free Times |
| OPD | OPD Visits, New OPD Visit |
| IPD | Admissions, New Admission, Discharge Reports |
| Pharmacy | Prescriptions, Medicines, Controlled Medicines |
| Pathology | Lab Tests, Results, Specimen Tracking |
| Radiology | Tests, Results |
| Blood Bank | Inventory, Bags, Groups and Cross-match, Issue Blood, Transfusions |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Operation Theatre | OT Schedule, Add OT Case, Theatre Availability, Theatres |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates, Stock Transfers |
| Insurance Claims | Claims, Files for Insurers |
| Billing | Bills, Online Payments, Charges for Tests, New Bill, Ledger |
| Front Office | Overview, Visitors, Complaints |
| Referral | Referrals, Create Referral |
| Patients | Patient List, Add Patient, Double Records |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Human Resource | Staff, Attendance, Leave, Leave Types, Balances, Payroll, Generate Payroll |
| Certificates | Overview, Birth Certificate, Death Certificate, Generate Certificate, Patient / Staff ID Card |
| Reports | Reports Workspace, Report Details, R1 - Daily Transaction Report, R2 - All Transaction Report, R6 - OPD Balance Report, R7 - IPD Balance Report, R20 - TPA Report, R21 - Income Report, R22 - Income Group Report, R23 - Expense Report, R24 - Expense Group Report, R39 - Patient Bill Report, R41 - Department Report, R42 - Financial Report, R43 - Occupancy Report, R3 - Appointment Report, R4 - OPD Report, R5 - IPD Report, R8 - OPD Discharged Patient Report, R9 - IPD Discharged Patient Report, R14 - Operation Theatre (OT) Report, R18 - Live Consultation Report, R19 - Live Meeting Report, R38 - Patient Visit Report, R40 - Referral Report, R50 - Discharge Summary Report, R12 - Pathology Patient Report, R13 - Radiology Patient Report, R10 - Pharmacy Balance Report, R11 - Expiry Medicine Report, R15 - Blood Issue Report, R16 - Blood Component Issue Report, R17 - Blood Donor Report, R34 - Inventory Stock Report, R35 - Inventory Item Report, R36 - Inventory Issue Report, R28 - Payroll Month Report, R29 - Payroll Report, R30 - Staff Attendance Report, R44 - Staff Report, R26 - Birth Report, R27 - Death Report, R25 - Ambulance Report, R31 - User Log Report, R32 - Patient Login Credential Report, R33 - Email / SMS Log Report, R37 - Audit Trail Report, R45 - Report Builder / Template, R46 - Report Scheduler, R47 - Generated Reports Archive, R48 - Legacy PHP Report Import, R49 - Report Preview |
| TPA Management | Providers, Claims, New Claim, Add Provider |
| Inventory | Items, Transactions, Low Stock, Vendors, Purchase Bills, Record Consumption, Consumption Report, Add Item |
| Messaging | Inbox, Sent, Compose, Broadcast |
| Download Center | Files, Upload |
| Live Consultation | Sessions, Schedule |
| Bed Management | Bed Overview, Add Bed |
| Website CMS | Pages, Notices, Menu, Booking Requests, Notification Settings, Site Settings, View Public Site |
| Chatbot Admin | Settings, Analytics, Escalations |
| Setup / Settings | App Config, Hospitals / Branches, Printers, Privacy, Connections, National Numbers, Languages, Accounts Approval, Password Mgmt |
| Quality & Compliance | Quality Dashboard, Report Incident, Incidents, Corrective Actions, Controlled Documents, Internal Audits, Training Records, Equipment Register |
| System Management | Report List, Create Report, Edit Report, Download Report, User Management, Theme Management |

## Not possible with this role

- An Admin cannot open module, security, backup and licence pages, and cannot make others Admin.
- Clinical entries such as observations or signed notes belong to clinical staff.
- Entries in the audit log cannot be changed.

## Rules to remember

- Everybody has their own account. Shared accounts make the audit log useless.
- Close the account of a person on the last working day.
- Alert rules and triage categories need the approval of your doctors before use.

## Questions

**What happens when the licence expires?**

Patient care goes on. Administrative pages close until a SuperAdmin loads a new licence.

**May I look into patient charts?**

Only when your work needs it. Every emergency access is recorded.
