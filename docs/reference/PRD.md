# MedyxHMS: product requirements

**Version:** 2.2 with repairs · **Date:** 2027-01-01 · **Platform:** ASP.NET Core 8 MVC, SQL Server

This document says what MedyxHMS must do and what it does today. A requirement counts as implemented only when it works in the running program and was tested ([COMPLETE_TEST_REPORT.md](../COMPLETE_TEST_REPORT.md)). The codes MD1 to MD27 are those of version 1, MD28 to MD49 came with 2.0, MD50 to MD61 with 2.1, MD62 to MD68 with 2.2, MD69 to MD86 after it. Code, tables, tests and guide of each requirement: [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md).0; MD28 onwards are new.

## 1. Product overview

MedyxHMS is a hospital management system for one hospital or a group. Staff use one web application for patient care, departments, finance, staff and quality. Patients have their own portal. The hospital has a public website. A help assistant explains how to use the program. It replaced an older PHP application.

| Part | Address | For |
|---|---|---|
| Staff application | `/` | All staff |
| Patient portal | `/PatientPortal` | Patients |
| Public website | `/Site` | Everybody |
| Mobile app (Android) | `/api/mobile/v1` | Patients and staff (off by default) |
| Mobile start-up data | `/api/v1/app`, `/api/v2/app/config` | Older start-up address: public names, colours and languages only; needs an `Authorization` header; setting `MobileAPI`. The app of today does not use it |

## 2. Business objectives

1. One record per patient, used by every department.
2. Nothing gets lost: every order, result, critical value, bed and claim has an owner and a status.
3. Safer care: recorded allergies, duplicate medicines and the hospital's own approved rules raise an alert before an action.
4. Each person sees only what the role needs, and important actions can be traced.
5. The hospital keeps its data. No patient data goes to an outside AI service.
6. Care continues when a contract or a service fails: an expired licence never closes the pages needed for patients.

## 3. Target users

| Group | Roles | Main work |
|---|---|---|
| System owner | SuperAdmin | Licence, modules, all hospitals, security |
| Administration | Admin | Users, settings, staff, reports |
| Clinical staff | Doctor, Nurse | Charts, orders, wards, emergency, theatre |
| Diagnostics | LabTechnician, Pathologist, Radiologist | Samples, results, sign-off, imaging |
| Pharmacy | Pharmacist | Medicines, stock, dispensing |
| Finance | Accountant | Bills, payments, claims |
| Front desk | Receptionist | Registration, appointments, visitors |
| Other staff | Staff | Depends on the rights given |
| Patients | Patient | Own data in the portal |
| Visitors | none | Website, appointment request |

## 4. System architecture

One web application in layers:

```
Browser ── HTTPS ── ASP.NET Core 8 MVC
                      Middleware: security headers, request limits, protected files, sign-in,
                                  hospital of the person, two-step rule, licence, module switches
                      Controllers (89) ── Services ── EF Core ── SQL Server
                      Background jobs: audit clean-up, licence reminder, assistant clean-up, scheduled reports,
                                       scheduled backups
                      Listener for laboratory analysers (HL7, ASTM), off until a device is set up
                      Local only: Ollama (language model, optional)
                      Optional outside services: mail, SMS, payment provider, video service, image archive, identity provider
```

- Controllers handle pages, services hold the rules. Clinical rules are in `Services/Clinical`, the assistant in `Services/Assistant`.
- Background jobs are hosted services inside the application. There is no separate scheduler.
- Designed for one application server. Two servers would need a shared session store, shared `App_Data` and a lock for background jobs and online payments.

## 5. Technology stack

| Area | Used |
|---|---|
| Framework | .NET 8, ASP.NET Core MVC, Razor |
| Data | Entity Framework Core 8, SQL Server 2017 or later (Express is enough for small sites) |
| Sign-in | ASP.NET Core Identity, authenticator app codes (TOTP) |
| Screens | Bootstrap 5, jQuery, Chart.js, Font Awesome, all served by the program itself |
| PDF / Excel | QuestPDF, ClosedXML |
| Mobile app | .NET MAUI (Android built; iOS prepared, not built) |
| Single sign-on | OpenID Connect of ASP.NET Core |
| Log | Serilog, files per day |
| Language model | Ollama with `qwen2.5:7b` on the hospital's server, optional |
| Tests | xUnit, Playwright with Chrome and Edge, axe-core |
| Build check | GitHub Actions (`.github/workflows/dotnet-ci.yml`) |

