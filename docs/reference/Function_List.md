# MedyxHMS function list

> Generated from the code with `node tests/browser/guides/reference.js`. Change the code or the generator, not this file.

## Pages and actions

A page address is `/Controller/Action`. Addresses of the patient portal start with `/PatientPortal`.

### AccountController

**File:** `Controllers/AccountController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Register` | GET | without signing in | GET / without signing in / Display user registration form |
| `Register` | POST | without signing in | GET / without signing in / Display user registration form |
| `Login` | GET | without signing in | GET / without signing in / Display login page |
| `ValidateCredentials` | POST | without signing in | POST / without signing in / AJAX: validate email/password & return user roles |
| `Login` | POST | without signing in | GET / without signing in / Display login page |
| `Logout` | POST | – | POST / – / Sign out user, end session |
| `LicenseExpired` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Display license-expired page |
| `RequestLicenseFile` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Email SuperAdmins license renewal request |
| `AccessDenied` | GET | without signing in | GET / without signing in / Display access-denied page |
| `Profile` | GET | – | GET / – / Display user profile with picture upload |
| `UpdateProfile` | POST | – | POST / – / POST /Account/UpdateProfile – personal details from My Profile (e-mail, user name and roles stay with the administrators). |
| `UploadProfileImage` | POST | – | POST / – / Upload profile picture (JPG/PNG, 2MB max) |
| `DeleteProfileImage` | POST | – | POST / – / Remove profile picture |
| `EnableMFA` | GET | – | GET / – / Show QR code for MFA setup |
| `CompleteMFASetup` | POST | – | POST / – / Verify OTP and enable MFA |
| `DisableMFA` | POST | – | POST / – / Disable MFA after password verification |
| `VerifyMFA` | GET | without signing in | GET / without signing in / Show MFA code entry during login |
| `VerifyMFA` | POST | without signing in | GET / without signing in / Show MFA code entry during login |
| `TestMFA` | POST | – | POST / – / AJAX: test OTP code validity |
| `ForceChangePassword` | GET | without signing in | GET / without signing in / Show forced password change page |
| `ForceChangePassword` | POST | without signing in | GET / without signing in / Show forced password change page |

### AccountsApprovalController

**File:** `Controllers/AccountsApprovalController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List pending/approved/rejected account requests |
| `Approve` | POST | – | POST / – / Approve pending account & activate user |
| `Reject` | POST | – | POST / – / Reject pending account |
| `Passwords` | GET | – | GET / – / Admin password management list |
| `ResetPassword` | GET | – | GET / – / Show password reset form |
| `ResetPassword` | POST | – | GET / – / Show password reset form |

### AmbulanceController

**File:** `Controllers/AmbulanceController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List all ambulance vehicles |
| `Create` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show vehicle create form |
| `Create` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show vehicle create form |
| `Edit` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show vehicle edit form |
| `Edit` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show vehicle edit form |
| `Dispatches` | GET | – | GET / – / List ambulance dispatches |
| `Dispatch` | GET | – | GET / – / Show dispatch form |
| `Dispatch` | POST | – | GET / – / Show dispatch form |
| `MarkReturned` | POST | – | POST / – / Mark dispatch as returned |

### AppController

**File:** `Controllers/AppController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | POST | – | POST / – / Mobile API v1: return app config |
| `Config` | GET | – | GET / – / Mobile API v2: return extended app config |

### AppointmentController

**File:** `Controllers/AppointmentController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List appointments with filters |
| `Export` | GET | – | GET / – / Export appointments to CSV/PDF |
| `Calendar` | GET | – | GET / – / Weekly calendar view |
| `Dashboard` | GET | – | GET / – / Appointment KPI dashboard |
| `ThermalSlip` | GET | – | GET / – / Shows: thermal slip |
| `Details` | GET | – | GET / – / Appointment detail view |
| `Create` | GET | – | GET / – / Show create form |
| `Create` | POST | – | GET / – / Show create form |
| `Edit` | GET | – | GET / – / Show edit form |
| `Edit` | POST | – | GET / – / Show edit form |
| `UpdateStatus` | GET | – | GET / – / Shows: update status |
| `UpdateStatus` | POST | – | GET / – / Shows: update status |
| `Delete` | POST | – | POST / – / Saves: delete |

### AttendanceController

**File:** `Controllers/AttendanceController.cs` · **Roles:** Admin, SuperAdmin, Staff, Nurse, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View attendance records |
| `MarkAttendance` | POST | – | POST / – / Manually mark attendance |
| `CheckIn` | POST | – | POST / – / Self-service check-in |
| `CheckOut` | POST | – | POST / – / Self-service check-out |

### AuditController

**File:** `Controllers/AuditController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View audit log entries |
| `Details` | GET | – | GET / – / View single audit log detail |
| `UserActions` | GET | – | GET / – / View user action logs |

### BedManagementController

**File:** `Controllers/BedManagementController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Radiologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Bed overview grid with summary stats |
| `Assign` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / Assign bed to patient |
| `Release` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / Release bed from patient |
| `Transfer` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / Transfer patient between beds |
| `SetStatus` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / Manually set bed status |
| `ChangeStatus` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / ── POST /BedManagement/ChangeStatus (right-click menu on a bed) ── Statuses: Available, Occupied (needs a patient), Cleaning, Maintenance, Blocked ("Maint./Blocked"). |
| `GetBedsApi` | GET | – | GET / – / REST API: return all beds |
| `AssignBedApi` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / REST API: assign bed |
| `ReleaseBedApi` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / REST API: release bed |
| `TransferBedApi` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / REST API: transfer bed |
| `UpdateBedStatusApi` | POST | SuperAdmin, Admin, Nurse | POST / BedManagementManageRoles / REST API: update bed status |
| `Create` | GET | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Show bed creation form |
| `Create` | POST | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Show bed creation form |
| `Edit` | GET | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Show bed edit form |
| `Edit` | POST | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Show bed edit form |
| `Wards` | GET | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / ── Wards (per hospital) ──────────────────────────────── |
| `CreateWard` | GET | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Shows: create ward |
| `CreateWard` | POST | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Shows: create ward |
| `EditWard` | GET | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Shows: edit ward |
| `EditWard` | POST | SuperAdmin, Admin, Nurse | GET / BedManagementManageRoles / Shows: edit ward |

### BillingController

**File:** `Controllers/BillingController.cs` · **Roles:** Admin, SuperAdmin, Staff, Accountant, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List bills with pagination & filter |
| `Export` | GET | – | GET / – / Export bills to CSV/PDF |
| `DownloadReceipt` | GET | – | GET / – / Download bill PDF receipt |
| `ThermalReceipt` | GET | – | GET / – / Shows: thermal receipt |
| `ThermalPaymentReceipt` | GET | – | GET / – / Shows: thermal payment receipt |
| `Details` | GET | – | GET / – / View bill details |
| `Create` | GET | – | GET / – / Show bill creation form |
| `Create` | POST | – | GET / – / Show bill creation form |
| `Pay` | GET | – | GET / – / Show payment form |
| `Pay` | POST | – | GET / – / Show payment form |
| `GatewaySettings` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / View payment gateway config |
| `GatewaySettings` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / View payment gateway config |
| `Checkout` | GET | – | GET / – / Initiate online payment |
| `GatewayReturn` | GET | without signing in | GET / without signing in / Handle gateway callback |
| `GatewayCallback` | POST | without signing in | POST / without signing in / Handle gateway webhook |

### BirthDeathController

**File:** `Controllers/BirthDeathController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List birth records |
| `CreateBirth` | GET | – | GET / – / Show birth record form |
| `CreateBirth` | POST | – | GET / – / Show birth record form |
| `BirthDetails` | GET | – | GET / – / View birth record details |
| `Deaths` | GET | – | GET / – / List death records |
| `CreateDeath` | GET | – | GET / – / Show death record form |
| `CreateDeath` | POST | – | GET / – / Show death record form |
| `DeathDetails` | GET | – | GET / – / View death record details |

### BloodBankController

**File:** `Controllers/BloodBankController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View blood inventory & issue history |
| `UpdateInventory` | POST | – | POST / – / Upsert blood group stock |
| `Issue` | GET | – | GET / – / Show blood issue form |
| `Issue` | POST | – | GET / – / Show blood issue form |

### CertificateController

**File:** `Controllers/CertificateController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Radiologist, Staff

Certificates & ID Cards module controller. Accessible to all non-Patient roles: Admin, SuperAdmin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, Staff, LabTechnician, Radiologist. Patient role is blocked by the [Authorize] gate.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View certificates & ID cards |
| `Birth` | GET | – | GET / – / Birth certificate page |
| `CreateBirth` | POST | – | POST / – / Generate birth certificate |
| `Death` | GET | – | GET / – / Death certificate page |
| `CreateDeath` | POST | – | POST / – / Generate death certificate |
| `GenerateCertificate` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show staff certificate form |
| `GenerateCertificate` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show staff certificate form |
| `GenerateIdCard` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show ID card form |
| `GenerateIdCard` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show ID card form |

### ChatbotAdminController

**File:** `Controllers/ChatbotAdminController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `RefreshHelp` | POST | – | POST / – / Reads the help files again, for example after a topic was changed on the server. |
| `Settings` | GET | – | GET / – / View chatbot admin settings |
| `Settings` | POST | – | GET / – / View chatbot admin settings |
| `Analytics` | GET | – | GET / – / View chatbot analytics |
| `Escalations` | GET | – | GET / – / View escalation queue |
| `ResolveEscalation` | POST | – | POST / – / Resolve escalation |

