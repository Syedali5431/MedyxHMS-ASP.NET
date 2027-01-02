# MedyxHMS menu

> Generated from the code with `node tests/browser/guides/reference.js`. Change the code or the generator, not this file.

The menu is drawn by `Components/SidebarNavViewComponent.cs` and `Views/Shared/Components/SidebarNav/Default.cshtml`. An entry appears only when the person may open the page: `INavAccessService` reads the same role rules that protect the page. Entries disappear when the module is switched off for the hospital or the person. The table shows what each role saw with all modules switched on.

## Top level

| Entry | Address | Roles |
|---|---|---|
| Dashboard | `/Dashboard` | All staff |
| Finance | `/Report/FinancialReport` | SuperAdmin, Admin, Accountant |
| Notifications | `/Notifications` | All staff |
| Audit Logs | `/Audit` | SuperAdmin, Admin |
| User Actions | `/Audit/UserActions` | SuperAdmin |

## Patient Charts

| Entry | Address | Roles |
|---|---|---|
| Charts | `/ClinicalChart` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist |
| Care Decisions | `/CareDecisions` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist |
| Growth Charts | `/Growth` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist |
| Growth References | `/Growth/References` | SuperAdmin, Admin, Doctor |
| Drafts of Notes | `/Drafts` | SuperAdmin, Admin, Doctor |
| Orders | `/Orders` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist |
| Order Sets | `/OrderSets` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicine Comparison | `/MedicineReconciliation` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Results to Review | `/Results` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist |
| Clinical Alerts | `/DecisionSupport` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Alert Rules | `/DecisionSupport/Rules` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Dose Limits | `/DoseLimits` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicine Reference | `/MedicineReference` | SuperAdmin, Admin, Doctor, Pharmacist |
| Emergency Access Review | `/ClinicalChart/AccessReview` | SuperAdmin, Admin |
| Languages | `/Languages` | SuperAdmin, Admin, Doctor |

## Patient Portal

| Entry | Address | Roles |
|---|---|---|
| Patient Messages | `/PatientMessages` | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist |
| Parents and Carers | `/PortalAccess` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## Emergency

| Entry | Address | Roles |
|---|---|---|
| Emergency Board | `/Emergency` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Register Arrival | `/Emergency/Register` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Visits and Report | `/Emergency/Report` | SuperAdmin, Admin, Doctor, Nurse |
| Triage Scale | `/Emergency/Categories` | SuperAdmin, Admin, Doctor |

## Nursing

| Entry | Address | Roles |
|---|---|---|
| Ward Nursing | `/Nursing` | SuperAdmin, Admin, Doctor, Nurse |
| Early Warning | `/EarlyWarning` | SuperAdmin, Admin, Doctor, Nurse |
| Medicine Round | `/Emar` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Diets and Kitchen List | `/Diet` | SuperAdmin, Admin, Doctor, Nurse |
| Warning Scales | `/EarlyWarning/Scales` | SuperAdmin, Admin, Doctor |

## Specialist Services

| Entry | Address | Roles |
|---|---|---|
| Specialist Services | `/Specialty` | SuperAdmin, Admin, Doctor, Nurse |

## Bed Flow

| Entry | Address | Roles |
|---|---|---|
| Reservations and History | `/BedFlow` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Free Beds Ahead | `/BedFlow/Forecast` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## Microbiology

| Entry | Address | Roles |
|---|---|---|
| Cultures | `/Microbiology` | SuperAdmin, Admin, LabTechnician, Pathologist |
| Resistance | `/Microbiology/Resistance` | SuperAdmin, Admin, Doctor, Pharmacist, LabTechnician, Pathologist |
| Organisms and Antibiotics | `/Microbiology/Lists` | SuperAdmin, Admin, Doctor, Pharmacist, LabTechnician, Pathologist |

## Laboratory Quality

| Entry | Address | Roles |
|---|---|---|
| Quality Control and Import | `/LabQuality` | SuperAdmin, Admin, LabTechnician, Pathologist |
| Analysers | `/LabDevices` | SuperAdmin, Admin, LabTechnician, Pathologist |

## Imaging Worklist

| Entry | Address | Roles |
|---|---|---|
| Imaging Worklist | `/Imaging` | SuperAdmin, Admin, Doctor, Radiologist |

## Theatre Records

| Entry | Address | Roles |
|---|---|---|
| Theatre Records | `/TheatreRecords` | SuperAdmin, Admin, Doctor, Nurse |