Corrected from version 1.0: Quartz.NET and the OpenAI service are not used.

## 6. Database architecture

- 245 tables. `scripts/New-Database.sql` creates all of them for a new installation. In an older database the program creates the missing clinical and integration tables at its start (`Services/Clinical/ClinicalSchema.cs`); both lead to the same structure. The program only adds missing tables and never changes or deletes data.
- There are no EF Core migrations; version 1.0 said so wrongly.
- Records that belong to a hospital carry its number. A filter in `ApplicationDbContext` limits every query to the hospital of the person. Patients are shared by the group.
- Signed notes and clinical forms are not overwritten; a change makes a new version. Order, claim, bed and sample histories are separate tables.
- Files: patient documents and generated reports in `App_Data`, outside the web folder; pictures and download files in `wwwroot/uploads`, protected by `ProtectedFilesMiddleware` where they are not public.

## 7. Authentication

| Requirement | State |
|---|---|
| Sign in with e-mail, user name or employee number (MD1) | Implemented |
| Password of 12 or more characters with capital, small letter and digit, not in common use and not containing the name. Passwords do not expire | Implemented |
| Account locked for 5 minutes after 5 wrong passwords, and for 15 minutes after 5 wrong two-step codes | Implemented |
| Two-step sign-in with authenticator app and 8 recovery codes; can be required for administrators or for all staff | Implemented |
| Passwords printed in the program's documents refused from outside the hospital network and changed at the first sign-in inside it | Implemented |
| Test accounts excused from two-step sign-in only inside the hospital network | Implemented |
| Account for people who try out the program: role Admin, never SuperAdmin, random password kept outside the repository, two-step sign-in required (`scripts/New-DemoAdmin.ps1`) | Implemented |
| A session ends within a minute after the account is switched off, its password reset or its roles changed | Implemented |
| Privacy policy, patient requests with deadline, copy of the own record, data-breach register | Implemented; text and contact must be approved by the hospital |
| Change of the initial default password is forced | Implemented |
| Sign-out after inactivity (30 minutes by default, can be changed), also while a page is open that nobody uses | Implemented |
| A password set by an administrator in the staff list works for one sign-in; the person then chooses an own one | Implemented |
| New staff and portal accounts need approval | Implemented |
| Reset link by e-mail in the patient portal | Implemented, needs a mail server |
| Single sign-on with OpenID Connect (MD63) | Implemented, tested with a simulated provider. SAML and direct Active Directory are not included; both can be connected through a provider such as AD FS or Keycloak |
| Mobile app: 15-minute access, key renewed at each use, list of devices, sign-out of one device (MD62) | Implemented |

## 8. Authorization

Access needs all of these: the role allows the page, finer rights allow the action (for example viewing bills), the module is switched on for the hospital and person, the licence covers it, and the record belongs to a hospital of the person. The menu and the assistant use the same rules as the pages (`INavAccessService`).

- **Confidential chart:** only the named people open it. Other clinical staff can open it in an emergency with a reason; this is logged and reviewed.
- **Only a doctor** authorises orders and answers results. A nurse's order waits for a doctor.
- **Only a pathologist** signs laboratory results.
- **Patients** see only their own records.

## 9. User roles

SuperAdmin, Admin, Doctor, Nurse, Staff, Accountant, Receptionist, Pharmacist, LabTechnician, Pathologist, Radiologist, Patient. What each sees: [Sidebar.md](Sidebar.md). What each does: [user guides](../user-guides/INDEX.md). One person can have several roles and several hospitals.

## 10. Complete module inventory

37 modules: [Modules.md](Modules.md). All 310 pages: [COMPLETE-PAGE-DIRECTORY.md](../COMPLETE-PAGE-DIRECTORY.md). All functions: [Function_List.md](Function_List.md).

## 11. Functional requirements

State: **I** implemented, **P** partly (see section 29), **E** implemented, but needs an account, contract or device of the hospital to be used, **C** implemented, but its content needs approval by qualified clinical staff, **–** not implemented.