### ChatbotController

**File:** `Controllers/ChatbotController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | without signing in | GET / without signing in / Chatbot interface page |
| `State` | GET | without signing in | GET / without signing in / What the window needs when it is opened: terms if they were not accepted yet, languages and first questions. |
| `AskJson` | POST | without signing in | POST / without signing in / AJAX: send prompt, get JSON |
| `History` | GET | – | GET / – / Shows: history |
| `Sessions` | GET | – | GET / – / Shows: sessions |
| `AcceptConsent` | POST | – | POST / – / Record consent |
| `Forget` | POST | – | POST / – / Deletes the person's own conversations and withdraws the consent. |
| `SubmitFeedback` | POST | – | POST / – / Submit chatbot feedback |
| `Escalate` | POST | – | POST / – / Escalate to human |

### PatientLookupController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Search used by the patient pickers: name, patient number or phone, at most 15 matches.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |

### ClinicalChartController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist

── Chart ────────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Chart` | GET | – | GET / – / Shows: chart |
| `EmergencyAccess` | GET | – | GET / – / Shows: emergency access |
| `EmergencyAccess` | POST | Doctor, Nurse | GET / – / Shows: emergency access |
| `AccessReview` | GET | SuperAdmin, Admin | GET / AppRoles.Managers / Shows: access review |
| `ReviewAccess` | POST | SuperAdmin, Admin | POST / AppRoles.Managers / Saves: review access |
| `Restrict` | POST | – | POST / – / Saves: restrict |
| `AddAllergy` | POST | – | POST / – / Saves: add allergy |
| `AllergyStatus` | POST | – | POST / – / Saves: allergy status |
| `AddProblem` | POST | – | POST / – / Saves: add problem |
| `ProblemStatus` | POST | – | POST / – / Saves: problem status |
| `AddHistory` | POST | – | POST / – / Saves: add history |
| `AddImmunization` | POST | – | POST / – / Saves: add immunization |
| `InError` | POST | – | POST / – / Saves: in error |
| `AddVitals` | POST | – | POST / – / Saves: add vitals |
| `StrikeVitals` | POST | – | POST / – / Saves: strike vitals |
| `AddConsent` | POST | – | POST / – / Saves: add consent |
| `AddNote` | POST | – | POST / – / Saves: add note |
| `Note` | GET | – | GET / – / Shows: note |
| `AmendNote` | POST | – | POST / – / Saves: amend note |
| `Form` | GET | – | GET / – / Shows: form |
| `SaveForm` | POST | – | POST / – / Saves: save form |
| `FormEntry` | GET | – | GET / – / Shows: form entry |

### OrdersController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist, Pharmacist

── Orders ───────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Create` | GET | Doctor, Nurse | GET / ClinicalRoles.Clinicians / Shows: create |
| `Create` | POST | Doctor, Nurse | GET / ClinicalRoles.Clinicians / Shows: create |
| `Details` | GET | – | GET / – / Shows: details |
| `Authorise` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: authorise |
| `Reject` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: reject |
| `Cancel` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: cancel |
| `Complete` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: complete |

### EmarController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist

── eMAR ─────────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Chart` | GET | – | GET / – / Shows: chart |
| `Record` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: record |
| `Stop` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: stop |
| `Verify` | POST | Pharmacist | POST / Pharmacist / Saves: verify |
| `Labels` | GET | – | GET / – / Wristband and dose labels with barcodes for bedside scanning. |

### ResultsController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist

── Results ──────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Acknowledge` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: acknowledge |

### DecisionSupportController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist

── Alerts and rules ─────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Answer` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: answer |
| `Rules` | GET | – | GET / – / Shows: rules |
| `AddRule` | POST | SuperAdmin, Admin, Doctor | POST / SuperAdmin, Admin, Doctor / Saves: add rule |
| `ValidateRule` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: validate rule |
| `SwitchOffRule` | POST | SuperAdmin, Admin, Doctor | POST / SuperAdmin, Admin, Doctor / Saves: switch off rule |

### BedFlowController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Reserve` | POST | SuperAdmin, Admin, Doctor, Nurse | POST / ClinicalRoles.Ward / Saves: reserve |
| `EndReservation` | POST | SuperAdmin, Admin, Doctor, Nurse | POST / ClinicalRoles.Ward / Saves: end reservation |

### TheatreRecordsController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Operation` | GET | – | GET / – / Shows: operation |
| `AddMember` | POST | – | POST / – / Saves: add member |
| `RemoveMember` | POST | – | POST / – / Saves: remove member |

### LabQualityController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, LabTechnician, Pathologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `AddRun` | POST | – | POST / – / Saves: add run |
| `Import` | POST | – | POST / – / Saves: import |

### ImagingController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Staff, Doctor, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Study` | GET | – | GET / – / Shows: study |
| `Schedule` | POST | – | POST / – / Saves: schedule |
| `Move` | POST | – | POST / – / Saves: move |
| `Authorise` | POST | Radiologist | POST / Radiologist / Saves: authorise |
| `Link` | POST | – | POST / – / Saves: link |

### ClaimsController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Accountant, Staff, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Details` | GET | – | GET / – / Shows: details |
| `Move` | POST | – | POST / – / Saves: move |

### InfectionControlController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pathologist, LabTechnician

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Report` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: report |
| `Update` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: update |
| `Indicators` | GET | SuperAdmin, Admin, Doctor | GET / AppRoles.Managers + , Doctor / Indicators calculated from the records of a period. |

### EmergencyController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Board` | GET | – | GET / – / The board without the page around it; the dashboard loads it again every 20 seconds. |
| `Register` | GET | – | GET / – / Shows: register |
| `Register` | POST | – | GET / – / Shows: register |
| `Details` | GET | – | GET / – / Shows: details |
| `Triage` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: triage |
| `StartTreatment` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: start treatment |
| `Observe` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: observe |
| `AssignBed` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: assign bed |
| `Discharge` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: discharge |
| `Transfer` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: transfer |
| `Left` | POST | – | POST / – / Saves: left |
| `Admit` | POST | ClinicalRoles.Doctor | POST / ClinicalRoles.Doctor / Saves: admit |
| `Categories` | GET | SuperAdmin, Admin | GET / AppRoles.Managers / Shows: categories |
| `SaveCategory` | POST | SuperAdmin, Admin | POST / AppRoles.Managers / Saves: save category |
| `Report` | GET | SuperAdmin, Admin, Doctor, Nurse | GET / ClinicalRoles.Ward / Shows: report |

### NursingController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Patient` | GET | – | GET / – / Shows: patient |
| `Assign` | POST | – | POST / – / Saves: assign |
| `AddTask` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: add task |
| `FinishTask` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: finish task |
| `AddPlan` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: add plan |
| `EvaluatePlan` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: evaluate plan |
| `AddFluid` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: add fluid |
| `StrikeFluid` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: strike fluid |
| `AddHandover` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: add handover |
| `AcceptHandover` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: accept handover |

### RosterController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Mine` | GET | – | GET / – / Shows: mine |
| `Plan` | POST | SuperAdmin, Admin | POST / AppRoles.Managers / Saves: plan |
| `Remove` | POST | SuperAdmin, Admin | POST / AppRoles.Managers / Saves: remove |
| `SaveShift` | POST | SuperAdmin, Admin | POST / AppRoles.Managers / Saves: save shift |

### ProcurementController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `RequestItems` | POST | – | POST / – / Saves: request items |
| `Decide` | POST | Buyers | POST / Buyers / Saves: decide |
| `Order` | GET | Buyers | GET / Buyers / Shows: order |
| `Order` | POST | Buyers | GET / Buyers / Shows: order |
| `OrderDetails` | GET | Buyers | GET / Buyers / Shows: order details |
| `Bill` | POST | Buyers | POST / Buyers / Saves: bill |
| `CancelOrder` | POST | Buyers | POST / Buyers / Saves: cancel order |
| `Transfers` | GET | Buyers | GET / Buyers / Shows: transfers |
| `Transfer` | POST | Buyers | POST / Buyers / Saves: transfer |
| `Expiry` | GET | – | GET / – / Medicines and received batches that expire soon. |

### SpecialtyController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Open` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: open |
| `Case` | GET | – | GET / – / Shows: case |
| `Update` | POST | Doctor, Nurse | POST / ClinicalRoles.Clinicians / Saves: update |
| `Charge` | POST | – | POST / – / Saves: charge |

### CmsController

