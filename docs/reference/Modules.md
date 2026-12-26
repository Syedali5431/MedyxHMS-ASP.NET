# MedyxHMS modules

> Last updated: 2026-12-26. 37 modules, all switched on in a new database.

A module decides whether its menu entries and pages are available. A SuperAdmin switches modules for the hospital or for one person (**Module Management**). The licence must cover the module too: seven newer modules and bed management are covered by the module in the column *Licensed through*. A SuperAdmin is not limited by module switches. A switched-off module keeps its data.

## Clinical

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 1 | `ClinicalChart` | Electronic Health Record | One chart per patient: allergies, problems, history, vital signs, vaccinations, notes with signature, restrictions, consents; orders, results to review, clinical alerts; confidential charts with emergency access; connected apps for one patient | `/ClinicalChart`, `/ConnectedApps`, `/Orders`, `/Results`, `/DecisionSupport` | `Patient` | [open](../user-guides/module-patient-chart.md) |
| 2 | `Emergency` | Emergency Department | Arrival, triage, live board, treatment, observation, bed, disposition, waiting-time report | `/Emergency` | `IPD` | [open](../user-guides/module-emergency.md) |
| 3 | `Nursing` | Nursing | Assignments, tasks, care plans, fluid balance, handover, medicine rounds (eMAR) with wristband and label check | `/Nursing`, `/Emar` | `IPD` | [open](../user-guides/module-nursing.md) |
| 4 | `Appointment` | Appointments | Booking, calendar, conflicts, slips, status | `/Appointment` | itself | [open](../user-guides/module-appointments.md) |
| 5 | `OPD` | Outpatient Department | Visits, consultation, fees | `/OPD` | itself | [open](../user-guides/module-outpatients.md) |
| 6 | `IPD` | Inpatient Department | Admissions, transfers, discharge reports | `/IPD`, `/Discharge` | itself | [open](../user-guides/module-inpatients.md) |
| 7 | `BedManagement` | Bed Management | Wards, beds, reservations, cleaning, closing, transfers | `/BedManagement`, `/BedFlow` | `IPD` | [open](../user-guides/module-inpatients.md) |
| 8 | `Prescription` | Pharmacy & Prescription | Prescriptions, medicines, stock and expiry, dispensing, pharmacy bills | `/Prescription`, `/Pharmacy` | itself | [open](../user-guides/module-pharmacy.md) |
| 9 | `Lab` | Laboratory | Tests, orders, samples with accession number, results with signature, quality control, analysers (HL7, ASTM, files) | `/Lab`, `/LabQuality` | itself | [open](../user-guides/module-laboratory.md) |
| 10 | `Radiology` | Radiology | Tests, orders, reports, imaging worklist, authorisation, image archive over DICOMweb | `/Radiology`, `/Imaging` | itself | [open](../user-guides/module-radiology.md) |
| 11 | `BloodBank` | Blood Bank | Blood stock and issue | `/BloodBank` | itself | [open](../user-guides/module-blood-ambulance.md) |
| 12 | `OperationTheatre` | Operation Theatre | Schedule, conflicts, team, safety checklist, implants | `/OperationTheatre`, `/TheatreRecords` | itself | [open](../user-guides/module-operation-theatre.md) |
| 13 | `Specialty` | Specialist Services | Programmes such as oncology, maternity and mental health with the forms the hospital defines | `/Specialty` | `OPD` | [open](../user-guides/module-specialist-services.md) |
| 14 | `LiveConsultation` | Live Consultation | Video consultations: planning, consent, waiting room, video room, summary, follow-up | `/LiveConsultation` | itself | [open](../user-guides/module-telemedicine.md) |
| 15 | `Referral` | Referrals | Referrals and their status | `/Referral` | itself | [open](../user-guides/module-outpatients.md) |
| 16 | `Ambulance` | Ambulance Management | Vehicles and dispatches | `/Ambulance` | itself | [open](../user-guides/module-blood-ambulance.md) |

## Patients and records

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 17 | `Patient` | Patient Management | Registration, insurance, documents | `/Patient`, `/PatientRecords`, `/PatientLookup` | itself | [open](../user-guides/module-patients.md) |
| 18 | `BirthDeath` | Birth / Death Records | Registers with certificates | `/BirthDeath` | itself | [open](../user-guides/module-patients.md) |
| 19 | `Certificate` | Certificates & ID Cards | Certificates, patient and staff cards | `/Certificate` | itself | [open](../user-guides/module-reports.md) |
| 20 | `PatientPortal` | Patient Portal | Own appointments, bills, records, documents, settings | `/PatientPortal` | itself | [open](../user-guides/module-patient-portal.md) |