| Code | Requirement | State |
|---|---|---|
| MD1 | Sign-in, dashboard with figures and shortcuts according to rights | I |
| MD2 | Patient registration with unique number, insurance, documents, search, export | I |
| MD3 | Appointments: booking, calendar, conflicts, status, slips, website requests with approval | I |
| MD4 | Outpatient visits: symptoms, diagnosis, treatment, fee, bill | I |
| MD5 | Admissions, transfers, daily charges, discharge report | I |
| MD6 | Bills, payments, receipts, balances, lists as CSV and PDF | I |
| MD7 | Prescriptions, medicines, stock per hospital, expiry, dispensing | I |
| MD8 | Laboratory: tests, orders, samples, results, signature, report | I |
| MD9 | Radiology: tests, orders, report, images | I |
| MD10 | Blood stock and issue | I |
| MD11 | Theatre schedule with conflict check | I |
| MD12 | Visitors, complaints, post, births and deaths, ambulance | I |
| MD13–MD15 | Attendance, leave, payroll | I |
| MD16 | Certificates and identity cards | I |
| MD17 | Referrals | I |
| MD18 | Reports, own templates, schedule, archive | I |
| MD19 | Patient portal: appointments, records, bills, prescriptions, settings | I |
| MD20 | Mobile start-up interface | I, replaced by MD62 |
| MD21 | Help assistant | I |
| MD22 | Website and its content, message templates, delivery log | I |
| MD23 | Licence: signed file, status, entitlements, reminder | I |
| MD24 | Messages in the program, mail and SMS | I; outside delivery needs credentials |
| MD25 | Audit log and user actions | I |
| MD26 | Staff, accounts, approvals | I |
| MD27 | Module switches for hospital and person | I |
| MD28 | Several hospitals in one installation | I |
| MD29 | Patient chart: allergies, problems, history, vital signs, vaccinations, signed notes with versions, consents, restrictions | I |
| MD30 | Orders for laboratory, imaging, medicine, nursing, with history | I |
| MD31 | Result review: each result answered by a doctor, critical ones escalated | I |
| MD32 | Clinical alerts: allergy, duplicate medicine, the hospital's own rules, vital sign limits | I; rule content C |
| MD33 | Emergency: arrival, triage, live board, observation, bed, disposition, waiting times | I; triage scale C |
| MD34 | Nursing: assignments, tasks, care plans, fluid balance, handover | I |
| MD35 | Medicine rounds with wristband and label check, reasons for doses not given | I |
| MD36 | Bed plan: reservation, cleaning, closing, isolation, history | I |
| MD37 | Theatre team, safety checklist, procedure with implants, anaesthesia and recovery records | I |
| MD38 | Laboratory quality control and import of analyser files | I |
| MD39 | Imaging worklist, authorisation, link to the image archive | I |
| MD40 | Claims: allowed steps, amounts, history, rejection and new submission | I |
| MD41 | Purchase requests, orders, receiving, transfers between hospitals | I |
| MD42 | Shift roster, own shifts, overlap check | I |
| MD43 | Incidents, corrective actions, controlled documents, audits, training, infection control | I |
| MD44 | Specialist programmes: oncology, maternity, mental health, chronic disease, cardiology, dialysis, rehabilitation, physiotherapy, specialist outpatients | I; content C |
| MD45 | Telemedicine: planning, consent, waiting room, video room, summary | I; calls over the internet E |
| MD46 | Patient care continues after licence expiry | I |
| MD47 | Privacy: policy page, patient requests with deadline, copy of one's own information, choice of messages, data-breach register | I; texts need approval by the hospital |
| MD48 | Staff dashboard with export and changes to several people at once; appointments of a departing doctor handed over | I |
| MD49 | Account security in the portal: two-step sign-in, recent sign-ins, sign-out of other devices | I |
| MD50 | Medicine reference: import of a licensed edition, check by a second person, links to the medicines of the hospital, interaction and class alerts from it | I; content C and E |
| MD51 | Alert rules with versions, tests, approving authority, effective and review dates, and a way back | I |
| MD52 | Allergies with verification and history | I |
| MD53 | FHIR R4 interface for other programs: reading only, own access per program, hospital boundary, confidential charts closed. Australian identifiers (IHI, Medicare, DVA, HPI-I, HPI-O), Indigenous status, sex at birth, gender identity and pronouns, sent with a separate right only | I; not checked with a real partner |
| MD54 | Analysers over HL7 v2 and ASTM: codes, units, duplicates, repeats, messages that need attention. Results are never released by themselves | I; E |
| MD55 | Image archive over DICOMweb: lookup, series, preview, connection test, viewer | I; E |
| MD56 | Online payments at the desk and in the portal: proof by the provider, booked once, refunds on record, comparison with the statement | I; E |
| MD57 | Claim files per insurer with checks, sending record, answers, settlement on the bill | I; E |
| MD58 | Assistant: finds the topic also for loose wording with the local model, explains the page, takes ratings | I |
| MD59 | A form can change only the fields it shows | I |
| MD60 | Long lists come in pages from the database; forms find a patient by name, number or phone | I |
| MD61 | Labels, readable colours in all 22 themes, use by keyboard | I; no test by people with a screen reader |
| MD62 | Mobile interface and Android app for patients and staff | I; iOS not built, not tried on a real phone |
| MD63 | Single sign-on for staff with OpenID Connect; an administrator approves new accounts, and roles never come from the provider | I; E |
| MD64 | Backups on a schedule: database and files, checked, kept for a set time, notice after a failure, restore test | I |
| MD65 | Triage scale with versions, source, approval by a second doctor and way back | I; content C |
| MD66 | Patients see laboratory and imaging results only after signature | I |
| MD67 | Interface in Spanish, French and Arabic; clinical words only after approval by a doctor | P: main pages; translations not reviewed (C) |
| MD68 | Staff see their own leave, attendance and salary only; reports with salaries, sign-ins, diagnoses or results only for the roles that need them | I |
| MD69 | A doctor or nurse allows another app to read one patient for an hour (SMART App Launch); read only, no confidential charts | I; not checked with a real app |
| MD70 | Blood bank safety: numbered bags with expiry date, blood group tested by two people, cross-match, no issue of an unsuitable bag, emergency release by a doctor, check at the bedside by two people, reactions | I; rules C |
| MD71 | One patient, one record: warning about a similar patient at registration, list of possible double records, merge by an administrator with preview, reason and audit entry, search by the old number, taking a merge back | I |
| MD72 | Medicine comparison: list of the medicines at home with source, decision for each medicine at admission, after a move and at discharge (continue, change, pause, stop), list of new, changed and stopped medicines in the discharge report, end of the hospital orders at discharge, reminder when an admission has no comparison | I; matching of names C |
| MD73 | Early warning score: scales of the hospital as versions with the approval of a second doctor (none after the installation), score of each set of observations with its points, missing values and course, alert with a time for the answer, reminders up to the managers, task to repeat the observations, list of all patients by urgency, another scale or none for one patient | I; the scale C |
| MD74 | Register of controlled medicines: the hospital marks which medicines are controlled (none after the installation); one register for each medicine and place with a running balance; every entry signed by a second person with their own password; delivery, movement between places, dose from the medication chart or without one, giving out to a patient with the bill, discarding, correction by a new entry; counts per shift, day or week without showing the expected number; differences are reported and settled by somebody who did not count | I; the use C |
| MD75 | Order sets: laboratory tests, examinations, medicines and procedures that belong together, written by one doctor and approved by another who did not write on them; clinical source and review date; versions; every line can be left out or changed for the patient; the checks of a single order run for every line and between the medicines of the set, and nothing is ordered until all lines are clear; orders of a nurse are authorised together by a doctor; what was changed or left out is kept (no set after the installation) | I; the content C |
| MD76 | Microbiology and resistance: cultures with material, growth, organisms and a table of antibiotics (sensitive, intermediate, resistant); preliminary, final and corrected reports, each kept as it was given out; signature of the pathologist over the report; a critical note when a current or new medicine is linked to an antibiotic that the last culture reported as resistant; alert rules approved by a second person that ask infection control for a decision; overview of resistance for a period with the first organism of each patient (no list, standard or rule after the installation) | I; the content C |
| MD77 | Waiting list and reminders by SMS: patients who wait for a doctor or a department, with urgency, latest day and availability; order by urgency, passed day and wait; free times offered to the next patient and kept until the answer is due; a reason when somebody else gets the offer; answers at the desk or in the portal; one SMS on the day before an appointment and one with an offer, only to patients whose agreement is recorded, without doctor or reason | I; sending needs an SMS provider |
| MD78 | Messages and access for parents and carers in the patient portal: questions by subject with the notice that messages are not for emergencies; answers, notes for the staff, passing on and finishing; a report when an answer is overdue; access to the portal of another person given and ended by the hospital with basis, checked papers, chosen parts and last day; end at the age limit; pause while the chart is confidential; a trace of every page opened | I; the age limit needs the approval of the hospital |
| MD79 | Growth charts: weight, length or height, head circumference and body mass index with percentiles and z from published LMS tables; the CDC tables of 2000 come with the program, others can be loaded with source and right to use; approval by a second doctor; corrected age for children born before 37 weeks; values of the vital signs in the same picture | I; reference and ages need the approval of the medical board |
| MD80 | Free beds ahead: expected day of discharge with history and what it waits for, planned admissions, free beds per ward for 7, 14 or 28 days, counted from entries only | I |
| MD81 | Ledger per hospital: accounts, balanced postings from bills, payments, pharmacy, purchases and salaries with only the difference when something changes, postings by hand with reversal, closed days, statement, balance sheet, comparison with the bills, Excel | I; the accountant decides about accounts and method |
| MD82 | Drafts of notes: a language model on the hospital's own computer prepares lines for a progress note or the course in hospital from the record without names; rules compare every line with the entry it names and leave out foreign numbers, medicines and claims; the doctor marks lines, changes the text and saves it; what is missing from the draft is listed; use is recorded | I; switched off until the hospital approves it |
| MD83 | Charges for tests: an ordered laboratory test or imaging examination goes on a bill of the patient by itself, once, at the price of that day; off again when cancelled; tests without a price and tests cancelled after payment wait for a decision of the office; the refund is recorded; can be switched off | I; the hospital checks its price lists |
| MD84 | Resuscitation and care plans: decision for or against resuscitation with the goal of treatment, limits, reason, discussion and day of review; advance care directives and the person who decides; shown at the top of every page of the patient to those who may read charts; nothing ends by itself, late reviews and decisions of earlier stays are marked | I; the words and the legal form need the approval of the hospital |
| MD85 | Dose limits by age, weight and kidney value, entered by a pharmacist or doctor and approved by another; orders, order sets, as-needed doses and prescriptions of outpatients are compared, doses of the same substance are added; a dose that cannot be read is reported as not checked; no limits are supplied | I; each limit needs the approval of the hospital. Prescriptions of outpatients also get the allergy, double medicine and interaction checks of an order; only a doctor continues in spite of an alert. Orders are compared with the current prescriptions too |
| MD86 | Diets: food and drink, nil by mouth, special diets, textures, thickness of drinks and fluid limit, planned changes, food allergies that must be confirmed, list for the kitchen without diagnoses | I; needs the approval of the dietitian |