**File:** `Controllers/CmsController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List CMS pages |
| `IndexExport` | GET | – | GET / – / Export CMS pages |
| `CreatePage` | GET | – | GET / – / Show page creation form |
| `CreatePage` | POST | – | GET / – / Show page creation form |
| `EditPage` | GET | – | GET / – / Show page edit form |
| `EditPage` | POST | – | GET / – / Show page edit form |
| `DeletePage` | POST | – | POST / – / Delete CMS page |
| `Notices` | GET | – | GET / – / List CMS notices |
| `NoticesExport` | GET | – | GET / – / Export notices |
| `CreateNotice` | GET | – | GET / – / Show notice creation form |
| `CreateNotice` | POST | – | GET / – / Show notice creation form |
| `EditNotice` | GET | – | GET / – / Show notice edit form |
| `EditNotice` | POST | – | GET / – / Show notice edit form |
| `DeleteNotice` | POST | – | POST / – / Delete CMS notice |
| `Menu` | GET | – | GET / – / List CMS menu items |
| `MenuExport` | GET | – | GET / – / Export menu |
| `CreateMenuItem` | GET | – | GET / – / Show menu item form |
| `CreateMenuItem` | POST | – | GET / – / Show menu item form |
| `DeleteMenuItem` | POST | – | POST / – / Delete menu item |
| `NotificationSettings` | GET | – | GET / – / View CMS notification config |
| `NotificationSettings` | POST | – | GET / – / View CMS notification config |
| `SendTestSms` | POST | – | POST / – / Saves: send test sms |
| `SendTestEmail` | POST | – | POST / – / Saves: send test email |
| `RunSmtpHealthCheck` | POST | – | POST / – / Saves: run smtp health check |
| `ClearNotificationTestHistory` | POST | – | POST / – / Saves: clear notification test history |
| `DeliveryLogs` | GET | – | GET / – / Shows: delivery logs |
| `DeliveryLogsExport` | GET | – | GET / – / Shows: delivery logs export |
| `AppointmentRequests` | GET | – | GET / – / Shows: appointment requests |
| `AppointmentRequestsExport` | GET | – | GET / – / Shows: appointment requests export |
| `ReviewDuplicates` | GET | – | GET / – / Shows: review duplicates |
| `ReviewDuplicatesExport` | GET | – | GET / – / Shows: review duplicates export |
| `UpdateRequestStatus` | POST | – | POST / – / Saves: update request status |

### DashboardController

**File:** `Controllers/DashboardController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main dashboard with KPIs & charts |
| `Admin` | GET | – | GET / – / Admin dashboard |
| `Patient` | GET | – | GET / – / Patient-focused dashboard |
| `Appointment` | GET | – | GET / – / Appointment-focused dashboard |
| `Billing` | GET | – | GET / – / Billing-focused dashboard |

### DischargeController

**File:** `Controllers/DischargeController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / GET /Discharge – discharge reports of all patients (choose a patient or search by name) and patients still admitted. |
| `Patient` | GET | – | GET / – / GET /Discharge/Patient?admissionId=5 – the Discharge Patient form. |
| `Patient` | POST | – | GET / – / GET /Discharge/Patient?admissionId=5 – the Discharge Patient form. |
| `Details` | GET | – | GET / – / GET /Discharge/Details/5 – the report as it prints, with Download PDF, Print and Complete. |
| `ForAdmission` | GET | – | GET / – / GET /Discharge/ForAdmission/5 – the report of an admission (created for older discharges without one). |
| `Edit` | GET | – | GET / – / Shows: edit |
| `Edit` | POST | – | GET / – / Shows: edit |
| `Reopen` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: reopen |
| `Download` | GET | – | GET / – / GET /Discharge/Download/5 – PDF with the hospital letterhead and logo. |

### DownloadCenterController

**File:** `Controllers/DownloadCenterController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List downloadable files |
| `Upload` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show upload form |
| `Upload` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show upload form |
| `Download` | GET | – | GET / – / Download file & increment counter |
| `Delete` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Delete file |

### EquipmentController

**File:** `Controllers/EquipmentController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Equipment register: assets of the active hospital with preventive-maintenance and calibration schedules, due/overdue alerts and service history. All staff can view the register and report a fault; Admin/SuperAdmin manage assets and record services.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Details` | GET | – | GET / – / Shows: details |
| `Create` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Create` | POST | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Edit` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: edit |
| `LogService` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Record maintenance, calibration, repair or inspection; updates the schedule and status. |
| `ReportFault` | POST | – | POST / – / Any staff member can report a fault; the device is marked out of service until it is repaired. |

### FrontOfficeController

**File:** `Controllers/FrontOfficeController.cs` · **Roles:** Admin, SuperAdmin, Staff, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Front office dashboard |
| `Visitors` | GET | – | GET / – / Visitor log |
| `AddVisitor` | POST | – | POST / – / Log visitor |
| `CheckOutVisitor` | POST | – | POST / – / Check out visitor |
| `Complaints` | GET | – | GET / – / View complaints |
| `AddComplaint` | POST | – | POST / – / Register complaint |
| `UpdateComplaintStatus` | POST | – | POST / – / Update complaint status |
| `DispatchReceive` | GET | – | GET / – / View dispatch/receive records |
| `AddDispatchReceive` | POST | – | POST / – / Add dispatch/receive record |

### HomeController

**File:** `Controllers/HomeController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Home/landing page |
| `Privacy` | GET | – | GET / – / Privacy policy page |
| `Error` | GET | – | GET / – / Error page |
| `HttpStatus` | GET | – | GET / – / Re-executed by UseStatusCodePagesWithReExecute for empty 4xx/5xx page responses. |

### HospitalController

**File:** `Controllers/HospitalController.cs`

Multi-hospital (branches of one group): hospital list, staff access and the hospital switcher.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Main page of this area |
| `Create` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Adding hospitals to the group is for SuperAdmins. |
| `Create` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Adding hospitals to the group is for SuperAdmins. |
| `Edit` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: edit |
| `Access` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: access |
| `Access` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: access |
| `UserAccess` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: user access |
| `UserAccess` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: user access |
| `Switch` | POST | – | POST / – / Saves: switch |

### InternalAuditController

**File:** `Controllers/InternalAuditController.cs` · **Roles:** SuperAdmin, Admin

Internal audit programme: plan audits, record findings, raise CAPA from findings, complete with a summary.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Create` | GET | – | GET / – / Shows: create |
| `Create` | POST | – | GET / – / Shows: create |
| `Details` | GET | – | GET / – / Shows: details |
| `Start` | POST | – | POST / – / Saves: start |
| `AddFinding` | POST | – | POST / – / Saves: add finding |
| `Complete` | POST | – | POST / – / Saves: complete |

### InventoryController

**File:** `Controllers/InventoryController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List inventory items |
| `Create` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show item creation form |
| `Create` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show item creation form |
| `Edit` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show item edit form |
| `Edit` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show item edit form |
| `Transactions` | GET | – | GET / – / List inventory transactions |
| `AddTransaction` | GET | – | GET / – / Show transaction form |
| `AddTransaction` | POST | – | GET / – / Show transaction form |
| `Consume` | GET | – | GET / – / Shows: consume |
| `Consume` | POST | – | GET / – / Shows: consume |
| `Consumption` | GET | – | GET / – / Consumption report: stock issued by department and patient, with cost value. |
| `LowStock` | GET | – | GET / – / View low stock items |

### IPDController

**File:** `Controllers/IPDController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List IPD admissions with filters |
| `Dashboard` | GET | – | GET / – / Shows: dashboard |
| `Details` | GET | – | GET / – / IPD admission detail |
| `Create` | GET | Admin, SuperAdmin, Doctor, Staff, Nurse | GET / Admin, SuperAdmin, Doctor, Staff, Nurse / Show admission form |
| `Create` | POST | Admin, SuperAdmin, Doctor, Staff, Nurse | GET / Admin, SuperAdmin, Doctor, Staff, Nurse / Show admission form |
| `Edit` | GET | Admin, SuperAdmin, Doctor, Staff | GET / Admin, SuperAdmin, Doctor, Staff / Show admission edit form |
| `Edit` | POST | Admin, SuperAdmin, Doctor, Staff | GET / Admin, SuperAdmin, Doctor, Staff / Show admission edit form |
| `Discharge` | POST | Admin, SuperAdmin, Doctor, Nurse | POST / Admin, SuperAdmin, Doctor, Nurse / Discharge patient, generate bill |
| `DischargeImmediately` | GET | – | GET / – / Former one-click discharge; replaced by Discharge Patient (DischargeController) and not routed. |
| `GetAvailableBedsForWard` | GET | – | GET / – / AJAX: available beds |
| `GetPatientMedicalHistory` | GET | – | GET / – / AJAX: patient history |

### LabController

