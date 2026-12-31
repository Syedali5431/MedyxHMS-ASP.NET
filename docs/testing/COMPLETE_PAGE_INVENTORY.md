# Complete page inventory

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

**States.** *Opened*: a person of this role reached the page by links, it answered and showed no error. *Opened by a suite*: another suite asked for it and got an answer. *Saved, audit entry*: the form was sent and the audit log shows what was saved. *Carried out*: the program accepted it, according to its own request log. This state alone does not prove the outcome; the outcome is proven where a suite names it. *Rights only*: the check of rights was tested, the action itself was not. *NOT TESTED one by one*: nothing of this kind.

The requirements document spoke of 296 pages in the brief for this check and of 305 later. That number counts pages described in the help (309 now); this list counts every address.

The program has **877 addresses**: 458 that open or download something and 419 that save, in 91 controllers. The list is read from the program itself, so nothing can be forgotten. The crawler opened 277 of the 458 as a person would.

| State | Opens | Saves |
|---|---|---|
| PASSED (opened by a suite) | 180 | 0 |
| PASSED (opened) | 277 | 0 |
| NOT TESTED one by one | 1 | 0 |
| PASSED (carried out) | 0 | 253 |
| PASSED (saved, audit entry) | 0 | 166 |

| Route | Controller | Action | Module | Title | Roles | Method | Expected | State |
|---|---|---|---|---|---|---|---|---|
| /Account/AccessDenied | Account | AccessDenied | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/CompleteMFASetup | Account | CompleteMFASetup | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/DeleteProfileImage | Account | DeleteProfileImage | Account |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Account/DisableMFA | Account | DisableMFA | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/EnableMFA | Account | EnableMFA | Account |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Account/ForceChangePassword | Account | ForceChangePassword | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/ForceChangePassword | Account | ForceChangePassword | Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/LicenseExpired | Account | LicenseExpired | Account |  | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Account/Login | Account | Login | Account | Login | everybody | GET | Page | PASSED (opened) |
| /Account/Login | Account | Login | Account | Login | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/Logout | Account | Logout | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/NewRecoveryCodes | Account | NewRecoveryCodes | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/Profile | Account | Profile | Account | My Profile | signed in | GET | Page | PASSED (opened) |
| /Account/Register | Account | Register | Account | Sign Up | everybody | GET | Page | PASSED (opened) |
| /Account/Register | Account | Register | Account | Sign Up | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/RequestLicenseFile | Account | RequestLicenseFile | Account |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/SsoConnect | Account | SsoConnect | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/SsoConnectMine | Account | SsoConnectMine | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/SsoConnectWithPassword | Account | SsoConnectWithPassword | Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/SsoDisconnect | Account | SsoDisconnect | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/SsoDone | Account | SsoDone | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/SsoFailed | Account | SsoFailed | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/SsoRequest | Account | SsoRequest | Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/SsoSignedOut | Account | SsoSignedOut | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/SsoSignOutThere | Account | SsoSignOutThere | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/SsoStart | Account | SsoStart | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/TestMFA | Account | TestMFA | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/UpdateProfile | Account | UpdateProfile | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/UploadProfileImage | Account | UploadProfileImage | Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/ValidateCredentials | Account | ValidateCredentials | Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Account/VerifyMFA | Account | VerifyMFA | Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Account/VerifyMFA | Account | VerifyMFA | Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /AccountsApproval/Approve | AccountsApproval | Approve | Accounts Approval |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /AccountsApproval/Index | AccountsApproval | Index | Accounts Approval | Accounts Approval | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /AccountsApproval/Passwords | AccountsApproval | Passwords | Accounts Approval | Password Management | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /AccountsApproval/Reject | AccountsApproval | Reject | Accounts Approval |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /AccountsApproval/ResetPassword | AccountsApproval | ResetPassword | Accounts Approval | Reset User Password | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /AccountsApproval/ResetPassword | AccountsApproval | ResetPassword | Accounts Approval | Reset User Password | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Ambulance/Create | Ambulance | Create | Ambulance | Add Ambulance Vehicle | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Ambulance/Create | Ambulance | Create | Ambulance | Add Ambulance Vehicle | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Ambulance/Dispatch | Ambulance | Dispatch | Ambulance | Dispatch Ambulance | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Ambulance/Dispatch | Ambulance | Dispatch | Ambulance | Dispatch Ambulance | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Ambulance/Dispatches | Ambulance | Dispatches | Ambulance | Ambulance Dispatches | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Ambulance/Edit | Ambulance | Edit | Ambulance | Edit Vehicle | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Ambulance/Edit | Ambulance | Edit | Ambulance | Edit Vehicle | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Ambulance/Index | Ambulance | Index | Ambulance | Ambulance Management | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Ambulance/MarkReturned | Ambulance | MarkReturned | Ambulance |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /api/v2/app/config | App | Config | App |  | everybody | GET | Data for a page or program | PASSED (opened by a suite) |
| /App/Index | App | Index | App |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Appointment/Calendar | Appointment | Calendar | Appointment | Appointment Calendar | signed in | GET | Page | PASSED (opened) |
| /Appointment/Create | Appointment | Create | Appointment | Schedule Appointment | signed in | GET | Page | PASSED (opened) |
| /Appointment/Create | Appointment | Create | Appointment | Schedule Appointment | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Appointment/Dashboard | Appointment | Dashboard | Appointment | Appointment Dashboard | signed in | GET | Page | PASSED (opened) |
| /Appointment/Delete | Appointment | Delete | Appointment |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Appointment/Details | Appointment | Details | Appointment | Appointment Details | signed in | GET | Page | PASSED (opened) |
| /Appointment/Edit | Appointment | Edit | Appointment | Edit Appointment | signed in | GET | Page | PASSED (opened) |
| /Appointment/Edit | Appointment | Edit | Appointment | Edit Appointment | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Appointment/Export | Appointment | Export | Appointment |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Appointment/Index | Appointment | Index | Appointment | Appointment Management | signed in | GET | Page | PASSED (opened) |
| /Appointment/IsFree | Appointment | IsFree | Appointment |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Appointment/ThermalSlip | Appointment | ThermalSlip | Appointment | Appointment Slip - Main Hospital | signed in | GET | File or printout | PASSED (opened) |
| /Appointment/UpdateStatus | Appointment | UpdateStatus | Appointment | Update Appointment Status | signed in | GET | Page | PASSED (opened) |
| /Appointment/UpdateStatus | Appointment | UpdateStatus | Appointment | Update Appointment Status | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Attendance/CheckIn | Attendance | CheckIn | Attendance |  | Admin,SuperAdmin,Staff,Nurse,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Attendance/CheckOut | Attendance | CheckOut | Attendance |  | Admin,SuperAdmin,Staff,Nurse,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Attendance/Index | Attendance | Index | Attendance | Staff Attendance | Admin,SuperAdmin,Staff,Nurse,Doctor | GET | Page | PASSED (opened) |
| /Attendance/MarkAttendance | Attendance | MarkAttendance | Attendance |  | Admin,SuperAdmin,Staff,Nurse,Doctor, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Audit/Details | Audit | Details | Audit | Audit Log Details | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Audit/Index | Audit | Index | Audit | Audit Logs | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Audit/UserActions | Audit | UserActions | Audit | User Action Logs | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /BedFlow/EndReservation | BedFlow | EndReservation | Bed Flow |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, SuperAdmin,Admin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedFlow/Index | BedFlow | Index | Bed Flow | Bed Reservations and History | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /BedFlow/Reserve | BedFlow | Reserve | Bed Flow |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, SuperAdmin,Admin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/Assign | BedManagement | Assign | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/beds/assign | BedManagement | AssignBedApi | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/ChangeStatus | BedManagement | ChangeStatus | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/Create | BedManagement | Create | Bed Management | Add New Bed | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | GET | Page | PASSED (opened) |
| /BedManagement/Create | BedManagement | Create | Bed Management | Add New Bed | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /BedManagement/CreateWard | BedManagement | CreateWard | Bed Management | Add Ward | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | GET | Page | PASSED (opened) |
| /BedManagement/CreateWard | BedManagement | CreateWard | Bed Management | Add Ward | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /BedManagement/Edit | BedManagement | Edit | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | GET | Page | PASSED (opened by a suite) |
| /BedManagement/Edit | BedManagement | Edit | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/EditWard | BedManagement | EditWard | Bed Management | Edit Ward | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | GET | Page | PASSED (opened) |
| /BedManagement/EditWard | BedManagement | EditWard | Bed Management | Edit Ward | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /api/beds | BedManagement | GetBedsApi | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /BedManagement | BedManagement | Index | Bed Management | Bed Management | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | GET | Page | PASSED (opened) |
| /BedManagement/Release | BedManagement | Release | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/beds/release | BedManagement | ReleaseBedApi | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/SetStatus | BedManagement | SetStatus | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/Transfer | BedManagement | Transfer | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/beds/transfer | BedManagement | TransferBedApi | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/beds/status | BedManagement | UpdateBedStatusApi | Bed Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /BedManagement/Wards | BedManagement | Wards | Bed Management | Wards | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, SuperAdmin,Admin,Nurse | GET | Page | PASSED (opened) |
| /Billing/Checkout | Billing | Checkout | Billing | Bill Details | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | Page | PASSED (opened) |
| /Billing/CheckPayment | Billing | CheckPayment | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/ComparePayments | Billing | ComparePayments | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/Create | Billing | Create | Billing | Create Bill | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | Page | PASSED (opened) |
| /Billing/Create | Billing | Create | Billing | Create Bill | Admin,SuperAdmin,Staff,Accountant,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/DecidePayment | Billing | DecidePayment | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/Details | Billing | Details | Billing | Bill Details | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | Page | PASSED (opened) |
| /Billing/DownloadReceipt | Billing | DownloadReceipt | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | File or printout | PASSED (opened by a suite) |
| /Billing/Export | Billing | Export | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | File or printout | PASSED (opened by a suite) |
| /Billing/GatewayCallback | Billing | GatewayCallback | Billing |  | everybody | GET | Page | NOT TESTED one by one |
| /Billing/GatewayReturn | Billing | GatewayReturn | Billing |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Billing/GatewaySettings | Billing | GatewaySettings | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Billing/GatewaySettings | Billing | GatewaySettings | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/Index | Billing | Index | Billing | Billing Overview | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | Page | PASSED (opened) |
| /Billing/OnlinePayments | Billing | OnlinePayments | Billing | Online Payments | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened) |
| /Billing/Pay | Billing | Pay | Billing | Pay Bill | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | Page | PASSED (opened) |
| /Billing/Pay | Billing | Pay | Billing | Pay Bill | Admin,SuperAdmin,Staff,Accountant,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Billing/RefundPayment | Billing | RefundPayment | Billing |  | Admin,SuperAdmin,Staff,Accountant,Receptionist, Admin,SuperAdmin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/Checkout | Billing | StartCheckout | Billing | Bill Details | Admin,SuperAdmin,Staff,Accountant,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Billing/ThermalPaymentReceipt | Billing | ThermalPaymentReceipt | Billing | Payment Receipt - Main Hospital | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | File or printout | PASSED (opened) |
| /Billing/ThermalReceipt | Billing | ThermalReceipt | Billing | Bill Receipt - Main Hospital | Admin,SuperAdmin,Staff,Accountant,Receptionist | GET | File or printout | PASSED (opened) |
| /BirthDeath/BirthDetails | BirthDeath | BirthDetails | Birth Death | Birth Record — Synthetic BabyName | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BirthDeath/CreateBirth | BirthDeath | CreateBirth | Birth Death | New Birth Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BirthDeath/CreateBirth | BirthDeath | CreateBirth | Birth Death | New Birth Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /BirthDeath/CreateDeath | BirthDeath | CreateDeath | Birth Death | New Death Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BirthDeath/CreateDeath | BirthDeath | CreateDeath | Birth Death | New Death Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /BirthDeath/DeathDetails | BirthDeath | DeathDetails | Birth Death | Death Record — Synthetic PatientName | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BirthDeath/Deaths | BirthDeath | Deaths | Birth Death | Death Records | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BirthDeath/Index | BirthDeath | Index | Birth Death | Birth Records | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /BloodBank/Index | BloodBank | Index | Blood Bank | Blood Bank | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /BloodBank/Issue | BloodBank | Issue | Blood Bank | Issue Blood | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /BloodBank/Issue | BloodBank | Issue | Blood Bank | Issue Blood | Admin,SuperAdmin,Staff,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /BloodBank/UpdateInventory | BloodBank | UpdateInventory | Blood Bank |  | Admin,SuperAdmin,Staff,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Certificate/Birth | Certificate | Birth | Certificate | Birth Certificate Management | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | GET | Page | PASSED (opened) |
| /Certificate/CreateBirth | Certificate | CreateBirth | Certificate |  | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Certificate/CreateDeath | Certificate | CreateDeath | Certificate |  | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Certificate/Death | Certificate | Death | Certificate | Death Certificate Management | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | GET | Page | PASSED (opened) |
| /Certificate/GenerateCertificate | Certificate | GenerateCertificate | Certificate | Generate Certificate | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Certificate/GenerateCertificate | Certificate | GenerateCertificate | Certificate | Generate Certificate | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Certificate/GenerateIdCard | Certificate | GenerateIdCard | Certificate | Generate ID Card | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Certificate/GenerateIdCard | Certificate | GenerateIdCard | Certificate | Generate ID Card | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Certificate/Index | Certificate | Index | Certificate | Certificates and ID Cards | Admin,SuperAdmin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Radiologist,Staff | GET | Page | PASSED (opened) |
| /Chatbot/AcceptConsent | Chatbot | AcceptConsent | Chatbot |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Chatbot/AskJson | Chatbot | AskJson | Chatbot |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Chatbot/Escalate | Chatbot | Escalate | Chatbot |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Chatbot/Forget | Chatbot | Forget | Chatbot |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Chatbot/History | Chatbot | History | Chatbot |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Chatbot/Index | Chatbot | Index | Chatbot |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Chatbot/Sessions | Chatbot | Sessions | Chatbot |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Chatbot/State | Chatbot | State | Chatbot |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Chatbot/SubmitFeedback | Chatbot | SubmitFeedback | Chatbot |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /ChatbotAdmin/Analytics | ChatbotAdmin | Analytics | Chatbot Admin | Chatbot Analytics | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /ChatbotAdmin/Escalations | ChatbotAdmin | Escalations | Chatbot Admin | Chatbot Escalations | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /ChatbotAdmin/RefreshHelp | ChatbotAdmin | RefreshHelp | Chatbot Admin |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ChatbotAdmin/ResolveEscalation | ChatbotAdmin | ResolveEscalation | Chatbot Admin |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ChatbotAdmin/Settings | ChatbotAdmin | Settings | Chatbot Admin | Help Assistant Settings | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /ChatbotAdmin/Settings | ChatbotAdmin | Settings | Chatbot Admin | Help Assistant Settings | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Claims/CreateBatch | Claims | CreateBatch | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Claims/Details | Claims | Details | Claims | Claim TPA-2026-0009 | SuperAdmin,Admin,Accountant,Staff,Receptionist | GET | Page | PASSED (opened) |
| /Claims/Download | Claims | Download | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | GET | File or printout | PASSED (opened by a suite) |
| /Claims/Exchange | Claims | Exchange | Claims | Files for Insurers | SuperAdmin,Admin,Accountant,Staff,Receptionist | GET | Page | PASSED (opened) |
| /Claims/Import | Claims | Import | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Claims/Index | Claims | Index | Claims | Insurance Claims | SuperAdmin,Admin,Accountant,Staff,Receptionist | GET | Page | PASSED (opened) |
| /Claims/Move | Claims | Move | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Claims/MoveBatch | Claims | MoveBatch | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Claims/RecordOnBill | Claims | RecordOnBill | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Claims/SaveProfile | Claims | SaveProfile | Claims |  | SuperAdmin,Admin,Accountant,Staff,Receptionist, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ClinicalChart/AccessReview | ClinicalChart | AccessReview | Clinical Chart | Emergency Access Review | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /ClinicalChart/AddAllergy | ClinicalChart | AddAllergy | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddConsent | ClinicalChart | AddConsent | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddHistory | ClinicalChart | AddHistory | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddImmunization | ClinicalChart | AddImmunization | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddNote | ClinicalChart | AddNote | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddProblem | ClinicalChart | AddProblem | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AddVitals | ClinicalChart | AddVitals | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AllergyStatus | ClinicalChart | AllergyStatus | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/AmendNote | ClinicalChart | AmendNote | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /ClinicalChart/Chart | ClinicalChart | Chart | Clinical Chart | Chart – Balram Singh | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /ClinicalChart/EmergencyAccess | ClinicalChart | EmergencyAccess | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened by a suite) |
| /ClinicalChart/EmergencyAccess | ClinicalChart | EmergencyAccess | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /ClinicalChart/Form | ClinicalChart | Form | Clinical Chart | Nursing admission assessment | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /ClinicalChart/FormEntry | ClinicalChart | FormEntry | Clinical Chart | Nursing admission assessment | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /ClinicalChart/Index | ClinicalChart | Index | Clinical Chart | Patient Charts | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /ClinicalChart/InError | ClinicalChart | InError | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/Note | ClinicalChart | Note | Clinical Chart | Clinical Note | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /ClinicalChart/ProblemStatus | ClinicalChart | ProblemStatus | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/Restrict | ClinicalChart | Restrict | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/ReviewAccess | ClinicalChart | ReviewAccess | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ClinicalChart/SaveForm | ClinicalChart | SaveForm | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/StrikeVitals | ClinicalChart | StrikeVitals | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/UpdateAllergy | ClinicalChart | UpdateAllergy | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /ClinicalChart/VerifyAllergy | ClinicalChart | VerifyAllergy | Clinical Chart |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Cms/AppointmentRequests | Cms | AppointmentRequests | Cms | Public Appointment Requests | signed in | GET | Page | PASSED (opened) |
| /Cms/AppointmentRequestsExport | Cms | AppointmentRequestsExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/ClearNotificationTestHistory | Cms | ClearNotificationTestHistory | Cms |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/CreateMenuItem | Cms | CreateMenuItem | Cms | Add Menu Item | signed in | GET | Page | PASSED (opened) |
| /Cms/CreateMenuItem | Cms | CreateMenuItem | Cms | Add Menu Item | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Cms/CreateNotice | Cms | CreateNotice | Cms | Create Notice | signed in | GET | Page | PASSED (opened) |
| /Cms/CreateNotice | Cms | CreateNotice | Cms | Create Notice | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/CreatePage | Cms | CreatePage | Cms | Create Page | signed in | GET | Page | PASSED (opened) |
| /Cms/CreatePage | Cms | CreatePage | Cms | Create Page | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/DeleteMenuItem | Cms | DeleteMenuItem | Cms |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Cms/DeleteNotice | Cms | DeleteNotice | Cms |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Cms/DeletePage | Cms | DeletePage | Cms |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Cms/DeliveryLogs | Cms | DeliveryLogs | Cms | Notification Delivery Logs | signed in | GET | Page | PASSED (opened) |
| /Cms/DeliveryLogsExport | Cms | DeliveryLogsExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/EditNotice | Cms | EditNotice | Cms | Edit Notice | signed in | GET | Page | PASSED (opened) |
| /Cms/EditNotice | Cms | EditNotice | Cms | Edit Notice | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/EditPage | Cms | EditPage | Cms | Edit Page | signed in | GET | Page | PASSED (opened) |
| /Cms/EditPage | Cms | EditPage | Cms | Edit Page | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/Index | Cms | Index | Cms | CMS Pages | signed in | GET | Page | PASSED (opened) |
| /Cms/IndexExport | Cms | IndexExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/Menu | Cms | Menu | Cms | Public Navigation Menu | signed in | GET | Page | PASSED (opened) |
| /Cms/MenuExport | Cms | MenuExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/Notices | Cms | Notices | Cms | CMS Notices | signed in | GET | Page | PASSED (opened) |
| /Cms/NoticesExport | Cms | NoticesExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/NotificationSettings | Cms | NotificationSettings | Cms | Notification Settings | signed in | GET | Page | PASSED (opened) |
| /Cms/NotificationSettings | Cms | NotificationSettings | Cms | Notification Settings | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Cms/ReviewDuplicates | Cms | ReviewDuplicates | Cms | Review Duplicate Requests | signed in | GET | Page | PASSED (opened by a suite) |
| /Cms/ReviewDuplicatesExport | Cms | ReviewDuplicatesExport | Cms |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Cms/RunSmtpHealthCheck | Cms | RunSmtpHealthCheck | Cms |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Cms/SendTestEmail | Cms | SendTestEmail | Cms |  | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Cms/SendTestSms | Cms | SendTestSms | Cms |  | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Cms/UpdateRequestStatus | Cms | UpdateRequestStatus | Cms |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /ConnectedApps/Authorize | ConnectedApps | Authorize | Connected Apps |  | Doctor,Nurse | GET | Page | PASSED (opened by a suite) |
| /ConnectedApps/Decide | ConnectedApps | Decide | Connected Apps |  | Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /ConnectedApps/End | ConnectedApps | End | Connected Apps |  | Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /ConnectedApps/Index | ConnectedApps | Index | Connected Apps | Connected Apps | Doctor,Nurse | GET | Page | PASSED (opened) |
| /ConnectedApps/Start | ConnectedApps | Start | Connected Apps |  | Doctor,Nurse | GET | Page | PASSED (opened by a suite) |
| /Dashboard/Admin | Dashboard | Admin | Dashboard |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Dashboard/Appointment | Dashboard | Appointment | Dashboard |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Dashboard/Billing | Dashboard | Billing | Dashboard |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Dashboard/Index | Dashboard | Index | Dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | signed in | GET | Page | PASSED (opened) |
| /Dashboard/Patient | Dashboard | Patient | Dashboard |  | signed in | GET | Page | PASSED (opened by a suite) |
| /DecisionSupport/AddRule | DecisionSupport | AddRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /DecisionSupport/AddVersion | DecisionSupport | AddVersion | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /DecisionSupport/Answer | DecisionSupport | Answer | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /DecisionSupport/ApproveRule | DecisionSupport | ApproveRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /DecisionSupport/Index | DecisionSupport | Index | Decision Support | Clinical Alerts | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /DecisionSupport/RejectRule | DecisionSupport | RejectRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /DecisionSupport/RollBackRule | DecisionSupport | RollBackRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /DecisionSupport/Rule | DecisionSupport | Rule | Decision Support | Rule Synthetic Name | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /DecisionSupport/Rules | DecisionSupport | Rules | Decision Support | Decision Support Rules | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /DecisionSupport/SwitchRule | DecisionSupport | SwitchRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /DecisionSupport/TestRule | DecisionSupport | TestRule | Decision Support |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Discharge/Details | Discharge | Details | Discharge | Discharge Report DS-2026-000056 | Admin,SuperAdmin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Discharge/Download | Discharge | Download | Discharge |  | Admin,SuperAdmin,Doctor,Nurse | GET | File or printout | PASSED (opened by a suite) |
| /Discharge/Edit | Discharge | Edit | Discharge | Edit Discharge Report | Admin,SuperAdmin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Discharge/Edit | Discharge | Edit | Discharge | Edit Discharge Report | Admin,SuperAdmin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Discharge/ForAdmission | Discharge | ForAdmission | Discharge | Discharge Report DS-2026-000056 | Admin,SuperAdmin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Discharge/Index | Discharge | Index | Discharge | Discharge Reports | Admin,SuperAdmin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Discharge/Patient | Discharge | Patient | Discharge | Discharge Patient | Admin,SuperAdmin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Discharge/Patient | Discharge | Patient | Discharge | Discharge Patient | Admin,SuperAdmin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Discharge/Reopen | Discharge | Reopen | Discharge |  | Admin,SuperAdmin,Doctor,Nurse, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /DownloadCenter/Delete | DownloadCenter | Delete | Download Center |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /DownloadCenter/Download | DownloadCenter | Download | Download Center |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /DownloadCenter/Index | DownloadCenter | Index | Download Center | Download Center | signed in | GET | Page | PASSED (opened by a suite) |
| /DownloadCenter/Upload | DownloadCenter | Upload | Download Center | Upload File | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /DownloadCenter/Upload | DownloadCenter | Upload | Download Center | Upload File | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emar/Chart | Emar | Chart | Emar | Medication Chart | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /Emar/Index | Emar | Index | Emar | Medicine Round | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /Emar/Labels | Emar | Labels | Emar | Wristband and Dose Labels | SuperAdmin,Admin,Doctor,Nurse,Pharmacist | GET | Page | PASSED (opened) |
| /Emar/Record | Emar | Record | Emar |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emar/Stop | Emar | Stop | Emar |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emar/Verify | Emar | Verify | Emar |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist, Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/Admit | Emergency | Admit | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emergency/ApproveScale | Emergency | ApproveScale | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/AssignBed | Emergency | AssignBed | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emergency/Board | Emergency | Board | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened by a suite) |
| /Emergency/Categories | Emergency | Categories | Emergency | Triage Scale | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, SuperAdmin,Admin,Doctor | GET | Page | PASSED (opened) |
| /Emergency/Details | Emergency | Details | Emergency | Emergency Visit ED-DEMO-006 | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /Emergency/Discharge | Emergency | Discharge | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/Index | Emergency | Index | Emergency | Emergency Department | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /Emergency/Left | Emergency | Left | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emergency/Observe | Emergency | Observe | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emergency/ProposeScale | Emergency | ProposeScale | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/Register | Emergency | Register | Emergency | Register Emergency Arrival | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /Emergency/Register | Emergency | Register | Emergency | Register Emergency Arrival | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/RejectScale | Emergency | RejectScale | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/Report | Emergency | Report | Emergency | Emergency Visits Report | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, SuperAdmin,Admin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Emergency/RollBackScale | Emergency | RollBackScale | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/StartTreatment | Emergency | StartTreatment | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Emergency/Transfer | Emergency | Transfer | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Emergency/Triage | Emergency | Triage | Emergency |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Equipment/Create | Equipment | Create | Equipment | Add Equipment | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Equipment/Create | Equipment | Create | Equipment | Add Equipment | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Equipment/Details | Equipment | Details | Equipment | EQ-26003 – Infusion pump | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Equipment/Edit | Equipment | Edit | Equipment | Edit Equipment | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Equipment/Edit | Equipment | Edit | Equipment | Edit Equipment | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Equipment/Index | Equipment | Index | Equipment | Equipment Register | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Equipment/LogService | Equipment | LogService | Equipment |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Equipment/ReportFault | Equipment | ReportFault | Equipment |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /fhir/{type} | Fhir | Change | Fhir |  | everybody | GET | Page | PASSED (opened by a suite) |
| /fhir/metadata | Fhir | Metadata | Fhir |  | everybody | GET | Page | PASSED (opened by a suite) |
| /fhir/{type}/{id} | Fhir | Read | Fhir |  | everybody | GET | Page | PASSED (opened by a suite) |
| /fhir/{type} | Fhir | Search | Fhir |  | everybody | GET | Page | PASSED (opened by a suite) |
| /fhir/.well-known/smart-configuration | Fhir | SmartConfiguration | Fhir |  | everybody | GET | Page | PASSED (opened by a suite) |
| /fhir/token | Fhir | Token | Fhir |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /FrontOffice/AddComplaint | FrontOffice | AddComplaint | Front Office |  | Admin,SuperAdmin,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /FrontOffice/AddDispatchReceive | FrontOffice | AddDispatchReceive | Front Office |  | Admin,SuperAdmin,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /FrontOffice/AddVisitor | FrontOffice | AddVisitor | Front Office |  | Admin,SuperAdmin,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /FrontOffice/CheckOutVisitor | FrontOffice | CheckOutVisitor | Front Office |  | Admin,SuperAdmin,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /FrontOffice/Complaints | FrontOffice | Complaints | Front Office | Complaints Management | Admin,SuperAdmin,Staff,Receptionist | GET | Page | PASSED (opened) |
| /FrontOffice/DispatchReceive | FrontOffice | DispatchReceive | Front Office | Dispatch and Receive | Admin,SuperAdmin,Staff,Receptionist | GET | Page | PASSED (opened) |
| /FrontOffice/Index | FrontOffice | Index | Front Office | Front Office | Admin,SuperAdmin,Staff,Receptionist | GET | Page | PASSED (opened) |
| /FrontOffice/UpdateComplaintStatus | FrontOffice | UpdateComplaintStatus | Front Office |  | Admin,SuperAdmin,Staff,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /FrontOffice/Visitors | FrontOffice | Visitors | Front Office | Visitor Tracking | Admin,SuperAdmin,Staff,Receptionist | GET | Page | PASSED (opened) |
| /Home/Error | Home | Error | Home |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Home/HttpStatus | Home | HttpStatus | Home |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Home/Index | Home | Index | Home |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Home/Privacy | Home | Privacy | Home | Privacy policy | everybody | GET | Page | PASSED (opened) |
| /Home/Terms | Home | Terms | Home | Terms of use | everybody | GET | Page | PASSED (opened) |
| /Hospital/Access | Hospital | Access | Hospital | Staff Access | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Hospital/Access | Hospital | Access | Hospital | Staff Access | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Hospital/Create | Hospital | Create | Hospital | Add Hospital | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Hospital/Create | Hospital | Create | Hospital | Add Hospital | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Hospital/Edit | Hospital | Edit | Hospital | Edit Hospital | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Hospital/Edit | Hospital | Edit | Hospital | Edit Hospital | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Hospital/Index | Hospital | Index | Hospital | Hospitals / Branches | SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /Hospital/Switch | Hospital | Switch | Hospital |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Hospital/UserAccess | Hospital | UserAccess | Hospital | Hospitals | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Hospital/UserAccess | Hospital | UserAccess | Hospital | Hospitals | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Imaging/Authorise | Imaging | Authorise | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist, Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Imaging/Index | Imaging | Index | Imaging | Imaging Worklist | SuperAdmin,Admin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Imaging/Link | Imaging | Link | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Imaging/Move | Imaging | Move | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Imaging/Preview | Imaging | Preview | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened by a suite) |
| /Imaging/Schedule | Imaging | Schedule | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Imaging/Series | Imaging | Series | Imaging |  | SuperAdmin,Admin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened by a suite) |
| /Imaging/Study | Imaging | Study | Imaging | Imaging Examination | SuperAdmin,Admin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /InfectionControl/Index | InfectionControl | Index | Infection Control | Infection Control | SuperAdmin,Admin,Doctor,Nurse,Pathologist,LabTechnician | GET | Page | PASSED (opened) |
| /InfectionControl/Indicators | InfectionControl | Indicators | Infection Control | Quality Indicators | SuperAdmin,Admin,Doctor,Nurse,Pathologist,LabTechnician, SuperAdmin,Admin,Doctor | GET | Page | PASSED (opened) |
| /InfectionControl/Report | InfectionControl | Report | Infection Control |  | SuperAdmin,Admin,Doctor,Nurse,Pathologist,LabTechnician, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /InfectionControl/Update | InfectionControl | Update | Infection Control |  | SuperAdmin,Admin,Doctor,Nurse,Pathologist,LabTechnician, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Integrations/AddFhirClient | Integrations | AddFhirClient | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/DisableFhirClient | Integrations | DisableFhirClient | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/DisconnectSignOn | Integrations | DisconnectSignOn | Integrations |  | SuperAdmin,Admin, SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/EndDevice | Integrations | EndDevice | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/Fhir | Integrations | Fhir | Integrations | FHIR Access | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Integrations/Index | Integrations | Index | Integrations | FHIR Access | SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /Integrations/Mobile | Integrations | Mobile | Integrations | Mobile App | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Integrations/Pacs | Integrations | Pacs | Integrations | Image Archive | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Integrations/SaveMobile | Integrations | SaveMobile | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/SavePacs | Integrations | SavePacs | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/SaveSignOn | Integrations | SaveSignOn | Integrations |  | SuperAdmin,Admin, SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/SaveTelemedicine | Integrations | SaveTelemedicine | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/SignOn | Integrations | SignOn | Integrations | Single Sign-On | SuperAdmin,Admin, SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Integrations/Telemedicine | Integrations | Telemedicine | Integrations | Video Settings | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Integrations/TestPacs | Integrations | TestPacs | Integrations |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Integrations/TestSignOn | Integrations | TestSignOn | Integrations |  | SuperAdmin,Admin, SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /InternalAudit/AddFinding | InternalAudit | AddFinding | Internal Audit |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /InternalAudit/Complete | InternalAudit | Complete | Internal Audit |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /InternalAudit/Create | InternalAudit | Create | Internal Audit | Plan Internal Audit | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /InternalAudit/Create | InternalAudit | Create | Internal Audit | Plan Internal Audit | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /InternalAudit/Details | InternalAudit | Details | Internal Audit | Details | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /InternalAudit/Index | InternalAudit | Index | Internal Audit | Internal Audits | SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /InternalAudit/Start | InternalAudit | Start | Internal Audit |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Inventory/AddTransaction | Inventory | AddTransaction | Inventory | Add Transaction | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Inventory/AddTransaction | Inventory | AddTransaction | Inventory | Add Transaction | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Inventory/Consume | Inventory | Consume | Inventory | Record Consumption | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Inventory/Consume | Inventory | Consume | Inventory | Record Consumption | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /Inventory/Consumption | Inventory | Consumption | Inventory | Consumption Report | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Inventory/Create | Inventory | Create | Inventory | Add Inventory Item | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Inventory/Create | Inventory | Create | Inventory | Add Inventory Item | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Inventory/Edit | Inventory | Edit | Inventory | Edit Inventory Item | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Inventory/Edit | Inventory | Edit | Inventory | Edit Inventory Item | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Inventory/Index | Inventory | Index | Inventory | Inventory | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Inventory/LowStock | Inventory | LowStock | Inventory | Low Stock Items | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Inventory/Transactions | Inventory | Transactions | Inventory | Inventory Transactions | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /IPD/Create | IPD | Create | IPD | Create IPD Admission | Admin,SuperAdmin,Staff,Doctor,Nurse, Admin,SuperAdmin,Doctor,Staff,Nurse | GET | Page | PASSED (opened) |
| /IPD/Create | IPD | Create | IPD | Create IPD Admission | Admin,SuperAdmin,Staff,Doctor,Nurse, Admin,SuperAdmin,Doctor,Staff,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /IPD/Dashboard | IPD | Dashboard | IPD |  | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened by a suite) |
| /IPD/Details | IPD | Details | IPD | IPD Admission Details | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /IPD/Discharge | IPD | Discharge | IPD |  | Admin,SuperAdmin,Staff,Doctor,Nurse, Admin,SuperAdmin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /IPD/Edit | IPD | Edit | IPD | Edit IPD Admission | Admin,SuperAdmin,Staff,Doctor,Nurse, Admin,SuperAdmin,Doctor,Staff | GET | Page | PASSED (opened) |
| /IPD/Edit | IPD | Edit | IPD | Edit IPD Admission | Admin,SuperAdmin,Staff,Doctor,Nurse, Admin,SuperAdmin,Doctor,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /IPD/GetAvailableBedsForWard | IPD | GetAvailableBedsForWard | IPD |  | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Data for a page or program | PASSED (opened by a suite) |
| /IPD/GetPatientMedicalHistory | IPD | GetPatientMedicalHistory | IPD |  | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Data for a page or program | PASSED (opened by a suite) |
| /IPD/Index | IPD | Index | IPD | IPD - Inpatient Department | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Lab/CollectSample | Lab | CollectSample | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/CreateTest | Lab | CreateTest | Lab | Create Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/CreateTest | Lab | CreateTest | Lab | Create Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/Dashboard | Lab | Dashboard | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened by a suite) |
| /Lab/DeleteResult | Lab | DeleteResult | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Lab/DeleteTest | Lab | DeleteTest | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Lab/EditResult | Lab | EditResult | Lab | Edit Lab Result | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/EditResult | Lab | EditResult | Lab | Edit Lab Result | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/EditTest | Lab | EditTest | Lab | Edit Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/EditTest | Lab | EditTest | Lab | Edit Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/GetPatientLabResults | Lab | GetPatientLabResults | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Lab/GetPendingCount | Lab | GetPendingCount | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Lab/GetTestsByCategory | Lab | GetTestsByCategory | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Lab/Index | Lab | Index | Lab | Lab Test Catalog | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/LabelPrinted | Lab | LabelPrinted | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Lab/OrderTest | Lab | OrderTest | Lab | Order Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/OrderTest | Lab | OrderTest | Lab | Order Lab Test | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/PrintLabel | Lab | PrintLabel | Lab | Label L2612270003 | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | File or printout | PASSED (opened) |
| /Lab/ReceiveSample | Lab | ReceiveSample | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Lab/RejectSample | Lab | RejectSample | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Lab/ResultDetails | Lab | ResultDetails | Lab | Lab Result Details | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/Results | Lab | Results | Lab | Lab Results | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/RevokeSignOff | Lab | RevokeSignOff | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist, Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Lab/Samples | Lab | Samples | Lab | Specimen Tracking | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Lab/Scan | Lab | Scan | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | GET | Page | PASSED (opened by a suite) |
| /Lab/SignOff | Lab | SignOff | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist, Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Lab/UpdateResultStatus | Lab | UpdateResultStatus | Lab |  | Admin,SuperAdmin,Staff,Doctor,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabDevices/Device | LabDevices | Device | Lab Devices | Analyser | SuperAdmin,Admin,LabTechnician,Pathologist | GET | Page | PASSED (opened by a suite) |
| /LabDevices/Dismiss | LabDevices | Dismiss | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabDevices/Index | LabDevices | Index | Lab Devices | Laboratory Analysers | SuperAdmin,Admin,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /LabDevices/LinkTest | LabDevices | LinkTest | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist, SuperAdmin,Admin,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabDevices/Message | LabDevices | Message | Lab Devices | Analyser Message | SuperAdmin,Admin,LabTechnician,Pathologist | GET | Page | PASSED (opened by a suite) |
| /LabDevices/Messages | LabDevices | Messages | Lab Devices | Analyser Messages | SuperAdmin,Admin,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /LabDevices/Retry | LabDevices | Retry | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabDevices/Save | LabDevices | Save | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /LabDevices/UnlinkTest | LabDevices | UnlinkTest | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist, SuperAdmin,Admin,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabDevices/Upload | LabDevices | Upload | Lab Devices |  | SuperAdmin,Admin,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabQuality/AddRun | LabQuality | AddRun | Lab Quality |  | SuperAdmin,Admin,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /LabQuality/Import | LabQuality | Import | Lab Quality |  | SuperAdmin,Admin,LabTechnician,Pathologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /LabQuality/Index | LabQuality | Index | Lab Quality | Laboratory Quality Control | SuperAdmin,Admin,LabTechnician,Pathologist | GET | Page | PASSED (opened) |
| /Language/Choose | Language | Choose | Language |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Languages/Approve | Languages | Approve | Languages |  | SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Languages/Index | Languages | Index | Languages | Languages | SuperAdmin,Admin,Doctor | GET | Page | PASSED (opened) |
| /Languages/Save | Languages | Save | Languages |  | SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Languages/Withdraw | Languages | Withdraw | Languages |  | SuperAdmin,Admin,Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Languages/Words | Languages | Words | Languages |  | SuperAdmin,Admin,Doctor | GET | Page | PASSED (opened by a suite) |
| /Leave/Balances | Leave | Balances | Leave | Leave Balances | Admin,SuperAdmin,Staff,Nurse,Doctor | GET | Page | PASSED (opened) |
| /Leave/CreateRequest | Leave | CreateRequest | Leave | Leave Request | Admin,SuperAdmin,Staff,Nurse,Doctor | GET | Page | PASSED (opened) |
| /Leave/CreateRequest | Leave | CreateRequest | Leave | Leave Request | Admin,SuperAdmin,Staff,Nurse,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Leave/CreateType | Leave | CreateType | Leave |  | Admin,SuperAdmin,Staff,Nurse,Doctor, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Leave/Index | Leave | Index | Leave | Leave Management | Admin,SuperAdmin,Staff,Nurse,Doctor | GET | Page | PASSED (opened) |
| /Leave/Types | Leave | Types | Leave | Leave Types | Admin,SuperAdmin,Staff,Nurse,Doctor, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Leave/UpdateStatus | Leave | UpdateStatus | Leave |  | Admin,SuperAdmin,Staff,Nurse,Doctor, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /License/Expired | License | Expired | License |  | signed in | GET | Page | PASSED (opened by a suite) |
| /License/ExportEntitlementMatrix | License | ExportEntitlementMatrix | License |  | SuperAdmin | GET | File or printout | PASSED (opened by a suite) |
| /License/FeatureLocked | License | FeatureLocked | License |  | signed in | GET | Page | PASSED (opened by a suite) |
| /License/Index | License | Index | License | License Management | SuperAdmin | GET | Page | PASSED (opened) |
| /License/LoadFromFile | License | LoadFromFile | License |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /License/Renew | License | Renew | License |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /License/SavePublicKey | License | SavePublicKey | License |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /License/SendReminder | License | SendReminder | License |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /License/Upload | License | Upload | License |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Admit | LiveConsultation | Admit | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Complete | LiveConsultation | Complete | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Details | LiveConsultation | Details | Live Consultation | Video Consultation | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /LiveConsultation/Extend | LiveConsultation | Extend | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Index | LiveConsultation | Index | Live Consultation | Video Consultations | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /LiveConsultation/Poll | LiveConsultation | Poll | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Problem | LiveConsultation | Problem | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/Room | LiveConsultation | Room | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | GET | Page | PASSED (opened by a suite) |
| /LiveConsultation/Schedule | LiveConsultation | Schedule | Live Consultation | Plan a Video Consultation | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | GET | Page | PASSED (opened) |
| /LiveConsultation/Schedule | LiveConsultation | Schedule | Live Consultation | Plan a Video Consultation | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /LiveConsultation/Servers | LiveConsultation | Servers | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | GET | Page | PASSED (opened by a suite) |
| /LiveConsultation/Signal | LiveConsultation | Signal | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /LiveConsultation/UpdateStatus | LiveConsultation | UpdateStatus | Live Consultation |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /MedicineReference/Activate | MedicineReference | Activate | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, Doctor,Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /MedicineReference/Approve | MedicineReference | Approve | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, Doctor,Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /MedicineReference/Details | MedicineReference | Details | Medicine Reference | Synthetic reference (test only) 221366 | SuperAdmin,Admin,Doctor,Pharmacist | GET | Page | PASSED (opened by a suite) |
| /MedicineReference/Import | MedicineReference | Import | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, SuperAdmin,Admin,Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /MedicineReference/Index | MedicineReference | Index | Medicine Reference | Medicine Reference | SuperAdmin,Admin,Doctor,Pharmacist | GET | Page | PASSED (opened) |
| /MedicineReference/Link | MedicineReference | Link | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /MedicineReference/Links | MedicineReference | Links | Medicine Reference | Link Medicines | SuperAdmin,Admin,Doctor,Pharmacist | GET | Page | PASSED (opened) |
| /MedicineReference/Retire | MedicineReference | Retire | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, Doctor,Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /MedicineReference/Search | MedicineReference | Search | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist | GET | Page | PASSED (opened by a suite) |
| /MedicineReference/Unlink | MedicineReference | Unlink | Medicine Reference |  | SuperAdmin,Admin,Doctor,Pharmacist, Pharmacist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Messaging/Broadcast | Messaging | Broadcast | Messaging | Broadcast Message | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Messaging/Broadcast | Messaging | Broadcast | Messaging | Broadcast Message | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Messaging/Compose | Messaging | Compose | Messaging | Compose Message | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Messaging/Compose | Messaging | Compose | Messaging | Compose Message | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Messaging/Delete | Messaging | Delete | Messaging |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Messaging/Index | Messaging | Index | Messaging | Inbox | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Messaging/Read | Messaging | Read | Messaging | Synthetic Subject | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /Messaging/Sent | Messaging | Sent | Messaging | Sent Messages | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Messaging/UnreadCount | Messaging | UnreadCount | Messaging |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /api/mobile/v1/devices | Mobile | Devices | Mobile |  | signed in | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/hospital | Mobile | Hospital | Mobile |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/me | Mobile | Me | Mobile |  | signed in | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/notifications | Mobile | Notifications | Mobile |  | signed in | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/notifications/{id:long}/read | Mobile | Read | Mobile |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/notifications/read-all | Mobile | ReadAll | Mobile |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/refresh | Mobile | Refresh | Mobile |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/sign-in | Mobile | SignIn | Mobile |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/devices/{id:int}/sign-out | Mobile | SignOutDevice | Mobile |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/sign-out | Mobile | SignOutHere | Mobile |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/patient/appointments | MobilePatient | Appointments | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/bills | MobilePatient | Bills | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/appointments | MobilePatient | Book | Mobile Patient |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/patient/booking | MobilePatient | Booking | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/appointments/{id:int}/cancel | MobilePatient | Cancel | Mobile Patient |  | Patient | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /api/mobile/v1/patient/home | MobilePatient | Home | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/payments | MobilePatient | Payments | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/prescriptions | MobilePatient | Prescriptions | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/profile | MobilePatient | Profile | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/records | MobilePatient | Records | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/patient/results | MobilePatient | Results | Mobile Patient |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/appointments | MobileStaff | Appointments | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/assignments | MobileStaff | Assignments | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Doctor,Nurse | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/colleagues | MobileStaff | Colleagues | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/tasks/{id:int}/finish | MobileStaff | Finish | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/staff/home | MobileStaff | Home | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/messages/{id:int} | MobileStaff | Message | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/messages | MobileStaff | Messages | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/patients/{id:int} | MobileStaff | Patient | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/patients | MobileStaff | Patients | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/messages | MobileStaff | Send | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /api/mobile/v1/staff/shifts | MobileStaff | Shifts | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Data for a page or program | PASSED (opened by a suite) |
| /api/mobile/v1/staff/tasks | MobileStaff | Tasks | Mobile Staff |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Doctor,Nurse | GET | Data for a page or program | PASSED (opened by a suite) |
| /ModuleManagement/Index | ModuleManagement | Index | Module Management | System Modules | SuperAdmin | GET | Page | PASSED (opened) |
| /ModuleManagement/SetUserAccess | ModuleManagement | SetUserAccess | Module Management |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ModuleManagement/ToggleGlobal | ModuleManagement | ToggleGlobal | Module Management |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /ModuleManagement/UserAccess | ModuleManagement | UserAccess | Module Management | Module Access | SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /ModuleManagement/Users | ModuleManagement | Users | Module Management | Users – Module Access | SuperAdmin | GET | Page | PASSED (opened) |
| /MyDevices/Index | MyDevices | Index | My Devices | My Devices - Patient Portal \| Medyx HMS | signed in | GET | Page | PASSED (opened) |
| /MyDevices/Remove | MyDevices | Remove | My Devices |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /NationalData/Doctor | NationalData | Doctor | National Data |  | SuperAdmin,Admin,Receptionist, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /NationalData/Hospital | NationalData | Hospital | National Data |  | SuperAdmin,Admin,Receptionist, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /NationalData/Index | NationalData | Index | National Data | National Numbers | SuperAdmin,Admin,Receptionist, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /NationalData/Patient | NationalData | Patient | National Data | Australian Details | SuperAdmin,Admin,Receptionist | GET | Page | PASSED (opened) |
| /NationalData/Patient | NationalData | Patient | National Data | Australian Details | SuperAdmin,Admin,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Notifications/Delete | Notifications | Delete | Notifications |  | signed in | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Notifications/Index | Notifications | Index | Notifications | Notifications - Patient Portal \| Medyx HMS | signed in | GET | Page | PASSED (opened) |
| /Notifications/MarkAllRead | Notifications | MarkAllRead | Notifications |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Notifications/MarkRead | Notifications | MarkRead | Notifications |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /Notifications/UnreadCount | Notifications | UnreadCount | Notifications |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Nursing/AcceptHandover | Nursing | AcceptHandover | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /Nursing/AddFluid | Nursing | AddFluid | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/AddHandover | Nursing | AddHandover | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/AddPlan | Nursing | AddPlan | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/AddTask | Nursing | AddTask | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/Assign | Nursing | Assign | Nursing |  | SuperAdmin,Admin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/EvaluatePlan | Nursing | EvaluatePlan | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/FinishTask | Nursing | FinishTask | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Nursing/Index | Nursing | Index | Nursing | Ward Nursing | SuperAdmin,Admin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Nursing/Patient | Nursing | Patient | Nursing | Nursing – Balram Singh | SuperAdmin,Admin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Nursing/StrikeFluid | Nursing | StrikeFluid | Nursing |  | SuperAdmin,Admin,Doctor,Nurse, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /OPD/Create | OPD | Create | OPD | Create OPD Visit | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /OPD/Create | OPD | Create | OPD | Create OPD Visit | Admin,SuperAdmin,Staff,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /OPD/Dashboard | OPD | Dashboard | OPD |  | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened by a suite) |
| /OPD/Delete | OPD | Delete | OPD |  | Admin,SuperAdmin,Staff,Doctor | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /OPD/Details | OPD | Details | OPD | OPD Visit Details | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /OPD/Edit | OPD | Edit | OPD | Edit OPD Visit | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /OPD/Edit | OPD | Edit | OPD | Edit OPD Visit | Admin,SuperAdmin,Staff,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /OPD/GetDoctorSchedule | OPD | GetDoctorSchedule | OPD |  | Admin,SuperAdmin,Staff,Doctor | GET | Data for a page or program | PASSED (opened by a suite) |
| /OPD/GetPatientDetails | OPD | GetPatientDetails | OPD |  | Admin,SuperAdmin,Staff,Doctor | GET | Data for a page or program | PASSED (opened by a suite) |
| /OPD/Index | OPD | Index | OPD | OPD - Outpatient Department | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /OPD/ThermalSlip | OPD | ThermalSlip | OPD | OPD Visit Slip - Main Hospital | Admin,SuperAdmin,Staff,Doctor | GET | File or printout | PASSED (opened) |
| /OperationTheatre/AddBlock | OperationTheatre | AddBlock | Operation Theatre |  | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /OperationTheatre/Availability | OperationTheatre | Availability | Operation Theatre | Theatre Availability | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/Create | OperationTheatre | Create | Operation Theatre | Book OT | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/Create | OperationTheatre | Create | Operation Theatre | Book OT | Admin,SuperAdmin,Staff,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /OperationTheatre/Details | OperationTheatre | Details | Operation Theatre | OT Booking | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/Edit | OperationTheatre | Edit | Operation Theatre | Reschedule OT Booking | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened by a suite) |
| /OperationTheatre/Edit | OperationTheatre | Edit | Operation Theatre | Reschedule OT Booking | Admin,SuperAdmin,Staff,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /OperationTheatre/Index | OperationTheatre | Index | Operation Theatre | Operation Theatre | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/RemoveBlock | OperationTheatre | RemoveBlock | Operation Theatre |  | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /OperationTheatre/TheatreCreate | OperationTheatre | TheatreCreate | Operation Theatre | Add Theatre | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /OperationTheatre/TheatreCreate | OperationTheatre | TheatreCreate | Operation Theatre | Add Theatre | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /OperationTheatre/TheatreDetails | OperationTheatre | TheatreDetails | Operation Theatre | Theatre OT-2 | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/TheatreEdit | OperationTheatre | TheatreEdit | Operation Theatre | Edit Theatre | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /OperationTheatre/TheatreEdit | OperationTheatre | TheatreEdit | Operation Theatre | Edit Theatre | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /OperationTheatre/Theatres | OperationTheatre | Theatres | Operation Theatre | Operation Theatres | Admin,SuperAdmin,Staff,Doctor,Nurse | GET | Page | PASSED (opened) |
| /OperationTheatre/ToggleTheatre | OperationTheatre | ToggleTheatre | Operation Theatre |  | Admin,SuperAdmin,Staff,Doctor,Nurse, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /OperationTheatre/UpdateStatus | OperationTheatre | UpdateStatus | Operation Theatre |  | Admin,SuperAdmin,Staff,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Orders/Authorise | Orders | Authorise | Orders |  | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Orders/Cancel | Orders | Cancel | Orders |  | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor,Nurse | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Orders/Complete | Orders | Complete | Orders |  | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /Orders/Create | Orders | Create | Orders | New Order | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor,Nurse | GET | Page | PASSED (opened) |
| /Orders/Create | Orders | Create | Orders | New Order | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Orders/Details | Orders | Details | Orders | Order DEMO-LAB-DEMO-003 | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist | GET | Page | PASSED (opened) |
| /Orders/Index | Orders | Index | Orders | Clinical Orders | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist | GET | Page | PASSED (opened) |
| /Orders/Reject | Orders | Reject | Orders |  | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist,Pharmacist, Doctor | POST | Saves or refuses with a message | PASSED (carried out) |
| /Patient/Create | Patient | Create | Patient | Add New Patient | signed in | GET | Page | PASSED (opened) |
| /Patient/Create | Patient | Create | Patient | Add New Patient | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Patient/Delete | Patient | Delete | Patient | Delete Patient | signed in | GET | Page | PASSED (opened) |
| /Patient/Delete | Patient | DeleteConfirmed | Patient | Delete Patient | signed in | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Patient/Details | Patient | Details | Patient | Patient Details | signed in | GET | Page | PASSED (opened) |
| /Patient/Edit | Patient | Edit | Patient | Edit Patient | signed in | GET | Page | PASSED (opened) |
| /Patient/Edit | Patient | Edit | Patient | Edit Patient | signed in | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Patient/Export | Patient | Export | Patient |  | signed in | GET | File or printout | PASSED (opened by a suite) |
| /Patient/Index | Patient | Index | Patient | Patient Management | signed in | GET | Page | PASSED (opened) |
| /Patient/InsuranceCreate | Patient | InsuranceCreate | Patient | Add Insurance | Receptionist,Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Patient/InsuranceCreate | Patient | InsuranceCreate | Patient | Add Insurance | Receptionist,Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Patient/InsuranceDelete | Patient | InsuranceDelete | Patient |  | Receptionist,Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Patient/InsuranceEdit | Patient | InsuranceEdit | Patient | Edit Insurance | Receptionist,Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Patient/InsuranceEdit | Patient | InsuranceEdit | Patient | Edit Insurance | Receptionist,Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Patient/InsuranceList | Patient | InsuranceList | Patient | Insurance — Rubina Yousaf | Receptionist,Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /PatientLookup/Index | PatientLookup | Index | Patient Lookup |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /PatientRecords/Document | PatientRecords | Document | Patient Records |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /PatientRecords/Index | PatientRecords | Index | Patient Records | Records – Vikram Patel | SuperAdmin,Admin,Doctor,Nurse,Receptionist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /PatientRecords/Remove | PatientRecords | Remove | Patient Records |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,LabTechnician,Radiologist,Pathologist,Staff | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PatientRecords/Share | PatientRecords | Share | Patient Records |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientRecords/Upload | PatientRecords | Upload | Patient Records |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Payroll/Generate | Payroll | Generate | Payroll | Generate Payroll | Admin,SuperAdmin,Staff,Accountant, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Payroll/Generate | Payroll | Generate | Payroll | Generate Payroll | Admin,SuperAdmin,Staff,Accountant, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Payroll/Index | Payroll | Index | Payroll | Payroll | Admin,SuperAdmin,Staff,Accountant | GET | Page | PASSED (opened) |
| /Payroll/MarkPaid | Payroll | MarkPaid | Payroll |  | Admin,SuperAdmin,Staff,Accountant, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Prescription/Create | Prescription | Create | Prescription | Create Prescription | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Doctor,Staff | GET | Page | PASSED (opened) |
| /Prescription/Create | Prescription | Create | Prescription | Create Prescription | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Doctor,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Prescription/CreateMedicine | Prescription | CreateMedicine | Prescription | Add Medicine | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/CreateMedicine | Prescription | CreateMedicine | Prescription | Add Medicine | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Pharmacist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Prescription/Delete | Prescription | Delete | Prescription |  | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Prescription/Details | Prescription | Details | Prescription | Prescription #106 | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/EditMedicine | Prescription | EditMedicine | Prescription | Edit Medicine | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/EditMedicine | Prescription | EditMedicine | Prescription | Edit Medicine | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Pharmacist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Prescription/GetExpiringMedicines | Prescription | GetExpiringMedicines | Prescription |  | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Prescription/GetLowStockMedicines | Prescription | GetLowStockMedicines | Prescription |  | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Prescription/Index | Prescription | Index | Prescription | Prescriptions | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/MedicineDetails | Prescription | MedicineDetails | Prescription | Medicine — Atenolol 50 | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/Medicines | Prescription | Medicines | Prescription | Medicines | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | Page | PASSED (opened) |
| /Prescription/PayBill | Prescription | PayBill | Prescription |  | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist, Admin,SuperAdmin,Pharmacist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /Prescription/ThermalPharmacyBill | Prescription | ThermalPharmacyBill | Prescription | Pharmacy Bill - Main Hospital | Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist | GET | File or printout | PASSED (opened) |
| /Printing/Receipt | Printing | Receipt | Printing |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /PrintSettings/DeletePrinter | PrintSettings | DeletePrinter | Print Settings |  | SuperAdmin,Admin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PrintSettings/Index | PrintSettings | Index | Print Settings | Printers | SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /PrintSettings/Index | PrintSettings | Index | Print Settings | Printers | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PrintSettings/Printer | PrintSettings | Printer | Print Settings |  | SuperAdmin,Admin | GET | File or printout | PASSED (opened by a suite) |
| /PrintSettings/Printer | PrintSettings | Printer | Print Settings |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /PrintSettings/TestConnection | PrintSettings | TestConnection | Print Settings |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /PrintSettings/TestPrint | PrintSettings | TestPrint | Print Settings |  | SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /PrintSettings/TestReceipt | PrintSettings | TestReceipt | Print Settings | Test Receipt | SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Privacy/Answer | Privacy | Answer | Privacy |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Privacy/Breach | Privacy | Breach | Privacy | Record a data breach | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Privacy/Breach | Privacy | Breach | Privacy | Record a data breach | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Privacy/Contact | Privacy | Contact | Privacy |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Privacy/CopyOfRecord | Privacy | CopyOfRecord | Privacy |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Privacy/Index | Privacy | Index | Privacy | Privacy | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Procurement/Bill | Procurement | Bill | Procurement |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Procurement/CancelOrder | Procurement | CancelOrder | Procurement |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Procurement/Decide | Procurement | Decide | Procurement |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Procurement/Expiry | Procurement | Expiry | Procurement | Expiry Dates | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Procurement/Index | Procurement | Index | Procurement | Purchase Requests | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Procurement/Order | Procurement | Order | Procurement | New Purchase Order | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | GET | Page | PASSED (opened) |
| /Procurement/Order | Procurement | Order | Procurement | New Purchase Order | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Procurement/OrderDetails | Procurement | OrderDetails | Procurement | Purchase Order PO-DEMO-001 | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | GET | Page | PASSED (opened) |
| /Procurement/RequestItems | Procurement | RequestItems | Procurement |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Procurement/Transfer | Procurement | Transfer | Procurement |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Procurement/Transfers | Procurement | Transfers | Procurement | Stock Transfers | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin,Accountant | GET | Page | PASSED (opened) |
| /PublicSiteAdmin/Settings | PublicSiteAdmin | Settings | Public Site Admin | Public Site Settings | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /PublicSiteAdmin/Settings | PublicSiteAdmin | Settings | Public Site Admin | Public Site Settings | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PurchaseBills/AddLine | PurchaseBills | AddLine | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /PurchaseBills/AddPayment | PurchaseBills | AddPayment | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PurchaseBills/Cancel | PurchaseBills | Cancel | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PurchaseBills/Create | PurchaseBills | Create | Purchase Bills | New Purchase Bill | SuperAdmin,Admin,Accountant,Pharmacist,Staff | GET | Page | PASSED (opened) |
| /PurchaseBills/Create | PurchaseBills | Create | Purchase Bills | New Purchase Bill | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /PurchaseBills/Decide | PurchaseBills | Decide | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /PurchaseBills/Details | PurchaseBills | Details | Purchase Bills | PB-MAIN-0001 | SuperAdmin,Admin,Accountant,Pharmacist,Staff | GET | Page | PASSED (opened) |
| /PurchaseBills/Index | PurchaseBills | Index | Purchase Bills | Purchase Bills | SuperAdmin,Admin,Accountant,Pharmacist,Staff | GET | Page | PASSED (opened) |
| /PurchaseBills/Receive | PurchaseBills | Receive | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PurchaseBills/RemoveLine | PurchaseBills | RemoveLine | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PurchaseBills/Submit | PurchaseBills | Submit | Purchase Bills |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /Quality/AddCapa | Quality | AddCapa | Quality |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Quality/Capa | Quality | Capa | Quality | Corrective & Preventive Actions | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Quality/CloseIncident | Quality | CloseIncident | Quality |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Quality/Incident | Quality | Incident | Quality | Incident details | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /Quality/Incidents | Quality | Incidents | Quality | Incidents | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Quality/Index | Quality | Index | Quality | Quality Dashboard | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /Quality/ReportIncident | Quality | ReportIncident | Quality | Report Incident | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Quality/ReportIncident | Quality | ReportIncident | Quality | Report Incident | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Quality/UpdateCapa | Quality | UpdateCapa | Quality |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Quality/UpdateInvestigation | Quality | UpdateInvestigation | Quality |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Quality/VerifyCapa | Quality | VerifyCapa | Quality |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /QualityDocuments/Create | QualityDocuments | Create | Quality Documents | New Controlled Document | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /QualityDocuments/Create | QualityDocuments | Create | Quality Documents | New Controlled Document | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /QualityDocuments/Decide | QualityDocuments | Decide | Quality Documents |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /QualityDocuments/Details | QualityDocuments | Details | Quality Documents | Quality document | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened by a suite) |
| /QualityDocuments/Download | QualityDocuments | Download | Quality Documents |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | File or printout | PASSED (opened by a suite) |
| /QualityDocuments/Index | QualityDocuments | Index | Quality Documents | Controlled Documents | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /QualityDocuments/MarkObsolete | QualityDocuments | MarkObsolete | Quality Documents |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /QualityDocuments/Submit | QualityDocuments | Submit | Quality Documents |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /QualityDocuments/UploadVersion | QualityDocuments | UploadVersion | Quality Documents |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Radiology/CreateTest | Radiology | CreateTest | Radiology | Create Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/CreateTest | Radiology | CreateTest | Radiology | Create Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Radiology/Dashboard | Radiology | Dashboard | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened by a suite) |
| /Radiology/DeleteResult | Radiology | DeleteResult | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Radiology/DeleteTest | Radiology | DeleteTest | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Radiology/EditResult | Radiology | EditResult | Radiology | Edit Radiology Result | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/EditResult | Radiology | EditResult | Radiology | Edit Radiology Result | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Radiology/EditTest | Radiology | EditTest | Radiology | Edit Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/EditTest | Radiology | EditTest | Radiology | Edit Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Radiology/GetPatientRadiologyResults | Radiology | GetPatientRadiologyResults | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Radiology/GetPendingCount | Radiology | GetPendingCount | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Radiology/GetTestsByCategory | Radiology | GetTestsByCategory | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Data for a page or program | PASSED (opened by a suite) |
| /Radiology/Index | Radiology | Index | Radiology | Radiology Test Catalog | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/OrderTest | Radiology | OrderTest | Radiology | Order Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/OrderTest | Radiology | OrderTest | Radiology | Order Radiology Test | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Radiology/ResultDetails | Radiology | ResultDetails | Radiology | Radiology Result Details | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/Results | Radiology | Results | Radiology | Radiology Results | Admin,SuperAdmin,Staff,Doctor,Radiologist | GET | Page | PASSED (opened) |
| /Radiology/UpdateResultStatus | Radiology | UpdateResultStatus | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Radiology/UploadImage | Radiology | UploadImage | Radiology |  | Admin,SuperAdmin,Staff,Doctor,Radiologist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Referral/Create | Referral | Create | Referral | Create Referral | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /Referral/Create | Referral | Create | Referral | Create Referral | Admin,SuperAdmin,Staff,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Referral/Index | Referral | Index | Referral | Referrals & TPA | Admin,SuperAdmin,Staff,Doctor | GET | Page | PASSED (opened) |
| /Referral/UpdateStatus | Referral | UpdateStatus | Referral |  | Admin,SuperAdmin,Staff,Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Report/AddField | Report | AddField | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/AllTransactionReport | Report | AllTransactionReport | Report | Reports Workspace | signed in | GET | Page | PASSED (opened) |
| /Report/AppointmentReport | Report | AppointmentReport | Report |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Report/Builder | Report | Builder | Report | Report Builder | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Report/CloneTemplate | Report | CloneTemplate | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Report/CreateTemplate | Report | CreateTemplate | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Report/DailyTransactionReport | Report | DailyTransactionReport | Report | Reports Workspace | signed in | GET | Page | PASSED (opened) |
| /Report/DeleteReport | Report | DeleteReport | Report |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Report/DeleteSchedule | Report | DeleteSchedule | Report |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Report/DeleteTemplate | Report | DeleteTemplate | Report |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Report/DepartmentReport | Report | DepartmentReport | Report |  | Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened by a suite) |
| /Report/Design | Report | Design | Report | Design Template | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Report/DownloadReport | Report | DownloadReport | Report |  | Admin,SuperAdmin | GET | File or printout | PASSED (opened by a suite) |
| /Report/EditReport | Report | EditReport | Report |  | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Report/EditReport | Report | EditReport | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/Export | Report | Export | Report |  | Admin,SuperAdmin,Accountant,Doctor,Nurse | GET | File or printout | PASSED (opened by a suite) |
| /Report/ExportLegacyReport | Report | ExportLegacyReport | Report |  | Admin,SuperAdmin,Accountant | GET | File or printout | PASSED (opened by a suite) |
| /Report/FinancialReport | Report | FinancialReport | Report | Financial Report | Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened) |
| /Report/GeneratedReports | Report | GeneratedReports | Report |  | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Report/ImportLegacyPhpReports | Report | ImportLegacyPhpReports | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/Index | Report | Index | Report | Reports Workspace | Admin,SuperAdmin,Accountant,Doctor,Nurse | GET | Page | PASSED (opened) |
| /Report/IPDLegacyReport | Report | IPDLegacyReport | Report |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Report/OccupancyReport | Report | OccupancyReport | Report |  | Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened by a suite) |
| /Report/OPDLegacyReport | Report | OPDLegacyReport | Report |  | signed in | GET | Page | PASSED (opened by a suite) |
| /Report/PayrollReport | Report | PayrollReport | Report |  | Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened by a suite) |
| /Report/Preview | Report | Preview | Report | Report Preview | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Report/PrintToPrinter | Report | PrintToPrinter | Report |  | Admin,SuperAdmin,Accountant,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/RemoveField | Report | RemoveField | Report |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Report/SaveTemplate | Report | SaveTemplate | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/ScheduleReport | Report | ScheduleReport | Report |  | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Report/ScheduleReport | Report | ScheduleReport | Report |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Report/StaffReport | Report | StaffReport | Report |  | Admin,SuperAdmin,Accountant | GET | Page | PASSED (opened by a suite) |
| /Results/Acknowledge | Results | Acknowledge | Results |  | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist, Doctor | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Results/Index | Results | Index | Results | Results to Review | SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist | GET | Page | PASSED (opened) |
| /Roster/Index | Roster | Index | Roster | Staff Roster | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Roster/Mine | Roster | Mine | Roster | My Shifts | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Roster/Plan | Roster | Plan | Roster |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Roster/Remove | Roster | Remove | Roster |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Roster/SaveShift | Roster | SaveShift | Roster |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /SecuritySettings/BackupNow | SecuritySettings | BackupNow | Security Settings |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SecuritySettings/Backups | SecuritySettings | Backups | Security Settings | Database Backups | SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /SecuritySettings/Index | SecuritySettings | Index | Security Settings | Security & Backups | SuperAdmin | GET | Page | PASSED (opened) |
| /SecuritySettings/Index | SecuritySettings | Index | Security Settings | Security & Backups | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SecuritySettings/PurgeAuditLogs | SecuritySettings | PurgeAuditLogs | Security Settings |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SecuritySettings/SaveSchedule | SecuritySettings | SaveSchedule | Security Settings |  | SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Site/BookAppointment | Site | BookAppointment | Site | Book an Appointment | everybody | GET | Page | PASSED (opened) |
| /Site/BookAppointment | Site | BookAppointment | Site | Book an Appointment | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /Site/BookingConfirmation | Site | BookingConfirmation | Site |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Site/Careers | Site | Careers | Site | Careers | everybody | GET | Page | PASSED (opened) |
| /Site/ContactUs | Site | ContactUs | Site | Contact Us | everybody | GET | Page | PASSED (opened) |
| /Site/Doctors | Site | Doctors | Site | Our Doctors | everybody | GET | Page | PASSED (opened) |
| /Site/GetAvailableSlots | Site | GetAvailableSlots | Site |  | everybody | GET | Data for a page or program | PASSED (opened by a suite) |
| /Site/Index | Site | Index | Site | Welcome | everybody | GET | Page | PASSED (opened) |
| /Site/Location | Site | Location | Site | Location | everybody | GET | Page | PASSED (opened) |
| /site/notice/{slug} | Site | NoticeDetail | Site |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Site/Notices | Site | Notices | Site | Notices | everybody | GET | Page | PASSED (opened) |
| /site/page/{slug} | Site | Page | Site |  | everybody | GET | Page | PASSED (opened by a suite) |
| /Specialty/Case | Specialty | Case | Specialty | Oncology – SP-DEMO-003 | SuperAdmin,Admin,Doctor,Nurse,Staff | GET | Page | PASSED (opened) |
| /Specialty/Charge | Specialty | Charge | Specialty |  | SuperAdmin,Admin,Doctor,Nurse,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Specialty/Index | Specialty | Index | Specialty | Specialist Services | SuperAdmin,Admin,Doctor,Nurse,Staff | GET | Page | PASSED (opened) |
| /Specialty/Open | Specialty | Open | Specialty |  | SuperAdmin,Admin,Doctor,Nurse,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (carried out) |
| /Specialty/Update | Specialty | Update | Specialty |  | SuperAdmin,Admin,Doctor,Nurse,Staff, Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Staff/Activate | Staff | Activate | Staff |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Staff/Bulk | Staff | Bulk | Staff | Change several people | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Staff/Bulk | Staff | Bulk | Staff | Change several people | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Staff/ChangePassword | Staff | ChangePassword | Staff | Change Password | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Staff/ChangePassword | Staff | ChangePassword | Staff | Change Password | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Staff/Create | Staff | Create | Staff | Add Staff Member | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Staff/Create | Staff | Create | Staff | Add Staff Member | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Staff/Dashboard | Staff | Dashboard | Staff | Staff Dashboard | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Staff/Deactivate | Staff | Deactivate | Staff |  | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Staff/Delete | Staff | Delete | Staff |  | Admin,SuperAdmin | GET | Page | PASSED (opened by a suite) |
| /Staff/Delete | Staff | DeleteConfirmed | Staff |  | Admin,SuperAdmin | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Staff/Details | Staff | Details | Staff | Staff Details | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Staff/Edit | Staff | Edit | Staff | Edit Staff Member | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Staff/Edit | Staff | Edit | Staff | Edit Staff Member | Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Staff/ExportReport | Staff | ExportReport | Staff |  | Admin,SuperAdmin | GET | File or printout | PASSED (opened by a suite) |
| /Staff/Index | Staff | Index | Staff | Staff Management | Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /SystemManagement/CreateReport | SystemManagement | CreateReport | System Management | Create Report | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /SystemManagement/CreateReport | SystemManagement | CreateReport | System Management | Create Report | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/DownloadReport | SystemManagement | DownloadReport | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | GET | File or printout | PASSED (opened by a suite) |
| /SystemManagement/DownloadReport | SystemManagement | DownloadReport | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/DownloadReportFile | SystemManagement | DownloadReportFile | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | GET | File or printout | PASSED (opened by a suite) |
| /SystemManagement/EditReport | SystemManagement | EditReport | System Management | Edit Report | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /SystemManagement/EditReport | SystemManagement | EditReport | System Management | Edit Report | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/MarkUserActive | SystemManagement | MarkUserActive | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/MarkUserInactive | SystemManagement | MarkUserInactive | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/PreviewReportData | SystemManagement | PreviewReportData | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | GET | Data for a page or program | PASSED (opened by a suite) |
| /SystemManagement/ReportManagement | SystemManagement | ReportManagement | System Management | System Management - Report List | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | GET | Page | PASSED (opened) |
| /SystemManagement/SelectTheme | SystemManagement | SelectTheme | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /SystemManagement/SetReportActive | SystemManagement | SetReportActive | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /SystemManagement/SetReportRoles | SystemManagement | SetReportRoles | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /SystemManagement/ThemeManagement | SystemManagement | ThemeManagement | System Management | Theme Management | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff | GET | Page | PASSED (opened) |
| /SystemManagement/ThemeStylesheet | SystemManagement | ThemeStylesheet | System Management |  | everybody | GET | Page | PASSED (opened by a suite) |
| /SystemManagement/UpdateReportAccess | SystemManagement | UpdateReportAccess | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin | POST | Saves or refuses with a message | PASSED (carried out) |
| /SystemManagement/UserDetails | SystemManagement | UserDetails | System Management |  | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /SystemManagement/UserManagement | SystemManagement | UserManagement | System Management | User Management | SuperAdmin,Admin,Doctor,Nurse,Pharmacist,Accountant,Receptionist,LabTechnician,Pathologist,Radiologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened) |
| /TheatreRecords/AddMember | TheatreRecords | AddMember | Theatre Records |  | SuperAdmin,Admin,Doctor,Nurse | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /TheatreRecords/Index | TheatreRecords | Index | Theatre Records | Theatre Records | SuperAdmin,Admin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /TheatreRecords/Operation | TheatreRecords | Operation | Theatre Records | Operation Record | SuperAdmin,Admin,Doctor,Nurse | GET | Page | PASSED (opened) |
| /TheatreRecords/RemoveMember | TheatreRecords | RemoveMember | Theatre Records |  | SuperAdmin,Admin,Doctor,Nurse | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /Tpa/Claims | Tpa | Claims | Tpa | TPA Claims | Admin,SuperAdmin,Staff,Doctor,Receptionist | GET | Page | PASSED (opened) |
| /Tpa/Create | Tpa | Create | Tpa | Add TPA Provider | Admin,SuperAdmin,Staff,Doctor,Receptionist, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Tpa/Create | Tpa | Create | Tpa | Add TPA Provider | Admin,SuperAdmin,Staff,Doctor,Receptionist, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Tpa/CreateClaim | Tpa | CreateClaim | Tpa | New TPA Claim | Admin,SuperAdmin,Staff,Doctor,Receptionist | GET | Page | PASSED (opened) |
| /Tpa/CreateClaim | Tpa | CreateClaim | Tpa | New TPA Claim | Admin,SuperAdmin,Staff,Doctor,Receptionist | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Tpa/Edit | Tpa | Edit | Tpa | Edit TPA Provider | Admin,SuperAdmin,Staff,Doctor,Receptionist, Admin,SuperAdmin | GET | Page | PASSED (opened) |
| /Tpa/Edit | Tpa | Edit | Tpa | Edit TPA Provider | Admin,SuperAdmin,Staff,Doctor,Receptionist, Admin,SuperAdmin | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Tpa/Index | Tpa | Index | Tpa | TPA Management | Admin,SuperAdmin,Staff,Doctor,Receptionist | GET | Page | PASSED (opened) |
| /Tpa/UpdateClaimStatus | Tpa | UpdateClaimStatus | Tpa |  | Admin,SuperAdmin,Staff,Doctor,Receptionist | POST | Saves or refuses with a message | PASSED (carried out) |
| /Training/Create | Training | Create | Training | Add Training Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Training/Create | Training | Create | Training | Add Training Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Training/Delete | Training | Delete | Training |  | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Removes or cancels, with an audit entry | PASSED (saved, audit entry) |
| /Training/Edit | Training | Edit | Training | Edit Training Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | GET | Page | PASSED (opened by a suite) |
| /Training/Edit | Training | Edit | Training | Edit Training Record | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff, SuperAdmin,Admin | POST | Saves or refuses with a message | PASSED (carried out) |
| /Training/Index | Training | Index | Training | My Training | SuperAdmin,Admin,Doctor,Nurse,Receptionist,Accountant,Pharmacist,LabTechnician,Radiologist,Pathologist,Staff | GET | Page | PASSED (opened) |
| /Vendors/Create | Vendors | Create | Vendors | Add Vendor | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | GET | Page | PASSED (opened) |
| /Vendors/Create | Vendors | Create | Vendors | Add Vendor | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (carried out) |
| /Vendors/Details | Vendors | Details | Vendors | CleanCare Linen & Hygiene | SuperAdmin,Admin,Accountant,Pharmacist,Staff | GET | Page | PASSED (opened) |
| /Vendors/Edit | Vendors | Edit | Vendors | Edit Vendor | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | GET | Page | PASSED (opened) |
| /Vendors/Edit | Vendors | Edit | Vendors | Edit Vendor | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /Vendors/Index | Vendors | Index | Vendors | Vendors | SuperAdmin,Admin,Accountant,Pharmacist,Staff | GET | Page | PASSED (opened) |
| /Vendors/ToggleActive | Vendors | ToggleActive | Vendors |  | SuperAdmin,Admin,Accountant,Pharmacist,Staff, SuperAdmin,Admin,Accountant | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Account/AccessDenied | Account | AccessDenied | Patient portal: Account |  | signed in | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Account/ConfirmEmail | Account | ConfirmEmail | Patient portal: Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Account/ForgotPassword | Account | ForgotPassword | Patient portal: Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Account/ForgotPassword | Account | ForgotPassword | Patient portal: Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Account/Login | Account | Login | Patient portal: Account | Login - Patient Portal \| Medyx HMS | everybody | GET | Page | PASSED (opened) |
| /PatientPortal/Account/Login | Account | Login | Patient portal: Account | Login - Patient Portal \| Medyx HMS | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Account/Logout | Account | Logout | Patient portal: Account |  | signed in | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Account/Register | Account | Register | Patient portal: Account | Patient Sign Up - Patient Portal \| Medyx HMS | everybody | GET | Page | PASSED (opened) |
| /PatientPortal/Account/Register | Account | Register | Patient portal: Account | Patient Sign Up - Patient Portal \| Medyx HMS | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Account/ResetPassword | Account | ResetPassword | Patient portal: Account |  | everybody | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Account/ResetPassword | Account | ResetPassword | Patient portal: Account |  | everybody | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Appointments/Book | Appointments | Book | Patient portal: Appointments | Book Appointment - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Appointments/Book | Appointments | Book | Patient portal: Appointments | Book Appointment - Patient Portal \| Medyx HMS | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Appointments/Cancel | Appointments | Cancel | Patient portal: Appointments |  | Patient | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PatientPortal/Appointments/Details | Appointments | Details | Patient portal: Appointments | Appointment Details - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Appointments/GetAvailableSlots | Appointments | GetAvailableSlots | Patient portal: Appointments |  | Patient | GET | Data for a page or program | PASSED (opened by a suite) |
| /PatientPortal/Appointments | Appointments | Index | Patient portal: Appointments | My Appointments - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Appointments/Reschedule | Appointments | Reschedule | Patient portal: Appointments | Reschedule Appointment | Patient | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Appointments/Reschedule | Appointments | Reschedule | Patient portal: Appointments | Reschedule Appointment | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Bills/Details | Bills | Details | Patient portal: Bills | Bill Details - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Bills/Download | Bills | Download | Patient portal: Bills |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/Bills/Export | Bills | Export | Patient portal: Bills |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/Bills | Bills | Index | Patient portal: Bills | Bills & Payments - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Bills/Pay | Bills | Pay | Patient portal: Bills | Pay Bill - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Bills/Payment/{reference} | Bills | Payment | Patient portal: Bills | Payment | Patient | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/Bills/Payments | Bills | Payments | Patient portal: Bills | My Online Payments - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Bills/Pay | Bills | StartPayment | Patient portal: Bills | Pay Bill - Patient Portal \| Medyx HMS | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Dashboard/ChangePassword | Dashboard | ChangePassword | Patient portal: Dashboard | Change Password - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Dashboard/ChangePassword | Dashboard | ChangePassword | Patient portal: Dashboard | Change Password - Patient Portal \| Medyx HMS | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Dashboard/Export | Dashboard | Export | Patient portal: Dashboard |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/Dashboard | Dashboard | Index | Patient portal: Dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Dashboard/Profile | Dashboard | Profile | Patient portal: Dashboard | My Profile - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Dashboard/RemovePhoto | Dashboard | RemovePhoto | Patient portal: Dashboard |  | Patient | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PatientPortal/Dashboard/UpdateProfile | Dashboard | UpdateProfile | Patient portal: Dashboard |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Dashboard/UploadPhoto | Dashboard | UploadPhoto | Patient portal: Dashboard |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/DischargeReports/Download/{id:int} | DischargeReports | Download | Patient portal: Discharge Reports |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/DischargeReports | DischargeReports | Index | Patient portal: Discharge Reports | Discharge Reports - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Documents/Download/{id:int} | Documents | Download | Patient portal: Documents |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/Documents | Documents | Index | Patient portal: Documents | My Documents - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Documents/Remove | Documents | Remove | Patient portal: Documents |  | Patient | POST | Removes or cancels, with an audit entry | PASSED (carried out) |
| /PatientPortal/Documents/Upload | Documents | Upload | Patient portal: Documents |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/MedicalRecords/Details | MedicalRecords | Details | Patient portal: Medical Records | Medical Record - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/MedicalRecords/DownloadLabResultsReport | MedicalRecords | DownloadLabResultsReport | Patient portal: Medical Records |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/MedicalRecords/DownloadPrescriptionsReport | MedicalRecords | DownloadPrescriptionsReport | Patient portal: Medical Records |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/MedicalRecords/DownloadRadiologyResultsReport | MedicalRecords | DownloadRadiologyResultsReport | Patient portal: Medical Records |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/MedicalRecords/DownloadReport | MedicalRecords | DownloadReport | Patient portal: Medical Records |  | Patient | GET | File or printout | PASSED (opened by a suite) |
| /PatientPortal/MedicalRecords | MedicalRecords | Index | Patient portal: Medical Records | Medical Records - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/MedicalRecords/LabResults | MedicalRecords | LabResults | Patient portal: Medical Records | Pathology Results - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/MedicalRecords/Prescriptions | MedicalRecords | Prescriptions | Patient portal: Medical Records | Prescriptions - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/MedicalRecords/RadiologyResults | MedicalRecords | RadiologyResults | Patient portal: Medical Records | Radiology Results - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Settings/AskPrivacy | Settings | AskPrivacy | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Settings/DisableTwoFactor | Settings | DisableTwoFactor | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/Settings/DownloadMyInformation | Settings | DownloadMyInformation | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Settings/EnableTwoFactor | Settings | EnableTwoFactor | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Settings | Settings | Index | Patient portal: Settings | Settings - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Settings/Privacy | Settings | Privacy | Patient portal: Settings | Privacy - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Settings/Security | Settings | Security | Patient portal: Settings | Security Settings - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/Settings/SignOutEverywhere | Settings | SignOutEverywhere | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/Settings/Update | Settings | Update | Patient portal: Settings |  | Patient | POST | Saves or refuses with a message | PASSED (saved, audit entry) |
| /PatientPortal/VideoVisits/Agree/{id:int} | VideoVisits | Agree | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/VideoVisits/Details/{id:int} | VideoVisits | Details | Patient portal: Video Visits | Video Visit | Patient | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/VideoVisits/Enter/{id:int} | VideoVisits | Enter | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/VideoVisits | VideoVisits | Index | Patient portal: Video Visits | Video Visits - Patient Portal \| Medyx HMS | Patient | GET | Page | PASSED (opened) |
| /PatientPortal/VideoVisits/Leave | VideoVisits | Leave | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/VideoVisits/Poll | VideoVisits | Poll | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/VideoVisits/Problem | VideoVisits | Problem | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
| /PatientPortal/VideoVisits/Room/{id:int} | VideoVisits | Room | Patient portal: Video Visits |  | Patient | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/VideoVisits/Servers/{id:int} | VideoVisits | Servers | Patient portal: Video Visits |  | Patient | GET | Page | PASSED (opened by a suite) |
| /PatientPortal/VideoVisits/Signal | VideoVisits | Signal | Patient portal: Video Visits |  | Patient | POST | Saves or refuses with a message | PASSED (carried out) |