## 12. Nonfunctional requirements

| Area | Requirement | State |
|---|---|---|
| Availability | Health address `/health`; care pages stay open when the licence or the model fails | Checked |
| Speed | Pages in under 2 seconds on a hospital network | Measured with 40,000 patients: no page above one second on one computer |
| Growth | Several hospitals in one database | Implemented. 100 simulated people at once were tried on one computer |
| Traceability | Who did what and when, for every saving action | Implemented |
| Language | English; Spanish, French and Arabic for the portal and main pages, off until reviewed; assistant in other languages with the model | Partly |
| Devices | Current Chrome, Edge, Firefox, Safari; phone layout; Android 8 or later for the app | Tested with Chrome, Edge and Firefox, and an emulated Android phone |
| Maintenance | Rules in services, automatic tests, generated reference lists | Implemented |

## 13. Clinical workflows

1. **Emergency:** arrival → triage with the approved scale → treatment and observation → orders → result → bed and admission, or discharge.
2. **Ward:** admission → nurse assigned → orders → medicine rounds, vital signs, fluids, tasks → handover → discharge report.
3. **Order to result:** doctor orders → sample with number → result → pathologist signs → doctor answers; the patient sees it after the signature. An unanswered critical result goes to more people.
4. **Medicine:** order with allergy and duplicate check → authorisation → dose due → wristband and label → given, or not given with reason.
5. **Operation:** booking without conflicts → team → safety checks → operation → recovery.
6. **Specialist programme:** case opened → forms → review date → closed with summary.