**File:** `Controllers/LabController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, LabTechnician, Pathologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List lab tests |
| `Dashboard` | GET | – | GET / – / Shows: dashboard |
| `CreateTest` | GET | – | GET / – / Show test creation form |
| `CreateTest` | POST | – | GET / – / Show test creation form |
| `EditTest` | GET | – | GET / – / Show test edit form |
| `EditTest` | POST | – | GET / – / Show test edit form |
| `DeleteTest` | POST | – | POST / – / Delete lab test |
| `Results` | GET | – | GET / – / List lab results |
| `OrderTest` | GET | – | GET / – / Show test order form |
| `OrderTest` | POST | – | GET / – / Show test order form |
| `ResultDetails` | GET | – | GET / – / View lab result detail |
| `EditResult` | GET | – | GET / – / Show result edit form |
| `EditResult` | POST | – | GET / – / Show result edit form |
| `UpdateResultStatus` | POST | – | POST / – / Update result status (AJAX) |
| `DeleteResult` | POST | – | POST / – / Delete lab result |
| `Samples` | GET | – | GET / – / Worklist by stage: awaiting collection, collected, received (awaiting result), awaiting sign-off, signed off, rejected. |
| `Scan` | GET | – | GET / – / Barcode scanners type the code followed by Enter: find the order by accession or order number. |
| `PrintLabel` | GET | – | GET / – / Specimen label (50 x 25 mm) with the accession barcode, for label printers. |
| `LabelPrinted` | POST | – | POST / – / Called by the label page after the print dialog closes: records the label print in the chain of custody. |
| `CollectSample` | POST | – | POST / – / Saves: collect sample |
| `ReceiveSample` | POST | – | POST / – / Saves: receive sample |
| `RejectSample` | POST | – | POST / – / Saves: reject sample |
| `SignOff` | POST | Pathologist | POST / LabTraceabilityService.SignOffRole / Electronic sign-off by the logged-in pathologist, confirmed by re-entering the password. |
| `RevokeSignOff` | POST | Pathologist | POST / LabTraceabilityService.SignOffRole / Withdraws a sign-off so that a result can be corrected; the reason is kept in the chain of custody. |
| `GetPatientLabResults` | GET | – | GET / – / AJAX: patient lab results |
| `GetPendingCount` | GET | – | GET / – / AJAX: pending test count |
| `GetTestsByCategory` | GET | – | GET / – / AJAX: tests by category |

### LeaveController

**File:** `Controllers/LeaveController.cs` · **Roles:** Admin, SuperAdmin, Staff, Nurse, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List leave requests |
| `CreateRequest` | GET | – | GET / – / Shows: create request |
| `CreateRequest` | POST | – | GET / – / Shows: create request |
| `UpdateStatus` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Approve/reject leave |
| `Types` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Manage leave types |
| `CreateType` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Create leave type |
| `Balances` | GET | – | GET / – / View leave balances |

### LicenseController

**File:** `Controllers/LicenseController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin | GET / SuperAdmin / View license status & history |
| `ExportEntitlementMatrix` | GET | SuperAdmin | GET / SuperAdmin / Export module entitlement CSV |
| `SavePublicKey` | POST | SuperAdmin | POST / SuperAdmin / Save RSA public key |
| `Upload` | POST | SuperAdmin | POST / SuperAdmin / Upload signed license file |
| `LoadFromFile` | POST | SuperAdmin | POST / SuperAdmin / Load license from disk |
| `Renew` | POST | SuperAdmin | POST / SuperAdmin / Renew license |
| `SendReminder` | POST | SuperAdmin | POST / SuperAdmin / Force-send license reminder |
| `Expired` | GET | – | GET / – / Display license-expired page |
| `FeatureLocked` | GET | – | GET / – / Display feature-locked page |

### LiveConsultationController

**File:** `Controllers/LiveConsultationController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List consultation sessions |
| `Schedule` | GET | – | GET / – / Show scheduling form |
| `Schedule` | POST | – | GET / – / Show scheduling form |
| `Details` | GET | – | GET / – / View session details |
| `UpdateStatus` | POST | – | POST / – / Update session status |
| `Cancel` | POST | – | POST / – / Cancel session |

### MessagingController

**File:** `Controllers/MessagingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View inbox |
| `Sent` | GET | – | GET / – / View sent messages |
| `Compose` | GET | – | GET / – / Show compose form |
| `Compose` | POST | – | GET / – / Show compose form |
| `Read` | GET | – | GET / – / Read message |
| `Delete` | POST | – | POST / – / Delete message |
| `Broadcast` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show broadcast form |
| `Broadcast` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show broadcast form |
| `UnreadCount` | GET | – | GET / – / Shows: unread count |

### ModuleManagementController

**File:** `Controllers/ModuleManagementController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin | GET / SuperAdmin / View module management |
| `ToggleGlobal` | POST | SuperAdmin | POST / SuperAdmin / SuperAdmin AJAX: toggle a module's global enabled state. |
| `Users` | GET | SuperAdmin | GET / SuperAdmin / View user module access |
| `UserAccess` | GET | SuperAdmin | GET / SuperAdmin / Shows the module access grid for a specific user. |
| `SetUserAccess` | POST | SuperAdmin | POST / SuperAdmin / SuperAdmin AJAX: set per-user module access. |

### NotificationsController

**File:** `Controllers/NotificationsController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / View notifications |
| `UnreadCount` | GET | – | GET / – / Shows: unread count |
| `MarkRead` | POST | – | POST / – / Saves: mark read |
| `MarkAllRead` | POST | – | POST / – / Saves: mark all read |
| `Delete` | POST | – | POST / – / Saves: delete |

### OPDController

**File:** `Controllers/OPDController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List OPD visits with filters |
| `Dashboard` | GET | – | GET / – / Shows: dashboard |
| `ThermalSlip` | GET | – | GET / – / Shows: thermal slip |
| `Details` | GET | – | GET / – / View OPD visit details |
| `Create` | GET | – | GET / – / Show OPD visit form |
| `Create` | POST | – | GET / – / Show OPD visit form |
| `Edit` | GET | – | GET / – / Show edit form |
| `Edit` | POST | – | GET / – / Show edit form |
| `Delete` | POST | – | POST / – / Saves: delete |
| `GetPatientDetails` | GET | – | GET / – / AJAX endpoints for dynamic content |
| `GetDoctorSchedule` | GET | – | GET / – / Shows: get doctor schedule |

### OperationTheatreController

**File:** `Controllers/OperationTheatreController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List OT schedules |
| `Details` | GET | – | GET / – / View OT case details |
| `Create` | GET | – | GET / – / Show OT case form |
| `Create` | POST | – | GET / – / Show OT case form |
| `Edit` | GET | – | GET / – / Show edit form |
| `Edit` | POST | – | GET / – / Show edit form |
| `UpdateStatus` | POST | – | POST / – / Saves: update status |
| `Availability` | GET | – | GET / – / Shows: availability |
| `Theatres` | GET | – | GET / – / Shows: theatres |
| `TheatreDetails` | GET | – | GET / – / Shows: theatre details |
| `TheatreCreate` | GET | SuperAdmin, Admin | GET / ManageRoles / Shows: theatre create |
| `TheatreCreate` | POST | SuperAdmin, Admin | GET / ManageRoles / Shows: theatre create |
| `TheatreEdit` | GET | SuperAdmin, Admin | GET / ManageRoles / Shows: theatre edit |
| `TheatreEdit` | POST | SuperAdmin, Admin | GET / ManageRoles / Shows: theatre edit |
| `ToggleTheatre` | POST | SuperAdmin, Admin | POST / ManageRoles / Saves: toggle theatre |
| `AddBlock` | POST | SuperAdmin, Admin | POST / ManageRoles / Saves: add block |
| `RemoveBlock` | POST | SuperAdmin, Admin | POST / ManageRoles / Saves: remove block |

### PatientController

**File:** `Controllers/PatientController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List patients with search & pagination |
| `Export` | GET | – | GET / – / Shows: export |
| `Details` | GET | – | GET / – / View patient details |
| `Create` | GET | – | GET / – / Show patient creation form |
| `Create` | POST | – | GET / – / Show patient creation form |
| `Edit` | GET | – | GET / – / Show edit form |
| `Edit` | POST | – | GET / – / Show edit form |
| `Delete` | GET | – | GET / – / Delete patient |
| `DeleteConfirmed` | POST | – | POST / – / Saves: delete confirmed |
| `InsuranceList` | GET | Receptionist, Admin, SuperAdmin | GET / Receptionist, Admin, SuperAdmin / Shows: insurance list |
| `InsuranceCreate` | GET | Receptionist, Admin, SuperAdmin | GET / Receptionist, Admin, SuperAdmin / Shows: insurance create |
| `InsuranceCreate` | POST | Receptionist, Admin, SuperAdmin | GET / Receptionist, Admin, SuperAdmin / Shows: insurance create |
| `InsuranceEdit` | GET | Receptionist, Admin, SuperAdmin | GET / Receptionist, Admin, SuperAdmin / Shows: insurance edit |
| `InsuranceEdit` | POST | Receptionist, Admin, SuperAdmin | GET / Receptionist, Admin, SuperAdmin / Shows: insurance edit |
| `InsuranceDelete` | POST | Receptionist, Admin, SuperAdmin | POST / Receptionist, Admin, SuperAdmin / Saves: insurance delete |

### AccountController (patient portal)

**File:** `Controllers/PatientPortal/AccountController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Login` | GET | without signing in | GET / without signing in / Display login page |
| `Login` | POST | without signing in | GET / without signing in / Display login page |
| `Register` | GET | without signing in | GET / without signing in / Display user registration form |
| `Register` | POST | without signing in | GET / without signing in / Display user registration form |
| `Logout` | POST | – | POST / – / Sign out user, end session |
| `ForgotPassword` | GET | without signing in | GET / without signing in / Shows: forgot password |
| `ForgotPassword` | POST | without signing in | GET / without signing in / Shows: forgot password |
| `ResetPassword` | GET | without signing in | GET / without signing in / Shows: reset password |
| `ResetPassword` | POST | without signing in | GET / without signing in / Shows: reset password |
| `ConfirmEmail` | GET | without signing in | GET / without signing in / Shows: confirm email |
| `AccessDenied` | GET | – | GET / without signing in / Display access-denied page |

### AppointmentsController (patient portal)

**File:** `Controllers/PatientPortal/AppointmentsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / My appointments |
| `Details` | GET | – | GET / – / Shows: details |
| `Book` | GET | – | GET / – / Shows: book |
| `Book` | POST | – | GET / – / Shows: book |
| `Reschedule` | GET | – | GET / – / Shows: reschedule |
| `Reschedule` | POST | – | GET / – / Shows: reschedule |
| `Cancel` | POST | – | POST / – / Cancel appointment |
| `GetAvailableSlots` | GET | – | GET / – / Shows: get available slots |

### BillsController (patient portal)

