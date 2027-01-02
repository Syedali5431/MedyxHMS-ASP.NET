# MedyxHMS gap analysis

**Date:** 2026-12-20 · Compared with the *functions* a large hospital system such as Epic is publicly known to offer. Nothing of Epic was copied: no screens, texts, data or code. Equality with Epic is not claimed.

**How it was made:** reading the code, opening every page as each role, and testing the work flows on a copy of the database. Evidence: [COMPLETE_TEST_REPORT.md](COMPLETE_TEST_REPORT.md).

**Status** is the state found *before* and the state *now*:

- **FULL** = fully implemented · **PART** = partially implemented · **NONE** = not implemented · **BROKEN** = implemented but broken · **IMPROVE** = requires improvement
- **Priority:** 1 patient safety or security, 2 daily work, 3 useful, 4 later

## 1. Clinical

| Feature | Existing implementation (before) | Before | Now | Still missing | Bugs found | Recommended next step | Prio | Depends on | Test needed |
|---|---|---|---|---|---|---|---|---|---|
| Patient registration | Form, search, insurance, documents | FULL | FULL | Automatic search for double records | "No known allergies" was shown although the chart had one (repaired) | Warn about similar names and birth dates | 2 | None | Double entry |
| Patient chart | Visits and results on separate pages | PART | FULL | Growth charts, family tree | Confidential charts could be reached through older pages (repaired) | Clinical review of the forms | 1 | Clinicians | `clinical.js`, `security.js` |
| Signed notes with versions | Free text, could be overwritten | NONE | FULL | Dictation | None | Own text templates | 2 | Chart | `clinical.js` |
| Allergies, problems, history, vaccinations | One text field | PART | FULL | Coding (ICD, SNOMED) | None | Licensed code lists | 1 | Licence of code lists | `clinical.js` |
| Vital signs with limits | None | NONE | FULL | Early warning score | None | Enter the hospital's approved limits | 1 | Clinicians | Unit tests |
| Orders | Separate forms per department | PART | FULL | Order sets | None | Sets approved by the hospital | 1 | Chart | `clinical.js` |
| Result review and escalation | None | NONE | FULL | Reading on a phone | None | Agree on waiting times | 1 | Laboratory, imaging | `operations.js` |
| Resuscitation decisions, care plans | None | NONE | FULL | Signed forms, exchange with ambulance | None | Approval of the words and the legal form | 1 | Medical director, law | `patient-safety.js` |
| Diets and kitchen list | None | NONE | FULL | Menus, ingredients | None | Approval by the dietitian | 2 | Dietitian, kitchen | `patient-safety.js` |
| Decision support | None | NONE | PART | Licensed interaction and dose data (own dose limits can be entered); check of outpatient prescriptions | Same medicine twice was not noticed (repaired) | Buy medicine data | 1 | Supplier, clinicians | Unit tests, `clinical.js` |
| Medicine rounds | None | NONE | FULL | Hand-held scanners tested on the ward | None | Trial with real scanners | 1 | Orders | `clinical.js` |
| Emergency | None | NONE | PART | Official triage scale, approved by the hospital | None | Enter and approve the scale | 1 | Clinicians | `clinical.js` |
| Nursing | Few pages | PART | FULL | Workload calculation | None | Trial on one ward | 1 | Admission | `clinical.js` |
| Outpatients | Visits and fees | FULL | FULL | Link from visit to signed note | None | Use chart notes in visits | 2 | Chart | `pages.js` |
| Admission and beds | Admission, wards, beds | BROKEN | FULL | Forecast of free beds | A bed could stay occupied or be given twice; reserved state was lost (repaired) | None | 1 | None | Unit tests, `operations.js` |
| Discharge report | Report as PDF | IMPROVE | FULL | Sending to the family doctor | Allergies of the chart were missing (repaired) | None | 1 | Chart | `security.js` |
| Theatre | Schedule | PART | FULL | Material per operation | None | Approve the checklists | 1 | Clinicians | `operations.js` |
| Specialist programmes (9) | None | NONE | PART | Scores, dose plans, curves | None | Review of each form by the department | 2 | Clinicians | `operations.js` |
| Infection control | None | NONE | FULL | Automatic finding from laboratory results | None | Rules of the hospital | 2 | Laboratory | `operations.js` |
| Telemedicine | Planning | PART | PART | Video inside the program | None | Choose a video service | 3 | Service | `pages.js` |

## 2. Departments

| Feature | Existing implementation (before) | Before | Now | Still missing | Bugs found | Recommended next step | Prio | Depends on | Test needed |
|---|---|---|---|---|---|---|---|---|---|
| Laboratory | Tests, samples, results, signature | FULL | FULL | Microbiology with resistance table | None | None | 2 | None | `operations.js` |
| Quality control, analysers | None | NONE | PART | Direct connection (HL7, ASTM) | None | Connection per device | 2 | Devices | `operations.js` |
| Imaging | Tests and reports | PART | PART | Image transfer (DICOM) | Images could be opened by anybody who knew the address (repaired) | Connect the image archive | 1 | PACS | `operations.js`, `security.js` |
| Pharmacy | Prescriptions, stock | FULL | FULL | Mixing and narcotics register | None | Rules of the country | 2 | Law | `pages.js` |
| Blood bank | Stock and issue | IMPROVE | IMPROVE | Cross-match, donor records, reactions | None | Own project with the blood bank | 1 | Clinicians | `pages.js` |
| Ambulance | Vehicles, trips | FULL | FULL | Position on a map | None | None | 4 | None | `pages.js` |

