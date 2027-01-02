# MedyxHMS — Functionality Reference

> **Date**: 2026-12-24 | **Architecture**: Controllers → Services → Data (EF Core). Step-by-step instructions: [user guides](../user-guides/INDEX.md). Open points: [PRD, section 30](PRD.md#30-known-limitations).

---

## 1. Authentication & Authorization

### Identity System
**Files:** `Models/ApplicationUser.cs`, `Program.cs` (lines 35–46)

- ASP.NET Core Identity with `ApplicationUser : IdentityUser`
- Password policy (`Services/Security/PasswordRules.cs`): 12 or more characters with digit, small letter, capital and sign, not containing the user name
- Email-based login with optional Employee ID lookup
- Role-based authorization with 12 roles: SuperAdmin, Admin, Doctor, Nurse, Staff, Accountant, Receptionist, Pharmacist, LabTechnician, Pathologist, Radiologist, Patient

### Login Flow
**File:** `Controllers/AccountController.cs`

1. User enters email/employee ID + password
2. System finds user by email → falls back to EmployeeId lookup
3. Checks `IsActive` — inactive users see approval/rejection status
4. `PasswordSignInAsync` with lockout on failure
5. Optional legacy bcrypt password migration
6. Concurrent session enforcement via `IConcurrentSessionService`
7. Role-based redirect after successful login
8. Audit logging for login success, failure, lockout

### Account Registration
**File:** `Controllers/AccountController.cs`

- Self-registration creates account + approval request
- Admin/SuperAdmin must approve via `AccountsApprovalController`
- Approval status: Pending → Approved/Rejected

### Permission-Based Authorization
**File:** `Extensions/` (custom permission handler)

- Fine-grained permissions: ViewPatients, AddPatients, EditPatients, DeletePatients, etc.
- Permission claims added to user identity
- `[Authorize(Roles = "...")]` on controllers
- Custom `IAuthorizationService` for programmatic permission checks

### Concurrent Session Control
**File:** `Services/Implementations/ConcurrentSessionService.cs`

- Enforces per-user session limits at login
- Tracks active sessions by userId, role, sessionId, IP, user agent
- Blocks login when limit exceeded
- Integrated with license enforcement

---

## 2. Dashboard
**Files:** `Controllers/DashboardController.cs`, `Views/Dashboard/`

### Main Dashboard
- Role-aware KPI cards (patients, appointments, revenue, occupancy)
- Module navigator with quick links
- Charts of the last seven days: appointments and amounts billed
- Figures about patients, appointments and money appear only with the matching right
- Role-based dashboard views: Admin, Patient, Appointment, Billing

---

## 3. Patient Management
**Files:** `Controllers/PatientController.cs`, `Services/Implementations/PatientService.cs`

### Patient Registration
- Full demographic capture: name, DOB, gender, blood group, contact
- Emergency contact with relationship
- Medical history & allergies
- Insurance information
- Guardian details

### One patient, one record
- Registration compares name (typing errors, exchanged and short names, accents), birth date, phone and e-mail with the existing patients and shows similar ones before anything is saved
- **Double Records** (`Controllers/Clinical/DuplicatePatientsController.cs`, `Services/Clinical/PatientIdentityService.cs`): list, comparison, merge, "different people", way back
- A merge moves everything that names the patient, in all hospitals of the group; new modules are included by the data model
- Refused: different tested blood groups or healthcare identifiers, two open stays or emergency visits, blood on its way

### Patient Records
- Searchable patient list with pagination; the number of a merged record still finds the patient
- Edit/update patient information
- Patient detail view with:
  - Appointment history
  - OPD visit history
  - IPD admission history
  - Billing history
  - Lab/radiology results

---

## 4. Appointment System
**Files:** `Controllers/AppointmentController.cs`, `Services/Implementations/AppointmentService.cs`

### Scheduling
- Create appointments with patient + doctor selection
- Appointment types and status tracking
- Conflict detection & validation

### Views
- List view with search, status filter, date filter, doctor filter
- Weekly calendar view
- KPI dashboard: today's appointments, upcoming, by type, by status

### Export
- CSV and PDF export of appointment lists

### Patient messages, parents and carers
- Patients write to the hospital in the portal by subject; every page says that messages are not for emergencies (`Services/Clinical/PatientMessageService.cs`)
- Clinical subjects are answered by clinical staff only; reception passes such questions on. Notes stay with the staff. A question without an answer is reported once after the time the hospital has set
- Parents and carers open the portal of a patient with an own account, for chosen parts and until a day; the access of parents ends at the age limit (`Services/Clinical/PortalAccessService.cs`)
- Basis, papers, age, period, confidential chart and death record are checked at every request. Every page a carer opens is in the audit trail. Settings, password and profile stay with the own account

### Patient safety
- A resuscitation decision is a doctor's, is never edited and never ends by itself. The newest open one counts; a late review, an earlier stay and different decisions after a merge are marked (`Services/Clinical/CareDecisionService.cs`). The banner shows it to everybody who may read charts, also for confidential charts; the front desk does not see it
- Dose limits are data of the hospital: entered by a pharmacist or doctor, approved by another, replaced and not edited (`Services/Clinical/DoseLimitService.cs`). Without an approved limit nothing is checked, and the pages say so
- A dose is read in full or not at all: number and unit, tablets with a strength, mL with a concentration, amounts for each kilogram. Anything else gives "Dose not checked" with the reason (`Services/Clinical/Dosing.cs`)
- Compared are orders, order sets, the release of a nurse's order, and as-needed doses of the last 24 hours. Other active medicines with the same substance are added. A new weight, kidney value or chosen laboratory result checks the present medicines again, but not prescriptions. Outpatient prescriptions are compared when they are written (section 9)
- Diets belong to a stay; the last one that has started counts. Food allergies are read from the chart each time the kitchen list is opened (`Services/Clinical/DietService.cs`)

### Growth charts
- Percentile and z from L, M and S, with the values between two rows in proportion and nothing beyond the ends of a table (`Services/Clinical/GrowthTables.cs`). The tests compare every row of the six CDC files with the percentiles the CDC printed in them
- A reference is loaded as a draft, never changed, and approved by a different doctor; two cannot be in use for one age (`Services/Clinical/GrowthService.cs`)
- Lying length and standing height have their own tables; the body mass index needs a standing height and 24 months. No sex at birth recorded: values without percentiles

### Free beds ahead
- Free beds per ward and evening = usable beds − patients who stay − planned patients − beds in use without an admission − reservations of today (`Services/Clinical/BedForecastService.cs`)
- No expected day, or one that has passed, counts as staying. Somebody in a bed is not counted again as planned

### Ledger
- One set of books per hospital (`Services/Clinical/LedgerService.cs`). Posting compares what each document should have in the books with what is there and posts the difference, so it can be repeated at any time
- Unpaid bills, supplier bills and salaries from before the first day are one opening posting that follows later corrections
- Every posting is balanced, numbered without gaps and never changed; closed days receive nothing more

### Drafts of notes
- A doctor asks for a draft of a progress note or of the course in hospital. The entries of the record are numbered and sent, without names, numbers and addresses, to the model on the hospital's own computer; another address is refused (`Services/Clinical/DraftService.cs`)
- Every sentence is compared with the entries it names (`Services/Clinical/DraftChecker.cs`). Left out: no entry named, a number, month or medicine that is not there, the opposite, an act or a change the entry does not state, a plan told as done. Marked: other words that are not in the entry
- Nothing is chosen or saved by itself. The doctor marks lines, they come into the text box, and the doctor saves. The note and the report say that a draft was used
- One draft at a time, 20 waiting places, an end after four minutes. The working text is removed after 30 days or the days set
- An administrator switches drafts on and off on the page Drafts of Notes, naming who approved them; the change is recorded

### Waiting list
- Patients who wait for a doctor or a department, with urgency, latest day, availability and history (`Controllers/Clinical/WaitingListController.cs`, `Services/Clinical/WaitingListService.cs`)
- Free times after a cancellation are offered to the next patient; the offer holds the time until the answer is due
- One rule for a free time in the staff pages, the portal and the phone app (`Services/Clinical/AppointmentSlots.cs`)
- Answers at the desk or in the portal; offers without an answer end by themselves and reception is told

---

## 5. OPD (Outpatient Department)
**Files:** `Controllers/OPDController.cs`, `Services/Implementations/OPDService.cs`

### OPD Visits
- Create OPD visit with patient, doctor, department
- Record symptoms, diagnosis, treatment, prescription
- Payment status tracking
- Edit and detail views

### Revenue Tracking
- OPD revenue calculation by date range

---

## 6. IPD (Inpatient Department)
**Files:** `Controllers/IPDController.cs`, `Services/Implementations/IPDService.cs`

### Admissions
- Admit patient with ward + bed assignment
- Diagnosis, treatment plan, attending doctor
- Daily charges tracking

### Early warning score
- Scales of the hospital with points, ages and steps, as versions; a second doctor approves, rejects, goes back or ends; nothing is scored without an approved scale (`Controllers/Clinical/EarlyWarningController.cs`, `Services/Clinical/EarlyWarningService.cs`)
- Every set of observations of a patient on a ward or in the emergency department gets a score with its points; a missing value is named and never counted as normal
- An alert with a time for the answer, reminders when nobody answers (from the second one also to the managers), a task to repeat the observations, one notice when they are late
- List of all patients by urgency; score and course on the nursing page, the emergency page and the chart
- A doctor can choose another scale or none for one stay

### Order sets
- Doctors write sets of laboratory, imaging, medicine and procedure orders; a doctor who did not write on a version approves it (`Controllers/Clinical/OrderSetsController.cs`, `Services/Clinical/OrderSetService.cs`)
- An approved version is never changed; a new version replaces it when it is approved. A set can be switched off at once
- Placing a set makes ordinary orders through `Services/Clinical/OrderService.cs`: every line is checked like a single order, also against the other medicines of the set, and all or nothing is saved
- Each use keeps which lines were changed or left out; the page of the set counts them for 90 days
- The orders of a nurse are authorised by a doctor, together or one by one

### Register of controlled medicines
- The hospital marks medicines of its pharmacy as controlled; none is marked after the installation (`Controllers/Clinical/ControlledMedicinesController.cs`, `Services/Clinical/ControlledMedicineService.cs`)
- One register for each medicine and place (pharmacy, ward, other places) with number, running balance and the two people of every entry
- The second person signs with their own user name and password; wrong passwords count towards the lock of the account (`Services/Clinical/SecondPersonCheck.cs`)
- A dose on the medication chart writes the register in the same step; the usual prescription page and the medicine page cannot change the stock of a controlled medicine
- Counts per shift, day or week; a missing count and a difference are reported; somebody who did not count settles a difference
- Entries are never changed or deleted; a correction is a new entry

### Medicine comparison
- List of the medicines at home with dose, route, time, reason, last intake and source; same medicine or substance twice is refused; allergy check (`Controllers/Clinical/MedicineReconciliationController.cs`, `Services/Clinical/MedicineReconciliationService.cs`)
- Decision of a doctor for every medicine at admission, after a move to another ward and at discharge; each repetition is a new version
- Pause and Stop end the hospital order; what goes on but is not ordered is marked, with a filled order form
- The discharge report lists new, changed, unchanged, paused and stopped medicines; the home list is brought up to date and the hospital orders end when the patient leaves
- One clinical alert per stay when nothing was compared in time (`Clinical:ReconciliationHours`)

### Discharge
- Generate final IPD bill on discharge
- Update bed status to cleaning

### AJAX Endpoints
- Get available beds for a ward
- Get patient medical history

---

## 7. Beds & Wards
**Files:** `Controllers/BedManagementController.cs`, `Services/Implementations/BedService.cs`, `Services/Implementations/WardService.cs`

### Ward Management
- Ward CRUD with bed capacity tracking
- Bed occupancy and availability statistics

### Bed Management
- Bed overview grid with status colors
- Assign bed to patient (ICU admin approval check)
- Release bed → Cleaning status
- Transfer patient between beds
- Manual status override (Available/Cleaning/Maintenance/Blocked)

### REST API
- Full CRUD via API endpoints for mobile/web integration
- Assign, release, transfer, status update

---

## 8. Billing & Payments
**Files:** `Controllers/BillingController.cs`, `Services/Implementations/BillingService.cs`

### Bill Management
- Create bills with line items (service, medicine, room charges)
- Bill status tracking: Pending, Paid, Partial, Cancelled
- Paginated list with status filter

### Payments
- Offline/internal payment processing
- Multi-gateway online payments (20+ gateways configurable)
- Gateway callback/webhook handling
- Payment refund support

### Receipts
- PDF receipt generation & download
- Export bills to CSV/PDF

### Payment Gateway Configuration
- A payment is booked only when the proof of the provider was checked, and once per transaction. Paytm, Instamojo, Walkingm and EasyPaisa are recorded by hand
- Gateway name, public key, private key, webhook secret
- Per-gateway currency and active status

---

## 9. Pharmacy & Prescriptions
**Files:** `Controllers/PrescriptionController.cs`, `Services/Implementations/PrescriptionService.cs`, `Services/Clinical/PrescriptionSafetyService.cs`

### Prescriptions
- Create prescriptions linked to OPD/IPD visits
- Medicine selection with dosage, frequency, duration
- The checks of a chart order run before saving: allergies, the same medicine twice, interactions, resistance, reference data and dose limits. Compared are the open orders and the prescriptions whose days are not over, in all hospitals of the group
- A critical alert or a double medicine stops the prescription; nothing is saved, not even an empty bill. Only a doctor continues, with a reason. The reason counts only for the alerts that were on the page
- Every alert is kept in `ClinicalAlerts` with the source `Prescription` and is shown on the page of the prescription. Roles without access to charts see the kind of alert and not its text
- Dosage and frequency are words. What is not understood in full, and a limit for one route (a prescription has none), gives "Dose not checked"
- A confidential chart needs emergency access first, as for an order
- Prescription list with filters

### Medicine Inventory
- Medicine CRUD with stock tracking
- Pharmacy bill generation
- Pharmacy revenue reporting

---

## 10. Laboratory
**Files:** `Controllers/LabController.cs`, `Services/Implementations/LabService.cs`

### Test Catalog
- Lab test CRUD with category, normal range, unit
- Test code generation

### Test Ordering
- Order lab test for patient (linked to OPD/IPD visit)
- Pending test tracking
- Tests by category filtering

### Results Management
- Result entry with value, normal range, interpretation
- Status workflow: Ordered → In Progress → Completed
- Performed by / Verified by tracking
- Result notes with patient notification
- AJAX endpoints: patient results, pending count

### Cultures and resistance
- Tests of the category Microbiology are entered as cultures: growth, site, microscopy, organisms and a table of antibiotics (`Controllers/Clinical/MicrobiologyController.cs`, `Services/Clinical/MicrobiologyService.cs`)
- Preliminary, final and corrected reports; each is kept as it was given out, and the pathologist signs the final one with a seal over its content
- "Resistant" can never be kept off a report; other lines can be marked "laboratory only"
- A current or new medicine that is linked to a resistant antibiotic gives a critical note (`Services/Clinical/DecisionSupportService.Cultures.cs`)
- Alert rules, approved by a second person, ask infection control to open a case, join one or write down why there is none
- Overview of resistance for a period, first organism of each patient, with CSV

---

## 11. Radiology
**Files:** `Controllers/RadiologyController.cs`, `Services/Implementations/RadiologyService.cs`

### Test Catalog
- Radiology test CRUD with category
- Test code generation

### Test Ordering
- Order radiology test for patient
- Pending test tracking

### Results Management
- Result entry with findings and impression
- Status workflow: Ordered → In Progress → Completed
- Performed by / Verified by tracking
- AJAX endpoints: patient results, pending count

---

## 12. Blood Bank
**Files:** `Controllers/BloodBankController.cs`, `Services/Implementations/BloodBankService.cs`, `Services/Clinical/BloodSafetyService.cs`, `Models/Clinical/BloodBank.cs`

### Inventory Management
- Blood group stock levels (A+, A-, B+, B-, AB+, AB-, O+, O-)
- Upsert inventory counts
- Issue history tracking

### Bags, blood groups and cross-match
- Bags with number, component, group and use-by date; discarding with a reason
- Blood group of a patient: tested by one person of the laboratory, confirmed by a second one with an own result; results that differ block the issue until a pathologist has settled them
- Cross-match per bag; a compatible bag is kept for the patient until the test runs out (`BloodBank:CrossMatchHours`)

### Blood Issuing
- Issue of bags that suit the tested group (`BloodRules`), are not expired and have a valid cross-match (red cells, whole blood)
- Emergency release by a doctor with a reason; wrong group, expired and incompatible bags stay refused
- Auto-creates billing entry for blood charges

### Transfusion
- Check at the bedside: patient number, bag number and a second person
- End, early stop, return of an unused bag
- Reactions: notice to care team and laboratory, investigation, warning in the patient banner

---

## 13. Operation Theatre
**Files:** `Controllers/OperationTheatreController.cs`, `Services/Implementations/OperationTheatreService.cs`

### OT Scheduling
- Schedule surgeries with patient, doctor, OT room
- Date/time, procedure type, status tracking
- Edit and detail views
- Status updates (Scheduled → In Progress → Completed)

---

## 14. Ambulance
**Files:** `Controllers/AmbulanceController.cs`

### Vehicle Management
- Ambulance vehicle CRUD (Admin/SuperAdmin)
- Vehicle status: Available, Dispatched, Maintenance

### Dispatch Management
- Dispatch ambulance to patient
- Vehicle status auto-update to "Dispatched"
- Mark returned → status back to "Available"

---

## 15. Front Office
**Files:** `Controllers/FrontOfficeController.cs`, `Services/Implementations/FrontOfficeService.cs`

### Visitor Management
- Visitor log with date filter
- Check-in/check-out functionality

### Complaint Management
- Register complaints with status tracking
- Status updates with resolution notes
- Filter by status

### Dispatch/Receive
- Record incoming/outgoing dispatches
- Date filter

---

## 16. HR & Staff Management
**Files:** `Controllers/StaffController.cs`, `Services/Implementations/StaffService.cs`

### Staff Records
- Staff CRUD with search & pagination
- Department, designation, salary, joining date
- Profile page with personal details

### Role Management
- Assign/remove roles per staff member
- Role-based dashboard and permissions

### Password Management
- Admin password reset for any user
- Staff self-service password change

---

## 17. Attendance
**Files:** `Controllers/AttendanceController.cs`, `Services/Implementations/AttendanceService.cs`

- Daily attendance records by date
- Staff self-check-in / check-out
- Manual attendance marking (Admin)
- Attendance summary statistics

---

## 18. Leave Management
**Files:** `Controllers/LeaveController.cs`, `Services/Implementations/LeaveService.cs`

### Leave Requests
- Submit leave request with date range, type, reason; the same days cannot be asked for twice
- Staff see their own requests, balances and attendance only; administrators see all
- Approve / Reject by Admin/SuperAdmin
- Leave balances by year

### Leave Types
- CRUD for leave types (Annual, Sick, Casual, etc.)
- Default days per type

---

## 19. Payroll
**Files:** `Controllers/PayrollController.cs`, `Services/Implementations/PayrollService.cs`

- Payroll generation with month/year selection
- Administrators and accountants see all salaries, others only their own
- Automatic calculation based on salary + attendance
- Mark payroll as paid
- Payroll listing with year filter

---

## 20. Birth & Death Records
**Files:** `Controllers/BirthDeathController.cs`

### Birth Records
- Record hospital births with auto-generated certificate number
- Parent details, baby details, delivery information

### Death Records
- Record hospital deaths with auto-generated certificate number
- Deceased details, cause of death, certifying doctor

---

## 21. Certificates & ID Cards
**Files:** `Controllers/CertificateController.cs`, `Services/Implementations/CertificateService.cs`

### Certificates
- Birth certificate generation
- Death certificate generation
- Staff certificates (experience, employment)

### ID Cards
- Patient ID card generation
- Staff ID card generation

---

## 22. Referrals
**Files:** `Controllers/ReferralController.cs`, `Services/Implementations/ReferralService.cs`

- Create patient referrals to external facilities
- Referral status tracking
- Detail view with referral information

---

## 23. TPA Management
**Files:** `Controllers/TpaController.cs`

### TPA Providers
- Provider CRUD with contact details

### TPA Claims
- Claim creation linked to patient and provider
- Claim status tracking

---

## 24. Inventory Management
**Files:** `Controllers/InventoryController.cs`

### Item Management
- Inventory item CRUD with category, unit, stock levels
- Reorder level tracking

### Transactions
- Stock IN/OUT transaction recording
- Transaction history by item
- Low stock alerts

---

## 25. Internal Messaging
**Files:** `Controllers/MessagingController.cs`

- Inbox (received + broadcasts)
- Sent messages folder
- Compose message with optional reply
- Broadcast to all staff (Admin/SuperAdmin)
- Soft-delete (per sender/recipient)
- Read/unread tracking

---

## 26. Live Consultation
**Files:** `Controllers/LiveConsultationController.cs`

- Schedule video consultation sessions
- Meeting link validation
- Session status tracking
- Cancel functionality

---

## 27. Download Center
**Files:** `Controllers/DownloadCenterController.cs`

- File upload by Admin/SuperAdmin
- Category-organized file listing
- Download counter tracking
- Soft-delete

---

## 28. Reports & Analytics
**Files:** `Controllers/ReportController.cs`, `Services/Implementations/ReportService.cs`

### Report Types
- **Department reports**: OPD, IPD, Lab, Radiology statistics
- **Financial reports**: Revenue by department, payment summaries
- **Occupancy reports**: Bed utilization, ward occupancy
- **Staff reports**: Attendance summary, leave balances
- **Custom reports**: User-defined templates via `IReportTemplateService`

### Export
- CSV, PDF, Excel formats
- Custom column selection for exports

### Report Templates
- Create/edit custom report templates
- Dynamic field management
- Role-based visibility via `IReportCatalogVisibilityService`

---

## 29. Audit Logging
**Files:** `Controllers/AuditController.cs`, `Services/Implementations/AuditService.cs`

### Audit Trail
- All sensitive actions logged with:
  - Timestamp, userId, action type, entity type, entity ID
  - Old values and new values (JSON)
- Date range and entity type filters
- Single audit entry detail view

### User Action Logs
- Filtered view per specific user
- Date range filtering

---

## 30. System Management
**File:** `Controllers/SystemManagementController.cs`

### User Management
- View all users (Admin/SuperAdmin)
- User activation/deactivation

### Report Management
- Report list, create, edit, download

### Theme Management
- Custom theme colors
- Dynamic CSS stylesheet generation (`/SystemManagement/ThemeStylesheet`)

---

## 31. Module Management
**File:** `Controllers/ModuleManagementController.cs`, `Services/Implementations/ModuleService.cs`

- Global module enable/disable (SuperAdmin)
- Per-user module access overrides
- Module access matrix view

---

## 32. Licensing
**Files:** `Controllers/LicenseController.cs`, `Services/Implementations/LicenseService.cs`

### License Activation
- Upload signed license file + optional RSA public key
- Load from `MedyxHMS.lic` disk file
- Cryptographic verification via `LicenseCryptoUtility`

### License Management
- View license status, expiry, audit history
- Renew license for N years
- Module entitlement matrix
- Export entitlement CSV

### Enforcement
- License expiry page
- Feature-locked page for unlicensed modules
- Expiry reminder system (background job + manual)
- Concurrent user limits

---

## 33. CMS / Public Website
**Files:** `Controllers/CmsController.cs`, `Controllers/PublicSiteAdminController.cs`, `Controllers/SiteController.cs`

### Pages
- CRUD for public website pages (About Us, Services, Contact)
- Status: Draft / Published
- Menu visibility toggle
- Sort order control

### Notices
- CRUD for public notices/announcements
- Type categorization
- Pagination

### Menu
- Menu item CRUD linked to CMS pages
- Sort order

### Public Booking
- Appointment request management from public site
- Notification settings for booking alerts

### Site Settings
- Public site configuration
- Notification templates

---

## 34. Help assistant (AI chatbot)
**Files:** `Controllers/ChatbotController.cs`, `Services/Implementations/ChatbotService.cs`, `Services/Assistant/`, `Help/`. Design: [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md)

- Answers how-to questions from the help texts and the description of the pages, with the source
- Knows the page the person is on: explains fields and buttons, and why a form does not save
- Tells why a page is closed and which roles may open it; gives no other details
- Local language model (Ollama) for wording and other languages; without it the help text is shown as written
- Refuses medical advice, requests for patient data and manipulation; shows emergency advice
- Removes personal data before storing; consent, hourly limit, deletion after a set time (daily job)
- Feedback and hand-over to the help desk; settings, analytics and escalations for administrators

---

## 35. Notifications
**Files:** `Controllers/NotificationsController.cs`, `Services/Implementations/SystemNotificationService.cs`

### In-App Notifications
- Notification list with read/unread status
- Mark as read / Mark all as read
- AJAX unread count badge

### Email Notifications
- SMTP email via `SmtpEmailNotificationProvider`
- Configurable retry, SSL, templates

### SMS Notifications
- Twilio SMS via `TwilioSmsNotificationProvider`
- Africa's Talking SMS (alternate gateway)
- Provider router with failover logic
- Reminder on the day before an appointment and offers of the waiting list, only to patients whose agreement is recorded (`Services/Clinical/PatientSmsService.cs`); off after the installation

### Delivery Audit
- Full audit trail for all notification deliveries
- Channel, provider, recipient, subject, body, status

---

## 36. Patient Portal
**Directory:** `Areas/PatientPortal/`

### Patient Self-Service
- Login/Register for patients
- Profile management (edit personal details, change password)
- View own appointments, book new ones, cancel
- View medical records (OPD visits, IPD admissions, lab results)
- View bills and payment history
- Doctor directory

---

## 37. Mobile API
**File:** `Controllers/AppController.cs`

- App configuration endpoint (logo, colors, API base URL)
- Feature capability listing
- Versioned API (v1/v2)
- AllowAnonymous access

---

## 38. Infrastructure

### Caching
**File:** `Services/Implementations/CacheService.cs`

- Memory-based caching with TTL
- Get-or-set pattern
- Prefix-based invalidation

### File Management
**File:** `Services/Implementations/FileService.cs`

- Upload to configured path
- Download with content type detection
- Delete with existence check

### Export Service
**File:** `Services/Implementations/ExportService.cs`

- CSV generation from data tables
- PDF table generation (QuestPDF)
- Excel generation (ClosedXML)

### Health Checks
- SMTP health check via `ISmtpHealthService`
- Standard ASP.NET Core health check endpoints

### Background Jobs
- `LicenseReminderHostedService`: once a day; mails administrators in the last 5 days of the licence
- `ChatbotDataCleanupHostedService`: once a day; deletes old conversations
- `AuditRetentionHostedService`: once a day; deletes audit entries older than the set time
- `ScheduledReportHostedService`: every minute; produces reports that are due and keeps them in the archive

---

## 39. Sidebar Toggle (UI)

**Implemented:** 2026-06-24 | **Files:** `wwwroot/js/sidebar-toggle.js`, `wwwroot/css/site.css`, `Views/Shared/_Layout.cshtml`

### Desktop Collapse
- Toggle button (`#sidebar-toggle-btn`) in top navbar, visible on all screen sizes
- Collapses sidebar from 250px to 56px (icon-only)
- Hides all text spans, sub-links, chevrons, section headers, and collapsed submenus
- Centers sidebar icons when collapsed
- Smooth CSS transition (0.25s ease)

### State Persistence
- Sidebar state saved to `localStorage` under key `medyx-sidebar-collapsed`
- State restored on page load for desktop viewports
- Falls back gracefully if localStorage is unavailable

### Mobile Behavior
- Existing mobile overlay toggle (`.show` class) is completely unaffected
- Toggle button switches between mobile overlay and desktop collapse based on viewport width
- On resize from mobile → desktop, saved desktop state is restored
- On resize from desktop → mobile, `sidebar-collapsed` class is removed

### Compatibility
- All existing sidebar features preserved: role-based visibility, module gating, active link highlighting
- No changes to `SidebarNavViewComponent` or any backend code
- Works alongside existing inline mobile sidebar JS

---

## 40. Visual Design Polish (UI)

**Implemented:** 2026-06-24 | **Files:** `wwwroot/css/site.css`, `Views/Dashboard/Index.cshtml`

### Dashboard Stat Cards
- Icons upgraded from faint `text-gray-300 fa-2x` to colored `fa-lg` inside `rounded-circle bg-{color} bg-opacity-10 p-3` containers
- Colors match card border accents: primary (Patients), success (Appointments), info (Revenue), warning (Pending Bills)
- Quick action buttons now include Font Awesome icons

### Table Styling (Global)
- `.table` gets `border-radius: 0.5rem` with hidden overflow
- `thead th`: uppercase, 0.8rem, 0.05em letter-spacing, `#64748b` color, `#f8fafc` background
- `.table-hover tbody tr:hover`: `#f1f5f9` background

### Form Enhancements (Global)
- `.form-container` max-width: 900px
- Floating labels use `--hms-primary` on focus/filled
- Last `.form-floating` in `.card` removes bottom margin

### Sidebar Hover Polish
- `.staff-sidebar-link`: 0.15s ease transitions, `border-radius: 0.375rem`, horizontal margin
- Hover: `rgba(255,255,255,0.08)` background
- Active: `rgba(255,255,255,0.15)` background + `font-weight: 600`
- `.staff-sidebar-sublink`: smooth color transition

### Safety
- CSS-only changes — no form names, IDs, or bindings modified
- No backend, controller, or service changes

---

## 41. Profile Pictures

**Implemented:** 2026-06-24 | **Files:** `Services/Interfaces/IProfileImageService.cs`, `Services/Implementations/ProfileImageService.cs`, `Components/ProfileImageViewComponent.cs`, `Views/Account/Profile.cshtml`, `Views/Shared/_Layout.cshtml`

### Upload Service
- `IProfileImageService` with `UploadAsync`, `DeleteAsync`, `GetDisplayPath`
- Validates file type (JPG/PNG only), file size (≤ 2MB)
- GUID-based filename: `{userId}_{Guid:N}{ext}`
- Deletes old image before saving new one
- Creates `/wwwroot/uploads/profile/` directory if missing

### Profile Page
- `/Account/Profile` — displays user info (name, email, username, employee ID, phone, status, member since)
- Profile picture upload form with preview (140px rounded circle)
- Remove button for clearing profile picture

### Navbar Display
- `ProfileImageViewComponent` renders 32px rounded profile image in navbar
- Shows default SVG avatar when no image set
- Rendered via `@await Component.InvokeAsync("ProfileImage")` in `_Layout.cshtml`

### Security
- Extension whitelist prevents executable uploads
- 2MB size limit prevents disk exhaustion
- GUID filenames prevent path traversal
- Audit logging on upload and delete actions
- RBAC: any authenticated user can manage their own picture

---

## 42. Multi-Factor Authentication (MFA)

**Implemented:** 2026-06-24 | **Files:** `Services/Interfaces/IMFAService.cs`, `Services/Implementations/MFAService.cs`, `Views/Account/EnableMFA.cshtml`, `Views/Account/VerifyMFA.cshtml`, `Views/Account/Profile.cshtml`, `Models/ApplicationUser.cs`

### TOTP Engine
- HMAC-SHA1 based TOTP (RFC 6238) with 160-bit random secrets
- Base32 encoding, ±1 time window (90 seconds effective)
- Compatible with Google/Microsoft Authenticator, Authy

### Setup Flow
- User clicks "Enable MFA" on Profile page → QR code displayed via qrcodejs
- Temp secret stored as `MFATempSecret`, OTP verified before activation
- On valid: `MFATempSecret` → `MFASecretKey`, `MFAEnabled = true`
- On invalid: error shown, setup not completed

### Login Flow
- Password succeeds → check `MFAEnabled`: false = normal login, true = redirect to `/Account/VerifyMFA`
- Session stores userId/rememberMe/returnUrl for MFA step
- OTP validated against `MFASecretKey`; on success = `LOGIN_SUCCESS_MFA`
- Non-MFA users completely unaffected

### Disable
- Requires password verification; clears all MFA fields
- Audit logged: `MFA_ENABLED`, `MFA_DISABLED`, `MFA_LOGIN_FAILED`, `MFA_SETUP_FAILED`

### Recovery Codes
- 8 one-time-use 16-char codes generated on MFA activation
- SHA256 hashes stored in `MFARecoveryCodes` (JSON array)
- Can be used instead of TOTP during login — each code consumed after use
- Audit logged as `MFA_RECOVERY_CODE_USED`

### Forced Password Change
- Login with the initial default password triggers redirect to `/Account/ForceChangePassword`
- Requires: current password, new password (8+ chars), confirm new password
- On success: signed in, audit logged (`PASSWORD_CHANGED_FORCED`), redirected to intended destination

---

## 43. Audit Log Viewer Enhancements

**Implemented:** 2026-06-24 | **Files:** `Controllers/AuditController.cs`, `Views/Audit/Index.cshtml`, `Views/Shared/Components/SidebarNav/Default.cshtml`

### Sidebar Access
- "Audit Logs" and "User Actions" added to Admin sidebar section
- Gated by `IsAdminOrSuper` — invisible to other roles
- Existing top navbar dropdown preserved

### Access Control
- `[Authorize(Roles = "Admin,SuperAdmin")]` on controller
- Meta-audit: viewing audit logs logged as `AUDIT_LOG_VIEWED`

### View Enhancements
- Color-coded action badges: FAILED=red, SUCCESS=green, LOGIN=blue
- Failed actions highlighted with `table-danger` row
- CSV export button added

---

## 44. Patient chart
**Files:** `Controllers/Clinical/`, `Services/Clinical/ChartService.cs`

- Banner with allergies, age, ward and warnings on chart, visit, admission, theatre and patient pages
- Allergies, problems, history, vaccinations, vital signs with course, forms, consents, restrictions
- Notes: draft, signature, later changes as a new version with reason
- Confidential charts: named people only; emergency access with reason, logged and reviewed

## 45. Orders, results and alerts
**Files:** `OrderService.cs`, `ResultReviewService.cs`, `DecisionSupportService.cs`

- Orders for laboratory, imaging, medicine and nursing; a nurse's order waits for a doctor
- Every result is answered by a doctor; unanswered critical results are escalated
- Orders, order sets and the release of a nurse's order are also compared with the outpatient prescriptions whose days are not over, in all hospitals of the group; the alert names the day of the prescription
- Built-in checks: recorded allergy, same medicine twice. Everything else comes from rules the hospital enters with a source and a clinician approves
- Continuing in spite of a critical alert needs a reason

## 46. Emergency department
**File:** `EmergencyService.cs`

- Arrival (also unknown patients), triage with the hospital's categories, live board with target times
- Treatment, observation, bed, disposition to ward, home or another hospital; waiting-time report

## 47. Nursing and medicine rounds
**Files:** `NursingService.cs`, `MedicationAdministrationService.cs`

- Assignments, tasks, care plans, fluid balance, handover that must be accepted
- Doses due, wristband and medicine label check, given or not given with reason, second person where required

## 48. Beds, theatre, laboratory quality, imaging, claims, infection control
**File:** `OperationsService.cs`

- Bed reservations, cleaning, closing and history; theatre team and records
- Control runs with limits; a failed run is shown; import of analyser files, results still need a signature
- Imaging steps from request to authorised report; link to the image archive
- Claims move only along allowed steps, with amounts and history
- Infection cases with isolation and notice to the care team

## 49. Purchasing and roster
**File:** `SupplyAndRosterService.cs`

- Request → approval → order → receipt into stock; nobody approves an own request; transfers between hospitals
- Shifts and roster; a person who is already planned is left out and named; staff see their own shifts

## 50. Specialist services
**Files:** `ClinicalFormCatalog.cs`, `Views/Specialty`

- Nine programmes with cases, review dates and forms. The forms record findings; they calculate nothing and advise nothing

## 51. Scheduled reports
**File:** `ScheduledReportRunner.cs`

- Daily, weekly, monthly, quarterly or yearly report about the last completed period, for the hospital of the owner
- Archive with download for the owner and SuperAdmins; a notice without figures by mail

## 52. When the licence expires
**File:** `Extensions/LicenseContinuity.cs`

- Pages needed for patients stay open for people who treat or register patients, with a red notice
- Administration, finance, reports and settings close until renewal. A SuperAdmin can always renew

---

## 53. Medicine reference and alert rules

**Files:** `Services/Clinical/MedicineReferenceService.cs`, `RuleGovernanceService.cs`, `DecisionSupportService.cs`

- Import of a licensed edition with source, licence and date. A second person approves it. The program supplies no medical content
- Medicines of the hospital are linked to the reference; only links that were confirmed count
- Alert rules have versions, tests, an approving authority, effective and review dates, and can be set back
- Allergies keep who verified them and every change

## 54. FHIR interface

**Files:** `Controllers/Integration/FhirController.cs`, `Services/Integration/FhirService.cs`, `FhirMapper.cs`

- R4, reading only, 14 kinds of resources. Each program has its own access for one hospital, with an end date
- Confidential charts are never given out. Every request is in the audit log
- Guide: [FHIR_API_GUIDE.md](../integrations/FHIR_API_GUIDE.md)

## 55. Laboratory analysers and image archive

**Files:** `Services/Integration/LabDeviceService.cs`, `LabDeviceListener.cs`, `AnalyserFormats.cs`, `PacsService.cs`

- HL7 v2, ASTM and CSV over the network, a folder or upload. Codes and units are matched per device; repeats are recognised
- Messages that do not fit wait in a list. A pathologist signs every result
- DICOMweb: studies and series of the patient, preview, link to the viewer

## 56. Video consultations

**Files:** `Services/Integration/TelemedicineService.cs`, `Controllers/LiveConsultationController.cs`, `wwwroot/js/video-room.js`

- Consent, waiting room, video room for doctor and patient, summary released to the patient, follow-up
- Nothing is recorded. Calls over the internet need a TURN server

## 57. Online payments

**Files:** `Services/Integration/OnlinePaymentService.cs`, `Services/Implementations/PaymentGatewayService.cs`, `BillingService.cs`

- The patient pays on the page of the provider; card details never reach the program
- Booked once, after the server asked the provider. Doubtful payments wait for a person. Refunds and comparison with the statement
- A payment is never more than is owed, also with two cashiers at once

## 58. Claim files

**Files:** `Services/Integration/ClaimExchangeService.cs`, `Controllers/Clinical/DepartmentControllers.cs`

- Checks before sending, file per insurer (CSV or XML), record of sending, reading of answers, settlement on the bill, resubmission

## 59. Record of changes, form protection, long lists

**Files:** `Extensions/SaveAudit.cs`, `PostedRecordRules.cs`, `Paging.cs`, `Services/Implementations/ListIndexes.cs`

- Every saving action of a signed-in person leaves an audit entry: page, kind and number of the record
- A form changes only the fields it shows
- Lists come in pages from the database; forms find a patient by name, number or phone

## Added in version 2.2

| Function | Where |
|---|---|
| Sign-on with the hospital's identity provider (OpenID Connect) | Connections, [guide](../security/SSO_CONFIGURATION_GUIDE.md) |
| Android app for patients and staff, own devices page | `mobile/`, `Controllers/Api`, My Devices, [guide](../mobile/MOBILE_USER_GUIDE.md) |
| Planned, checked backups | Security & Backups, [operation](../operations/BACKUP_AND_RECOVERY.md) |
| Triage scale with draft, second approval and versions | Emergency, Triage Scale |
| Results reach patients after signature only | Patient portal, app |
| Spanish, French and Arabic (from right to left) with approval of clinical words | Languages, [state](../localization/TRANSLATION_STATUS.md) |
| Clear message with a way back when the database refuses an entry | Every form |