**File:** `Controllers/PatientPortal/BillsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Details` | GET | – | GET / – / Shows: details |
| `Pay` | GET | – | GET / – / Shows: pay |
| `Pay` | POST | – | GET / – / Shows: pay |
| `Download` | GET | – | GET / – / Shows: download |
| `Export` | GET | – | GET / – / Shows: export |

### DashboardController (patient portal)

**File:** `Controllers/PatientPortal/DashboardController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main dashboard with KPIs & charts |
| `Profile` | GET | – | GET / – / Shows: profile |
| `UploadPhoto` | POST | – | POST / – / Saves: upload photo |
| `RemovePhoto` | POST | – | POST / – / Saves: remove photo |
| `UpdateProfile` | POST | – | POST / – / Saves: update profile |
| `ChangePassword` | GET | – | GET / – / Shows: change password |
| `ChangePassword` | POST | – | GET / – / Shows: change password |
| `Export` | GET | – | GET / – / Shows: export |

### DischargeReportsController (patient portal)

**File:** `Controllers/PatientPortal/DischargeReportsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Download` | GET | – | GET / – / GET /PatientPortal/DischargeReports/Download/5?inline=true – own, completed reports only. |

### DocumentsController (patient portal)

**File:** `Controllers/PatientPortal/DocumentsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Upload` | POST | – | POST / – / Saves: upload |
| `Download` | GET | – | GET / – / Shows: download |
| `Remove` | POST | – | POST / – / Saves: remove |

### MedicalRecordsController (patient portal)

**File:** `Controllers/PatientPortal/MedicalRecordsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / My medical records |
| `Details` | GET | – | GET / – / Shows: details |
| `Prescriptions` | GET | – | GET / – / Shows: prescriptions |
| `LabResults` | GET | – | GET / – / Shows: lab results |
| `RadiologyResults` | GET | – | GET / – / Shows: radiology results |
| `DownloadReport` | GET | – | GET / – / Shows: download report |
| `DownloadPrescriptionsReport` | GET | – | GET / – / Shows: download prescriptions report |
| `DownloadLabResultsReport` | GET | – | GET / – / Shows: download lab results report |
| `DownloadRadiologyResultsReport` | GET | – | GET / – / Shows: download radiology results report |

### SettingsController (patient portal)

**File:** `Controllers/PatientPortal/SettingsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Update` | POST | – | POST / – / Saves: update |
| `Privacy` | GET | – | GET / – / Shows: privacy |
| `Security` | GET | – | GET / – / Shows: security |
| `EnableTwoFactor` | POST | – | POST / – / Saves: enable two factor |

### PatientRecordsController

**File:** `Controllers/PatientRecordsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Upload` | POST | – | POST / – / Saves: upload |
| `Document` | GET | – | GET / – / Shows: document |
| `Share` | POST | – | POST / – / Saves: share |
| `Remove` | POST | – | POST / – / Saves: remove |

### PayrollController

**File:** `Controllers/PayrollController.cs` · **Roles:** Admin, SuperAdmin, Staff, Accountant

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List payroll records |
| `Generate` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show payroll generation form |
| `Generate` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show payroll generation form |
| `MarkPaid` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: mark paid |

### PrescriptionController

**File:** `Controllers/PrescriptionController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse, Staff, Pharmacist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List prescriptions |
| `ThermalPharmacyBill` | GET | – | GET / – / Shows: thermal pharmacy bill |
| `Details` | GET | – | GET / – / Get prescription details |
| `Create` | GET | Admin, SuperAdmin, Doctor, Staff | GET / Admin, SuperAdmin, Doctor, Staff / Show prescription form |
| `Create` | POST | Admin, SuperAdmin, Doctor, Staff | GET / Admin, SuperAdmin, Doctor, Staff / Show prescription form |
| `Delete` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Delete prescription |
| `Medicines` | GET | – | GET / – / Medicine inventory |
| `MedicineDetails` | GET | – | GET / – / Get medicine details |
| `CreateMedicine` | GET | Admin, SuperAdmin, Pharmacist | GET / Admin, SuperAdmin, Pharmacist / Show medicine form |
| `CreateMedicine` | POST | Admin, SuperAdmin, Pharmacist | GET / Admin, SuperAdmin, Pharmacist / Show medicine form |
| `EditMedicine` | GET | Admin, SuperAdmin, Pharmacist | GET / Admin, SuperAdmin, Pharmacist / Show medicine edit form |
| `EditMedicine` | POST | Admin, SuperAdmin, Pharmacist | GET / Admin, SuperAdmin, Pharmacist / Show medicine edit form |
| `GetLowStockMedicines` | GET | – | GET / – / AJAX: Get low stock medicines |
| `GetExpiringMedicines` | GET | – | GET / – / AJAX: Get expiring medicines |

### PrintingController

**File:** `Controllers/PrintingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Pathologist, Radiologist, Staff

Sends receipts straight to a network printer (print mode "network printers" in Settings → Printers).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Receipt` | POST | – | POST / – / POST /Printing/Receipt – the receipt shown on screen, printed on a receipt printer of the user's hospital. |

### PrintSettingsController

**File:** `Controllers/PrintSettingsController.cs` · **Roles:** SuperAdmin, Admin

Printing settings: the Windows default printer (browser print dialog) or network printers on the LAN / IP, the printer list, receipt options (thermal, 80 mm / 58 mm) and test prints.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Index` | POST | – | GET / – / Main page of this area |
| `TestReceipt` | GET | – | GET / – / Shows: test receipt |
| `Printer` | GET | – | GET / – / Shows: printer |
| `Printer` | POST | – | GET / – / Shows: printer |
| `DeletePrinter` | POST | – | POST / – / Saves: delete printer |
| `TestConnection` | POST | – | POST / – / Saves: test connection |
| `TestPrint` | POST | – | POST / – / Saves: test print |

### PublicSiteAdminController

**File:** `Controllers/PublicSiteAdminController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Settings` | GET | – | GET / – / Public site settings |
| `Settings` | POST | – | GET / – / Public site settings |

### PurchaseBillsController

**File:** `Controllers/PurchaseBillsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

Bills of items purchased: a vendor invoice is entered as a draft, submitted, approved by a different finance user (or rejected with a reason), the goods are received into stock, and payments are recorded.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Create` | GET | – | GET / – / Shows: create |
| `Create` | POST | – | GET / – / Shows: create |
| `Details` | GET | – | GET / – / Shows: details |
| `AddLine` | POST | – | POST / – / Saves: add line |
| `RemoveLine` | POST | – | POST / – / Saves: remove line |
| `Submit` | POST | – | POST / – / Saves: submit |
| `Decide` | POST | SuperAdmin, Admin, Accountant | POST / ApproveRoles / Approve or reject a submitted bill; the person who entered it cannot decide on it. |
| `Receive` | POST | – | POST / – / Goods received: stock lines are added to inventory (IN transactions) at the purchase cost. |
| `AddPayment` | POST | SuperAdmin, Admin, Accountant | POST / ApproveRoles / Saves: add payment |
| `Cancel` | POST | – | POST / – / Saves: cancel |

### QualityController

**File:** `Controllers/QualityController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Quality management: dashboard, incident reporting/investigation and CAPA (corrective and preventive actions).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Main page of this area |
| `Incidents` | GET | – | GET / – / Shows: incidents |
| `ReportIncident` | GET | – | GET / – / Shows: report incident |
| `ReportIncident` | POST | – | GET / – / Shows: report incident |
| `Incident` | GET | – | GET / – / Shows: incident |
| `UpdateInvestigation` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: update investigation |
| `AddCapa` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: add capa |
| `CloseIncident` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: close incident |
| `Capa` | GET | – | GET / – / Shows: capa |
| `UpdateCapa` | POST | – | POST / – / The owner (or a manager) records progress or completion. |
| `VerifyCapa` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / A manager confirms the completed action was effective. |

### QualityDocumentsController

**File:** `Controllers/QualityDocumentsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Document control: policies/SOPs/forms with numbered versions. A version is drafted, submitted, and approved by a different administrator; the approved version becomes effective and the previous one is superseded. All staff can read effective documents.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Create` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Create` | POST | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Details` | GET | – | GET / – / Shows: details |
| `UploadVersion` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: upload version |
| `Submit` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: submit |
| `Decide` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: decide |
| `MarkObsolete` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: mark obsolete |
| `Download` | GET | – | GET / – / Staff can download the effective version; administrators can download any version. |

### RadiologyController

**File:** `Controllers/RadiologyController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List radiology tests |
| `Dashboard` | GET | – | GET / – / Shows: dashboard |
| `CreateTest` | GET | – | GET / – / Show test form |
| `CreateTest` | POST | – | GET / – / Show test form |
| `EditTest` | GET | – | GET / – / Show edit form |
| `EditTest` | POST | – | GET / – / Show edit form |
| `DeleteTest` | POST | – | POST / – / Delete radiology test |
| `Results` | GET | – | GET / – / List radiology results |
| `OrderTest` | GET | – | GET / – / Show order form |
| `OrderTest` | POST | – | GET / – / Show order form |
| `ResultDetails` | GET | – | GET / – / View result detail |
| `EditResult` | GET | – | GET / – / Show result edit form |
| `EditResult` | POST | – | GET / – / Show result edit form |
| `UpdateResultStatus` | POST | – | POST / – / Update result status (AJAX) |
| `DeleteResult` | POST | – | POST / – / Delete result |
| `UploadImage` | POST | – | POST / – / Saves: upload image |
| `GetPatientRadiologyResults` | GET | – | GET / – / AJAX: patient results |
| `GetPendingCount` | GET | – | GET / – / AJAX: pending test count |
| `GetTestsByCategory` | GET | – | GET / – / Shows: get tests by category |

