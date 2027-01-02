# MedyxHMS function list

> Generated from the code with `node tests/browser/guides/reference.js`. Change the code or the generator, not this file.

## Pages and actions

A page address is `/Controller/Action`. Addresses of the patient portal start with `/PatientPortal`.

### AccountController

**File:** `Controllers/AccountController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Register` | GET | without signing in | Display user registration form |
| `Register` | POST | without signing in | Process user registration, create account + approval request |
| `Login` | GET | without signing in | Display login page |
| `ValidateCredentials` | POST | without signing in | AJAX: validate email/password & return user roles |
| `Login` | POST | without signing in | Authenticate user, enforce session/license limits, role redirect |
| `Logout` | POST | – | Sign out user, end session |
| `LicenseExpired` | GET | Admin, SuperAdmin | Display license-expired page |
| `RequestLicenseFile` | POST | Admin, SuperAdmin | Email SuperAdmins license renewal request |
| `AccessDenied` | GET | without signing in | Display access-denied page |
| `Profile` | GET | – | Display user profile with picture upload |
| `UpdateProfile` | POST | – | POST /Account/UpdateProfile – personal details from My Profile (e-mail, user name and roles stay with the administrators). |
| `UploadProfileImage` | POST | – | Upload profile picture (JPG/PNG, 2MB max) |
| `DeleteProfileImage` | POST | – | Remove profile picture |
| `EnableMFA` | GET | – | Show QR code for MFA setup |
| `CompleteMFASetup` | POST | – | Verify OTP and enable MFA |
| `NewRecoveryCodes` | POST | – | POST /Account/NewRecoveryCodes – new codes replace the old ones; the password is asked for. |
| `DisableMFA` | POST | – | Disable MFA after password verification |
| `VerifyMFA` | GET | without signing in | Show MFA code entry during login |
| `VerifyMFA` | POST | without signing in | Validate OTP/recovery code and complete login |
| `TestMFA` | POST | – | AJAX: test OTP code validity |
| `ForceChangePassword` | GET | without signing in | Show forced password change page |
| `ForceChangePassword` | POST | without signing in | Change password and complete login |

### AccountController

**File:** `Controllers/AccountController.Sso.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `SsoStart` | GET | without signing in | Hands over to the identity provider. |
| `SsoFailed` | GET | without signing in | Shows: sso failed |
| `SsoDone` | GET | without signing in | Back from the provider: sign in, or offer to connect an account. |
| `SsoConnect` | GET | without signing in | The account of the organisation is known, but not yet connected with an account of MedyxHMS. |
| `SsoConnectMine` | POST | – | Connects the account the person is signed in with. |
| `SsoConnectWithPassword` | POST | without signing in | Connects an account after its password was entered, then goes on like every sign-in, with the two-step code. |
| `SsoRequest` | POST | without signing in | Asks for a new account. |
| `SsoDisconnect` | POST | – | Saves: sso disconnect |
| `SsoSignedOut` | GET | without signing in | Shown after signing out of a session that began at the provider: its own session may still be open. |
| `SsoSignOutThere` | GET | without signing in | Ends the session at the provider too. |

### AccountsApprovalController

**File:** `Controllers/AccountsApprovalController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List pending/approved/rejected account requests |
| `Approve` | POST | – | Approve pending account & activate user |
| `Reject` | POST | – | Reject pending account |
| `Passwords` | GET | – | Admin password management list |
| `ResetPassword` | GET | – | Show password reset form |
| `ResetPassword` | POST | – | Execute password reset |

### AmbulanceController

**File:** `Controllers/AmbulanceController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List all ambulance vehicles |
| `Create` | GET | Admin, SuperAdmin | Show vehicle create form |
| `Create` | POST | Admin, SuperAdmin | Create new ambulance vehicle |
| `Edit` | GET | Admin, SuperAdmin | Show vehicle edit form |
| `Edit` | POST | Admin, SuperAdmin | Update ambulance vehicle |
| `Dispatches` | GET | – | List ambulance dispatches |
| `Dispatch` | GET | – | Show dispatch form |
| `Dispatch` | POST | – | Create ambulance dispatch |
| `MarkReturned` | POST | – | Mark dispatch as returned |

### AppController

**File:** `Controllers/AppController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | POST | – | Mobile API v1: return app config |
| `Config` | GET | – | Mobile API v2: return extended app config |

### AppointmentController

**File:** `Controllers/AppointmentController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List appointments with filters |
| `Export` | GET | – | Export appointments to CSV/PDF |
| `Calendar` | GET | – | Weekly calendar view |
| `Dashboard` | GET | – | Appointment KPI dashboard |
| `ThermalSlip` | GET | – | Shows: thermal slip |
| `Details` | GET | – | Appointment detail view |
| `Create` | GET | – | Show create form |
| `Create` | POST | – | Create appointment |
| `Edit` | GET | – | Show edit form |
| `Edit` | POST | – | Update appointment |
| `UpdateStatus` | GET | – | Shows: update status |
| `UpdateStatus` | POST | – | Saves: update status |
| `Delete` | POST | – | Saves: delete |
| `IsFree` | GET | – | Shows: is free |

### AttendanceController

**File:** `Controllers/AttendanceController.cs` · **Roles:** Admin, SuperAdmin, Staff, Nurse, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View attendance records |
| `MarkAttendance` | POST | Admin, SuperAdmin | Manually mark attendance |
| `CheckIn` | POST | – | Self-service check-in |
| `CheckOut` | POST | – | Self-service check-out |

### AuditController

**File:** `Controllers/AuditController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View audit log entries |
| `Details` | GET | – | View single audit log detail |
| `UserActions` | GET | – | View user action logs |

### BedManagementController

**File:** `Controllers/BedManagementController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Radiologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Bed overview grid with summary stats |
| `Assign` | POST | SuperAdmin, Admin, Nurse | Assign bed to patient |
| `Release` | POST | SuperAdmin, Admin, Nurse | Release bed from patient |
| `Transfer` | POST | SuperAdmin, Admin, Nurse | Transfer patient between beds |
| `SetStatus` | POST | SuperAdmin, Admin, Nurse | Manually set bed status |
| `ChangeStatus` | POST | SuperAdmin, Admin, Nurse | ── POST /BedManagement/ChangeStatus (right-click menu on a bed) ── Statuses: Available, Occupied (needs a patient), Cleaning, Maintenance, Blocked ("Maint./Blocked"). |
| `GetBedsApi` | GET | – | REST API: return all beds |
| `AssignBedApi` | POST | SuperAdmin, Admin, Nurse | REST API: assign bed |
| `ReleaseBedApi` | POST | SuperAdmin, Admin, Nurse | REST API: release bed |
| `TransferBedApi` | POST | SuperAdmin, Admin, Nurse | REST API: transfer bed |
| `UpdateBedStatusApi` | POST | SuperAdmin, Admin, Nurse | REST API: update bed status |
| `Create` | GET | SuperAdmin, Admin, Nurse | Show bed creation form |
| `Create` | POST | SuperAdmin, Admin, Nurse | Create 1–50 beds |
| `Edit` | GET | SuperAdmin, Admin, Nurse | Show bed edit form |
| `Edit` | POST | SuperAdmin, Admin, Nurse | Update bed properties |
| `Wards` | GET | SuperAdmin, Admin, Nurse | ── Wards (per hospital) ──────────────────────────────── |
| `CreateWard` | GET | SuperAdmin, Admin, Nurse | Shows: create ward |
| `CreateWard` | POST | SuperAdmin, Admin, Nurse | Saves: create ward |
| `EditWard` | GET | SuperAdmin, Admin, Nurse | Shows: edit ward |
| `EditWard` | POST | SuperAdmin, Admin, Nurse | Saves: edit ward |

### BillingController

**File:** `Controllers/BillingController.cs` · **Roles:** Admin, SuperAdmin, Staff, Accountant, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List bills with pagination & filter |
| `Export` | GET | – | Export bills to CSV/PDF |
| `DownloadReceipt` | GET | – | Download bill PDF receipt |
| `ThermalReceipt` | GET | – | Shows: thermal receipt |
| `ThermalPaymentReceipt` | GET | – | Shows: thermal payment receipt |
| `Details` | GET | – | View bill details |
| `Create` | GET | – | Show bill creation form |
| `Create` | POST | – | Create new bill |
| `Pay` | GET | – | Show payment form |
| `Pay` | POST | – | Process offline payment |
| `GatewaySettings` | GET | Admin, SuperAdmin | View payment gateway config |
| `GatewaySettings` | POST | Admin, SuperAdmin | Save gateway settings |
| `Checkout` | GET | – | Initiate online payment |
| `StartCheckout` | POST | – | Saves: start checkout |
| `GatewayReturn` | GET | without signing in | Handle gateway callback |
| `GatewayCallback` | GET | without signing in | The provider's server reports a payment. |
| `OnlinePayments` | GET | Office | Shows: online payments |
| `CheckPayment` | POST | Office | Saves: check payment |
| `DecidePayment` | POST | Office | Saves: decide payment |
| `RefundPayment` | POST | Office | Saves: refund payment |
| `ComparePayments` | POST | Office | Saves: compare payments |
| `TestCharges` | GET | TestChargeService.Office | ── Charges for laboratory tests and imaging ───────────────────────────── |
| `PriceTest` | POST | TestChargeService.Office | Saves: price test |
| `WaiveTest` | POST | TestChargeService.Office | Saves: waive test |
| `SettleTest` | POST | TestChargeService.Office | Saves: settle test |
| `SwitchTestCharges` | POST | Admin, SuperAdmin | Saves: switch test charges |

### BirthDeathController

**File:** `Controllers/BirthDeathController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List birth records |
| `CreateBirth` | GET | – | Show birth record form |
| `CreateBirth` | POST | – | Create birth record |
| `BirthDetails` | GET | – | View birth record details |
| `Deaths` | GET | – | List death records |
| `CreateDeath` | GET | – | Show death record form |
| `CreateDeath` | POST | – | Create death record |
| `DeathDetails` | GET | – | View death record details |

### BloodBankController

**File:** `Controllers/BloodBankController.cs` · **Roles:** BloodSafetyService.Everyone

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View blood inventory & issue history |
| `UpdateInventory` | POST | – | Upsert blood group stock |
| `Units` | GET | – | ── Bags ── |
| `AddUnit` | POST | BloodSafetyService.Keepers | Saves: add unit |
| `DiscardUnit` | POST | BloodSafetyService.Keepers | Saves: discard unit |
| `ReleaseUnit` | POST | BloodSafetyService.Keepers | Saves: release unit |
| `Tests` | GET | – | ── Blood groups and cross-matches ── |
| `AddGroupTest` | POST | BloodSafetyService.Laboratory | Saves: add group test |
| `ConfirmGroupTest` | POST | BloodSafetyService.Laboratory | Saves: confirm group test |
| `WithdrawGroupTest` | POST | Pathologist | Saves: withdraw group test |
| `CrossMatch` | POST | BloodSafetyService.Laboratory | Saves: cross match |
| `Issue` | GET | – | Show blood issue form |
| `Issue` | POST | – | Issue blood to patient |
| `Transfusions` | GET | – | ── Transfusions ── |
| `StartTransfusion` | POST | Doctor, Nurse | Saves: start transfusion |
| `EndTransfusion` | POST | Doctor, Nurse | Saves: end transfusion |
| `ReturnBag` | POST | BloodSafetyService.Keepers | Saves: return bag |
| `ReportReaction` | POST | Doctor, Nurse | Saves: report reaction |
| `CloseReaction` | POST | Doctor, Pathologist | Saves: close reaction |

### CertificateController

**File:** `Controllers/CertificateController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Radiologist, Staff

Certificates & ID Cards module controller. Accessible to all non-Patient roles: Admin, SuperAdmin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, Staff, LabTechnician, Radiologist. Patient role is blocked by the [Authorize] gate.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View certificates & ID cards |
| `Birth` | GET | – | Birth certificate page |
| `CreateBirth` | POST | – | Generate birth certificate |
| `Death` | GET | – | Death certificate page |
| `CreateDeath` | POST | – | Generate death certificate |
| `GenerateCertificate` | GET | Admin, SuperAdmin | Show staff certificate form |
| `GenerateCertificate` | POST | Admin, SuperAdmin | Generate staff certificate |
| `GenerateIdCard` | GET | Admin, SuperAdmin | Show ID card form |
| `GenerateIdCard` | POST | Admin, SuperAdmin | Generate staff ID card |

### ChatbotAdminController

**File:** `Controllers/ChatbotAdminController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `RefreshHelp` | POST | – | Reads the help files again, for example after a topic was changed on the server. |
| `Settings` | GET | – | View chatbot admin settings |
| `Settings` | POST | – | Save chatbot settings |
| `Analytics` | GET | – | View chatbot analytics |
| `Escalations` | GET | – | View escalation queue |
| `ResolveEscalation` | POST | – | Resolve escalation |

### ChatbotController

**File:** `Controllers/ChatbotController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | without signing in | Chatbot interface page |
| `State` | GET | without signing in | What the window needs when it is opened: terms if they were not accepted yet, languages and first questions. |
| `AskJson` | POST | without signing in | AJAX: send prompt, get JSON |
| `History` | GET | – | Shows: history |
| `Sessions` | GET | – | Shows: sessions |
| `AcceptConsent` | POST | – | Record consent |
| `Forget` | POST | – | Deletes the person's own conversations and withdraws the consent. |
| `SubmitFeedback` | POST | – | Submit chatbot feedback |
| `Escalate` | POST | – | Escalate to human |

### PatientLookupController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Search used by the patient pickers: name, patient number or phone, at most 15 matches.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |

### ClinicalChartController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist

── Chart ────────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Chart` | GET | – | Shows: chart |
| `EmergencyAccess` | GET | – | Shows: emergency access |
| `EmergencyAccess` | POST | Doctor, Nurse | Saves: emergency access |
| `AccessReview` | GET | SuperAdmin, Admin | Shows: access review |
| `ReviewAccess` | POST | SuperAdmin, Admin | Saves: review access |
| `Restrict` | POST | – | Saves: restrict |
| `AddAllergy` | POST | – | Saves: add allergy |
| `UpdateAllergy` | POST | – | Saves: update allergy |
| `VerifyAllergy` | POST | – | Saves: verify allergy |
| `AllergyStatus` | POST | – | Saves: allergy status |
| `AddProblem` | POST | – | Saves: add problem |
| `ProblemStatus` | POST | – | Saves: problem status |
| `AddHistory` | POST | – | Saves: add history |
| `AddImmunization` | POST | – | Saves: add immunization |
| `InError` | POST | – | Saves: in error |
| `AddVitals` | POST | – | Saves: add vitals |
| `StrikeVitals` | POST | – | Saves: strike vitals |
| `AddConsent` | POST | – | Saves: add consent |
| `AddNote` | POST | – | Saves: add note |
| `Note` | GET | – | Shows: note |
| `AmendNote` | POST | – | Saves: amend note |
| `Form` | GET | – | Shows: form |
| `SaveForm` | POST | – | Saves: save form |
| `FormEntry` | GET | – | Shows: form entry |

