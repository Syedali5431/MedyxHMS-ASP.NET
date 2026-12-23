# MedyxHMS: product requirements

**Version:** 2.1 · **Date:** 2026-12-21 · **Platform:** ASP.NET Core 8 MVC, SQL Server

This document says what MedyxHMS must do and what it does today. A requirement counts as implemented only when it works in the running program and was tested ([COMPLETE_TEST_REPORT.md](../COMPLETE_TEST_REPORT.md)). The codes MD1 to MD27 are those of version 1.0; MD28 onwards are new.

## 1. Product overview

MedyxHMS is a hospital management system for one hospital or a group. Staff use one web application for patient care, departments, finance, staff and quality. Patients have their own portal. The hospital has a public website. A help assistant explains how to use the program. It replaced an older PHP application.

| Part | Address | For |
|---|---|---|
| Staff application | `/` | All staff |
| Patient portal | `/PatientPortal` | Patients |
| Public website | `/Site` | Everybody |
| Mobile start-up data | `/api/v1/app`, `/api/v2/app/config` | Mobile apps (off by default) |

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
                      Controllers (79) ── Services ── EF Core ── SQL Server
                      Background jobs: audit clean-up, licence reminder, assistant clean-up, scheduled reports
                      Local only: Ollama (language model, optional)
                      Optional outside services: mail, SMS, payment provider, video service, image archive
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
| Screens | Bootstrap 5, jQuery, Chart.js, Font Awesome (loaded from public CDNs) |
| PDF / Excel | QuestPDF, ClosedXML |
| Log | Serilog, files per day |
| Language model | Ollama with `qwen2.5:7b` on the hospital's server, optional |
| Tests | xUnit, Playwright with Chrome |
| Build check | GitHub Actions (`.github/workflows/dotnet-ci.yml`) |

Corrected from version 1.0: Quartz.NET and the OpenAI service are not used.

## 6. Database architecture

- About 150 tables. The older part comes from `scripts/New-Database.sql`. The 39 clinical tables are created by the program at start (`Services/Clinical/ClinicalSchema.cs`). It only adds missing tables and never changes or deletes data.
- There are no EF Core migrations; version 1.0 said so wrongly.
- Records that belong to a hospital carry its number. A filter in `ApplicationDbContext` limits every query to the hospital of the person. Patients are shared by the group.
- Signed notes and clinical forms are not overwritten; a change makes a new version. Order, claim, bed and sample histories are separate tables.
- Files: patient documents and generated reports in `App_Data`, outside the web folder; pictures and download files in `wwwroot/uploads`, protected by `ProtectedFilesMiddleware` where they are not public.

## 7. Authentication

| Requirement | State |
|---|---|
| Sign in with e-mail, user name or employee number (MD1) | Implemented |
| Password of 12 or more characters with capital, small letter, digit and sign, not containing the user name | Implemented |
| Account locked for 5 minutes after 5 wrong passwords, and for 15 minutes after 5 wrong two-step codes | Implemented |
| Two-step sign-in with authenticator app and 8 recovery codes; can be required for administrators or for all staff | Implemented |
| Passwords printed in the program's documents refused from outside the hospital network and changed at the first sign-in inside it | Implemented |
| Test accounts excused from two-step sign-in only inside the hospital network | Implemented |
| A session ends within a minute after the account is switched off, its password reset or its roles changed | Implemented |
| Privacy policy, patient requests with deadline, copy of the own record, data-breach register | Implemented; text and contact must be approved by the hospital |
| Change of the initial default password is forced | Implemented |
| Sign-out after inactivity (30 minutes by default, can be changed) | Implemented |
| New staff and portal accounts need approval | Implemented |
| Reset link by e-mail in the patient portal | Implemented, needs a mail server |
| Single sign-on (SAML, OpenID Connect, Active Directory) | Not implemented |

## 8. Authorization

Access needs all of these: the role allows the page, finer rights allow the action (for example viewing bills), the module is switched on for the hospital and person, the licence covers it, and the record belongs to a hospital of the person. The menu and the assistant use the same rules as the pages (`INavAccessService`).

- **Confidential chart:** only the named people open it. Other clinical staff can open it in an emergency with a reason; this is logged and reviewed.
- **Only a doctor** authorises orders and answers results. A nurse's order waits for a doctor.
- **Only a pathologist** signs laboratory results.
- **Patients** see only their own records.

## 9. User roles

SuperAdmin, Admin, Doctor, Nurse, Staff, Accountant, Receptionist, Pharmacist, LabTechnician, Pathologist, Radiologist, Patient. What each sees: [Sidebar.md](Sidebar.md). What each does: [user guides](../user-guides/INDEX.md). One person can have several roles and several hospitals.

## 10. Complete module inventory

37 modules: [Modules.md](Modules.md). All 269 pages: [COMPLETE-PAGE-DIRECTORY.md](../COMPLETE-PAGE-DIRECTORY.md). All functions: [Function_List.md](Function_List.md).

## 11. Functional requirements