The program informs; the clinician decides. It contains no medical rules, doses or interaction data of its own.

## 14. Administrative workflows

Account request → approval → role, hospital and modules. Leave request → approval → balance. Roster → overlap check → own shifts. Shortage → purchase request → approval → order → receipt → stock. Incident → investigation → corrective action → check. Website request → approval → appointment → confirmation.

## 15. Financial workflows

1. Service → bill → payment (cash, card, cheque, online, insurance) → receipt → daily report.
2. Admission → charges during the stay → final bill at discharge.
3. Claim → checked → claim file → sent by the hospital → answer read → question or decision → settlement, or rejection and a corrected new submission.
4. Online payment: the bill is marked as paid only when the provider's proof was checked, and each transaction counts once. Paytm, Instamojo, Walkingm and EasyPaisa must be recorded by hand.
5. Payroll per month → payment marked. A printed payslip is not available.

## 16. AI chatbot architecture

The assistant explains the program. It cannot read or change patient records and gives no medical advice. Order of work: switches and limits → safety → is this person allowed on that page → help text → optional wording or translation by the local model, which is thrown away if it changes names or numbers → answer with source. Details: [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md).

## 17. AI model configuration

`appsettings.json`, section `Assistant`: `Enabled`, `BaseUrl`, `Model`, `TimeoutSeconds`. Default is `qwen2.5:7b` through Ollama on the same server. Roles, hourly limit, languages, consent and storage time are set on **Chatbot > Settings**. Without a model the help texts are shown as written.

