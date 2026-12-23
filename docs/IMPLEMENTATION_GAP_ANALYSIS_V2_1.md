# Gap analysis for version 2.1

Made on 24 December 2026 from the running program, its source code and its tests, not from the older documents. Branch `feature/v2.1-remaining-features`, started from `main` at commit `2a6d90d`.

## Baseline

| Check | Result |
|---|---|
| Working tree before the work | Clean |
| Build | 0 errors |
| Rule tests (xUnit) | 263 passed, 0 failed (154 + 106 + 3) |
| Browser suites on the unchanged build | clinical 55, assistant 107, portal 24, reports 10, attack 17, superadmin 13, pages 9: all passed. operations: 46 passed, 1 failed (a roster entry left by an earlier run). security: 70 passed, 2 failed (an appointment in the past cannot be moved, and the image file was missing in the folder the old build ran from). All three were faults of the test data, not of the program |
| Start on the test copy of the database | Starts, `/health` answers 200, database reached |
| Database | 159 tables. No Entity Framework migrations: missing tables are created at start by `ClinicalSchema`; existing tables are never altered by it |
| Documents named in the order that do not exist | "PRD 1.md". All others exist, some under `docs/reference` |

All tests run against a copy of the database with invented patients. Production was not touched.

## State of each requirement

Words used: **Verified** = works and is covered by a test that was run. **Partial** = part of the requirement is missing. **External** = needs a contract, account, device or service that is not here. **Clinical approval** = works, but its content must be approved by qualified staff before use.

| ID | Feature | State at the start | What is missing | Main source files | Stage |
|---|---|---|---|---|---|
| MD1 | Sign-in, dashboard | Verified | – | `AccountController`, `DashboardController` | – |
| MD2 | Patient registration | Verified | – | `PatientController` | – |
| MD3 | Appointments | Verified | – | `AppointmentController` | – |
| MD4–MD5 | Outpatients, inpatients | Verified | – | `OPDController`, `IPDController` | – |
| MD6 | Billing | Verified for the counter | Online checkout is damaged, see defects D1 and D2 | `BillingController`, `PaymentGatewayService` | 6 |
| MD7 | Pharmacy | Verified | Medicines have no link to a coded reference | `PrescriptionController` | 2 |
| MD8 | Laboratory | Verified | See MD38 | `LabController` | – |
| MD9 | Radiology | Verified | See MD39 | `RadiologyController` | – |
| MD10–MD18 | Blood bank, theatre, front office, attendance, payroll, certificates, referrals, reports | Verified | – | one controller each | – |
| MD19 | Patient portal | Partial | Online payment, video visits | `Controllers/PatientPortal` | 5, 6 |
| MD20 | Mobile start-up interface | Partial | Only the start-up call exists; there is no mobile app in this order | `Controllers/Api` | – |
| MD21 | Help assistant | Verified | Rating by the user, configurable model on a settings page, wider question bank, written evaluation | `Services/Assistant`, `Help` | 7 |
| MD22 | Website, templates | Verified | – | `SiteController` | – |
| MD23 | Licence | Verified | – | `LicenseService` | – |
| MD24 | Messages, mail, SMS | External | Accounts at a mail and SMS provider | `NotificationService` | – |
| MD25–MD28 | Audit, staff, module switches, several hospitals | Verified | – | – | – |
| MD29 | Patient chart | Partial | Allergies have no verification state and no change history | `ChartService` | 2 |
| MD30–MD31 | Orders, result review | Verified | – | `OrderService`, `ResultReviewService` | – |
| MD32 | Clinical alerts | Partial, clinical approval | Rule versions, approving authority, effective and review dates, rule tests, rollback, reference data import | `DecisionSupportService` | 2 |
| MD33 | Emergency | Clinical approval | Triage scale must be approved by the hospital | `EmergencyService` | – |
| MD34 | Nursing | Verified | – | `NursingService` | – |
| MD35 | Medication rounds | Verified | Test with nurses charting the same dose at the same moment | `MedicationAdministrationService` | 2 |
| MD36–MD37 | Beds, theatre records | Verified | – | – | – |
| MD38 | Laboratory analysers | Partial | Only a CSV upload. No message receiver, device list, code mapping, duplicate check, retry or error queue | `OperationsService` | 4 |
| MD39 | Image archive | Partial | Lookup without sign-in to the archive; no connection test | `OperationsService`, `ImagingController` | 4 |
| MD40 | Claims | Partial | Claim file, checks before sending, submission record, insurer's answer, matching of payments | `ClaimsController`, `OperationsService` | 6 |
| MD41–MD43 | Purchasing, roster, quality | Verified | – | – | – |
| MD44 | Specialist programmes | Clinical approval | Form content | `SpecialtyCatalog` | – |
| MD45 | Telemedicine | Partial | Everything for the patient: consent, waiting room, own link, state changes with rules and audit | `LiveConsultationController` | 5 |
| MD46–MD49 | Licence continuity, privacy, dashboard, portal security | Verified | Wording of the privacy texts needs the hospital's approval | – | – |
| new | FHIR interface | Not implemented | Whole interface | – | 3 |
| new | Files from public content networks | Partial | Bootstrap, jQuery, DataTables, Chart.js, Font Awesome, FullCalendar, validation and QR scripts come from two public networks | `Views/Shared` | 8 |

## Defects found while reading the code

| No. | Defect | Effect | Stage |
|---|---|---|---|
| D1 | The security header allows no script of a payment provider | Card pages of Stripe, Razorpay, Paystack, Flutterwave and Midtrans cannot load | 6 |
| D2 | The payment forms for PayU and JazzCash contain the patient's name and e-mail without encoding | A name with markup in it becomes part of the page | 6 |
| D3 | A telemedicine session accepts any text as its state, and changes leave no audit entry | Wrong states, no trace | 5 |
| D4 | The security header forbids leaving the site by form | Providers that are opened by a posted form (PayU, JazzCash) cannot be reached | 6 |

## Priorities, security and database

| Work | Priority | Security points | New tables | Tests planned |
|---|---|---|---|---|
| Medication safety | Critical | Two people for every activation; every change recorded | Rule versions, tests and events; reference sets, items and facts; medicine links; allergy verification and events | Rules, browser, parallel charting |
| FHIR | High | Own access keys, hospital boundary, confidential charts closed, audit, limits | Access clients | HTTP tests |
| Analysers and archive | High | Device key per analyser; results never released automatically | Devices, code mappings, messages | Rules, HTTP, simulated devices |
| Telemedicine | Medium | Own link per person, time window, consent | Visits and events | Rules, browser |
| Claims and portal payments | Medium | Server-side proof, amounts from the bill, no card data | Payment attempts, claim submissions | Rules, simulated provider |
| Assistant | High | Permission check before the search | Feedback | Question bank |
| Security, speed, accessibility | High | – | – | Attack suite, timing, axe-style checks |

All new tables are added next to the existing ones. No existing table, column or record is changed or removed.

## What cannot be finished here

| Item | Why |
|---|---|
| Medicine interaction content | Needs a licensed reference and approval by a pharmacist and a doctor. The program ships none and invents none |
| Real analysers and a real image archive | No devices here. Tested with simulated messages |
| Insurer connections | No insurer has supplied an interface description |
| Payments at a real provider | Needs the hospital's own merchant account; tested against a simulated provider |
| Safari | Not available on Windows; the WebKit engine of Playwright is the nearest test |