## Infection and Quality

| Entry | Address | Roles |
|---|---|---|
| Infection Control | `/InfectionControl` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |
| Quality Indicators | `/InfectionControl/Indicators` | SuperAdmin, Admin, Doctor |

## Appointments

| Entry | Address | Roles |
|---|---|---|
| All Appointments | `/Appointment` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Calendar | `/Appointment/Calendar` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Schedule New | `/Appointment/Create` | SuperAdmin, Admin, Doctor, Receptionist |
| Waiting List | `/WaitingList` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Free Times | `/WaitingList/Free` | SuperAdmin, Admin, Doctor, Receptionist |

## OPD

| Entry | Address | Roles |
|---|---|---|
| OPD Visits | `/OPD` | SuperAdmin, Admin, Doctor |
| New OPD Visit | `/OPD/Create` | SuperAdmin, Admin, Doctor |

## IPD

| Entry | Address | Roles |
|---|---|---|
| Admissions | `/IPD` | SuperAdmin, Admin, Doctor, Nurse |
| New Admission | `/IPD/Create` | SuperAdmin, Admin, Doctor, Nurse |
| Discharge Reports | `/Discharge` | SuperAdmin, Admin, Doctor, Nurse |

## Pharmacy

| Entry | Address | Roles |
|---|---|---|
| Prescriptions | `/Prescription` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicines | `/Prescription/Medicines` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Controlled Medicines | `/ControlledMedicines` | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## Pathology

| Entry | Address | Roles |
|---|---|---|
| Lab Tests | `/Lab` | SuperAdmin, Admin, Doctor, LabTechnician, Pathologist |
| Results | `/Lab/Results` | SuperAdmin, Admin, Doctor, LabTechnician, Pathologist |
| Specimen Tracking | `/Lab/Samples` | SuperAdmin, Admin, Doctor, LabTechnician, Pathologist |

## Radiology

| Entry | Address | Roles |
|---|---|---|
| Tests | `/Radiology` | SuperAdmin, Admin, Doctor, Radiologist |
| Results | `/Radiology/Results` | SuperAdmin, Admin, Doctor, Radiologist |

## Blood Bank

| Entry | Address | Roles |
|---|---|---|
| Inventory | `/BloodBank` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |
| Bags | `/BloodBank/Units` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |
| Groups and Cross-match | `/BloodBank/Tests` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |
| Issue Blood | `/BloodBank/Issue` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |
| Transfusions | `/BloodBank/Transfusions` | SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist |

## Ambulance

| Entry | Address | Roles |
|---|---|---|
| Vehicles | `/Ambulance` | All staff |
| Dispatch Log | `/Ambulance/Dispatches` | All staff |
| New Dispatch | `/Ambulance/Dispatch` | All staff |

## Operation Theatre

| Entry | Address | Roles |
|---|---|---|
| OT Schedule | `/OperationTheatre` | SuperAdmin, Admin, Doctor, Nurse |
| Add OT Case | `/OperationTheatre/Create` | SuperAdmin, Admin, Doctor, Nurse |
| Theatre Availability | `/OperationTheatre/Availability` | SuperAdmin, Admin, Doctor, Nurse |
| Theatres | `/OperationTheatre/Theatres` | SuperAdmin, Admin, Doctor, Nurse |

## Staff Roster

| Entry | Address | Roles |
|---|---|---|
| Roster | `/Roster` | All staff |
| My Shifts | `/Roster/Mine` | All staff |

## Purchasing

| Entry | Address | Roles |
|---|---|---|
| Requests and Orders | `/Procurement` | All staff |
| Expiry Dates | `/Procurement/Expiry` | All staff |
| Stock Transfers | `/Procurement/Transfers` | SuperAdmin, Admin, Accountant |

## Insurance Claims

| Entry | Address | Roles |
|---|---|---|
| Claims | `/Claims` | SuperAdmin, Admin, Receptionist, Accountant |
| Files for Insurers | `/Claims/Exchange` | SuperAdmin, Admin, Receptionist, Accountant |

## Billing

| Entry | Address | Roles |
|---|---|---|
| Bills | `/Billing` | SuperAdmin, Admin, Receptionist, Accountant |
| Online Payments | `/Billing/OnlinePayments` | SuperAdmin, Admin, Accountant |
| Charges for Tests | `/Billing/TestCharges` | SuperAdmin, Admin, Accountant |
| New Bill | `/Billing/Create` | SuperAdmin, Admin, Receptionist, Accountant |
| Ledger | `/Ledger` | SuperAdmin, Admin, Accountant |