## 18. RAG knowledge architecture

- **Sources:** help topics written by people (`Help/topics`, 185 topics) and a description of every page recorded from the running program (`Help/pages.json`, 309 pages). No patient data.
- **Finding:** word matching with synonyms and the current page. When the words are not clear, the local model chooses one title from the topics **this person may read**; anything else it says is ignored. No vector database is needed for this amount of text.
- **Access:** the rights are checked before the search and before the answer.
- **Improving:** ratings and questions without an answer are listed under **Analytics**; add or correct a topic. The model is not trained.

## 19. Security

| Requirement | How |
|---|---|
| Server-side rights on every page | Role, right, module, licence, hospital |
| Forms protected against forged requests | Checked for every form post |
| Headers, request limits (100 a minute per person or address; small counters 600) | `SecurityHeadersMiddleware` |
| Files with patient data not public | `App_Data`, `ProtectedFilesMiddleware` |
| Queries with parameters | EF Core |
| Uploads: type, size and content checked | Document and file services |
| Payment confirmations checked with the provider's secret | `PaymentGatewayService` |
| No secrets in the source | Settings by environment variable or on the settings pages |
| Audit log, kept for a set number of days; opening a patient record and every saving action are logged | `AuditService`, `RecordViewAudit`, `SaveAudit`, daily clean-up |
| A form changes only the fields it shows | `PostedRecordRules` |
| Scripts run only with a one-time mark; no code from other servers | `SecurityHeadersMiddleware`, `ScriptNonceTagHelper` |
| Money: a payment is never more than is owed, and two at the same moment are both counted correctly | `BillingService` |
| Text written by administrators (website, notices) cleaned of scripts | `SafeHtml` (HtmlSanitizer) |
| Passwords of outside services and two-step keys stored encrypted | `SecretProtector`, keys in `App_Data/keys` |
| Real address of a visitor behind a proxy or tunnel used for limits and the log | Forwarded headers |
| Error pages show no program details | `ExceptionText.ForUser` |
| Packages with known weaknesses fail the build | CI step |
| Attack tests (forged requests, scripts in fields, other people's records, guessing) | `tests/browser/attack.js`, `security.js` |

Remaining points: section 30.

## 20. Privacy

- Least access per role; confidential charts; emergency access is logged and reviewed.
- The assistant removes personal data before storing a question. Consent is asked once and can be withdrawn. Old conversations are deleted every day.
- Mails about reports contain no figures. Message texts are kept in the delivery log; password links are removed from it.
- Privacy policy page for patients and visitors, with the contact the hospital enters.
- Patients choose which messages they get, see recent sign-ins, sign out other devices and download a copy of their information in the portal. Requests for access, correction or complaints are listed for staff with a 30-day deadline.
- Data-breach register with the deadline for the assessment and a record of whom was told.
- Written for the Australian Privacy Principles and the notifiable data breaches scheme. The hospital must still approve the texts and its own procedures: [SECURITY-AND-PRIVACY-AUSTRALIA.md](../SECURITY-AND-PRIVACY-AUSTRALIA.md).
- The hospital decides how long records are kept. The program deletes no clinical records by itself.

## 21. Integration

| Link | State |
|---|---|
| Mail (SMTP), SMS (Twilio, Africa's Talking) | Ready, needs credentials. Not tested with real accounts |
| Payment providers (17) | Ready for 13, by hand for 4. Tested with a simulated provider ([PATIENT_PORTAL_PAYMENTS.md](../finance/PATIENT_PORTAL_PAYMENTS.md)) |
| Analysers | HL7 v2 and ASTM over the network, and CSV files. Tested with simulated devices ([LAB_ANALYSER_INTEGRATION.md](../integrations/LAB_ANALYSER_INTEGRATION.md)) |
| Image archive (PACS) | DICOMweb: lookup, series, preview; the viewer of the hospital opens the images. Tested with a simulated archive ([DICOM_PACS_INTEGRATION.md](../integrations/DICOM_PACS_INTEGRATION.md)) |
| Video | Own video room for two sides, or the link of another service ([TELEMEDICINE_GUIDE.md](../telemedicine/TELEMEDICINE_GUIDE.md)) |
| Insurers | Claim files and answers as CSV or XML; no direct line ([INSURANCE_INTEGRATION.md](../finance/INSURANCE_INTEGRATION.md)) |
| HL7 FHIR | R4, reading only ([FHIR_API_GUIDE.md](../integrations/FHIR_API_GUIDE.md)); apps of doctors and nurses with SMART App Launch ([SMART_APP_SIGN_IN.md](../integrations/SMART_APP_SIGN_IN.md)) |
| Receipt printers | Browser, network printer port 9100, shared Windows printers |

## 22. Reporting

44 built-in reports (finance, clinical, pharmacy, diagnostics, staff, registers, management), each with filter, PDF and Excel. Own templates with the report editor. Administrators decide which roles see a report. Five management reports can run every day, week, month, quarter or year; the file stays in the archive and only its owner and SuperAdmins open it.

## 23. Testing

xUnit tests for the rules, and browser tests that work as each role against a copy of the database. The list of all 877 addresses is read from the program: every page and saving action is asked for by eleven roles and a visitor, and a crawler opens every page a role can reach, presses its buttons and sends its forms. Numbers and gaps: [REGRESSION_TEST_REPORT.md](../testing/REGRESSION_TEST_REPORT.md), [PAGE_TEST_MATRIX.md](../testing/PAGE_TEST_MATRIX.md), [MODULE_TEST_MATRIX.md](../testing/MODULE_TEST_MATRIX.md), [ROLE_PERMISSION_TESTS.md](../testing/ROLE_PERMISSION_TESTS.md), [COMPLETE_TEST_REPORT.md](../COMPLETE_TEST_REPORT.md). Further suites send wrong values to every address, use records of other hospitals and check what a deletion removes. The complete quality check of 27 December 2026 with its open points: [FINAL_QA_CERTIFICATION_REPORT.md](../FINAL_QA_CERTIFICATION_REPORT.md).

## 24. Deployment

Windows Server with IIS, or any system with .NET 8; SQL Server. Publish with `dotnet publish -c Release`, set connection and secrets by environment variables, use HTTPS. Steps, upgrade and way back: [DEPLOYMENT-RUNBOOK.md](DEPLOYMENT-RUNBOOK.md). A demo with its own database is started by `scripts/Start-Demo.ps1` ([script of the demo](../demo/DEMO_SCRIPT.html)).

## 25. Backup and recovery

**Security & Backups** makes checked copies of the database and the uploaded files, on demand or on a schedule. Old ones are deleted after a set time, three always stay, and a failed or missing backup is reported. `scripts/Test-Restore.ps1` proves that a backup can be restored. A copy on another machine and a practised recovery are the task of the hospital: [BACKUP_AND_RECOVERY.md](../operations/BACKUP_AND_RECOVERY.md), [DISASTER_RECOVERY_PLAN.md](../operations/DISASTER_RECOVERY_PLAN.md). Keep `App_Data/keys` apart from the database copies: together they open the encrypted secrets.

## 26. Performance

The database pages the long lists, and nine indexes serve them (`ListIndexes`). With 40,000 patients no page took longer than one second on one computer; before the change some took 14 seconds. Many people over a real network and years of data were **not** measured. Details: [PERFORMANCE_TEST_REPORT.md](../performance/PERFORMANCE_TEST_REPORT.md).

## 27. Accessibility

Labels on fields, link to the content, use by keyboard, readable colours in all 22 themes, layout for phones. axe-core finds no fault of WCAG 2.2 levels A and AA on the pages of any role. Such a program finds only a part of all faults: a check by people with a screen reader has **not** been done. Details: [ACCESSIBILITY_REPORT.md](../accessibility/ACCESSIBILITY_REPORT.md).

## 28. Implemented features

Everything marked **I** in section 11, with guides and pictures in [user-guides](../user-guides/INDEX.md). New since 2.2: MD69 to MD86 ([progress](../IMPLEMENTATION_PROGRESS.md)), the last of them resuscitation decisions, dose limits and diets. New in 2.2: MD62 to MD68; the assistant (MD58) was improved and faults in billing and payroll repaired: [FINAL_IMPLEMENTATION_REPORT_V2_2.md](../FINAL_IMPLEMENTATION_REPORT_V2_2.md). New in 2.1: MD50 to MD61: [report](../FINAL_IMPLEMENTATION_REPORT_V2_1.md).

## 29. Partially implemented

| Feature | Works | Missing |
|---|---|---|
| Interaction alerts | Import, approval and use of a reference; own rules with versions | Licensed medicine data and its clinical approval |
| Triage | Own scale with versions and approval | The official scale must be entered and approved by the hospital |
| Analysers, image archive, payment providers, insurers | Tested with simulated partners | A test with the real device, account or partner |
| Video over the internet | Video room, settings for a TURN server | The TURN server of the hospital |
| Mobile app | Android app for patients and staff | iOS, push messages, work without a connection, real phones, publishing |
| Single sign-on | OpenID Connect with a simulated provider | Test with the provider of the hospital |
| Languages | Portal and main staff pages in Spanish, French, Arabic | Review by speakers and doctors; other pages, help, mails, app |

## 30. Known limitations

1. **Not for use with patients before clinical approval.** Qualified staff must approve triage categories, alert rules, medicine reference, forms and procedures.
2. No interaction, dose or allergy database is supplied. Without a licensed and approved reference allergies are compared by name only.
3. Outside services (mail, SMS, payment, insurers, image archive, analysers) were tested with simulated partners only.
4. No test with many people over a real network, no outside security test, no certification as a medical device or under a health record standard.
5. The FHIR resources are valid R4 by the Firely validator. The HL7 validator found no errors against AU Core 2.0.0 in a sample with invented patients, when the program has the rights for Australian details and SNOMED CT codes. Conformance of the whole interface is not claimed: coded laboratory tests, medicines and procedures and parts of the sign-in for apps are missing ([SMART_APP_SIGN_IN.md](../integrations/SMART_APP_SIGN_IN.md)) ([report](../integrations/FHIR_CONFORMANCE_REPORT.md)).
6. Backups are not encrypted by the program and stay on the chosen disk. Copying them elsewhere is the task of the hospital.
7. Website content written by administrators is cleaned of scripts, but can still change how pages look. Give that right only to trusted people.
8. Passwords of mail, SMS and payment providers and two-step keys are encrypted with the keys in `App_Data/keys`. If that folder is lost, they must be entered or set up again.
9. Designed for one application server.
10. Existing patient text fields for allergies are shown, but should be entered again as structured allergies.
11. Not tested: Safari, real phones, barcode scanners, receipt printers, screen readers.
12. The main figures of all 44 reports and the sums of payroll were compared with a second calculation from the database, by script. Every row of the tables was compared too, on the page and in the Excel file. The charts, the text of the PDF files and own templates were not, and nobody from accounting has checked them. Money for a pharmacy bill counts on the day of the bill, not on the day of the payment.
13. The assistant found the right topic for 95.5% of a frozen set of 178 questions with the local model, and for 71.9% without it. Harder sets gave less ([evaluation](../ai/CHATBOT_IMPROVEMENT_REPORT.md)).
14. The translations were made by a computer and nobody has reviewed them. Only English is on after the installation.

## 31. Future roadmap

Proposals, not promises, in this order:

1. Clinical approval and a trial on one ward.
2. Licensed medicine data.
3. Tests with the real partners: one payment provider, one analyser, the image archive, one insurer.
4. Outside security test, test with many people, check with screen readers.
5. A first FHIR partner; the rest of AU Core (coded tests, medicines and procedures), and a first SMART app where the hospital needs it.
6. Single sign-on with the provider of the hospital.
7. Review of the translations.
8. Mobile app on real phones, for iOS, with push messages.

## Related documents

[All documents](INDEX.md) · [Gap analysis](../MEDYX_EPIC_GAP_ANALYSIS.md) · [Test report](../COMPLETE_TEST_REPORT.md) · [Final report](../FINAL_IMPLEMENTATION_REPORT_V2_2.md)