State: **I** implemented, **P** partly (see section 29).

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
| MD19 | Patient portal: appointments, records, bills, prescriptions, settings | I; online payment P |
| MD20 | Mobile start-up interface | P |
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
| MD32 | Clinical alerts: allergy, duplicate medicine, the hospital's own rules, vital sign limits | I; rule content P |
| MD33 | Emergency: arrival, triage, live board, observation, bed, disposition, waiting times | I; triage scale P |
| MD34 | Nursing: assignments, tasks, care plans, fluid balance, handover | I |
| MD35 | Medicine rounds with wristband and label check, reasons for doses not given | I |
| MD36 | Bed plan: reservation, cleaning, closing, isolation, history | I |
| MD37 | Theatre team, safety checklist, procedure with implants, anaesthesia and recovery records | I |
| MD38 | Laboratory quality control and import of analyser files | I; direct connection P |
| MD39 | Imaging worklist, authorisation, link to the image archive | I; archive itself P |
| MD40 | Claims: allowed steps, amounts, history, rejection and new submission | I; electronic sending P |
| MD41 | Purchase requests, orders, receiving, transfers between hospitals | I |
| MD42 | Shift roster, own shifts, overlap check | I |
| MD43 | Incidents, corrective actions, controlled documents, audits, training, infection control | I |
| MD44 | Specialist programmes: oncology, maternity, mental health, chronic disease, cardiology, dialysis, rehabilitation, physiotherapy, specialist outpatients | I; content needs approval |
| MD45 | Telemedicine planning | P |
| MD46 | Patient care continues after licence expiry | I |
| MD47 | Privacy: policy page, patient requests with deadline, copy of one's own information, choice of messages, data-breach register | I; texts need approval by the hospital |
| MD48 | Staff dashboard with export and changes to several people at once; appointments of a departing doctor handed over | I |
| MD49 | Account security in the portal: two-step sign-in, recent sign-ins, sign-out of other devices | I |

## 12. Nonfunctional requirements

| Area | Requirement | State |
|---|---|---|
| Availability | Health address `/health`; care pages stay open when the licence or the model fails | Checked |
| Speed | Pages in under 2 seconds on a hospital network | Aim. Not measured under load |
| Growth | Several hospitals in one database | Implemented. No load test |
| Traceability | Who did what and when for important actions | Implemented |
| Language | English screens; assistant can answer in other languages with the model | Partly |
| Devices | Current Chrome, Edge, Firefox, Safari; phone layout | Tested with Chrome only |
| Maintenance | Rules in services, automatic tests, generated reference lists | Implemented |

## 13. Clinical workflows

1. **Emergency:** arrival → triage → treatment and observation → orders → result → bed and admission, or discharge.
2. **Ward:** admission → nurse assigned → orders → medicine rounds, vital signs, fluids, tasks → handover → discharge report.
3. **Order to result:** doctor orders → sample with number → result → pathologist signs → doctor answers. An unanswered critical result goes to more people.
4. **Medicine:** order with allergy and duplicate check → authorisation → dose due → wristband and label → given, or not given with reason.
5. **Operation:** booking without conflicts → team → safety checks → operation → recovery.
6. **Specialist programme:** case opened → forms → review date → closed with summary.

The program informs; the clinician decides. It contains no medical rules, doses or interaction data of its own.

## 14. Administrative workflows

Account request → approval → role, hospital and modules. Leave request → approval → balance. Roster → overlap check → own shifts. Shortage → purchase request → approval → order → receipt → stock. Incident → investigation → corrective action → check. Website request → approval → appointment → confirmation.

## 15. Financial workflows

1. Service → bill → payment (cash, card, cheque, online, insurance) → receipt → daily report.
2. Admission → charges during the stay → final bill at discharge.
3. Claim → sent to the insurer (outside the program) → question or decision → settlement, or rejection and a corrected new submission.
4. Online payment: the bill is marked as paid only when the provider's proof was checked, and each transaction counts once. Paytm, Instamojo, Walkingm and EasyPaisa must be recorded by hand.
5. Payroll per month → payment marked. A printed payslip is not available.

## 16. AI chatbot architecture

The assistant explains the program. It cannot read or change patient records and gives no medical advice. Order of work: switches and limits → safety → is this person allowed on that page → help text → optional wording or translation by the local model, which is thrown away if it changes names or numbers → answer with source. Details: [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md).

## 17. AI model configuration

`appsettings.json`, section `Assistant`: `Enabled`, `BaseUrl`, `Model`, `TimeoutSeconds`. Default is `qwen2.5:7b` through Ollama on the same server. Roles, hourly limit, languages, consent and storage time are set on **Chatbot > Settings**. Without a model the help texts are shown as written.

## 18. RAG knowledge architecture