## Front Office

| Entry | Address | Roles |
|---|---|---|
| Overview | `/FrontOffice` | SuperAdmin, Admin, Receptionist |
| Visitors | `/FrontOffice/Visitors` | SuperAdmin, Admin, Receptionist |
| Complaints | `/FrontOffice/Complaints` | SuperAdmin, Admin, Receptionist |

## Referral

| Entry | Address | Roles |
|---|---|---|
| Referrals | `/Referral` | SuperAdmin, Admin, Doctor |
| Create Referral | `/Referral/Create` | SuperAdmin, Admin, Doctor |

## Patients

| Entry | Address | Roles |
|---|---|---|
| Patient List | `/Patient` | All staff |
| Add Patient | `/Patient/Create` | SuperAdmin, Admin, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Pathologist, Radiologist |
| Double Records | `/DuplicatePatients` | SuperAdmin, Admin |

## Birth / Death

| Entry | Address | Roles |
|---|---|---|
| Birth Records | `/BirthDeath` | All staff |
| Death Records | `/BirthDeath/Deaths` | All staff |
| New Birth | `/BirthDeath/CreateBirth` | All staff |
| New Death | `/BirthDeath/CreateDeath` | All staff |

## Human Resource

| Entry | Address | Roles |
|---|---|---|
| Staff | `/Staff` | SuperAdmin, Admin |
| Attendance | `/Attendance` | SuperAdmin, Admin, Doctor, Nurse |
| Leave | `/Leave` | SuperAdmin, Admin, Doctor, Nurse |
| Leave Types | `/Leave/Types` | SuperAdmin, Admin |
| Balances | `/Leave/Balances` | SuperAdmin, Admin |
| Payroll | `/Payroll` | SuperAdmin, Admin, Accountant |
| Generate Payroll | `/Payroll/Generate` | SuperAdmin, Admin |

## Certificates

| Entry | Address | Roles |
|---|---|---|
| Overview | `/Certificate` | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist |
| Birth Certificate | `/Certificate/Birth` | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist |
| Death Certificate | `/Certificate/Death` | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist |
| Generate Certificate | `/Certificate/GenerateCertificate` | SuperAdmin, Admin |
| Patient / Staff ID Card | `/Certificate/GenerateIdCard` | SuperAdmin, Admin |

## Reports