### OrdersController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist, Pharmacist

── Orders ───────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | Doctor, Nurse | Shows: create |
| `Create` | POST | Doctor, Nurse | Saves: create |
| `Details` | GET | – | Shows: details |
| `Authorise` | POST | ClinicalRoles.Doctor | Saves: authorise |
| `Reject` | POST | ClinicalRoles.Doctor | Saves: reject |
| `Cancel` | POST | Doctor, Nurse | Saves: cancel |
| `Complete` | POST | Doctor, Nurse | Saves: complete |

### EmarController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist

── eMAR ─────────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Chart` | GET | – | Shows: chart |
| `Record` | POST | Doctor, Nurse | Saves: record |
| `Stop` | POST | ClinicalRoles.Doctor | Saves: stop |
| `Verify` | POST | Pharmacist | Saves: verify |
| `Labels` | GET | – | Wristband and dose labels with barcodes for bedside scanning. |

### ResultsController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist

── Results ──────────────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Acknowledge` | POST | ClinicalRoles.Doctor | Saves: acknowledge |

### DecisionSupportController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist

── Alerts and rules ─────────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Answer` | POST | Doctor, Nurse | Saves: answer |
| `Rules` | GET | – | Shows: rules |
| `Rule` | GET | – | One rule with its versions, tests and history. |
| `AddRule` | POST | RuleEditors | Saves: add rule |
| `AddVersion` | POST | RuleEditors | Saves: add version |
| `TestRule` | POST | RuleEditors | Saves: test rule |
| `ApproveRule` | POST | ClinicalRoles.Doctor | Saves: approve rule |
| `RejectRule` | POST | ClinicalRoles.Doctor | Saves: reject rule |
| `RollBackRule` | POST | ClinicalRoles.Doctor | Saves: roll back rule |
| `SwitchRule` | POST | RuleEditors | Saves: switch rule |

### MedicineReferenceController

**File:** `Controllers/Clinical/ClinicalControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Pharmacist

── Medicine reference ───────────────────────────────────────

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Import` | POST | SuperAdmin, Admin, Pharmacist | Saves: import |
| `Approve` | POST | Doctor, Pharmacist | Saves: approve |
| `Activate` | POST | Doctor, Pharmacist | Saves: activate |
| `Retire` | POST | Doctor, Pharmacist | Saves: retire |
| `Links` | GET | – | The hospital's medicines and the reference entry a pharmacist has confirmed for each. |
| `Search` | GET | – | Shows: search |
| `Link` | POST | Pharmacist | Saves: link |
| `Unlink` | POST | Pharmacist | Saves: unlink |

### ControlledMedicinesController

**File:** `Controllers/Clinical/ControlledMedicinesController.cs` · **Roles:** ControlledMedicineService.Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Place` | GET | – | Shows: place |
| `Register` | GET | – | One register for a period, newest first; it can be printed. |
| `Receive` | POST | Pharmacist, Doctor, Nurse | Saves: receive |
| `Move` | POST | Keepers | Saves: move |
| `Give` | POST | Doctor, Nurse | Saves: give |
| `Dispense` | POST | Keepers | Saves: dispense |
| `Discard` | POST | Keepers | Saves: discard |
| `Correct` | POST | Keepers | Saves: correct |
| `CheckEntry` | POST | ControlledMedicineService.Supervisors | Saves: check entry |
| `Count` | GET | Keepers | ── Counts ── |
| `Count` | POST | Keepers | Saves: count |
| `Settle` | POST | ControlledMedicineService.Supervisors | Saves: settle |
| `Medicines` | GET | ControlledMedicineService.Supervisors | ── What is controlled, and where ── |
| `Mark` | POST | ControlledMedicineService.Supervisors | Saves: mark |
| `End` | POST | ControlledMedicineService.Supervisors | Saves: end |
| `AddPlace` | POST | ControlledMedicineService.Supervisors | Saves: add place |
| `ChangePlace` | POST | ControlledMedicineService.Supervisors | Saves: change place |

### BedFlowController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Forecast` | GET | – | Shows: forecast |
| `Expected` | POST | Doctor, Nurse | Saves: expected |
| `Plan` | POST | Doctor, Nurse | Saves: plan |
| `ClosePlan` | POST | Doctor, Nurse | Saves: close plan |
| `Reserve` | POST | SuperAdmin, Admin, Doctor, Nurse | Saves: reserve |
| `EndReservation` | POST | SuperAdmin, Admin, Doctor, Nurse | Saves: end reservation |

### TheatreRecordsController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Operation` | GET | – | Shows: operation |
| `AddMember` | POST | – | Saves: add member |
| `RemoveMember` | POST | – | Saves: remove member |

### LabQualityController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, LabTechnician, Pathologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `AddRun` | POST | – | Saves: add run |
| `Import` | POST | – | Saves: import |

### ImagingController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Staff, Doctor, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Study` | GET | – | Shows: study |
| `Series` | GET | – | The series of the linked study. |
| `Preview` | GET | – | Shows: preview |
| `Schedule` | POST | – | Saves: schedule |
| `Move` | POST | – | Saves: move |
| `Authorise` | POST | Radiologist | Saves: authorise |
| `Link` | POST | – | Saves: link |

### ClaimsController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Accountant, Staff, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Exchange` | GET | – | ── Files for insurers ─────────────────────────────────── |
| `SaveProfile` | POST | SuperAdmin, Admin | Saves: save profile |
| `CreateBatch` | POST | – | Saves: create batch |
| `Download` | GET | – | Shows: download |
| `MoveBatch` | POST | – | Saves: move batch |
| `Import` | POST | – | Saves: import |
| `RecordOnBill` | POST | – | Saves: record on bill |
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Move` | POST | – | Saves: move |

### InfectionControlController

**File:** `Controllers/Clinical/DepartmentControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pathologist, LabTechnician

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Report` | POST | Doctor, Nurse | Saves: report |
| `Update` | POST | Doctor, Nurse | Saves: update |
| `Indicators` | GET | SuperAdmin, Admin, Doctor | Indicators calculated from the records of a period. |

### DraftsController

**File:** `Controllers/Clinical/DraftsController.cs` · **Roles:** SuperAdmin, Admin, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Rules` | POST | SuperAdmin, Admin | Saves: rules |
| `Start` | POST | ClinicalRoles.Doctor | Saves: start |
| `State` | GET | ClinicalRoles.Doctor | Shows: state |
| `Take` | POST | ClinicalRoles.Doctor | Saves: take |

### DuplicatePatientsController

**File:** `Controllers/Clinical/DuplicatePatientsController.cs` · **Roles:** SuperAdmin, Admin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Compare` | GET | – | Shows: compare |
| `Merge` | POST | – | Saves: merge |
| `NotSame` | POST | – | Saves: not same |
| `Details` | GET | – | Shows: details |
| `MoveLate` | POST | – | Saves: move late |
| `Undo` | POST | – | Saves: undo |

### EarlyWarningController

**File:** `Controllers/Clinical/EarlyWarningController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Choose` | POST | ClinicalRoles.Doctor | Saves: choose |
| `EndChoice` | POST | ClinicalRoles.Doctor | Saves: end choice |
| `Scales` | GET | Authors | ── Scales ── |
| `Scale` | GET | Authors | Shows: scale |
| `Propose` | GET | Authors | An empty form, or the values of an earlier version to change. |
| `Propose` | POST | Authors | Saves: propose |
| `Approve` | POST | ClinicalRoles.Doctor | Saves: approve |
| `Reject` | POST | ClinicalRoles.Doctor | Saves: reject |
| `EndScale` | POST | ClinicalRoles.Doctor | Saves: end scale |
| `RollBack` | POST | ClinicalRoles.Doctor | Saves: roll back |

### GrowthController

**File:** `Controllers/Clinical/GrowthController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Patient` | GET | – | Shows: patient |
| `Add` | POST | Doctor, Nurse | Saves: add |
| `StrikeOut` | POST | Doctor, Nurse | Saves: strike out |
| `Gestation` | POST | Doctor, Nurse | Saves: gestation |
| `References` | GET | Office | ── References ── |
| `LoadCdc` | POST | Office | Saves: load cdc |
| `Import` | POST | Office | Saves: import |
| `Decide` | POST | ClinicalRoles.Doctor | Saves: decide |
| `End` | POST | ClinicalRoles.Doctor | Saves: end |

### LanguagesController

**File:** `Controllers/Clinical/LanguagesController.cs` · **Roles:** SuperAdmin, Admin, Doctor

Languages of the interface: offer, choice of each person, approval of the clinical words.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Words` | GET | – | Shows: words |
| `Save` | POST | – | Saves: save |
| `Approve` | POST | – | Saves: approve |
| `Withdraw` | POST | – | Saves: withdraw |

### LanguageController

**File:** `Controllers/Clinical/LanguagesController.cs`

The language list at the top of every page. Also works before the sign-in.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Choose` | POST | – | Saves: choose |

### LedgerController

**File:** `Controllers/Clinical/LedgerController.cs` · **Roles:** LedgerService.Users

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Open` | POST | – | Saves: open |
| `Collect` | POST | – | Saves: collect |
| `Close` | POST | – | Saves: close |
| `Reopen` | POST | SuperAdmin, Admin | Saves: reopen |
| `Account` | GET | – | Shows: account |
| `Entries` | GET | – | Shows: entries |
| `Entry` | GET | – | Shows: entry |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Reverse` | POST | – | Saves: reverse |
| `Accounts` | GET | – | Shows: accounts |
| `SaveAccount` | POST | – | Saves: save account |
| `Export` | GET | – | Shows: export |

### MedicineReconciliationController

**File:** `Controllers/Clinical/MedicineReconciliationController.cs` · **Roles:** MedicineReconciliationService.Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | All open stays of the hospital; those with something to do come first. |
| `Patient` | GET | – | Shows: patient |
| `Add` | POST | MedicineReconciliationService.Recorders | Saves: add |
| `Change` | POST | MedicineReconciliationService.Recorders | Saves: change |
| `End` | POST | MedicineReconciliationService.Recorders | Saves: end |
| `Compare` | GET | – | Shows: compare |
| `Compare` | POST | ClinicalRoles.Doctor | Saves: compare |
| `Details` | GET | – | Shows: details |

### MicrobiologyController

**File:** `Controllers/Clinical/MicrobiologyController.cs` · **Roles:** MicrobiologyService.Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | MicrobiologyService.Workers | ── Work list ── |
| `Culture` | GET | MicrobiologyService.Laboratory | Shows: culture |
| `Culture` | POST | MicrobiologyService.Laboratory | Saves: culture |
| `Isolate` | GET | MicrobiologyService.Laboratory | One organism with its table of antibiotics. |
| `Isolate` | POST | MicrobiologyService.Laboratory | Saves: isolate |
| `RemoveIsolate` | POST | MicrobiologyService.Laboratory | Saves: remove isolate |
| `Release` | POST | MicrobiologyService.Laboratory | Saves: release |
| `Reopen` | POST | MicrobiologyService.Laboratory | Saves: reopen |
| `Report` | GET | – | The report as it was given out, with all earlier ones. |
| `Decide` | POST | Doctor, Nurse | ── Infection control ── |
| `Resistance` | GET | MicrobiologyService.Overview | ── Resistance ── |
| `Lists` | GET | MicrobiologyService.Overview | ── Lists of the hospital ── |
| `SaveOrganism` | POST | MicrobiologyService.Laboratory | Saves: save organism |
| `SaveAntibiotic` | POST | MicrobiologyService.Laboratory | Saves: save antibiotic |
| `Link` | POST | MicrobiologyService.Linkers | Saves: link |
| `Unlink` | POST | MicrobiologyService.Linkers | Saves: unlink |
| `AddRule` | POST | Doctor, MicrobiologyService.Laboratory | Saves: add rule |
| `ApproveRule` | POST | MicrobiologyService.Approvers | Saves: approve rule |
| `EndRule` | POST | Doctor, MicrobiologyService.Laboratory | Saves: end rule |
| `SaveStandard` | POST | Pathologist | Saves: save standard |

### NationalDataController

**File:** `Controllers/Clinical/NationalDataController.cs` · **Roles:** SuperAdmin, Admin, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin, Admin | Main page of this area |
| `Doctor` | POST | SuperAdmin, Admin | Saves: doctor |
| `Hospital` | POST | SuperAdmin, Admin | Saves: hospital |
| `Patient` | GET | – | Shows: patient |
| `Patient` | POST | – | Saves: patient |

### OrderSetsController

**File:** `Controllers/Clinical/OrderSetsController.cs` · **Roles:** OrderSetService.Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | ── Lists ── |
| `Details` | GET | – | A set with all its versions, and how often it was used. |
| `Create` | GET | ClinicalRoles.Doctor | ── Writing ── |
| `Create` | POST | ClinicalRoles.Doctor | Saves: create |
| `Edit` | GET | ClinicalRoles.Doctor | Shows: edit |
| `Edit` | POST | ClinicalRoles.Doctor | Saves: edit |
| `Line` | GET | ClinicalRoles.Doctor | Shows: line |
| `Line` | POST | ClinicalRoles.Doctor | Saves: line |
| `RemoveLine` | POST | ClinicalRoles.Doctor | Saves: remove line |
| `MoveUp` | POST | ClinicalRoles.Doctor | Saves: move up |
| `NewVersion` | POST | ClinicalRoles.Doctor | Saves: new version |
| `Submit` | POST | ClinicalRoles.Doctor | ── Approval ── |
| `Approve` | POST | ClinicalRoles.Doctor | Saves: approve |
| `SendBack` | POST | ClinicalRoles.Doctor | Saves: send back |
| `Withdraw` | POST | ClinicalRoles.Doctor | Saves: withdraw |
| `Switch` | POST | SuperAdmin, Admin, Doctor | Saves: switch |
| `Place` | GET | Doctor, Nurse | Shows: place |
| `Place` | POST | Doctor, Nurse | Saves: place |
| `Placed` | GET | – | Shows: placed |
| `Authorise` | POST | ClinicalRoles.Doctor | Saves: authorise |

### PatientMessagesController

**File:** `Controllers/Clinical/PatientMessagesController.cs` · **Roles:** PatientMessageService.Users

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Conversation` | GET | – | Shows: conversation |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Answer` | POST | – | A refused answer keeps its text: nobody should write it twice. |
| `Note` | POST | – | Saves: note |
| `Take` | POST | – | Saves: take |
| `PassOn` | POST | – | Saves: pass on |
| `Close` | POST | – | Saves: close |
| `Reopen` | POST | – | Saves: reopen |

### PortalAccessController

**File:** `Controllers/Clinical/PatientMessagesController.cs` · **Roles:** PortalAccessService.Ending

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | PortalAccessService.Granting | Shows: create |
| `Create` | POST | PortalAccessService.Granting | Saves: create |
| `End` | POST | – | Saves: end |
| `Rules` | POST | PortalAccessService.Granting | Saves: rules |

### CareDecisionsController

**File:** `Controllers/Clinical/PatientSafetyControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Patient` | GET | – | Shows: patient |
| `Decide` | POST | ClinicalRoles.Doctor | Saves: decide |
| `Withdraw` | POST | ClinicalRoles.Doctor | Saves: withdraw |
| `AddDocument` | POST | Doctor, Nurse | Saves: add document |
| `EndDocument` | POST | Doctor, Nurse | Saves: end document |

### DoseLimitsController

**File:** `Controllers/Clinical/PatientSafetyControllers.cs` · **Roles:** Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Propose` | GET | Experts | Shows: propose |
| `Propose` | POST | Experts | Saves: propose |
| `Limit` | GET | – | One limit, with a trial that runs the same comparison as a real order. |
| `Decide` | POST | Experts | Saves: decide |
| `End` | POST | Experts | Saves: end |
| `KidneyTest` | POST | Experts | Saves: kidney test |
| `Patient` | GET | – | Shows: patient |
| `AddKidney` | POST | Doctor, Nurse, Pharmacist | Saves: add kidney |
| `StrikeOut` | POST | Doctor, Nurse, Pharmacist | Saves: strike out |