### ReferralController

**File:** `Controllers/ReferralController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List referrals |
| `Create` | GET | – | GET / – / Show referral form |
| `Create` | POST | – | GET / – / Show referral form |
| `UpdateStatus` | POST | – | POST / – / Update referral status |

### ReportController

**File:** `Controllers/ReportController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | Admin, SuperAdmin, Accountant, Doctor, Nurse | GET / Admin, SuperAdmin, Accountant, Doctor, Nurse / Reports workspace |
| `DailyTransactionReport` | GET | – | GET / – / Old links to the converted reports open them in the workspace. |
| `AllTransactionReport` | GET | – | GET / – / Shows: all transaction report |
| `AppointmentReport` | GET | – | GET / – / Shows: appointment report |
| `OPDLegacyReport` | GET | – | GET / – / Shows: opd legacy report |
| `IPDLegacyReport` | GET | – | GET / – / Shows: ipd legacy report |
| `ExportLegacyReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Shows: export legacy report |
| `Export` | GET | Admin, SuperAdmin, Accountant, Doctor, Nurse | GET / Admin, SuperAdmin, Accountant, Doctor, Nurse / Export report |
| `PrintToPrinter` | POST | Admin, SuperAdmin, Accountant, Doctor, Nurse | POST / Admin, SuperAdmin, Accountant, Doctor, Nurse / POST /Report/PrintToPrinter – the report sent straight to a network document printer (Settings → Printers). |
| `DepartmentReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Shows: department report |
| `FinancialReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Financial report |
| `OccupancyReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Shows: occupancy report |
| `StaffReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Shows: staff report |
| `PayrollReport` | GET | Admin, SuperAdmin, Accountant | GET / Admin, SuperAdmin, Accountant / Shows: payroll report |
| `Builder` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: builder |
| `CreateTemplate` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: create template |
| `DeleteTemplate` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: delete template |
| `CloneTemplate` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: clone template |
| `Design` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: design |
| `SaveTemplate` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: save template |
| `AddField` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: add field |
| `RemoveField` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: remove field |
| `Preview` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: preview |
| `GeneratedReports` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: generated reports |
| `DownloadReport` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: download report |
| `EditReport` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: edit report |
| `EditReport` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: edit report |
| `DeleteReport` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: delete report |
| `ScheduleReport` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: schedule report |
| `ScheduleReport` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: schedule report |
| `DeleteSchedule` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: delete schedule |
| `ImportLegacyPhpReports` | POST | Admin, SuperAdmin | POST / Admin, SuperAdmin / Saves: import legacy php reports |

### SecuritySettingsController

**File:** `Controllers/SecuritySettingsController.cs` · **Roles:** SuperAdmin

Security &amp; Backups (ISO 27001-style controls): two-step login policy, sign-in timeout, audit-log retention and database backups. SuperAdmin only.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Index` | POST | – | GET / – / Main page of this area |
| `PurgeAuditLogs` | POST | – | POST / – / Saves: purge audit logs |
| `Backups` | GET | – | GET / – / Shows: backups |
| `BackupNow` | POST | – | POST / – / Saves: backup now |

### SiteController

**File:** `Controllers/SiteController.cs`

Public-facing website controller â€” no authentication required. Serves CMS pages, notices/news, doctor listings, and the online appointment booking form.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Public site home |
| `ContactUs` | GET | – | GET / – / Shows: contact us |
| `Careers` | GET | – | GET / – / Shows: careers |
| `Location` | GET | – | GET / – / Shows: location |
| `Page` | GET | – | GET / – / Shows: page |
| `Notices` | GET | – | GET / – / Shows: notices |
| `NoticeDetail` | GET | – | GET / – / Shows: notice detail |
| `Doctors` | GET | – | GET / – / Shows: doctors |
| `BookAppointment` | GET | – | GET / – / Shows: book appointment |
| `BookAppointment` | POST | – | GET / – / Shows: book appointment |
| `BookingConfirmation` | GET | – | GET / – / Shows: booking confirmation |
| `GetAvailableSlots` | GET | – | GET / – / Shows: get available slots |

### StaffController

**File:** `Controllers/StaffController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List staff with search |
| `Details` | GET | – | GET / – / View staff details |
| `Create` | GET | – | GET / – / Show staff creation form |
| `Create` | POST | – | GET / – / Show staff creation form |
| `Edit` | GET | – | GET / – / Show edit form |
| `Edit` | POST | – | GET / – / Show edit form |
| `Delete` | GET | – | GET / – / Delete staff |
| `DeleteConfirmed` | POST | – | POST / – / Saves: delete confirmed |
| `Activate` | POST | – | POST / – / Saves: activate |
| `Deactivate` | POST | – | POST / – / Saves: deactivate |
| `ChangePassword` | GET | – | GET / – / Show password change form |
| `ChangePassword` | POST | – | GET / – / Show password change form |
| `Dashboard` | GET | – | GET / – / Shows: dashboard |

### SystemManagementController

**File:** `Controllers/SystemManagementController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Pathologist, Radiologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `ReportManagement` | GET | – | GET / – / Report list management |
| `SetReportActive` | POST | SuperAdmin | POST / SuperAdmin / Saves: set report active |
| `SetReportRoles` | POST | SuperAdmin | POST / SuperAdmin / Saves: set report roles |
| `UpdateReportAccess` | POST | SuperAdmin | POST / SuperAdmin / Saves: update report access |
| `CreateReport` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Show report creation form |
| `CreateReport` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Show report creation form |
| `EditReport` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Show report edit form |
| `EditReport` | POST | SuperAdmin, Admin | GET / SuperAdmin, Admin / Show report edit form |
| `DownloadReport` | GET | – | GET / – / Download report |
| `DownloadReport` | POST | – | GET / – / Download report |
| `DownloadReportFile` | GET | – | GET / – / Shows: download report file |
| `PreviewReportData` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: preview report data |
| `UserManagement` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / User management |
| `MarkUserInactive` | POST | SuperAdmin, Admin | POST / SuperAdmin, Admin / Saves: mark user inactive |
| `MarkUserActive` | POST | SuperAdmin, Admin | POST / SuperAdmin, Admin / Saves: mark user active |
| `UserDetails` | GET | SuperAdmin, Admin | GET / SuperAdmin, Admin / Shows: user details |
| `ThemeManagement` | GET | – | GET / – / Theme customization |
| `SelectTheme` | POST | – | POST / – / Saves: select theme |
| `ThemeStylesheet` | GET | without signing in | GET / without signing in / Dynamic theme CSS |

### TpaController

**File:** `Controllers/TpaController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / List TPA providers |
| `Create` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show provider form |
| `Create` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Show provider form |
| `Edit` | GET | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: edit |
| `Edit` | POST | Admin, SuperAdmin | GET / Admin, SuperAdmin / Shows: edit |
| `Claims` | GET | – | GET / – / List TPA claims |
| `CreateClaim` | GET | – | GET / – / Show claim form |
| `CreateClaim` | POST | – | GET / – / Show claim form |
| `UpdateClaimStatus` | POST | – | POST / – / Saves: update claim status |

### TrainingController

**File:** `Controllers/TrainingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff training and certification records with expiry tracking. Staff see their own records.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Create` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Create` | POST | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: create |
| `Edit` | GET | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | GET / QualityService.ManagerRoles / Shows: edit |
| `Delete` | POST | SuperAdmin, Admin | POST / QualityService.ManagerRoles / Saves: delete |

### VendorsController