| Entry | Address | Roles |
|---|---|---|
| Reports Workspace | `/Report` | SuperAdmin, Admin, Doctor, Nurse, Accountant |
| Report Details | `/SystemManagement/ReportManagement` | All staff |
| R1 - Daily Transaction Report | `/Report?reportKey=R1` | SuperAdmin, Admin, Accountant |
| R2 - All Transaction Report | `/Report?reportKey=R2` | SuperAdmin, Admin, Accountant |
| R6 - OPD Balance Report | `/Report?reportKey=R6` | SuperAdmin, Admin, Accountant |
| R7 - IPD Balance Report | `/Report?reportKey=R7` | SuperAdmin, Admin, Accountant |
| R20 - TPA Report | `/Report?reportKey=R20` | SuperAdmin, Admin, Accountant |
| R21 - Income Report | `/Report?reportKey=R21` | SuperAdmin, Admin, Accountant |
| R22 - Income Group Report | `/Report?reportKey=R22` | SuperAdmin, Admin, Accountant |
| R23 - Expense Report | `/Report?reportKey=R23` | SuperAdmin, Admin, Accountant |
| R24 - Expense Group Report | `/Report?reportKey=R24` | SuperAdmin, Admin, Accountant |
| R39 - Patient Bill Report | `/Report?reportKey=R39` | SuperAdmin, Admin, Accountant |
| R41 - Department Report | `/Report?reportKey=R41` | SuperAdmin, Admin, Accountant |
| R42 - Financial Report | `/Report?reportKey=R42` | SuperAdmin, Admin, Accountant |
| R43 - Occupancy Report | `/Report?reportKey=R43` | SuperAdmin, Admin, Accountant |
| R3 - Appointment Report | `/Report?reportKey=R3` | SuperAdmin, Admin, Accountant |
| R4 - OPD Report | `/Report?reportKey=R4` | SuperAdmin, Admin, Accountant |
| R5 - IPD Report | `/Report?reportKey=R5` | SuperAdmin, Admin, Accountant |
| R8 - OPD Discharged Patient Report | `/Report?reportKey=R8` | SuperAdmin, Admin |
| R9 - IPD Discharged Patient Report | `/Report?reportKey=R9` | SuperAdmin, Admin |
| R14 - Operation Theatre (OT) Report | `/Report?reportKey=R14` | SuperAdmin, Admin |
| R18 - Live Consultation Report | `/Report?reportKey=R18` | SuperAdmin, Admin, Accountant |
| R19 - Live Meeting Report | `/Report?reportKey=R19` | SuperAdmin, Admin, Accountant |
| R38 - Patient Visit Report | `/Report?reportKey=R38` | SuperAdmin, Admin, Accountant |
| R40 - Referral Report | `/Report?reportKey=R40` | SuperAdmin, Admin, Accountant |
| R50 - Discharge Summary Report | `/Report?reportKey=R50` | SuperAdmin, Admin, Doctor, Nurse |
| R12 - Pathology Patient Report | `/Report?reportKey=R12` | SuperAdmin, Admin |
| R13 - Radiology Patient Report | `/Report?reportKey=R13` | SuperAdmin, Admin |
| R10 - Pharmacy Balance Report | `/Report?reportKey=R10` | SuperAdmin, Admin, Accountant |
| R11 - Expiry Medicine Report | `/Report?reportKey=R11` | SuperAdmin, Admin, Accountant |
| R15 - Blood Issue Report | `/Report?reportKey=R15` | SuperAdmin, Admin, Accountant |
| R16 - Blood Component Issue Report | `/Report?reportKey=R16` | SuperAdmin, Admin, Accountant |
| R17 - Blood Donor Report | `/Report?reportKey=R17` | SuperAdmin, Admin, Accountant |
| R34 - Inventory Stock Report | `/Report?reportKey=R34` | SuperAdmin, Admin, Accountant |
| R35 - Inventory Item Report | `/Report?reportKey=R35` | SuperAdmin, Admin, Accountant |
| R36 - Inventory Issue Report | `/Report?reportKey=R36` | SuperAdmin, Admin, Accountant |
| R28 - Payroll Month Report | `/Report?reportKey=R28` | SuperAdmin, Admin, Accountant |
| R29 - Payroll Report | `/Report?reportKey=R29` | SuperAdmin, Admin, Accountant |
| R30 - Staff Attendance Report | `/Report?reportKey=R30` | SuperAdmin, Admin, Accountant |
| R44 - Staff Report | `/Report?reportKey=R44` | SuperAdmin, Admin, Accountant |
| R26 - Birth Report | `/Report?reportKey=R26` | SuperAdmin, Admin, Accountant |
| R27 - Death Report | `/Report?reportKey=R27` | SuperAdmin, Admin, Accountant |
| R25 - Ambulance Report | `/Report?reportKey=R25` | SuperAdmin, Admin, Accountant |
| R31 - User Log Report | `/Report?reportKey=R31` | SuperAdmin, Admin |
| R32 - Patient Login Credential Report | `/Report?reportKey=R32` | SuperAdmin, Admin |
| R33 - Email / SMS Log Report | `/Report?reportKey=R33` | SuperAdmin, Admin |
| R37 - Audit Trail Report | `/Report?reportKey=R37` | SuperAdmin, Admin, Accountant |
| R45 - Report Builder / Template | `/Report?reportKey=R45` | SuperAdmin, Admin |
| R46 - Report Scheduler | `/Report?reportKey=R46` | SuperAdmin, Admin |
| R47 - Generated Reports Archive | `/Report?reportKey=R47` | SuperAdmin, Admin, Accountant |
| R48 - Legacy PHP Report Import | `/Report?reportKey=R48` | SuperAdmin, Admin |
| R49 - Report Preview | `/Report?reportKey=R49` | SuperAdmin, Admin |

## TPA Management

| Entry | Address | Roles |
|---|---|---|
| Providers | `/Tpa` | SuperAdmin, Admin, Doctor, Receptionist |
| Claims | `/Tpa/Claims` | SuperAdmin, Admin, Doctor, Receptionist |
| New Claim | `/Tpa/CreateClaim` | SuperAdmin, Admin, Doctor, Receptionist |
| Add Provider | `/Tpa/Create` | SuperAdmin, Admin |

## Inventory