- **Sources:** help topics written by people (`Help/topics`) and a description of every page recorded from the running program (`Help/pages.json`). No patient data.
- **Finding:** word matching with synonyms and the current page. No vector database is needed for this amount of text.
- **Access:** the rights are checked before the answer is written.
- **Improving:** add or correct a topic. The model is not trained.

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
| Audit log, kept for a set number of days; opening a patient record is logged | `AuditService`, `RecordViewAudit`, daily clean-up |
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
| Payment providers (17) | Ready for 13, by hand for 4. Not tested with real accounts |
| Analysers | CSV file import. No HL7 or ASTM connection |
| Image archive (PACS) | Opens the hospital's web viewer. No DICOM transfer |
| Video | The link of the hospital's service is stored |
| Insurers | No electronic exchange |
| HL7 FHIR | Not implemented |
| Receipt printers | Browser, network printer port 9100, shared Windows printers |

## 22. Reporting

44 built-in reports (finance, clinical, pharmacy, diagnostics, staff, registers, management), each with filter, PDF and Excel. Own templates with the report editor. Administrators decide which roles see a report. Five management reports can run every day, week, month, quarter or year; the file stays in the archive and only its owner and SuperAdmins open it.

## 23. Testing

263 xUnit tests for rules, and browser tests with Chrome that work as each role against a copy of the database. One test opens every page each role can reach and presses every button and form on it. `scripts/Validate-DatabaseDeployment.ps1` builds the database scripts in a temporary database and checks the result; `scripts/Run-RoleModuleSmoke.ps1` signs in as each role and opens its pages. Numbers, results and gaps: [COMPLETE_TEST_REPORT.md](../COMPLETE_TEST_REPORT.md). How to run: [tests/browser/README.md](../../tests/browser/README.md).

## 24. Deployment

Windows Server with IIS, or any system with .NET 8; SQL Server. Publish with `dotnet publish -c Release`, set connection and secrets by environment variables, use HTTPS. Steps, upgrade and way back: [DEPLOYMENT-RUNBOOK.md](DEPLOYMENT-RUNBOOK.md).

## 25. Backup and recovery

**Security & Backups** makes a checked copy of the database on demand. A daily plan, a copy on another machine and a practised restore are the task of the hospital. `App_Data` and `wwwroot/uploads` belong to the backup. Keep `App_Data/keys` apart from the database copies: together they open the encrypted secrets.

## 26. Performance

Lists are paged, the dashboard counts in the database, and report queries have their own indexes (`scripts/CreateIndexes.sql`). Some older lists load all rows before paging (for example bills). Speed with many users or years of data was **not** measured; do that before a large installation.

## 27. Accessibility

Labels on fields, keyboard use of the assistant, readable colours in each theme (tested automatically), layout for phones. A full check against WCAG 2.2 with screen readers has **not** been done.

## 28. Implemented features

Everything marked **I** in section 11, with guides and pictures in [user-guides](../user-guides/INDEX.md). New in version 2.0: MD28 to MD46 except where marked, the local assistant, and the repairs listed in [FINAL_IMPLEMENTATION_REPORT.md](../FINAL_IMPLEMENTATION_REPORT.md).

## 29. Partially implemented

| Feature | Works | Missing |
|---|---|---|
| Interaction and dose checks | Entering, approving and applying own rules | Licensed medicine data |
| Triage | Own categories with target times | The official scale must be entered and approved by the hospital |
| Analysers | File import | Direct connection |
| Imaging | Worklist, report, link to viewer | Receiving images |
| Telemedicine | Planning, link, notes | Video inside the program |
| Claims | Full tracking | Electronic sending |
| Online payment | Checked booking for staff bills | Payment in the patient portal; tests with real providers |
| Mobile interface | Start-up data | Interface for clinical or patient data |
| Languages | Assistant | Screens |

## 30. Known limitations

1. **Not for use with patients before clinical approval.** Qualified staff must approve triage categories, alert rules, forms and procedures.
2. No interaction, dose or allergy database is supplied. Allergies are compared by name only: a medicine of the same group is not recognised without a rule.
3. Outside services (mail, SMS, payment, video, image archive) were not tested with real accounts.
4. No load test, no outside security test, no certification as a medical device or under a health record standard.
5. Screens load styles and scripts from public CDNs. Without internet access the pages work but look plain. For a closed network, host these files locally.
6. Backups are not scheduled by the program.
7. Website content written by administrators is cleaned of scripts, but can still change how pages look. Give that right only to trusted people.
8. Passwords of mail, SMS and payment providers and two-step keys are encrypted with the keys in `App_Data/keys`. If that folder is lost, they must be entered or set up again.
9. Designed for one application server.
10. Existing patient text fields for allergies are shown, but should be entered again as structured allergies.

## 31. Future roadmap

Proposals, not promises, in this order:

1. Clinical approval and a trial on one ward.
2. Host styles and scripts locally.
3. Licensed medicine data.
4. HL7 v2 or ASTM for analysers, DICOM worklist for imaging.
5. HL7 FHIR interface for exchange with other systems.
6. Payment in the patient portal with one tested provider.
7. Single sign-on.
8. Load test, outside security test, accessibility check.
9. Screens in further languages.

## Related documents

[All documents](INDEX.md) · [Gap analysis](../MEDYX_EPIC_GAP_ANALYSIS.md) · [Test report](../COMPLETE_TEST_REPORT.md) · [Final report](../FINAL_IMPLEMENTATION_REPORT.md)