## 3. Administration and finance

| Feature | Existing implementation (before) | Before | Now | Still missing | Bugs found | Recommended next step | Prio | Depends on | Test needed |
|---|---|---|---|---|---|---|---|---|---|
| Appointments | Calendar, conflicts | FULL | FULL | Waiting list, reminders | Moved appointments could not be cancelled; past dates were accepted (repaired) | Reminder by SMS | 2 | SMS account | `portal.js` |
| Bills and payments | Bills, receipts | FULL | FULL | Price lists per insurer | Today's payments were missing in monthly totals (repaired) | None | 2 | None | `pages.js` |
| Online payment | 17 providers | BROKEN | PART | Trial with a real provider; payment in the portal | **Anybody could mark a bill as paid**; one payment could be booked twice (repaired) | Test one provider fully | 1 | Account | Unit tests, `security.js` |
| Insurance claims | Claims with status | PART | FULL | Electronic sending | Status could be set freely (repaired) | Format of the insurer | 3 | Insurer | `operations.js` |
| Stock | Items, vendors, movements | FULL | FULL | Barcode at issue | None | None | 3 | None | `pages.js` |
| Purchasing, transfers | None | NONE | FULL | Comparison of offers | None | None | 3 | Stock | `operations.js` |
| Staff, attendance, leave, payroll | Present | FULL | FULL | Tax rules, time clocks | None | Rules of the country | 3 | Law | `pages.js` |
| Roster | None | NONE | FULL | Automatic planning | None | None | 2 | Staff | `operations.js` |
| Reports | 44 reports, schedule | BROKEN | FULL | Data warehouse | Scheduled reports were never produced; quarterly schedules failed from October on; a report could delete other files (repaired) | None | 2 | None | `reports.js` |
| Quality | Incidents, audits, documents | FULL | FULL | Complaints linked to incidents | None | None | 2 | None | `pages.js` |
| Several hospitals | Present | FULL | FULL | None | None | None | 2 | None | Unit tests |

## 4. Patients, public and assistant

| Feature | Existing implementation (before) | Before | Now | Still missing | Bugs found | Recommended next step | Prio | Depends on | Test needed |
|---|---|---|---|---|---|---|---|---|---|
| Patient portal | Appointments, records, bills | IMPROVE | FULL | Messages to the doctor, payment, access for parents | Short addresses gave "not found"; notes were overwritten (repaired) | Messages | 2 | None | `portal.js` |
| Website | Pages, booking request | FULL | FULL | None | None | None | 4 | None | `pages.js` |
| Help assistant | Outside service, fixed answers | BROKEN | FULL | Voice, more languages tested | Canned or wrong answers; history open without sign-in (repaired) | Add topics from real questions | 2 | Local model (optional) | `assistant.js` |
| Mobile app | Start-up data | PART | PART | Interface for patient data, the app itself | None | Decide whether an app is needed | 4 | Security concept | Unit tests |

## 5. Technology and safety

| Feature | Existing implementation (before) | Before | Now | Still missing | Bugs found | Recommended next step | Prio | Depends on | Test needed |
|---|---|---|---|---|---|---|---|---|---|
| Rights | Roles, finer rights, modules | IMPROVE | FULL | Review of rights every year | Money shown to people without the right (repaired) | None | 1 | None | `security.js` |
| Two-step sign-in, lockout | Present | FULL | FULL | Single sign-on | None | Connect the directory of the hospital | 3 | Directory | `security.js` |
| Audit | Present | IMPROVE | FULL | Proof against changes by database administrators | Module switches were not recorded (repaired) | Copy to another system | 2 | None | `security.js` |
| Licence | Signed file | BROKEN | FULL | None | Expiry closed patient care; reminders were never sent (repaired) | None | 1 | None | `licence-expired.js` |
| Data exchange (HL7 FHIR) | None | NONE | NONE | All | None | First step: read-only patient summary | 3 | Partner | None yet |
| Backup | By button | PART | PART | Plan and practised restore | None | Plan in SQL Server | 1 | Operations | Restore practice |
| Speed under load | Not known | IMPROVE | IMPROVE | Measurement | Dashboard loaded every record (repaired) | Load test with years of data | 2 | Test system | Load test |
| Automatic tests | Tests for some parts, build check broken | BROKEN | FULL | Other browsers | Build check named a project that did not exist (repaired) | None | 2 | None | CI |
| Accessibility | Bootstrap defaults | IMPROVE | IMPROVE | Check with screen readers | None | WCAG 2.2 check | 3 | None | Expert check |

## 6. What cannot be closed by programming alone

1. Clinical approval of scales, rules, forms and procedures.
2. Licensed medicine and code lists.
3. Contracts and test accounts: payment, SMS, video, insurers.
4. Devices: analysers, scanners, image archive.
5. Outside security test, load test on the hospital's own server, and where required by law a certification.