| Entry | Address | Roles |
|---|---|---|
| Items | `/Inventory` | All staff |
| Transactions | `/Inventory/Transactions` | All staff |
| Low Stock | `/Inventory/LowStock` | All staff |
| Vendors | `/Vendors` | SuperAdmin, Admin, Accountant, Pharmacist |
| Purchase Bills | `/PurchaseBills` | SuperAdmin, Admin, Accountant, Pharmacist |
| Record Consumption | `/Inventory/Consume` | All staff |
| Consumption Report | `/Inventory/Consumption` | All staff |
| Add Item | `/Inventory/Create` | SuperAdmin, Admin |

## Messaging

| Entry | Address | Roles |
|---|---|---|
| Inbox | `/Messaging` | All staff |
| Sent | `/Messaging/Sent` | All staff |
| Compose | `/Messaging/Compose` | All staff |
| Broadcast | `/Messaging/Broadcast` | SuperAdmin, Admin |

## Download Center

| Entry | Address | Roles |
|---|---|---|
| Files | `/DownloadCenter` | All staff |
| Upload | `/DownloadCenter/Upload` | SuperAdmin, Admin |

## Live Consultation

| Entry | Address | Roles |
|---|---|---|
| Sessions | `/LiveConsultation` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |
| Schedule | `/LiveConsultation/Schedule` | SuperAdmin, Admin, Doctor, Nurse, Receptionist |

## Bed Management

| Entry | Address | Roles |
|---|---|---|
| Bed Overview | `/BedManagement` | SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist |
| Add Bed | `/BedManagement/Create` | SuperAdmin, Admin, Nurse |

## Website CMS

| Entry | Address | Roles |
|---|---|---|
| Pages | `/Cms` | SuperAdmin, Admin |
| Notices | `/Cms/Notices` | SuperAdmin, Admin |
| Menu | `/Cms/Menu` | SuperAdmin, Admin |
| Booking Requests | `/Cms/AppointmentRequests` | SuperAdmin, Admin |
| Notification Settings | `/Cms/NotificationSettings` | SuperAdmin, Admin |
| Site Settings | `/PublicSiteAdmin/Settings` | SuperAdmin, Admin |
| View Public Site | `/Site` | SuperAdmin, Admin |

## Chatbot Admin

| Entry | Address | Roles |
|---|---|---|
| Settings | `/ChatbotAdmin/Settings` | SuperAdmin, Admin |
| Analytics | `/ChatbotAdmin/Analytics` | SuperAdmin, Admin |
| Escalations | `/ChatbotAdmin/Escalations` | SuperAdmin, Admin |

## Setup / Settings

| Entry | Address | Roles |
|---|---|---|
| App Config | `/PublicSiteAdmin/Settings` | SuperAdmin, Admin |
| Hospitals / Branches | `/Hospital` | SuperAdmin, Admin |
| Printers | `/PrintSettings` | SuperAdmin, Admin |
| Security & Backups | `/SecuritySettings` | SuperAdmin |
| Privacy | `/Privacy` | SuperAdmin, Admin |
| Connections | `/Integrations` | SuperAdmin, Admin |
| National Numbers | `/NationalData` | SuperAdmin, Admin |
| Languages | `/Languages` | SuperAdmin, Admin |
| Accounts Approval | `/AccountsApproval` | SuperAdmin, Admin |
| Password Mgmt | `/AccountsApproval/Passwords` | SuperAdmin, Admin |
| Module Management | `/ModuleManagement` | SuperAdmin |
| User Module Access | `/ModuleManagement/Users` | SuperAdmin |
| License | `/License` | SuperAdmin |

## Quality & Compliance

| Entry | Address | Roles |
|---|---|---|
| Quality Dashboard | `/Quality` | SuperAdmin, Admin |
| Report Incident | `/Quality/ReportIncident` | All staff |
| Incidents | `/Quality/Incidents` | All staff |
| Corrective Actions | `/Quality/Capa` | All staff |
| Controlled Documents | `/QualityDocuments` | All staff |
| Internal Audits | `/InternalAudit` | SuperAdmin, Admin |
| Training Records | `/Training` | All staff |
| Equipment Register | `/Equipment` | All staff |

## System Management

| Entry | Address | Roles |
|---|---|---|
| Report List | `/SystemManagement/ReportManagement` | All staff |
| Create Report | `/SystemManagement/CreateReport` | SuperAdmin, Admin |
| Edit Report | `/SystemManagement/EditReport` | SuperAdmin, Admin |
| Download Report | `/SystemManagement/DownloadReport` | All staff |
| User Management | `/SystemManagement/UserManagement` | SuperAdmin, Admin |
| Theme Management | `/SystemManagement/ThemeManagement` | All staff |