### DietController

**File:** `Controllers/Clinical/PatientSafetyControllers.cs` · **Roles:** Readers

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Stay` | GET | SuperAdmin, Admin, Doctor, Nurse | Shows: stay |
| `Order` | POST | Doctor, Nurse | Saves: order |
| `Cancel` | POST | Doctor, Nurse | Saves: cancel |

### WaitingListController

**File:** `Controllers/Clinical/WaitingListController.cs` · **Roles:** WaitingListService.Users

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Edit` | GET | – | Shows: edit |
| `Edit` | POST | – | Saves: edit |
| `Remove` | POST | – | Saves: remove |
| `Return` | POST | – | Saves: return |
| `Free` | GET | – | ── Free times ── |
| `Offer` | GET | – | Shows: offer |
| `Offer` | POST | – | Saves: offer |
| `Answer` | POST | – | The answer the patient gave on the phone or at the desk. |
| `Withdraw` | POST | – | Saves: withdraw |
| `SmsChoice` | POST | – | Saves: sms choice |

### EmergencyController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Board` | GET | – | The board without the page around it; the dashboard loads it again every 20 seconds. |
| `Register` | GET | – | Shows: register |
| `Register` | POST | – | Saves: register |
| `Details` | GET | – | Shows: details |
| `Triage` | POST | Doctor, Nurse | Saves: triage |
| `StartTreatment` | POST | Doctor, Nurse | Saves: start treatment |
| `Observe` | POST | Doctor, Nurse | Saves: observe |
| `AssignBed` | POST | Doctor, Nurse | Saves: assign bed |
| `Discharge` | POST | ClinicalRoles.Doctor | Saves: discharge |
| `Transfer` | POST | ClinicalRoles.Doctor | Saves: transfer |
| `Left` | POST | – | Saves: left |
| `Admit` | POST | ClinicalRoles.Doctor | Saves: admit |
| `Categories` | GET | SuperAdmin, Admin, ClinicalRoles.Doctor | Shows: categories |
| `ProposeScale` | POST | SuperAdmin, Admin, ClinicalRoles.Doctor | Saves: propose scale |
| `ApproveScale` | POST | ClinicalRoles.Doctor | Saves: approve scale |
| `RejectScale` | POST | ClinicalRoles.Doctor | Saves: reject scale |
| `RollBackScale` | POST | ClinicalRoles.Doctor | Saves: roll back scale |
| `Report` | GET | SuperAdmin, Admin, Doctor, Nurse | Shows: report |

### NursingController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Patient` | GET | – | Shows: patient |
| `Assign` | POST | – | Saves: assign |
| `AddTask` | POST | Doctor, Nurse | Saves: add task |
| `FinishTask` | POST | Doctor, Nurse | Saves: finish task |
| `AddPlan` | POST | Doctor, Nurse | Saves: add plan |
| `EvaluatePlan` | POST | Doctor, Nurse | Saves: evaluate plan |
| `AddFluid` | POST | Doctor, Nurse | Saves: add fluid |
| `StrikeFluid` | POST | Doctor, Nurse | Saves: strike fluid |
| `AddHandover` | POST | Doctor, Nurse | Saves: add handover |
| `AcceptHandover` | POST | Doctor, Nurse | Saves: accept handover |

### RosterController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Mine` | GET | – | Shows: mine |
| `Plan` | POST | SuperAdmin, Admin | Saves: plan |
| `Remove` | POST | SuperAdmin, Admin | Saves: remove |
| `SaveShift` | POST | SuperAdmin, Admin | Saves: save shift |

### ProcurementController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `RequestItems` | POST | – | Saves: request items |
| `Decide` | POST | Buyers | Saves: decide |
| `Order` | GET | Buyers | Shows: order |
| `Order` | POST | Buyers | Saves: order |
| `OrderDetails` | GET | Buyers | Shows: order details |
| `Bill` | POST | Buyers | Saves: bill |
| `CancelOrder` | POST | Buyers | Saves: cancel order |
| `Transfers` | GET | Buyers | Shows: transfers |
| `Transfer` | POST | Buyers | Saves: transfer |
| `Expiry` | GET | – | Medicines and received batches that expire soon. |

### SpecialtyController

**File:** `Controllers/Clinical/WardControllers.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Open` | POST | Doctor, Nurse | Saves: open |
| `Case` | GET | – | Shows: case |
| `Update` | POST | Doctor, Nurse | Saves: update |
| `Charge` | POST | – | Saves: charge |

### CmsController

**File:** `Controllers/CmsController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List CMS pages |
| `IndexExport` | GET | – | Export CMS pages |
| `CreatePage` | GET | – | Show page creation form |
| `CreatePage` | POST | – | Create CMS page |
| `EditPage` | GET | – | Show page edit form |
| `EditPage` | POST | – | Update CMS page |
| `DeletePage` | POST | – | Delete CMS page |
| `Notices` | GET | – | List CMS notices |
| `NoticesExport` | GET | – | Export notices |
| `CreateNotice` | GET | – | Show notice creation form |
| `CreateNotice` | POST | – | Create CMS notice |
| `EditNotice` | GET | – | Show notice edit form |
| `EditNotice` | POST | – | Update CMS notice |
| `DeleteNotice` | POST | – | Delete CMS notice |
| `Menu` | GET | – | List CMS menu items |
| `MenuExport` | GET | – | Export menu |
| `CreateMenuItem` | GET | – | Show menu item form |
| `CreateMenuItem` | POST | – | Create menu item |
| `DeleteMenuItem` | POST | – | Delete menu item |
| `NotificationSettings` | GET | – | View CMS notification config |
| `NotificationSettings` | POST | – | View CMS notification config |
| `SendTestSms` | POST | – | Saves: send test sms |
| `SendTestEmail` | POST | – | Saves: send test email |
| `RunSmtpHealthCheck` | POST | – | Saves: run smtp health check |
| `ClearNotificationTestHistory` | POST | – | Saves: clear notification test history |
| `DeliveryLogs` | GET | – | Shows: delivery logs |
| `DeliveryLogsExport` | GET | – | Shows: delivery logs export |
| `AppointmentRequests` | GET | – | Shows: appointment requests |
| `AppointmentRequestsExport` | GET | – | Shows: appointment requests export |
| `ReviewDuplicates` | GET | – | Shows: review duplicates |
| `ReviewDuplicatesExport` | GET | – | Shows: review duplicates export |
| `UpdateRequestStatus` | POST | – | Saves: update request status |

### DashboardController

**File:** `Controllers/DashboardController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main dashboard with KPIs & charts |
| `Admin` | GET | – | Admin dashboard |
| `Patient` | GET | – | Patient-focused dashboard |
| `Appointment` | GET | – | Appointment-focused dashboard |
| `Billing` | GET | – | Billing-focused dashboard |

### DischargeController

**File:** `Controllers/DischargeController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | GET /Discharge – discharge reports of all patients (choose a patient or search by name) and patients still admitted. |
| `Patient` | GET | – | GET /Discharge/Patient?admissionId=5 – the Discharge Patient form. |
| `Patient` | POST | – | Saves: patient |
| `Details` | GET | – | GET /Discharge/Details/5 – the report as it prints, with Download PDF, Print and Complete. |
| `ForAdmission` | GET | – | GET /Discharge/ForAdmission/5 – the report of an admission (created for older discharges without one). |
| `Edit` | GET | – | Shows: edit |
| `Edit` | POST | – | Saves: edit |
| `Reopen` | POST | Admin, SuperAdmin | Saves: reopen |
| `Download` | GET | – | GET /Discharge/Download/5 – PDF with the hospital letterhead and logo. |

### DownloadCenterController

**File:** `Controllers/DownloadCenterController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List downloadable files |
| `Upload` | GET | Admin, SuperAdmin | Show upload form |
| `Upload` | POST | Admin, SuperAdmin | Upload file |
| `Download` | GET | – | Download file & increment counter |
| `Delete` | POST | Admin, SuperAdmin | Delete file |

### EquipmentController

**File:** `Controllers/EquipmentController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Equipment register: assets of the active hospital with preventive-maintenance and calibration schedules, due/overdue alerts and service history. All staff can view the register and report a fault; Admin/SuperAdmin manage assets and record services.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Create` | GET | SuperAdmin, Admin | Shows: create |
| `Create` | POST | SuperAdmin, Admin | Saves: create |
| `Edit` | GET | SuperAdmin, Admin | Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | Saves: edit |
| `LogService` | POST | SuperAdmin, Admin | Record maintenance, calibration, repair or inspection; updates the schedule and status. |
| `ReportFault` | POST | – | Any staff member can report a fault; the device is marked out of service until it is repaired. |

### FrontOfficeController

**File:** `Controllers/FrontOfficeController.cs` · **Roles:** Admin, SuperAdmin, Staff, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Front office dashboard |
| `Visitors` | GET | – | Visitor log |
| `AddVisitor` | POST | – | Log visitor |
| `CheckOutVisitor` | POST | – | Check out visitor |
| `Complaints` | GET | – | View complaints |
| `AddComplaint` | POST | – | Register complaint |
| `UpdateComplaintStatus` | POST | – | Update complaint status |
| `DispatchReceive` | GET | – | View dispatch/receive records |
| `AddDispatchReceive` | POST | – | Add dispatch/receive record |

### HomeController

**File:** `Controllers/HomeController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Home/landing page |
| `Privacy` | GET | – | Privacy policy page |
| `Terms` | GET | – | Shows: terms |
| `Error` | GET | – | Error page |
| `HttpStatus` | GET | – | Re-executed by UseStatusCodePagesWithReExecute for empty 4xx/5xx page responses. |

### HospitalController

**File:** `Controllers/HospitalController.cs`

Multi-hospital (branches of one group): hospital list, staff access and the hospital switcher.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin, Admin | Main page of this area |
| `Create` | GET | SuperAdmin, Admin | Adding hospitals to the group is for SuperAdmins. |
| `Create` | POST | SuperAdmin, Admin | Saves: create |
| `Edit` | GET | SuperAdmin, Admin | Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | Saves: edit |
| `Access` | GET | SuperAdmin, Admin | Shows: access |
| `Access` | POST | SuperAdmin, Admin | Saves: access |
| `UserAccess` | GET | SuperAdmin, Admin | Shows: user access |
| `UserAccess` | POST | SuperAdmin, Admin | Saves: user access |
| `Switch` | POST | – | Saves: switch |

### ConnectedAppsController

**File:** `Controllers/Integration/ConnectedAppsController.cs` · **Roles:** Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Start` | GET | – | Opens an app for a patient. |
| `End` | POST | – | Saves: end |
| `Authorize` | GET | – | An app asks for access. |
| `Decide` | POST | – | Saves: decide |

### FhirController

**File:** `Controllers/Integration/FhirController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Token` | POST | – | ── Sign-in ────────────────────────────────────────────── OAuth 2.0 client credentials. |
| `SmartConfiguration` | GET | – | ── Capabilities ───────────────────────────────────────── SMART App Launch: where and how apps sign in. |
| `Metadata` | GET | – | ── Capabilities ───────────────────────────────────────── |
| `Read` | GET | – | Shows: read |
| `Search` | GET | – | Shows: search |
| `Change` | GET | – | Changes are not offered: clinical entries need a responsible person in the program. |

### IntegrationsController