## Finance

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 21 | `Billing` | Billing | Bills, payments, receipts | `/Billing` | itself | [open](../user-guides/module-billing.md) |
| 22 | `TPA` | TPA Management | Insurers, claims with allowed steps, claim files, answers and settlement | `/Tpa`, `/Claims` | itself | [open](../user-guides/module-insurance.md) |
| 23 | `Procurement` | Procurement | Purchase requests, orders, receiving, transfers between hospitals | `/Procurement` | `Inventory` | [open](../user-guides/module-inventory-purchasing.md) |
| 24 | `Inventory` | Inventory Management | Items, stock movements, vendors, purchase bills, expiry | `/Inventory` | itself | [open](../user-guides/module-inventory-purchasing.md) |

## Staff

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 25 | `Attendance` | Attendance | Check-in, check-out, history | `/Attendance` | itself | [open](../user-guides/module-staff-roster.md) |
| 26 | `Leave` | Leave Management | Requests, approval, balances, types | `/Leave` | itself | [open](../user-guides/module-staff-roster.md) |
| 27 | `Payroll` | Payroll | Monthly salaries and payment status | `/Payroll` | itself | [open](../user-guides/module-payroll.md) |
| 28 | `Roster` | Staff Roster | Shifts, planning, own roster | `/Roster` | `Attendance` | [open](../user-guides/module-staff-roster.md) |

## Operations

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 29 | `FrontOffice` | Front Office | Visitors, complaints, post | `/FrontOffice` | itself | [open](../user-guides/module-reports.md) |
| 30 | `Messaging` | Internal Messaging | Messages between staff | `/Messaging` | itself | [open](../user-guides/module-reports.md) |
| 31 | `DownloadCenter` | Download Center | Files for staff | `/DownloadCenter` | itself | [open](../user-guides/module-reports.md) |
| 32 | `CMS` | CMS / Public Website | Website pages, notices, menu, booking requests, message templates | `/Cms` | itself | [open](../user-guides/module-administration.md) |
| 33 | `Chatbot` | Chatbot | Help assistant on the local server | `/Chatbot`, `/ChatbotAdmin` | itself | [open](../user-guides/module-assistant.md) |

## Management and system

| # | Key | Module | What it does | Addresses | Licensed through | Guide |
|---|---|---|---|---|---|---|
| 34 | `Dashboard` | Dashboard | Figures and shortcuts according to rights | `/Dashboard` | itself | [open](../user-guides/module-getting-started.md) |
| 35 | `Report` | Reports | 44 reports, own templates, schedule and archive | `/Report` | itself | [open](../user-guides/module-reports.md) |
| 36 | `Quality` | Quality and Safety | Incidents, corrective actions, documents, audits, training, infection control | `/QualityDocuments`, `/Quality`, `/InfectionControl` | `Dashboard` | [open](../user-guides/module-quality-safety.md) |
| 37 | `License` | License Management | Licence file, status, entitlements | `/License` | itself | [open](../user-guides/module-administration.md) |

Pages without a module (staff, user management, audit, hospitals, security) are limited by role only: see [Sidebar.md](Sidebar.md).

## Feature Toggles (appsettings.json)

Older switches. They decide which shortcuts the dashboard shows, whether the website and the mobile start-up interface report a part as available, and (`ChatbotEnabled`) the assistant. **They do not open or close pages**; use Module Management for that. Stored in the Settings table; defaults:

| Toggle Key | Default | Related Module |
|-----------|---------|----------------|
| `PatientPortal` | `true` | PatientPortal |
| `AppointmentSystem` | `true` | Appointment |
| `BillingModule` | `true` | Billing |
| `OPDModule` | `true` | OPD |
| `IPDModule` | `true` | IPD |
| `PharmacyModule` | `true` | Prescription |
| `LabModule` | `true` | Lab |
| `RadiologyModule` | `true` | Radiology |
| `HRModule` | `false` | Attendance, Leave |
| `PayrollModule` | `false` | Payroll |
| `InventoryModule` | `false` | Inventory |
| `ReportsModule` | `true` | Report |
| `PublicWebsite` | `false` | CMS |
| `MobileAPI` | `false` | App (Mobile API) |
| `CertificateModule` | `true` | Certificate |

---

## Module Access Model

```
SystemModule (global)
    ├── IsGloballyEnabled (bool) ← SuperAdmin toggles
    └── UserModuleAccess (per-user overrides)
            ├── UserId
            ├── IsEnabled (bool)
            └── Effective = IsGloballyEnabled AND (default true OR UserModuleAccess.IsEnabled)
```

**SuperAdmin** sees all modules regardless of settings.

**File locations:**
- Model: `Models/RBAC.cs` → `SystemModule`, `UserModuleAccess`
- Service: `Services/Interfaces/IServices.cs` → `IModuleService`
- Implementation: `Services/Implementations/ModuleService.cs`
- Controller: `Controllers/ModuleManagementController.cs`