**File:** `Controllers/VendorsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

Vendors / suppliers master shared by all hospitals of the group.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET / – / Main page of this area |
| `Details` | GET | – | GET / – / Shows: details |
| `Create` | GET | SuperAdmin, Admin | GET / ManageRoles / Shows: create |
| `Create` | POST | SuperAdmin, Admin | GET / ManageRoles / Shows: create |
| `Edit` | GET | SuperAdmin, Admin | GET / ManageRoles / Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | GET / ManageRoles / Shows: edit |
| `ToggleActive` | POST | SuperAdmin, Admin | POST / ManageRoles / Saves: toggle active |

## Services, middleware and background jobs

| Class | Contract | File | Purpose |
|---|---|---|---|
| `PageContext` | – | `Services/Assistant/AssistantBrain.cs` | What the browser tells about the page the person is on. |
| `AssistantPerson` | – | `Services/Assistant/AssistantBrain.cs` | Who asks. |
| `AssistantPlan` | – | `Services/Assistant/AssistantBrain.cs` | Decides what the assistant answers. |
| `AssistantBrain` | – | `Services/Assistant/AssistantBrain.cs` | Decides what the assistant answers. |
| `AssistantModel` | IAssistantModel | `Services/Assistant/AssistantModel.cs` | Talks to the language model. |
| `HelpIndex` | – | `Services/Assistant/HelpIndex.cs` | The assistant's knowledge. |
| `PatientChart` | – | `Services/Clinical/ChartService.cs` | The longitudinal chart of a patient: safety information, history, observations, versioned notes and forms, consent, and confidential charts with emergency ("break-glass") access. |
| `ChartService` | – | `Services/Clinical/ChartService.cs` | The longitudinal chart of a patient: safety information, history, observations, versioned notes and forms, consent, and confidential charts with emergency ("break-glass") access. |
| `ClinicalRoles` | – | `Services/Clinical/ClinicalCommon.cs` | Shared building blocks of the clinical services: the acting user, role lists, number generation, settings, care-team notifications and errors that are safe to show to the user. |
| `ClinicalUser` | – | `Services/Clinical/ClinicalCommon.cs` | The signed-in user, for attribution and role checks inside services. |
| `ClinicalStore` | – | `Services/Clinical/ClinicalCommon.cs` | Data access helpers used by every clinical service. |
| `ClinicalFormCatalog` | – | `Services/Clinical/ClinicalFormCatalog.cs` | Definitions of the structured clinical forms and of the specialist services that use them. |
| `SpecialtyCatalog` | – | `Services/Clinical/ClinicalFormCatalog.cs` | Definitions of the structured clinical forms and of the specialist services that use them. |
| `ClinicalRegistration` | – | `Services/Clinical/ClinicalRegistration.cs` | clinical registration |
| `ClinicalSchema` | – | `Services/Clinical/ClinicalSchema.cs` | Brings an existing database up to the clinical model. |
| `DecisionSupportService` | – | `Services/Clinical/DecisionSupportService.cs` | Clinical decision support. |
| `EmergencyService` | – | `Services/Clinical/EmergencyService.cs` | Emergency visits from arrival and triage to discharge, admission or transfer. |
| `ChartDoseRequest` | – | `Services/Clinical/MedicationAdministrationService.cs` | Electronic medication administration record (eMAR): which doses are due, and what happened to each of them. |
| `MedicationAdministrationService` | – | `Services/Clinical/MedicationAdministrationService.cs` | Electronic medication administration record (eMAR): which doses are due, and what happened to each of them. |
| `NursingService` | – | `Services/Clinical/NursingService.cs` | Ward nursing: who looks after whom, tasks, care plans, fluid balance and handovers. |
| `ClinicalMonitorHostedService` | background job | `Services/Clinical/NursingService.cs` | Runs the safety checks every minute: new results, unanswered critical results and emergency waits. |
| `OperationsService` | – | `Services/Clinical/OperationsService.cs` | Rules of the operational extensions: bed reservations, theatre team, laboratory quality control and analyser import, imaging workflow with PACS lookup, claim progress, infection surveillance and specialist cases. |
| `OrderRequest` | – | `Services/Clinical/OrderService.cs` | Clinical orders. |
| `OrderService` | – | `Services/Clinical/OrderService.cs` | Clinical orders. |
| `ResultReviewService` | – | `Services/Clinical/ResultReviewService.cs` | Follow-up of completed laboratory and imaging results: every result is reviewed by a doctor, critical ones are notified at once and escalated until somebody answers. |
| `SupplyService` | – | `Services/Clinical/SupplyAndRosterService.cs` | Purchase requests and orders, stock transfers between hospitals, and the staff roster. |
| `RosterService` | – | `Services/Clinical/SupplyAndRosterService.cs` | Purchase requests and orders, stock transfers between hospitals, and the staff roster. |
| `ConfidentialChartFilter` | IAsyncActionFilter | `Services/Filters/ConfidentialChartFilter.cs` | A confidential chart stays confidential on the pages that existed before the chart did: the patient's details and documents, outpatient visits, ward stays, discharge reports and test results. |
| `LicenseExpiryFilter` | IAsyncActionFilter | `Services/Filters/LicenseExpiryFilter.cs` | Global action filter that enforces license-expiry access rules: - Admin: can only access Account/LicenseExpired, Account/RequestLicenseFile, Account/Logout - Staff who treat patients: keep the care pages (LicenseContinuity); other pages explain why they are closed - Other non-privileged roles: are signed out with a message - SuperAdmin and Patient: always allowed through |
| `AfricaTalkingSmsNotificationProvider` | – | `Services/Implementations/AfricaTalkingSmsNotificationProvider.cs` | africa talking sms notification provider |
| `AppointmentService` | IAppointmentService | `Services/Implementations/AppointmentService.cs` | appointment service |
| `AppRoles` | – | `Services/Implementations/AppRoles.cs` | Role lists for [Authorize(Roles = ...)] (compile-time constants). |
| `AttendanceService` | IAttendanceService | `Services/Implementations/AttendanceService.cs` | attendance service |
| `AuditRetentionHostedService` | background job | `Services/Implementations/AuditRetentionHostedService.cs` | Once a day, deletes audit and user-action logs older than the configured retention period. |
| `AuditService` | IAuditService | `Services/Implementations/AuditService.cs` | audit service |
| `AuthorizationService` | – | `Services/Implementations/AuthorizationService.cs` | authorization service |
| `BedService` | IBedService | `Services/Implementations/BedService.cs` | bed service |
| `BillingService` | IBillingService | `Services/Implementations/BillingService.cs` | billing service |
| `BloodBankService` | IBloodBankService | `Services/Implementations/BloodBankService.cs` | blood bank service |
| `Branding` | – | `Services/Implementations/Branding.cs` | The Medyx logo on system-generated documents – PDF reports, invoices and lists, Excel exports, printed receipts (HTML) and ESC/POS network receipts (pre-rendered raster image). |
| `CacheService` | ICacheService | `Services/Implementations/CacheService.cs` | Caching service for performance optimization. |
| `CertificateService` | ICertificateService | `Services/Implementations/CertificateService.cs` | certificate service |
| `ChatbotConsentService` | IChatbotConsentService | `Services/Implementations/ChatbotConsentService.cs` | Service for managing chatbot user consent tracking and audit compliance. |
| `ChatbotDataCleanupHostedService` | background job | `Services/Implementations/ChatbotDataCleanupHostedService.cs` | chatbot data cleanup hosted service |
| `ChatbotDataCleanupService` | IChatbotDataCleanupService | `Services/Implementations/ChatbotDataCleanupService.cs` | chatbot data cleanup service |
| `ChatbotKnowledgeService` | IChatbotKnowledgeService | `Services/Implementations/ChatbotKnowledgeService.cs` | What the assistant may use besides the help text: pages and notices the hospital has published on its own website, and for a patient the number of their own appointments and open bills. |
| `ChatbotModerationService` | IChatbotModerationService | `Services/Implementations/ChatbotModerationService.cs` | Safety checks before and after an answer. |
| `ChatbotPiiRedactionService` | IChatbotPiiRedactionService | `Services/Implementations/ChatbotPiiRedactionService.cs` | chatbot pii redaction service |
| `ChatbotService` | IChatbotService | `Services/Implementations/ChatbotService.cs` | One question to the assistant from start to end: switches and limits, safety, what the person may see, the answer (AssistantBrain, optionally worded by the local model), and the record of the conversation. |
| `Code128Barcode` | – | `Services/Implementations/Code128Barcode.cs` | Code 128 (subset B) barcode as inline SVG, generated on the server so labels print without internet access. |
| `ConcurrentSessionService` | IConcurrentSessionService | `Services/Implementations/ConcurrentSessionService.cs` | concurrent session service |
| `DatabaseBackupService` | IDatabaseBackupService | `Services/Implementations/DatabaseBackupService.cs` | "Back up now": a full COPY_ONLY backup of the application database to a folder on the database server, verified with RESTORE VERIFYONLY and recorded in DatabaseBackups. |
| `DatabaseInitializer` | – | `Services/Implementations/DatabaseInitializer.cs` | database initializer |
| `DemoDataSeeder` | – | `Services/Implementations/DemoDataSeeder.cs` | Seeds realistic demo/dummy data for development and testing. |
| `DischargeService` | IDischargeService | `Services/Implementations/DischargeService.cs` | Discharging in-patients and their discharge reports. |
| `ExportService` | IExportService | `Services/Implementations/ExportService.cs` | PDF, Excel and CSV exports with the hospital letterhead (reports and module lists). |
| `FileService` | IFileService | `Services/Implementations/FileService.cs` | file service |
| `FrontOfficeService` | IFrontOfficeService | `Services/Implementations/FrontOfficeService.cs` | front office service |
| `HospitalContext` | IHospitalContext | `Services/Implementations/HospitalContext.cs` | Per-request holder for the active hospital. |
| `HospitalSetup` | – | `Services/Implementations/HospitalSetup.cs` | Records every hospital of the group needs from the start (multi-hospital). |
| `IPDService` | IIPDService | `Services/Implementations/IPDService.cs` | ipd service |
| `LabService` | ILabService | `Services/Implementations/LabService.cs` | lab service |
| `LabTraceabilityService` | – | `Services/Implementations/LabTraceabilityService.cs` | Specimen traceability (ISO 15189): accession numbers, chain-of-custody events and the electronic sign-off signature of lab results. |
| `LeaveService` | ILeaveService | `Services/Implementations/LeaveService.cs` | leave service |
| `LicenseFileService` | ILicenseFileService | `Services/Implementations/LicenseFileService.cs` | license file service |
| `LicenseReminderHostedService` | background job | `Services/Implementations/LicenseReminderHostedService.cs` | license reminder hosted service |
| `LicenseService` | ILicenseService | `Services/Implementations/LicenseService.cs` | license service |
| `MedicalRecordService` | IMedicalRecordService | `Services/Implementations/MedicalRecordService.cs` | Keeps the patient's medical records (shown to staff and in the patient portal) in step with OPD visits and IPD admissions: one record per visit/admission, created, updated and removed with its source. |
| `MFAService` | IMFAService | `Services/Implementations/MFAService.cs` | mfa service |
| `ModuleService` | IModuleService | `Services/Implementations/ModuleService.cs` | module service |
| `NavAccessService` | INavAccessService | `Services/Implementations/NavAccessService.cs` | Decides whether a navigation link should be shown, using the same authorization rules ([Authorize] roles/policies and in-action permission checks) that apply when the link is opened. |
| `NetworkPrintService` | INetworkPrintService | `Services/Implementations/NetworkPrintService.cs` | Sends print jobs straight to printers on the network: IP printers receive the data on their raw port (9100, "JetDirect"), Windows-shared LAN printers (\\COMPUTER\Printer) receive it through the Windows print share. |
| `NotificationDeliveryAuditService` | INotificationDeliveryAuditService | `Services/Implementations/NotificationDeliveryAuditService.cs` | notification delivery audit service |
| `OPDService` | IOPDService | `Services/Implementations/OPDService.cs` | opd service |
| `OperationTheatreService` | IOperationTheatreService | `Services/Implementations/OperationTheatreService.cs` | Operation theatre bookings: clash prevention (theatre, block times, surgeon, patient, opening hours), status workflow, OT billing and theatre availability. |
| `PatientDocumentService` | – | `Services/Implementations/PatientDocumentService.cs` | Stores patient documents outside wwwroot (App_Data/PatientDocuments) after checking type, size and file signature, and records a SHA-256 fingerprint of each file. |
| `PatientPortalService` | IPatientPortalService | `Services/Implementations/PatientPortalService.cs` | patient portal service |
| `PatientService` | IPatientService | `Services/Implementations/PatientService.cs` | patient service |
| `PaymentGatewayService` | IPaymentGatewayService | `Services/Implementations/PaymentGatewayService.cs` | payment gateway service |
| `PayrollService` | IPayrollService | `Services/Implementations/PayrollService.cs` | payroll service |
| `PrescriptionService` | IPrescriptionService | `Services/Implementations/PrescriptionService.cs` | prescription service |
| `ProfileImageService` | IProfileImageService | `Services/Implementations/ProfileImageService.cs` | profile image service |
| `PublicBookingNotificationService` | IPublicBookingNotificationService | `Services/Implementations/PublicBookingNotificationService.cs` | public booking notification service |
| `QualityService` | – | `Services/Implementations/QualityService.cs` | Shared helpers for the quality module: numbering, document file storage and staff look-ups. |
| `RadiologyService` | IRadiologyService | `Services/Implementations/RadiologyService.cs` | radiology service |
| `ReceiptPrintService` | IReceiptPrintService | `Services/Implementations/ReceiptPrintService.cs` | receipt print service |
| `ReferralService` | IReferralService | `Services/Implementations/ReferralService.cs` | referral service |
| `ReportCatalogVisibilityService` | IReportCatalogVisibilityService | `Services/Implementations/ReportCatalogVisibilityService.cs` | report catalog visibility service |
| `ReportEngine` | IReportEngine | `Services/Implementations/ReportEngine.cs` | The hospital's reports, built from live data. |
| `ReportService` | IReportService | `Services/Implementations/ReportService.cs` | report service |
| `ReportTemplateService` | IReportTemplateService | `Services/Implementations/ReportTemplateService.cs` | Service for managing custom report templates with caching support. |
| `ScheduledReportRunner` | – | `Services/Implementations/ScheduledReportRunner.cs` | Produces the reports people have scheduled. |
| `ScheduledReportHostedService` | background job | `Services/Implementations/ScheduledReportRunner.cs` | Produces the reports people have scheduled. |
| `SecurityPolicyService` | ISecurityPolicyService | `Services/Implementations/SecurityPolicyService.cs` | security policy service |
| `SettingService` | ISettingService | `Services/Implementations/SettingService.cs` | setting service |
| `SmsLogNotificationProvider` | ISmsNotificationProvider | `Services/Implementations/SmsLogNotificationProvider.cs` | sms log notification provider |
| `SmsNotificationProviderRouter` | ISmsNotificationProvider | `Services/Implementations/SmsNotificationProviderRouter.cs` | sms notification provider router |
| `SmtpEmailNotificationProvider` | IEmailNotificationProvider | `Services/Implementations/SmtpEmailNotificationProvider.cs` | smtp email notification provider |
| `SmtpHealthService` | ISmtpHealthService | `Services/Implementations/SmtpHealthService.cs` | smtp health service |
| `StaffService` | IStaffService | `Services/Implementations/StaffService.cs` | staff service |
| `SystemNotificationService` | ISystemNotificationService | `Services/Implementations/SystemNotificationService.cs` | system notification service |
| `ThemePalette` | – | `Services/Implementations/ThemePalette.cs` | Readable colours for every workspace theme. |
| `TwilioSmsNotificationProvider` | ISmsNotificationProvider | `Services/Implementations/TwilioSmsNotificationProvider.cs` | twilio sms notification provider |
| `WardService` | IWardService | `Services/Implementations/WardService.cs` | ward service |
| `Year2026SampleDataSeeder` | – | `Services/Implementations/Year2026SampleDataSeeder.cs` | Sample records for January to October 2026 in every module (all hospitals of the group), so the dashboards, lists and reports of the current year have data: appointments, OPD visits with bills and payments, admissions with discharge reports and IPD bills, laboratory and radiology, pharmacy, operations, referrals, insurance claims, blood bank, ambulance, births and deaths, front office, HR (leave, payroll, training), quality, equipment, live consultations and website appointment requests. |
| `PaymentGatewayRequest` | – | `Services/Interfaces/IPaymentGatewayService.cs` | payment gateway request |
| `DoctorAvailability` | – | `Services/Interfaces/IServices.cs` | doctor availability |
| `Notification` | – | `Services/Interfaces/IServices.cs` | notification |
| `BedManagementSummary` | – | `Services/Interfaces/IServices.cs` | bed management summary |
| `UserModuleAccessRow` | – | `Services/Interfaces/IServices.cs` | Flat projection used in the module-management UI. |
| `AdminMfaEnforcementMiddleware` | – | `Extensions/AdminMfaEnforcementMiddleware.cs` | Security policy "Require two-step login for Admin and SuperAdmin": a signed-in admin who has not set up two-step login can only open the set-up page (and sign out) until it is done. |
| `PermissionRequirement` | IAuthorizationRequirement | `Extensions/AuthorizationExtensions.cs` | permission requirement |
| `PermissionAuthorizationHandler` | – | `Extensions/AuthorizationExtensions.cs` | permission authorization handler |
| `AuthorizationExtensions` | – | `Extensions/AuthorizationExtensions.cs` | authorization extensions |
| `PermissionAuthorizationPolicyProvider` | – | `Extensions/AuthorizationExtensions.cs` | permission authorization policy provider |
| `PermissionAuthorizeAttribute` | – | `Extensions/AuthorizationExtensions.cs` | permission authorize attribute |
| `PermissionFilter` | IAsyncAuthorizationFilter | `Extensions/AuthorizationExtensions.cs` | permission filter |
| `ClaimsPrincipalExtensions` | – | `Extensions/AuthorizationExtensions.cs` | claims principal extensions |
| `ClinicalUi` | – | `Extensions/ClinicalUi.cs` | Small display helpers shared by the clinical pages. |
| `DateRange` | – | `Extensions/DateRange.cs` | Helpers for date-range filters. |
| `HospitalContextMiddleware` | – | `Extensions/HospitalContextMiddleware.cs` | Works out which hospital of the group the signed-in staff member is working in and fills the per-request . |
| `HospitalCurrencyMiddleware` | – | `Extensions/HospitalCurrencyMiddleware.cs` | Shows money in the hospital's currency everywhere. |
| `HtmlHelperExtensions` | – | `Extensions/HtmlHelperExtensions.cs` | html helper extensions |
| `HumanizedDisplayNameProvider` | IDisplayMetadataProvider | `Extensions/HumanizedDisplayNameProvider.cs` | Forms show readable field labels and validation messages ("Date of birth", "Doctor") for properties that have no [Display]/[DisplayName] attribute, instead of the raw property name ("DateOfBirth", "DoctorId"). |
| `LicenseContinuity` | – | `Extensions/LicenseContinuity.cs` | What stays available when a licence lapses. |
| `LicenseEnforcementMiddleware` | – | `Extensions/LicenseEnforcementMiddleware.cs` | license enforcement middleware |
| `MinutePrecisionInputTagHelper` | – | `Extensions/MinutePrecisionInputTagHelper.cs` | Date-time and time fields are filled in to the minute. |
| `ModuleEntitlementMiddleware` | – | `Extensions/ModuleEntitlementMiddleware.cs` | module entitlement middleware |
| `ProtectedFilesMiddleware` | – | `Extensions/ProtectedFilesMiddleware.cs` | Radiology images and download files lie in the web folder, where every file is public. |
| `SecurityHeadersExtensions` | – | `Extensions/SecurityHeadersMiddleware.cs` | Security middleware for enforcing HTTP security headers and protections. |
| `RateLimitingMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Rate limiting middleware to prevent brute force attacks and DDoS. |
| `InputValidationMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Input validation middleware for sanitizing and validating request data. |
| `ApiSecurityMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Middleware for validating and enforcing API security policies. |
| `SecurityMiddlewareExtensions` | – | `Extensions/SecurityHeadersMiddleware.cs` | Extension methods to register security middleware. |

## Summary

| What | Count |
|---|---|
| Controllers | 79 |
| Actions | 713 |
| Service classes | 134 |