**File:** `Controllers/Integration/IntegrationsController.cs` · **Roles:** SuperAdmin, Admin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Fhir` | GET | – | Shows: fhir |
| `AddFhirClient` | POST | – | Saves: add fhir client |
| `SignOn` | GET | SuperAdmin | ── Single sign-on ─────────────────────────────────────── |
| `SaveSignOn` | POST | SuperAdmin | Saves: save sign on |
| `DisconnectSignOn` | POST | SuperAdmin | Saves: disconnect sign on |
| `TestSignOn` | POST | SuperAdmin | Saves: test sign on |
| `Mobile` | GET | – | ── Mobile app ─────────────────────────────────────────── |
| `SaveMobile` | POST | – | Saves: save mobile |
| `EndDevice` | POST | – | Saves: end device |
| `Pacs` | GET | – | Shows: pacs |
| `SavePacs` | POST | – | Saves: save pacs |
| `TestPacs` | POST | – | Saves: test pacs |
| `Telemedicine` | GET | – | ── Video consultations ────────────────────────────────── |
| `SaveTelemedicine` | POST | – | Saves: save telemedicine |
| `DisableFhirClient` | POST | – | Saves: disable fhir client |

### LabDevicesController

**File:** `Controllers/Integration/LabDevicesController.cs` · **Roles:** SuperAdmin, Admin, LabTechnician, Pathologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Device` | GET | – | Shows: device |
| `Save` | POST | SuperAdmin, Admin | Saves: save |
| `LinkTest` | POST | SuperAdmin, Admin, Pathologist | Saves: link test |
| `UnlinkTest` | POST | SuperAdmin, Admin, Pathologist | Saves: unlink test |
| `Messages` | GET | – | Shows: messages |
| `Message` | GET | – | Shows: message |
| `Upload` | POST | – | Saves: upload |
| `Retry` | POST | – | Saves: retry |
| `Dismiss` | POST | – | Saves: dismiss |

### InternalAuditController

**File:** `Controllers/InternalAuditController.cs` · **Roles:** SuperAdmin, Admin

Internal audit programme: plan audits, record findings, raise CAPA from findings, complete with a summary.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Details` | GET | – | Shows: details |
| `Start` | POST | – | Saves: start |
| `AddFinding` | POST | – | Saves: add finding |
| `Complete` | POST | – | Saves: complete |

### InventoryController

**File:** `Controllers/InventoryController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List inventory items |
| `Create` | GET | Admin, SuperAdmin | Show item creation form |
| `Create` | POST | Admin, SuperAdmin | Create inventory item |
| `Edit` | GET | Admin, SuperAdmin | Show item edit form |
| `Edit` | POST | Admin, SuperAdmin | Update inventory item |
| `Transactions` | GET | – | List inventory transactions |
| `AddTransaction` | GET | – | Show transaction form |
| `AddTransaction` | POST | – | Record stock transaction |
| `Consume` | GET | – | Shows: consume |
| `Consume` | POST | – | Issues stock to a department (optionally for a patient, optionally charged to the patient's bill). |
| `Consumption` | GET | – | Consumption report: stock issued by department and patient, with cost value. |
| `LowStock` | GET | – | View low stock items |

### IPDController

**File:** `Controllers/IPDController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List IPD admissions with filters |
| `Dashboard` | GET | – | Shows: dashboard |
| `Details` | GET | – | IPD admission detail |
| `Create` | GET | Admin, SuperAdmin, Doctor, Staff, Nurse | Show admission form |
| `Create` | POST | Admin, SuperAdmin, Doctor, Staff, Nurse | Create IPD admission |
| `Edit` | GET | Admin, SuperAdmin, Doctor, Staff | Show admission edit form |
| `Edit` | POST | Admin, SuperAdmin, Doctor, Staff | Update IPD admission |
| `Discharge` | POST | Admin, SuperAdmin, Doctor, Nurse | Discharge patient, generate bill |
| `DischargeImmediately` | GET | – | Former one-click discharge; replaced by Discharge Patient (DischargeController) and not routed. |
| `GetAvailableBedsForWard` | GET | – | AJAX: available beds |
| `GetPatientMedicalHistory` | GET | – | AJAX: patient history |

### LabController

**File:** `Controllers/LabController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, LabTechnician, Pathologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List lab tests |
| `Dashboard` | GET | – | Shows: dashboard |
| `CreateTest` | GET | – | Show test creation form |
| `CreateTest` | POST | – | Create lab test |
| `EditTest` | GET | – | Show test edit form |
| `EditTest` | POST | – | Update lab test |
| `DeleteTest` | POST | – | Delete lab test |
| `Results` | GET | – | List lab results |
| `OrderTest` | GET | – | Show test order form |
| `OrderTest` | POST | – | Order lab test |
| `ResultDetails` | GET | – | View lab result detail |
| `EditResult` | GET | – | Show result edit form |
| `EditResult` | POST | – | Update lab result |
| `UpdateResultStatus` | POST | – | Update result status (AJAX) |
| `DeleteResult` | POST | – | Delete lab result |
| `Samples` | GET | – | Worklist by stage: awaiting collection, collected, received (awaiting result), awaiting sign-off, signed off, rejected. |
| `Scan` | GET | – | Barcode scanners type the code followed by Enter: find the order by accession or order number. |
| `PrintLabel` | GET | – | Specimen label (50 x 25 mm) with the accession barcode, for label printers. |
| `LabelPrinted` | POST | – | Called by the label page after the print dialog closes: records the label print in the chain of custody. |
| `CollectSample` | POST | – | Saves: collect sample |
| `ReceiveSample` | POST | – | Saves: receive sample |
| `RejectSample` | POST | – | Saves: reject sample |
| `SignOff` | POST | Pathologist | Electronic sign-off by the logged-in pathologist, confirmed by re-entering the password. |
| `RevokeSignOff` | POST | Pathologist | Withdraws a sign-off so that a result can be corrected; the reason is kept in the chain of custody. |
| `GetPatientLabResults` | GET | – | AJAX: patient lab results |
| `GetPendingCount` | GET | – | AJAX: pending test count |
| `GetTestsByCategory` | GET | – | AJAX: tests by category |

### LeaveController

**File:** `Controllers/LeaveController.cs` · **Roles:** Admin, SuperAdmin, Staff, Nurse, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List leave requests |
| `CreateRequest` | GET | – | Shows: create request |
| `CreateRequest` | POST | – | Saves: create request |
| `UpdateStatus` | POST | Admin, SuperAdmin | Approve/reject leave |
| `Types` | GET | Admin, SuperAdmin | Manage leave types |
| `CreateType` | POST | Admin, SuperAdmin | Create leave type |
| `Balances` | GET | – | View leave balances |

### LicenseController

**File:** `Controllers/LicenseController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin | View license status & history |
| `ExportEntitlementMatrix` | GET | SuperAdmin | Export module entitlement CSV |
| `SavePublicKey` | POST | SuperAdmin | Save RSA public key |
| `Upload` | POST | SuperAdmin | Upload signed license file |
| `LoadFromFile` | POST | SuperAdmin | Load license from disk |
| `Renew` | POST | SuperAdmin | Renew license |
| `SendReminder` | POST | SuperAdmin | Force-send license reminder |
| `Expired` | GET | – | Display license-expired page |
| `FeatureLocked` | GET | – | Display feature-locked page |

### LiveConsultationController

**File:** `Controllers/LiveConsultationController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List consultation sessions |
| `Schedule` | GET | – | Show scheduling form |
| `Schedule` | POST | – | Schedule consultation |
| `Details` | GET | – | View session details |
| `UpdateStatus` | POST | – | Update session status |
| `Room` | GET | Doctor | ── The room, for the doctor of the consultation ───────── |
| `Servers` | GET | Doctor | Shows: servers |
| `Poll` | POST | Doctor | Saves: poll |
| `Signal` | POST | Doctor | Saves: signal |
| `Admit` | POST | Doctor | Saves: admit |
| `Problem` | POST | Doctor | Saves: problem |
| `Extend` | POST | Doctor | Saves: extend |
| `Complete` | POST | Doctor | Saves: complete |

### MessagingController

**File:** `Controllers/MessagingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View inbox |
| `Sent` | GET | – | View sent messages |
| `Compose` | GET | – | Show compose form |
| `Compose` | POST | – | Send message |
| `Read` | GET | – | Read message |
| `Delete` | POST | – | Delete message |
| `Broadcast` | GET | Admin, SuperAdmin | Show broadcast form |
| `Broadcast` | POST | Admin, SuperAdmin | Send broadcast |
| `UnreadCount` | GET | – | Shows: unread count |

### MobileController

**File:** `Controllers/Mobile/MobileController.cs`

Sign-in, devices, notifications: for patients and staff.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `SignIn` | POST | without signing in | Saves: sign in |
| `Refresh` | POST | without signing in | Saves: refresh |
| `SignOutHere` | POST | – | Saves: sign out here |
| `Me` | GET | – | Shows: me |
| `Hospital` | POST | – | Saves: hospital |
| `Devices` | GET | – | Shows: devices |
| `SignOutDevice` | POST | – | Saves: sign out device |
| `Notifications` | GET | – | Shows: notifications |
| `Read` | POST | – | Saves: read |
| `ReadAll` | POST | – | Saves: read all |

### MobilePatientController

**File:** `Controllers/Mobile/MobileController.cs` · **Roles:** Patient

The own record of a patient. Every query starts from the patient of the token.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Home` | GET | – | Shows: home |
| `Profile` | GET | – | Shows: profile |
| `Appointments` | GET | – | Shows: appointments |
| `Booking` | GET | – | Shows: booking |
| `Book` | POST | – | Saves: book |
| `Cancel` | POST | – | Saves: cancel |
| `Records` | GET | – | Shows: records |
| `Prescriptions` | GET | – | Shows: prescriptions |
| `Results` | GET | – | Shows: results |
| `Bills` | GET | – | Shows: bills |
| `Payments` | GET | – | Shows: payments |

### MobileStaffController

**File:** `Controllers/Mobile/MobileController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Daily work of staff: appointments, patients, tasks, assignments, shifts and messages.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Home` | GET | – | Shows: home |
| `Appointments` | GET | – | Shows: appointments |
| `Patients` | GET | – | Shows: patients |
| `Patient` | GET | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist | What matters at the bedside. |
| `Tasks` | GET | SuperAdmin, Admin, Doctor, Nurse | Shows: tasks |
| `Finish` | POST | Doctor, Nurse | Saves: finish |
| `Assignments` | GET | SuperAdmin, Admin, Doctor, Nurse | Shows: assignments |
| `Shifts` | GET | – | Shows: shifts |
| `Messages` | GET | – | Shows: messages |
| `Message` | GET | – | Shows: message |
| `Colleagues` | GET | – | Shows: colleagues |
| `Send` | POST | – | Saves: send |

### ModuleManagementController

**File:** `Controllers/ModuleManagementController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin | View module management |
| `ToggleGlobal` | POST | SuperAdmin | SuperAdmin AJAX: toggle a module's global enabled state. |
| `Users` | GET | SuperAdmin | View user module access |
| `UserAccess` | GET | SuperAdmin | Shows the module access grid for a specific user. |
| `SetUserAccess` | POST | SuperAdmin | SuperAdmin AJAX: set per-user module access. |

### MyDevicesController

**File:** `Controllers/MyDevicesController.cs`

Everybody can see on the website which phones are signed in with the own account, and sign out a lost one.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Remove` | POST | – | Saves: remove |

### NotificationsController

**File:** `Controllers/NotificationsController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | View notifications |
| `UnreadCount` | GET | – | Shows: unread count |
| `MarkRead` | POST | – | Saves: mark read |
| `MarkAllRead` | POST | – | Saves: mark all read |
| `Delete` | POST | – | Saves: delete |

### OPDController

**File:** `Controllers/OPDController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List OPD visits with filters |
| `Dashboard` | GET | – | Shows: dashboard |
| `ThermalSlip` | GET | – | Shows: thermal slip |
| `Details` | GET | – | View OPD visit details |
| `Create` | GET | – | Show OPD visit form |
| `Create` | POST | – | Create OPD visit |
| `Edit` | GET | – | Show edit form |
| `Edit` | POST | – | Update OPD visit |
| `Delete` | POST | – | Saves: delete |
| `GetPatientDetails` | GET | – | AJAX endpoints for dynamic content |
| `GetDoctorSchedule` | GET | – | Is the doctor free on this day? |

### OperationTheatreController

**File:** `Controllers/OperationTheatreController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Nurse

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List OT schedules |
| `Details` | GET | – | View OT case details |
| `Create` | GET | – | Show OT case form |
| `Create` | POST | – | Create OT case |
| `Edit` | GET | – | Show edit form |
| `Edit` | POST | – | Update OT case |
| `UpdateStatus` | POST | – | Saves: update status |
| `Availability` | GET | – | Shows: availability |
| `Theatres` | GET | – | Shows: theatres |
| `TheatreDetails` | GET | – | Shows: theatre details |
| `TheatreCreate` | GET | SuperAdmin, Admin | Shows: theatre create |
| `TheatreCreate` | POST | SuperAdmin, Admin | Saves: theatre create |
| `TheatreEdit` | GET | SuperAdmin, Admin | Shows: theatre edit |
| `TheatreEdit` | POST | SuperAdmin, Admin | Saves: theatre edit |
| `ToggleTheatre` | POST | SuperAdmin, Admin | Saves: toggle theatre |
| `AddBlock` | POST | SuperAdmin, Admin | Saves: add block |
| `RemoveBlock` | POST | SuperAdmin, Admin | Saves: remove block |

### PatientController

**File:** `Controllers/PatientController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List patients with search & pagination |
| `Export` | GET | – | Shows: export |
| `Details` | GET | – | View patient details |
| `Create` | GET | – | Show patient creation form |
| `Create` | POST | – | Create patient |
| `Edit` | GET | – | Show edit form |
| `Edit` | POST | – | Update patient |
| `Delete` | GET | – | Delete patient |
| `DeleteConfirmed` | POST | – | Saves: delete confirmed |
| `InsuranceList` | GET | Receptionist, Admin, SuperAdmin | Shows: insurance list |
| `InsuranceCreate` | GET | Receptionist, Admin, SuperAdmin | Shows: insurance create |
| `InsuranceCreate` | POST | Receptionist, Admin, SuperAdmin | Saves: insurance create |
| `InsuranceEdit` | GET | Receptionist, Admin, SuperAdmin | Shows: insurance edit |
| `InsuranceEdit` | POST | Receptionist, Admin, SuperAdmin | Saves: insurance edit |
| `InsuranceDelete` | POST | Receptionist, Admin, SuperAdmin | Saves: insurance delete |

### AccountController (patient portal)

**File:** `Controllers/PatientPortal/AccountController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Login` | GET | without signing in | Display login page |
| `Login` | POST | without signing in | Authenticate user, enforce session/license limits, role redirect |
| `Register` | GET | without signing in | Display user registration form |
| `Register` | POST | without signing in | Process user registration, create account + approval request |
| `Logout` | POST | – | Sign out user, end session |
| `ForgotPassword` | GET | without signing in | Shows: forgot password |
| `ForgotPassword` | POST | without signing in | Saves: forgot password |
| `ResetPassword` | GET | without signing in | Shows: reset password |
| `ResetPassword` | POST | without signing in | Saves: reset password |
| `ConfirmEmail` | GET | without signing in | Shows: confirm email |
| `AccessDenied` | GET | – | Display access-denied page |

### AppointmentsController (patient portal)

**File:** `Controllers/PatientPortal/AppointmentsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | My appointments |
| `AnswerOffer` | POST | – | Saves: answer offer |
| `Details` | GET | – | Shows: details |
| `Book` | GET | – | Shows: book |
| `Book` | POST | – | Saves: book |
| `Reschedule` | GET | – | Shows: reschedule |
| `Reschedule` | POST | – | Saves: reschedule |
| `Cancel` | POST | – | Cancel appointment |
| `GetAvailableSlots` | GET | – | Shows: get available slots |

### BillsController (patient portal)

**File:** `Controllers/PatientPortal/BillsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Pay` | GET | – | Shows: pay |
| `StartPayment` | POST | – | Hands over to the page of the payment provider. |
| `Payment` | GET | – | What became of a payment. |
| `Payments` | GET | – | All online payments of the patient. |
| `Download` | GET | – | Shows: download |
| `Export` | GET | – | Shows: export |

### DashboardController (patient portal)

**File:** `Controllers/PatientPortal/DashboardController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main dashboard with KPIs & charts |
| `Profile` | GET | – | Shows: profile |
| `UploadPhoto` | POST | – | Saves: upload photo |
| `RemovePhoto` | POST | – | Saves: remove photo |
| `UpdateProfile` | POST | – | Saves: update profile |
| `ChangePassword` | GET | – | Shows: change password |
| `ChangePassword` | POST | – | Saves: change password |
| `Export` | GET | – | Shows: export |

### DischargeReportsController (patient portal)

**File:** `Controllers/PatientPortal/DischargeReportsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Download` | GET | – | GET /PatientPortal/DischargeReports/Download/5?inline=true – own, completed reports only. |

### DocumentsController (patient portal)

**File:** `Controllers/PatientPortal/DocumentsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Upload` | POST | – | Saves: upload |
| `Download` | GET | – | Shows: download |
| `Remove` | POST | – | Saves: remove |

### MedicalRecordsController (patient portal)

**File:** `Controllers/PatientPortal/MedicalRecordsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | My medical records |
| `Details` | GET | – | Shows: details |
| `Prescriptions` | GET | – | Shows: prescriptions |
| `LabResults` | GET | – | Shows: lab results |
| `RadiologyResults` | GET | – | Shows: radiology results |
| `DownloadReport` | GET | – | Shows: download report |
| `DownloadPrescriptionsReport` | GET | – | Shows: download prescriptions report |
| `DownloadLabResultsReport` | GET | – | Shows: download lab results report |
| `DownloadRadiologyResultsReport` | GET | – | Shows: download radiology results report |

### MessagesController (patient portal)

**File:** `Controllers/PatientPortal/MessagesController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Conversation` | GET | – | Shows: conversation |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Write` | POST | – | Saves: write |

### PeopleController (patient portal)

**File:** `Controllers/PatientPortal/MessagesController.cs` · **Roles:** Patient

Has no PortalPart: this page must open for the own account and for another person alike.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Open` | POST | – | Saves: open |
| `Back` | POST | – | Saves: back |
| `End` | POST | – | Saves: end |

### SettingsController (patient portal)

**File:** `Controllers/PatientPortal/SettingsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Update` | POST | – | Saves: update |
| `Privacy` | GET | – | Shows: privacy |
| `AskPrivacy` | POST | – | Saves: ask privacy |
| `DownloadMyInformation` | POST | – | Saves: download my information |
| `Security` | GET | – | Shows: security |
| `EnableTwoFactor` | POST | – | Saves: enable two factor |
| `DisableTwoFactor` | POST | – | Saves: disable two factor |
| `SignOutEverywhere` | POST | – | Saves: sign out everywhere |

### VideoVisitsController (patient portal)

**File:** `Controllers/PatientPortal/VideoVisitsController.cs` · **Roles:** Patient

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Agree` | POST | – | Saves: agree |
| `Enter` | POST | – | Waiting room and room in one. |
| `Room` | GET | – | Shows: room |
| `Servers` | GET | – | Shows: servers |
| `Poll` | POST | – | Saves: poll |
| `Signal` | POST | – | Saves: signal |
| `Problem` | POST | – | Saves: problem |
| `Leave` | POST | – | Saves: leave |

### PatientRecordsController

**File:** `Controllers/PatientRecordsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Upload` | POST | – | Saves: upload |
| `Document` | GET | – | Shows: document |
| `Share` | POST | – | Saves: share |
| `Remove` | POST | – | Saves: remove |

### PayrollController

**File:** `Controllers/PayrollController.cs` · **Roles:** Admin, SuperAdmin, Staff, Accountant

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List payroll records |
| `Generate` | GET | Admin, SuperAdmin | Show payroll generation form |
| `Generate` | POST | Admin, SuperAdmin | Generate payroll |
| `MarkPaid` | POST | Admin, SuperAdmin | Saves: mark paid |

### PrescriptionController

**File:** `Controllers/PrescriptionController.cs` · **Roles:** Admin, SuperAdmin, Doctor, Nurse, Staff, Pharmacist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List prescriptions |
| `ThermalPharmacyBill` | GET | – | Shows: thermal pharmacy bill |
| `Details` | GET | – | Get prescription details |
| `PayBill` | POST | Admin, SuperAdmin, Pharmacist, Staff | Records what a patient pays for the medicines of a pharmacy bill, at most what is owed. |
| `Create` | GET | Admin, SuperAdmin, Doctor, Staff | Show prescription form |
| `Create` | POST | Admin, SuperAdmin, Doctor, Staff | Create prescription |
| `Delete` | POST | Admin, SuperAdmin | Delete prescription |
| `Medicines` | GET | – | Medicine inventory |
| `MedicineDetails` | GET | – | Get medicine details |
| `CreateMedicine` | GET | Admin, SuperAdmin, Pharmacist | Show medicine form |
| `CreateMedicine` | POST | Admin, SuperAdmin, Pharmacist | Create medicine |
| `EditMedicine` | GET | Admin, SuperAdmin, Pharmacist | Show medicine edit form |
| `EditMedicine` | POST | Admin, SuperAdmin, Pharmacist | Update medicine |
| `GetLowStockMedicines` | GET | – | AJAX: Get low stock medicines |
| `GetExpiringMedicines` | GET | – | AJAX: Get expiring medicines |

### PrintingController

**File:** `Controllers/PrintingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Pathologist, Radiologist, Staff

Sends receipts straight to a network printer (print mode "network printers" in Settings → Printers).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Receipt` | POST | – | POST /Printing/Receipt – the receipt shown on screen, printed on a receipt printer of the user's hospital. |

### PrintSettingsController

**File:** `Controllers/PrintSettingsController.cs` · **Roles:** SuperAdmin, Admin

Printing settings: the Windows default printer (browser print dialog) or network printers on the LAN / IP, the printer list, receipt options (thermal, 80 mm / 58 mm) and test prints.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Index` | POST | – | Main page of this area |
| `TestReceipt` | GET | – | Shows: test receipt |
| `Printer` | GET | – | Shows: printer |
| `Printer` | POST | – | Saves: printer |
| `DeletePrinter` | POST | – | Saves: delete printer |
| `TestConnection` | POST | – | Saves: test connection |
| `TestPrint` | POST | – | Saves: test print |

### PrivacyController

**File:** `Controllers/PrivacyController.cs` · **Roles:** Admin, SuperAdmin

Privacy: requests of patients, the register of data breaches and the contact shown in the privacy policy.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Answer` | POST | – | Saves: answer |
| `CopyOfRecord` | POST | – | Everything the hospital holds about the patient of a request, for the person who answers it. |
| `Breach` | GET | – | Shows: breach |
| `Breach` | POST | – | Saves: breach |
| `Contact` | POST | – | Saves: contact |

### PublicSiteAdminController

**File:** `Controllers/PublicSiteAdminController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Settings` | GET | – | Public site settings |
| `Settings` | POST | – | Public site settings |

### PurchaseBillsController

**File:** `Controllers/PurchaseBillsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

Bills of items purchased: a vendor invoice is entered as a draft, submitted, approved by a different finance user (or rejected with a reason), the goods are received into stock, and payments are recorded.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | – | Shows: create |
| `Create` | POST | – | Saves: create |
| `Details` | GET | – | Shows: details |
| `AddLine` | POST | – | Saves: add line |
| `RemoveLine` | POST | – | Saves: remove line |
| `Submit` | POST | – | Saves: submit |
| `Decide` | POST | SuperAdmin, Admin, Accountant | Approve or reject a submitted bill; the person who entered it cannot decide on it. |
| `Receive` | POST | – | Goods received: stock lines are added to inventory (IN transactions) at the purchase cost. |
| `AddPayment` | POST | SuperAdmin, Admin, Accountant | Saves: add payment |
| `Cancel` | POST | – | Saves: cancel |

### QualityController

**File:** `Controllers/QualityController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Quality management: dashboard, incident reporting/investigation and CAPA (corrective and preventive actions).

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | SuperAdmin, Admin | Main page of this area |
| `Incidents` | GET | – | Shows: incidents |
| `ReportIncident` | GET | – | Shows: report incident |
| `ReportIncident` | POST | – | Saves: report incident |
| `Incident` | GET | – | Shows: incident |
| `UpdateInvestigation` | POST | SuperAdmin, Admin | Saves: update investigation |
| `AddCapa` | POST | SuperAdmin, Admin | Saves: add capa |
| `CloseIncident` | POST | SuperAdmin, Admin | Saves: close incident |
| `Capa` | GET | – | Shows: capa |
| `UpdateCapa` | POST | – | The owner (or a manager) records progress or completion. |
| `VerifyCapa` | POST | SuperAdmin, Admin | A manager confirms the completed action was effective. |

### QualityDocumentsController

**File:** `Controllers/QualityDocumentsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Document control: policies/SOPs/forms with numbered versions. A version is drafted, submitted, and approved by a different administrator; the approved version becomes effective and the previous one is superseded. All staff can read effective documents.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | SuperAdmin, Admin | Shows: create |
| `Create` | POST | SuperAdmin, Admin | Saves: create |
| `Details` | GET | – | Shows: details |
| `UploadVersion` | POST | SuperAdmin, Admin | Saves: upload version |
| `Submit` | POST | SuperAdmin, Admin | Saves: submit |
| `Decide` | POST | SuperAdmin, Admin | Saves: decide |
| `MarkObsolete` | POST | SuperAdmin, Admin | Saves: mark obsolete |
| `Download` | GET | – | Staff can download the effective version; administrators can download any version. |

### RadiologyController

**File:** `Controllers/RadiologyController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Radiologist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List radiology tests |
| `Dashboard` | GET | – | Shows: dashboard |
| `CreateTest` | GET | – | Show test form |
| `CreateTest` | POST | – | Create radiology test |
| `EditTest` | GET | – | Show edit form |
| `EditTest` | POST | – | Update radiology test |
| `DeleteTest` | POST | – | Delete radiology test |
| `Results` | GET | – | List radiology results |
| `OrderTest` | GET | – | Show order form |
| `OrderTest` | POST | – | Order radiology test |
| `ResultDetails` | GET | – | View result detail |
| `EditResult` | GET | – | Show result edit form |
| `EditResult` | POST | – | Update result |
| `UpdateResultStatus` | POST | – | Update result status (AJAX) |
| `DeleteResult` | POST | – | Delete result |
| `UploadImage` | POST | – | Saves: upload image |
| `GetPatientRadiologyResults` | GET | – | AJAX: patient results |
| `GetPendingCount` | GET | – | AJAX: pending test count |
| `GetTestsByCategory` | GET | – | Shows: get tests by category |

### ReferralController

**File:** `Controllers/ReferralController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List referrals |
| `Create` | GET | – | Show referral form |
| `Create` | POST | – | Create referral |
| `UpdateStatus` | POST | – | Update referral status |

### ReportController

**File:** `Controllers/ReportController.cs`

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | Admin, SuperAdmin, Accountant, Doctor, Nurse | Reports workspace |
| `DailyTransactionReport` | GET | – | Old links to the converted reports open them in the workspace. |
| `AllTransactionReport` | GET | – | Shows: all transaction report |
| `AppointmentReport` | GET | – | Shows: appointment report |
| `OPDLegacyReport` | GET | – | Shows: opd legacy report |
| `IPDLegacyReport` | GET | – | Shows: ipd legacy report |
| `ExportLegacyReport` | GET | Admin, SuperAdmin, Accountant | Shows: export legacy report |
| `Export` | GET | Admin, SuperAdmin, Accountant, Doctor, Nurse | Export report |
| `PrintToPrinter` | POST | Admin, SuperAdmin, Accountant, Doctor, Nurse | POST /Report/PrintToPrinter – the report sent straight to a network document printer (Settings → Printers). |
| `DepartmentReport` | GET | Admin, SuperAdmin, Accountant | Shows: department report |
| `FinancialReport` | GET | Admin, SuperAdmin, Accountant | Financial report |
| `OccupancyReport` | GET | Admin, SuperAdmin, Accountant | Shows: occupancy report |
| `StaffReport` | GET | Admin, SuperAdmin, Accountant | Shows: staff report |
| `PayrollReport` | GET | Admin, SuperAdmin, Accountant | Shows: payroll report |
| `Builder` | GET | Admin, SuperAdmin | Shows: builder |
| `CreateTemplate` | POST | Admin, SuperAdmin | Saves: create template |
| `DeleteTemplate` | POST | Admin, SuperAdmin | Saves: delete template |
| `CloneTemplate` | POST | Admin, SuperAdmin | Saves: clone template |
| `Design` | GET | Admin, SuperAdmin | Shows: design |
| `SaveTemplate` | POST | Admin, SuperAdmin | Saves: save template |
| `AddField` | POST | Admin, SuperAdmin | Saves: add field |
| `RemoveField` | POST | Admin, SuperAdmin | Saves: remove field |
| `Preview` | GET | Admin, SuperAdmin | Shows: preview |
| `GeneratedReports` | GET | Admin, SuperAdmin | Shows: generated reports |
| `DownloadReport` | GET | Admin, SuperAdmin | Shows: download report |
| `EditReport` | GET | Admin, SuperAdmin | Shows: edit report |
| `EditReport` | POST | Admin, SuperAdmin | Saves: edit report |
| `DeleteReport` | POST | Admin, SuperAdmin | Saves: delete report |
| `ScheduleReport` | GET | Admin, SuperAdmin | Shows: schedule report |
| `ScheduleReport` | POST | Admin, SuperAdmin | Saves: schedule report |
| `DeleteSchedule` | POST | Admin, SuperAdmin | Saves: delete schedule |
| `ImportLegacyPhpReports` | POST | Admin, SuperAdmin | Saves: import legacy php reports |

### SecuritySettingsController

**File:** `Controllers/SecuritySettingsController.cs` · **Roles:** SuperAdmin

Security &amp; Backups (ISO 27001-style controls): two-step login policy, sign-in timeout, audit-log retention and database backups. SuperAdmin only.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Index` | POST | – | Main page of this area |
| `PurgeAuditLogs` | POST | – | Saves: purge audit logs |
| `Backups` | GET | – | Shows: backups |
| `SaveSchedule` | POST | – | Saves: save schedule |
| `BackupNow` | POST | – | Saves: backup now |

### SiteController

**File:** `Controllers/SiteController.cs`

Public-facing website controller â€” no authentication required. Serves CMS pages, notices/news, doctor listings, and the online appointment booking form.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Public site home |
| `ContactUs` | GET | – | Shows: contact us |
| `Careers` | GET | – | Shows: careers |
| `Location` | GET | – | Shows: location |
| `Page` | GET | – | Shows: page |
| `Notices` | GET | – | Shows: notices |
| `NoticeDetail` | GET | – | Shows: notice detail |
| `Doctors` | GET | – | Shows: doctors |
| `BookAppointment` | GET | – | Shows: book appointment |
| `BookAppointment` | POST | – | Saves: book appointment |
| `BookingConfirmation` | GET | – | Shows: booking confirmation |
| `GetAvailableSlots` | GET | – | Shows: get available slots |

### StaffController

**File:** `Controllers/StaffController.cs` · **Roles:** Admin, SuperAdmin

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List staff with search |
| `Details` | GET | – | View staff details |
| `Create` | GET | – | Show staff creation form |
| `Create` | POST | – | Create staff |
| `Edit` | GET | – | Show edit form |
| `Edit` | POST | – | Update staff |
| `Delete` | GET | – | Delete staff |
| `DeleteConfirmed` | POST | – | Saves: delete confirmed |
| `Activate` | POST | – | Saves: activate |
| `Deactivate` | POST | – | Saves: deactivate |
| `ChangePassword` | GET | – | Show password change form |
| `ChangePassword` | POST | – | Change password |
| `ExportReport` | GET | – | Shows: export report |
| `Bulk` | GET | – | Shows: bulk |
| `Bulk` | POST | – | Saves: bulk |
| `Dashboard` | GET | – | Shows: dashboard |

### SystemManagementController

**File:** `Controllers/SystemManagementController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Pathologist, Radiologist, Staff

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `ReportManagement` | GET | – | Report list management |
| `SetReportActive` | POST | SuperAdmin | Saves: set report active |
| `SetReportRoles` | POST | SuperAdmin | Saves: set report roles |
| `UpdateReportAccess` | POST | SuperAdmin | Saves: update report access |
| `CreateReport` | GET | SuperAdmin, Admin | Show report creation form |
| `CreateReport` | POST | SuperAdmin, Admin | Create report |
| `EditReport` | GET | SuperAdmin, Admin | Show report edit form |
| `EditReport` | POST | SuperAdmin, Admin | Update report |
| `DownloadReport` | GET | – | Download report |
| `DownloadReport` | POST | – | Download report |
| `DownloadReportFile` | GET | – | Shows: download report file |
| `PreviewReportData` | GET | SuperAdmin, Admin | Shows: preview report data |
| `UserManagement` | GET | SuperAdmin, Admin | User management |
| `MarkUserInactive` | POST | SuperAdmin, Admin | Saves: mark user inactive |
| `MarkUserActive` | POST | SuperAdmin, Admin | Saves: mark user active |
| `UserDetails` | GET | SuperAdmin, Admin | Shows: user details |
| `ThemeManagement` | GET | – | Theme customization |
| `SelectTheme` | POST | – | Saves: select theme |
| `ThemeStylesheet` | GET | without signing in | Dynamic theme CSS |

### TpaController

**File:** `Controllers/TpaController.cs` · **Roles:** Admin, SuperAdmin, Staff, Doctor, Receptionist

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | List TPA providers |
| `Create` | GET | Admin, SuperAdmin | Show provider form |
| `Create` | POST | Admin, SuperAdmin | Create TPA provider |
| `Edit` | GET | Admin, SuperAdmin | Shows: edit |
| `Edit` | POST | Admin, SuperAdmin | Saves: edit |
| `Claims` | GET | – | List TPA claims |
| `CreateClaim` | GET | – | Show claim form |
| `CreateClaim` | POST | – | Create TPA claim |
| `UpdateClaimStatus` | POST | – | Saves: update claim status |

### TrainingController

**File:** `Controllers/TrainingController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist, Pathologist, Staff

Staff training and certification records with expiry tracking. Staff see their own records.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Create` | GET | SuperAdmin, Admin | Shows: create |
| `Create` | POST | SuperAdmin, Admin | Saves: create |
| `Edit` | GET | SuperAdmin, Admin | Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | Saves: edit |
| `Delete` | POST | SuperAdmin, Admin | Saves: delete |

### VendorsController

**File:** `Controllers/VendorsController.cs` · **Roles:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, LabTechnician, Radiologist, Pathologist, Staff

Vendors / suppliers master shared by all hospitals of the group.

| Action | Kind | Roles, if different | Purpose |
|---|---|---|---|
| `Index` | GET | – | Main page of this area |
| `Details` | GET | – | Shows: details |
| `Create` | GET | SuperAdmin, Admin | Shows: create |
| `Create` | POST | SuperAdmin, Admin | Saves: create |
| `Edit` | GET | SuperAdmin, Admin | Shows: edit |
| `Edit` | POST | SuperAdmin, Admin | Saves: edit |
| `ToggleActive` | POST | SuperAdmin, Admin | Saves: toggle active |

## Services, middleware and background jobs

| Class | Contract | File | Purpose |
|---|---|---|---|
| `PageContext` | – | `Services/Assistant/AssistantBrain.cs` | What the browser tells about the page the person is on. |
| `AssistantPerson` | – | `Services/Assistant/AssistantBrain.cs` | Who asks. |
| `AssistantPlan` | – | `Services/Assistant/AssistantBrain.cs` | Decides what the assistant answers. |
| `AssistantBrain` | – | `Services/Assistant/AssistantBrain.cs` | Decides what the assistant answers. |
| `AssistantModel` | IAssistantModel | `Services/Assistant/AssistantModel.cs` | Talks to the language model. |
| `HelpIndex` | – | `Services/Assistant/HelpIndex.cs` | The assistant's knowledge. |
| `AppointmentSlots` | – | `Services/Clinical/AppointmentSlots.cs` | One rule for all pages that book: is this doctor free at this time? |
| `AustralianNumbers` | – | `Services/Clinical/AustralianData.cs` | The form of the numbers. |
| `AustralianCodes` | – | `Services/Clinical/AustralianData.cs` | Australian healthcare identifiers and background details: the rules of the numbers, the official codes, saving. |
| `NationalDataService` | – | `Services/Clinical/AustralianData.cs` | Australian healthcare identifiers and background details: the rules of the numbers, the official codes, saving. |
| `BedForecast` | – | `Services/Clinical/BedForecastService.cs` | Free beds of the coming days, counted from what the staff entered. |
| `BedForecastService` | – | `Services/Clinical/BedForecastService.cs` | Free beds of the coming days, counted from what the staff entered. |
| `BloodRules` | – | `Services/Clinical/BloodSafetyService.cs` | ABO and Rh D compatibility. |
| `BloodSafetyService` | – | `Services/Clinical/BloodSafetyService.cs` | Blood bank safety. |
| `CareDecisionService` | – | `Services/Clinical/CareDecisionService.cs` | Decisions about resuscitation and limits of treatment, and advance care documents. |
| `PatientChart` | – | `Services/Clinical/ChartService.cs` | The longitudinal chart of a patient: safety information, history, observations, versioned notes and forms, consent, and confidential charts with emergency ("break-glass") access. |
| `ChartService` | – | `Services/Clinical/ChartService.cs` | The longitudinal chart of a patient: safety information, history, observations, versioned notes and forms, consent, and confidential charts with emergency ("break-glass") access. |
| `ClinicalRoles` | – | `Services/Clinical/ClinicalCommon.cs` | Shared building blocks of the clinical services: the acting user, role lists, number generation, settings, care-team notifications and errors that are safe to show to the user. |
| `ClinicalUser` | – | `Services/Clinical/ClinicalCommon.cs` | The signed-in user, for attribution and role checks inside services. |
| `ClinicalStore` | – | `Services/Clinical/ClinicalCommon.cs` | Data access helpers used by every clinical service. |
| `ClinicalFormCatalog` | – | `Services/Clinical/ClinicalFormCatalog.cs` | Definitions of the structured clinical forms and of the specialist services that use them. |
| `SpecialtyCatalog` | – | `Services/Clinical/ClinicalFormCatalog.cs` | Definitions of the structured clinical forms and of the specialist services that use them. |
| `ClinicalRegistration` | – | `Services/Clinical/ClinicalRegistration.cs` | clinical registration |
| `ClinicalSchema` | – | `Services/Clinical/ClinicalSchema.cs` | Brings an existing database up to the clinical model. |
| `ControlledMedicineService` | – | `Services/Clinical/ControlledMedicineService.cs` | Register of controlled medicines: every unit that comes in, is given or destroyed is one entry signed by two people, with the balance after it. |
| `DecisionSupportService` | – | `Services/Clinical/DecisionSupportService.cs` | Clinical decision support. |
| `DecisionSupportService` | – | `Services/Clinical/DecisionSupportService.Cultures.cs` | Clinical decision support. |
| `DecisionSupportService` | – | `Services/Clinical/DecisionSupportService.Reference.cs` | Clinical decision support. |
| `DietService` | – | `Services/Clinical/DietService.cs` | Diets of the patients in the wards and the list for the kitchen. |
| `DecisionSupportService` | – | `Services/Clinical/DoseLimitService.cs` | Clinical decision support. |
| `DoseLimitService` | – | `Services/Clinical/DoseLimitService.cs` | Dose limits of the hospital (entered by one pharmacist or doctor, approved by another), kidney values, and the check of a patient's orders against them. |
| `Dosing` | – | `Services/Clinical/Dosing.cs` | Reads a written dose and compares it with a limit of the hospital. |
| `DraftChecker` | – | `Services/Clinical/DraftChecker.cs` | Compares every line the language model wrote with the entries of the record it names. |
| `DraftQueue` | – | `Services/Clinical/DraftService.cs` | Drafts of a note or of the course in hospital, written by the language model on the hospital's own computer. |
| `DraftService` | – | `Services/Clinical/DraftService.cs` | Drafts of a note or of the course in hospital, written by the language model on the hospital's own computer. |
| `DraftWorker` | background job | `Services/Clinical/DraftService.cs` | Drafts of a note or of the course in hospital, written by the language model on the hospital's own computer. |
| `WarningDefinition` | – | `Services/Clinical/EarlyWarningService.cs` | Early warning score. |
| `EarlyWarningService` | – | `Services/Clinical/EarlyWarningService.cs` | Early warning score. |
| `EmergencyService` | – | `Services/Clinical/EmergencyService.cs` | Emergency visits from arrival and triage to discharge, admission or transfer. |
| `GrowthPage` | – | `Services/Clinical/GrowthService.cs` | Growth of a child: measurements from the growth page and from the vital signs, compared with the approved references. |
| `GrowthService` | – | `Services/Clinical/GrowthService.cs` | Growth of a child: measurements from the growth page and from the vital signs, compared with the approved references. |
| `GrowthTables` | – | `Services/Clinical/GrowthTables.cs` | The tables of one reference by measure and sex. |
| `LedgerOverview` | – | `Services/Clinical/LedgerService.cs` | The books of the active hospital. |
| `LedgerService` | – | `Services/Clinical/LedgerService.cs` | The books of the active hospital. |
| `ChartDoseRequest` | – | `Services/Clinical/MedicationAdministrationService.cs` | Electronic medication administration record (eMAR): which doses are due, and what happened to each of them. |
| `MedicationAdministrationService` | – | `Services/Clinical/MedicationAdministrationService.cs` | Electronic medication administration record (eMAR): which doses are due, and what happened to each of them. |
| `MedicineComparison` | – | `Services/Clinical/MedicineReconciliationService.cs` | The list of medicines a patient takes at home, and the comparison of it with the hospital orders at admission, at a move to another ward and at discharge. |
| `MedicineReconciliationService` | – | `Services/Clinical/MedicineReconciliationService.cs` | The list of medicines a patient takes at home, and the comparison of it with the hospital orders at admission, at a move to another ward and at discharge. |
| `ReferenceFile` | – | `Services/Clinical/MedicineReferenceService.cs` | Imports medicine reference data that the hospital has obtained (docs/clinical/MEDICATION_SAFETY_DESIGN.md describes the file), keeps every edition with its licence and approval, and links the hospital's medicines to it. |
| `Item` | – | `Services/Clinical/MedicineReferenceService.cs` | Imports medicine reference data that the hospital has obtained (docs/clinical/MEDICATION_SAFETY_DESIGN.md describes the file), keeps every edition with its licence and approval, and links the hospital's medicines to it. |
| `Fact` | – | `Services/Clinical/MedicineReferenceService.cs` | Imports medicine reference data that the hospital has obtained (docs/clinical/MEDICATION_SAFETY_DESIGN.md describes the file), keeps every edition with its licence and approval, and links the hospital's medicines to it. |
| `MedicineReferenceService` | – | `Services/Clinical/MedicineReferenceService.cs` | Imports medicine reference data that the hospital has obtained (docs/clinical/MEDICATION_SAFETY_DESIGN.md describes the file), keeps every edition with its licence and approval, and links the hospital's medicines to it. |
| `MicrobiologyService` | – | `Services/Clinical/MicrobiologyService.cs` | Cultures: the laboratory enters growth, organisms and the table of antibiotics and gives out preliminary and final reports; every report given out stays as it was. |
| `NursingService` | – | `Services/Clinical/NursingService.cs` | Ward nursing: who looks after whom, tasks, care plans, fluid balance and handovers. |
| `ClinicalMonitorHostedService` | background job | `Services/Clinical/NursingService.cs` | Runs the safety checks every minute: new results, unanswered critical results and emergency waits. |
| `OperationsService` | – | `Services/Clinical/OperationsService.cs` | Rules of the operational extensions: bed reservations, theatre team, laboratory quality control and analyser import, imaging workflow with PACS lookup, claim progress, infection surveillance and specialist cases. |
| `OrderRequest` | – | `Services/Clinical/OrderService.cs` | Clinical orders. |
| `OrderService` | – | `Services/Clinical/OrderService.cs` | Clinical orders. |
| `Prepared` | – | `Services/Clinical/OrderService.cs` | An order that is checked but not saved yet. |
| `SetPlacement` | – | `Services/Clinical/OrderSetService.cs` | Order sets. |
| `LineState` | – | `Services/Clinical/OrderSetService.cs` | What the page has to show at one line. |
| `OrderSetService` | – | `Services/Clinical/OrderSetService.cs` | Order sets. |
| `PatientMatch` | – | `Services/Clinical/PatientIdentityService.cs` | The comparison itself, without a database. |
| `MergePreview` | – | `Services/Clinical/PatientIdentityService.cs` | One person, one record. |
| `PatientIdentityService` | – | `Services/Clinical/PatientIdentityService.cs` | One person, one record. |
| `PatientMessageService` | – | `Services/Clinical/PatientMessageService.cs` | Messages between patients (or their carers) and the hospital: who reads which subject, answers, overdue messages. |
| `PatientSmsService` | – | `Services/Clinical/PatientSmsService.cs` | SMS to patients about appointments: only when the hospital has switched them on, the patient has agreed and the number can be used. |
| `WaitingListWorker` | background job | `Services/Clinical/PatientSmsService.cs` | Ends offers that nobody answered and sends the reminders by SMS. |
| `PortalAccessService` | – | `Services/Clinical/PortalAccessService.cs` | Parents and carers in the portal: who may open which part of whose record, checked at every request. |
| `PortalPerson` | – | `Services/Clinical/PortalAccessService.cs` | Whose record the portal shows in this request: the own one, or that of a person the account cares for. |
| `PortalPartAttribute` | IAsyncActionFilter | `Services/Clinical/PortalAccessService.cs` | Parents and carers in the portal: who may open which part of whose record, checked at every request. |
| `ResultReviewService` | – | `Services/Clinical/ResultReviewService.cs` | Follow-up of completed laboratory and imaging results: every result is reviewed by a doctor, critical ones are notified at once and escalated until somebody answers. |
| `RuleDecision` | – | `Services/Clinical/RuleGovernanceService.cs` | The life of a decision-support rule: draft, tests, approval by a second doctor for a named authority, effective and review dates, new versions, return to an earlier version, switching off and on. |
| `RuleGovernanceService` | – | `Services/Clinical/RuleGovernanceService.cs` | The life of a decision-support rule: draft, tests, approval by a second doctor for a named authority, effective and review dates, new versions, return to an earlier version, switching off and on. |
| `SecondPersonCheck` | – | `Services/Clinical/SecondPersonCheck.cs` | The second person signs on the same screen with their own user name and password. |
| `SupplyService` | – | `Services/Clinical/SupplyAndRosterService.cs` | Purchase requests and orders, stock transfers between hospitals, and the staff roster. |
| `RosterService` | – | `Services/Clinical/SupplyAndRosterService.cs` | Purchase requests and orders, stock transfers between hospitals, and the staff roster. |
| `TestChargeService` | – | `Services/Clinical/TestChargeService.cs` | Puts laboratory tests and imaging examinations on the patient's bill when they are ordered, and takes them off when they are cancelled. |
| `TriageScaleService` | – | `Services/Clinical/TriageScaleService.cs` | The life of the triage scale: draft with its source, approval by a second doctor, review date, return to an earlier version. |
| `WaitingListService` | – | `Services/Clinical/WaitingListService.cs` | Rules of the waiting list: who is next, who gets an offer, what an answer does. |
| `ConfidentialChartFilter` | IAsyncActionFilter | `Services/Filters/ConfidentialChartFilter.cs` | A confidential chart stays confidential on the pages that existed before the chart did: the patient's details and documents, outpatient visits, ward stays, discharge reports and test results. |
| `LicenseExpiryFilter` | IAsyncActionFilter | `Services/Filters/LicenseExpiryFilter.cs` | Global action filter that enforces license-expiry access rules: - Admin: can only access Account/LicenseExpired, Account/RequestLicenseFile, Account/Logout - Staff who treat patients: keep the care pages (LicenseContinuity); other pages explain why they are closed - Other non-privileged roles: are signed out with a message - SuperAdmin and Patient: always allowed through |
| `AfricaTalkingSmsNotificationProvider` | – | `Services/Implementations/AfricaTalkingSmsNotificationProvider.cs` | africa talking sms notification provider |
| `AppointmentService` | IAppointmentService | `Services/Implementations/AppointmentService.cs` | Appointment CRUD, filtering |
| `AppRoles` | – | `Services/Implementations/AppRoles.cs` | Role lists for [Authorize(Roles = ...)] (compile-time constants). |
| `AttendanceService` | IAttendanceService | `Services/Implementations/AttendanceService.cs` | Staff attendance, check-in/out |
| `AuditRetentionHostedService` | background job | `Services/Implementations/AuditRetentionHostedService.cs` | Once a day, deletes audit and user-action logs older than the configured retention period. |
| `AuditService` | IAuditService | `Services/Implementations/AuditService.cs` | Activity logging, audit queries |
| `AuthorizationService` | – | `Services/Implementations/AuthorizationService.cs` | Permission checks, role management |
| `BackupScheduleService` | – | `Services/Implementations/BackupScheduleService.cs` | Backups on a schedule: the database and the uploaded files, how long they are kept, and a message when one fails or is missing. |
| `BackupHostedService` | background job | `Services/Implementations/BackupScheduleService.cs` | Backups on a schedule: the database and the uploaded files, how long they are kept, and a message when one fails or is missing. |
| `BedService` | IBedService | `Services/Implementations/BedService.cs` | Bed CRUD, assign/release/transfer |
| `BillingService` | IBillingService | `Services/Implementations/BillingService.cs` | Bill CRUD, payments, revenue |
| `BloodBankService` | IBloodBankService | `Services/Implementations/BloodBankService.cs` | Blood inventory, issuing |
| `Branding` | – | `Services/Implementations/Branding.cs` | The Medyx logo on system-generated documents – PDF reports, invoices and lists, Excel exports, printed receipts (HTML) and ESC/POS network receipts (pre-rendered raster image). |
| `CacheService` | ICacheService | `Services/Implementations/CacheService.cs` | Memory caching |
| `CertificateService` | ICertificateService | `Services/Implementations/CertificateService.cs` | Certificates & ID cards |
| `ChatbotConsentService` | IChatbotConsentService | `Services/Implementations/ChatbotConsentService.cs` | GDPR consent management |
| `ChatbotDataCleanupHostedService` | background job | `Services/Implementations/ChatbotDataCleanupHostedService.cs` | chatbot data cleanup hosted service |
| `ChatbotDataCleanupService` | IChatbotDataCleanupService | `Services/Implementations/ChatbotDataCleanupService.cs` | Data cleanup |
| `ChatbotKnowledgeService` | IChatbotKnowledgeService | `Services/Implementations/ChatbotKnowledgeService.cs` | Context retrieval |
| `ChatbotModerationService` | IChatbotModerationService | `Services/Implementations/ChatbotModerationService.cs` | Content moderation |
| `ChatbotPiiRedactionService` | IChatbotPiiRedactionService | `Services/Implementations/ChatbotPiiRedactionService.cs` | PII redaction |
| `ChatbotService` | IChatbotService | `Services/Implementations/ChatbotService.cs` | One question to the assistant from start to end: switches and limits, safety, what the person may see, the answer (AssistantBrain, optionally worded by the local model), and the record of the conversation. |
| `Code128Barcode` | – | `Services/Implementations/Code128Barcode.cs` | Code 128 (subset B) barcode as inline SVG, generated on the server so labels print without internet access. |
| `ConcurrentSessionService` | IConcurrentSessionService | `Services/Implementations/ConcurrentSessionService.cs` | Session enforcement |
| `DatabaseBackupService` | IDatabaseBackupService | `Services/Implementations/DatabaseBackupService.cs` | "Back up now": a full COPY_ONLY backup of the application database to a folder on the database server, verified with RESTORE VERIFYONLY and recorded in DatabaseBackups. |
| `DatabaseInitializer` | – | `Services/Implementations/DatabaseInitializer.cs` | database initializer |
| `DemoDataSeeder` | – | `Services/Implementations/DemoDataSeeder.cs` | Seeds realistic demo/dummy data for development and testing. |
| `DischargeService` | IDischargeService | `Services/Implementations/DischargeService.cs` | Discharging in-patients and their discharge reports. |
| `ExportService` | IExportService | `Services/Implementations/ExportService.cs` | CSV, PDF, Excel export |
| `FileService` | IFileService | `Services/Implementations/FileService.cs` | File upload/download/delete |
| `FrontOfficeService` | IFrontOfficeService | `Services/Implementations/FrontOfficeService.cs` | Visitors, complaints, dispatch |
| `HospitalContext` | IHospitalContext | `Services/Implementations/HospitalContext.cs` | Per-request holder for the active hospital. |
| `HospitalSetup` | – | `Services/Implementations/HospitalSetup.cs` | Records every hospital of the group needs from the start (multi-hospital). |
| `IPDService` | IIPDService | `Services/Implementations/IPDService.cs` | IPD admission CRUD, discharge |
| `LabService` | ILabService | `Services/Implementations/LabService.cs` | Lab test catalog, results, revenue |
| `LabTraceabilityService` | – | `Services/Implementations/LabTraceabilityService.cs` | Specimen traceability (ISO 15189): accession numbers, chain-of-custody events and the electronic sign-off signature of lab results. |
| `LeaveService` | ILeaveService | `Services/Implementations/LeaveService.cs` | Leave types, requests, balances |
| `LicenseFileService` | ILicenseFileService | `Services/Implementations/LicenseFileService.cs` | License file validation & crypto |
| `LicenseReminderHostedService` | background job | `Services/Implementations/LicenseReminderHostedService.cs` | license reminder hosted service |
| `LicenseService` | ILicenseService | `Services/Implementations/LicenseService.cs` | License status, renewal, reminders |
| `ListIndexes` | – | `Services/Implementations/ListIndexes.cs` | Indexes for the lists that are sorted by date. |
| `MedicalRecordService` | IMedicalRecordService | `Services/Implementations/MedicalRecordService.cs` | Keeps the patient's medical records (shown to staff and in the patient portal) in step with OPD visits and IPD admissions: one record per visit/admission, created, updated and removed with its source. |
| `MFAService` | IMFAService | `Services/Implementations/MFAService.cs` | TOTP MFA with recovery codes |
| `ModuleService` | IModuleService | `Services/Implementations/ModuleService.cs` | Module visibility, per-user access |
| `NavAccessService` | INavAccessService | `Services/Implementations/NavAccessService.cs` | Decides whether a navigation link should be shown, using the same authorization rules ([Authorize] roles/policies and in-action permission checks) that apply when the link is opened. |
| `NetworkPrintService` | INetworkPrintService | `Services/Implementations/NetworkPrintService.cs` | Sends print jobs straight to printers on the network: IP printers receive the data on their raw port (9100, "JetDirect"), Windows-shared LAN printers (\\COMPUTER\Printer) receive it through the Windows print share. |
| `NotificationDeliveryAuditService` | INotificationDeliveryAuditService | `Services/Implementations/NotificationDeliveryAuditService.cs` | Delivery audit |
| `OPDService` | IOPDService | `Services/Implementations/OPDService.cs` | OPD visit CRUD, revenue |
| `OperationTheatreService` | IOperationTheatreService | `Services/Implementations/OperationTheatreService.cs` | OT schedule CRUD |
| `PatientDocumentService` | – | `Services/Implementations/PatientDocumentService.cs` | Stores patient documents outside wwwroot (App_Data/PatientDocuments) after checking type, size and file signature, and records a SHA-256 fingerprint of each file. |
| `PatientPortalService` | IPatientPortalService | `Services/Implementations/PatientPortalService.cs` | Patient self-service operations |
| `PatientService` | IPatientService | `Services/Implementations/PatientService.cs` | Patient CRUD, search |
| `PaymentGatewayService` | IPaymentGatewayService | `Services/Implementations/PaymentGatewayService.cs` | Multi-gateway payments |
| `PayrollService` | IPayrollService | `Services/Implementations/PayrollService.cs` | Payroll generation, payments |
| `PrescriptionService` | IPrescriptionService | `Services/Implementations/PrescriptionService.cs` | Prescriptions, medicines, pharmacy bills |
| `ProfileImageService` | IProfileImageService | `Services/Implementations/ProfileImageService.cs` | Profile picture upload, delete, display |
| `PublicBookingNotificationService` | IPublicBookingNotificationService | `Services/Implementations/PublicBookingNotificationService.cs` | Booking confirmations |
| `QualityService` | – | `Services/Implementations/QualityService.cs` | Shared helpers for the quality module: numbering, document file storage and staff look-ups. |
| `RadiologyService` | IRadiologyService | `Services/Implementations/RadiologyService.cs` | Radiology tests, results, revenue |
| `ReceiptPrintService` | IReceiptPrintService | `Services/Implementations/ReceiptPrintService.cs` | receipt print service |
| `ReferralService` | IReferralService | `Services/Implementations/ReferralService.cs` | Referral CRUD, status |
| `ReportCatalogVisibilityService` | IReportCatalogVisibilityService | `Services/Implementations/ReportCatalogVisibilityService.cs` | Report visibility |
| `ReportEngine` | IReportEngine | `Services/Implementations/ReportEngine.cs` | The hospital's reports, built from live data. |
| `ReportService` | IReportService | `Services/Implementations/ReportService.cs` | Department, financial, occupancy, custom reports |
| `ReportTemplateService` | IReportTemplateService | `Services/Implementations/ReportTemplateService.cs` | Custom report templates |
| `ScheduledReportRunner` | – | `Services/Implementations/ScheduledReportRunner.cs` | Produces the reports people have scheduled. |
| `ScheduledReportHostedService` | background job | `Services/Implementations/ScheduledReportRunner.cs` | Produces the reports people have scheduled. |
| `SecurityPolicyService` | ISecurityPolicyService | `Services/Implementations/SecurityPolicyService.cs` | security policy service |
| `SettingService` | ISettingService | `Services/Implementations/SettingService.cs` | Hospital settings, feature toggles, language config |
| `SmsLogNotificationProvider` | ISmsNotificationProvider | `Services/Implementations/SmsLogNotificationProvider.cs` | sms log notification provider |
| `SmsNotificationProviderRouter` | ISmsNotificationProvider | `Services/Implementations/SmsNotificationProviderRouter.cs` | SMS router |
| `SmtpEmailNotificationProvider` | IEmailNotificationProvider | `Services/Implementations/SmtpEmailNotificationProvider.cs` | SMTP email |
| `SmtpHealthService` | ISmtpHealthService | `Services/Implementations/SmtpHealthService.cs` | SMTP health check |
| `StaffService` | IStaffService | `Services/Implementations/StaffService.cs` | Staff CRUD, passwords, roles, statistics |
| `SystemNotificationService` | ISystemNotificationService | `Services/Implementations/SystemNotificationService.cs` | In-app notifications |
| `ThemePalette` | – | `Services/Implementations/ThemePalette.cs` | Readable colours for every workspace theme. |
| `TwilioSmsNotificationProvider` | ISmsNotificationProvider | `Services/Implementations/TwilioSmsNotificationProvider.cs` | Twilio SMS |
| `WardService` | IWardService | `Services/Implementations/WardService.cs` | Ward CRUD, bed tracking |
| `Year2026SampleDataSeeder` | – | `Services/Implementations/Year2026SampleDataSeeder.cs` | Sample records for January to October 2026 in every module (all hospitals of the group), so the dashboards, lists and reports of the current year have data: appointments, OPD visits with bills and payments, admissions with discharge reports and IPD bills, laboratory and radiology, pharmacy, operations, referrals, insurance claims, blood bank, ambulance, births and deaths, front office, HR (leave, payroll, training), quality, equipment, live consultations and website appointment requests. |
| `AnalyserFormats` | – | `Services/Integration/AnalyserFormats.cs` | Reads the messages of laboratory analysers. |
| `Hl7Format` | IAnalyserFormat | `Services/Integration/AnalyserFormats.cs` | Reads the messages of laboratory analysers. |
| `AstmFormat` | IAnalyserFormat | `Services/Integration/AnalyserFormats.cs` | Reads the messages of laboratory analysers. |
| `CsvFormat` | IAnalyserFormat | `Services/Integration/AnalyserFormats.cs` | Lines of sample,code,value,unit,flag. |
| `CsvClaims` | IClaimFormat | `Services/Integration/ClaimExchangeService.cs` | Claim files for insurers and their answers. |
| `XmlClaims` | IClaimFormat | `Services/Integration/ClaimExchangeService.cs` | Claim files for insurers and their answers. |
| `ClaimExchangeService` | – | `Services/Integration/ClaimExchangeService.cs` | Claim files for insurers and their answers. |
| `FhirMapper` | – | `Services/Integration/FhirMapper.cs` | Turns records of MedyxHMS into FHIR R4 (4.0.1) resources. |
| `FhirService` | – | `Services/Integration/FhirService.cs` | Reads and searches for the FHIR interface. |
| `FhirAccess` | – | `Services/Integration/FhirService.cs` | Clients of the interface: their secrets and short-lived access tokens. |
| `LabDeviceListener` | background job | `Services/Integration/LabDeviceListener.cs` | Listens for analysers on the network (HL7 v2 over MLLP), empties their folders and repeats waiting messages. |
| `LabDeviceService` | – | `Services/Integration/LabDeviceService.cs` | Takes the messages of laboratory analysers into a queue and enters their results. |
| `OnlinePaymentService` | – | `Services/Integration/OnlinePaymentService.cs` | The course of an online payment: started, confirmed by the provider, booked once, checked again after an interruption. |
| `OnlinePaymentWorker` | background job | `Services/Integration/OnlinePaymentService.cs` | Asks providers about payments that were interrupted. |
| `PaymentSimulatorHandler` | – | `Services/Integration/OnlinePaymentService.cs` | Tests only: sends every request for a payment provider to a simulator on this computer. |
| `PacsService` | – | `Services/Integration/PacsService.cs` | The connection to the hospital's image archive (PACS) through DICOMweb: find a study, list its series, show a small preview. |
| `SmartAccess` | – | `Services/Integration/SmartAccess.cs` | Sign-in of people from other apps (SMART App Launch 2: authorization code with PKCE). |
| `VideoRooms` | – | `Services/Integration/TelemedicineService.cs` | The messages with which the two browsers find each other. |
| `TelemedicineService` | – | `Services/Integration/TelemedicineService.cs` | Video consultations. |
| `PaymentGatewayRequest` | – | `Services/Interfaces/IPaymentGatewayService.cs` | payment gateway request |
| `DoctorAvailability` | – | `Services/Interfaces/IServices.cs` | doctor availability |
| `Notification` | – | `Services/Interfaces/IServices.cs` | notification |
| `BedManagementSummary` | – | `Services/Interfaces/IServices.cs` | bed management summary |
| `UserModuleAccessRow` | – | `Services/Interfaces/IServices.cs` | Flat projection used in the module-management UI. |
| `InterfaceTexts` | – | `Services/Localization/InterfaceTexts.cs` | the texts of the interface in other languages. |
| `InterfaceTextsLocalizer` | IStringLocalizer | `Services/Localization/InterfaceTexts.cs` | Lets ASP.NET Core (labels, validation messages, IStringLocalizer in code) read the same texts. |
| `PageTranslator` | – | `Services/Localization/InterfaceTexts.cs` | Puts the translations into a finished page. |
| `LanguageService` | – | `Services/Localization/LanguageService.cs` | Which languages the hospital offers, what each person chose and which clinical translations a doctor approved. |
| `ChosenLanguageProvider` | – | `Services/Localization/LanguageService.cs` | Tells ASP.NET Core the language of the reader. |
| `TranslatePages` | IAsyncResultFilter | `Services/Localization/LanguageService.cs` | Puts the translations into the pages of readers who chose another language. |
| `TranslatableMessages` | IValidationMetadataProvider | `Services/Localization/LanguageService.cs` | Gives the standard validation messages a text of their own, so that they can be translated. |
| `MobileAccess` | – | `Services/Mobile/MobileAccess.cs` | Sign-in of the mobile app. |
| `PatientDataService` | – | `Services/Privacy/PatientDataService.cs` | A patient's own choices and a copy of the information the hospital holds about a patient. |
| `AppointmentReminderHostedService` | background job | `Services/Privacy/PatientDataService.cs` | Puts a reminder in the portal (and, when wanted, an e-mail) the day before an appointment. |
| `ReleasedResults` | – | `Services/Privacy/ReleasedResults.cs` | The one rule for which test results a patient may see: laboratory results after a pathologist has signed them, imaging reports after the radiologist has authorised them. |
| `DatabaseHealthCheck` | IHealthCheck | `Services/Security/DatabaseHealthCheck.cs` | /health answers "Unhealthy" (503) while the database cannot be used. |
| `PasswordRules` | – | `Services/Security/PasswordRules.cs` | Which passwords may be used. |
| `StrongPasswordValidator` | IPasswordValidator<ApplicationUser> | `Services/Security/PasswordRules.cs` | Applies the rules when a person sets a password. |
| `SecretProtector` | – | `Services/Security/SecretProtector.cs` | Encrypts the secrets the application stores in the database (two-step login keys, passwords and keys of the payment, SMS and e-mail providers), so a copy of the database or a backup does not give them away. |
| `MedyxSignInManager` | – | `Services/Security/SignInSecurity.cs` | A switched-off account loses its running sessions at the next check (every minute). |
| `SessionRevocation` | – | `Services/Security/SignInSecurity.cs` | Remembers signed-out sessions, so a copied sign-in cookie is worthless after signing out. |
| `SignInGuard` | – | `Services/Security/SignInSecurity.cs` | Signed-in sessions end when the person signs out or the account is switched off, and wrong two-step codes are counted. |
| `SsoService` | – | `Services/Security/SsoService.cs` | Sign-in with the account of the organisation (OpenID Connect: Microsoft Entra ID, AD FS, Keycloak, Okta and others). |
| `SsoRegistration` | – | `Services/Security/SsoService.cs` | Sign-in with the account of the organisation (OpenID Connect: Microsoft Entra ID, AD FS, Keycloak, Okta and others). |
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
| `ExcelText` | – | `Extensions/ExcelText.cs` | excel text |
| `ExceptionText` | – | `Extensions/ExceptionText.cs` | What a person sees when something fails. |
| `FhirPreflightMiddleware` | – | `Extensions/FhirPreflightMiddleware.cs` | Before a script of another site may send a token, the browser asks whether it is allowed. |
| `HospitalContextMiddleware` | – | `Extensions/HospitalContextMiddleware.cs` | Works out which hospital of the group the signed-in staff member is working in and fills the per-request . |
| `HospitalCurrencyMiddleware` | – | `Extensions/HospitalCurrencyMiddleware.cs` | Shows money in the hospital's currency everywhere. |
| `HtmlHelperExtensions` | – | `Extensions/HtmlHelperExtensions.cs` | html helper extensions |
| `HumanizedDisplayNameProvider` | IDisplayMetadataProvider | `Extensions/HumanizedDisplayNameProvider.cs` | Forms show readable field labels and validation messages ("Date of birth", "Doctor") for properties that have no [Display]/[DisplayName] attribute, instead of the raw property name ("DateOfBirth", "DoctorId"). |
| `LicenseContinuity` | – | `Extensions/LicenseContinuity.cs` | What stays available when a licence lapses. |
| `LicenseEnforcementMiddleware` | – | `Extensions/LicenseEnforcementMiddleware.cs` | license enforcement middleware |
| `MinutePrecisionInputTagHelper` | – | `Extensions/MinutePrecisionInputTagHelper.cs` | Date-time and time fields are filled in to the minute. |
| `MobileSignInMiddleware` | – | `Extensions/MobileSignInMiddleware.cs` | Requests of the mobile app are signed in with their token only. |
| `ModuleEntitlementMiddleware` | – | `Extensions/ModuleEntitlementMiddleware.cs` | module entitlement middleware |
| `Paging` | – | `Extensions/Paging.cs` | Long lists are cut into pages by the database, and forms offer the newest patients plus a search, so that a page stays as fast with 40,000 patients as with 40. |
| `PatientChoices` | – | `Extensions/Paging.cs` | Long lists are cut into pages by the database, and forms offer the newest patients plus a search, so that a page stays as fast with 40,000 patients as with 40. |
| `PlainErrorPage` | – | `Extensions/PlainErrorPage.cs` | The last answer when even the error page cannot be shown, for example because the database is away: the error page needs it for the menu, the licence and the hospital. |
| `PlainInputBinderProvider` | IModelBinderProvider | `Extensions/PlainInputBinders.cs` | Two kinds of input the framework lets through to a server error: a word for a tick box (the page cannot be drawn again with it) and dates at the edge of the calendar (the day before or after them does not exist). |
| `PostedRecordRules` | IBindingMetadataProvider | `Extensions/PostedRecordRules.cs` | What a form can never fill in when an action takes a whole database record: linked records, the hospital, and everything the program itself writes down (who signed, when a sample was received). |
| `ProtectedFilesMiddleware` | – | `Extensions/ProtectedFilesMiddleware.cs` | Radiology images and download files lie in the web folder, where every file is public. |
| `RecordViewAudit` | IAsyncResultFilter | `Extensions/RecordViewAudit.cs` | Notes in the audit log who opened which patient record, so the hospital can find out about curious looks and can tell after an incident whose information was seen. |
| `SafeHtmlExtensions` | – | `Extensions/SafeHtml.cs` | Shows text of the public website with its formatting, but without scripts, event handlers or forms, so the account of a website editor cannot be used to attack visitors or administrators. |
| `OneAtATimeAttribute` | IAsyncActionFilter | `Extensions/SameMoment.cs` | several people at the same moment. |
| `SendOnce` | IAsyncActionFilter | `Extensions/SameMoment.cs` | The very same form of the very same page arrives again (double click, slow network, browser asks to send again): it is not saved a second time, the person is led to the result of the first one. |
| `OpenedVersionAttribute` | IAsyncActionFilter | `Extensions/SameMoment.cs` | several people at the same moment. |
| `OpenedVersionFormTagHelper` | – | `Extensions/SameMoment.cs` | several people at the same moment. |
| `SaveAudit` | IAsyncActionFilter | `Extensions/SaveAudit.cs` | Writes an audit entry for every saving action that did not write one itself: who, which action and which records. |
| `SecurityHeadersExtensions` | – | `Extensions/SecurityHeadersMiddleware.cs` | Security middleware for enforcing HTTP security headers and protections. |
| `RateLimitingMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Rate limiting middleware to prevent brute force attacks and DDoS. |
| `InputValidationMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Input validation middleware for sanitizing and validating request data. |
| `ApiSecurityMiddleware` | – | `Extensions/SecurityHeadersMiddleware.cs` | Middleware for validating and enforcing API security policies. |
| `SecurityMiddlewareExtensions` | – | `Extensions/SecurityHeadersMiddleware.cs` | Extension methods to register security middleware. |
| `ScriptNonceExtensions` | – | `Extensions/SecurityHeadersMiddleware.cs` | script nonce extensions |
| `StaffMessages` | – | `Extensions/StaffMessages.cs` | Who sees which message between staff: the website and the phone app ask here. |
| `StaffRights` | – | `Extensions/StaffRights.cs` | Who looks after the records of other staff (leave, attendance, salary). |

## Summary

| What | Count |
|---|---|
| Controllers | 111 |
| Actions | 1074 |
| Service classes | 248 |
