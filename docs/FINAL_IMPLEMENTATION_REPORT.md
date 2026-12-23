# MedyxHMS upgrade: final report of version 2.0

> Later work: [FINAL_IMPLEMENTATION_REPORT_V2_1.md](FINAL_IMPLEMENTATION_REPORT_V2_1.md).

**Date:** 2026-12-20 · **Branch:** `feature/clinical-modules-and-local-ai` (not pushed) · Base: `main`

The existing program was extended, not rebuilt. Technology, sign-in, licence and data were kept. All work and tests ran on a copy (`MedyxHMS_Upgrade`); the live database was not changed.

**In one sentence:** the program now covers the patient's way from arrival to discharge with safety checks, but it must not be used for patients until clinical staff have approved its rules and forms.

## 1. Original system assessment

ASP.NET Core 8 MVC with SQL Server, 30 modules, 11 staff roles and the patient role. Good base: rights by role, two-step sign-in, several hospitals, billing, stock, quality. Missing: patient chart, orders, result follow-up, medicine rounds, emergency, nursing, purchasing, roster. Broken: the help chatbot, parts of bed handling, online payment checks, background jobs, the build check. Full comparison: [MEDYX_EPIC_GAP_ANALYSIS.md](MEDYX_EPIC_GAP_ANALYSIS.md).

## 2. Implemented features

| Feature | Main files |
|---|---|
| Patient chart, signed notes with versions, confidential charts | `Services/Clinical/ChartService.cs`, `Services/Filters/ConfidentialChartFilter.cs`, `Controllers/Clinical/ClinicalControllers.cs` |
| Orders, result review with escalation | `OrderService.cs`, `ResultReviewService.cs` |
| Clinical alerts and the hospital's own rules | `DecisionSupportService.cs` |
| Emergency department | `EmergencyService.cs`, `Controllers/Clinical/WardControllers.cs` |
| Nursing and medicine rounds | `NursingService.cs`, `MedicationAdministrationService.cs` |
| Bed plan, theatre records, laboratory quality and analyser import, imaging worklist, claim steps, infection control, specialist programmes | `OperationsService.cs`, `ClinicalFormCatalog.cs`, `Controllers/Clinical/DepartmentControllers.cs` |
| Purchasing, transfers, roster | `SupplyAndRosterService.cs` |
| Scheduled reports with archive | `Services/Implementations/ScheduledReportRunner.cs`, `Controllers/ReportController.cs` |
| Patient care after licence expiry | `Extensions/LicenseContinuity.cs` |

## 3. Improved existing features

- Allergies of the chart on patient, visit, admission and theatre pages and in discharge reports (`Views/Shared/Components/PatientBanner`).
- Dashboard shows figures only with the right to see them, counts in the database, and shows the real last seven days (`DashboardController.cs`).
- Patient portal: short addresses, cancelling moved appointments, notes kept, no past dates (`Controllers/PatientPortal`).
- Licence reminder only to administrators, in the last five days (`LicenseService.cs`).
- History of role assignments names the person who made the change (`StaffService.cs`).
- Menu and pages use the same access check (`NavAccessService.cs`).

## 4. Newly created modules

Emergency, Nursing, Electronic Health Record, Roster, Procurement, Specialist Services, Quality (as a module of its own). All 37: [Modules.md](reference/Modules.md).

## 5. AI chatbot improvements

The old assistant gave fixed or wrong answers and was designed for an outside service. The new one runs on the hospital's server, answers only from help texts and page descriptions, knows the page in front of the person, checks rights before it answers, refuses medical advice, and also works without a language model. Files: `Services/Assistant`, `ChatbotService.cs`, `Help`, `wwwroot/js/assistant.js`. Design: [CHATBOT_ARCHITECTURE.md](ai/CHATBOT_ARCHITECTURE.md).

## 6. Database changes

39 new tables (`Data/ApplicationDbContext.Clinical.cs`), created at the first start by `ClinicalSchema.cs`. Existing tables and rows are not changed or deleted. Tested with the copy of the live database and with new installations: script with data, script without data, and no database at all. Each ended with 156 tables and 37 modules, without errors.

## 7. Security improvements

- Payment confirmations are accepted only with the provider's proof, and booked once (`PaymentGatewayService.cs`, `BillingController.cs`).
- Radiology images and download files need a sign-in (`ProtectedFilesMiddleware.cs`).
- Confidential charts are also closed on older pages.
- Every form is protected against forged requests.
- Stored reports: a report can no longer delete another file; only the owner and SuperAdmins open it.
- Assistant history only for the person who asked.
- No message texts of switched-off SMS in the log; password links are removed from the delivery log.
- Placeholder credentials removed from `appsettings.json`; sending SMS is off until it is set up. Passwords removed from the documents.

## 8. Bugs identified

| No. | Fault | Effect |
|---|---|---|
| 1 | Licence expiry closed clinical pages | Patient care blocked |
| 2 | Online payment return could be forged | Unpaid bills marked as paid |
| 3 | The same payment could be booked twice | Wrong balances |
| 4 | Address for returning from Stripe was wrong; providers that post back were refused | Payment not recorded |
| 5 | "No known allergies" although the chart had one | Patient safety |
| 6 | Same medicine ordered twice was not noticed | Patient safety |
| 7 | Beds stayed occupied, could be given twice, reservation was lost | Wrong bed plan |
| 8 | Confidential charts open through older pages | Privacy |
| 9 | Images and files open to everybody with the address | Privacy |
| 10 | Assistant history open without sign-in | Privacy |
| 11 | Assistant gave canned or wrong answers; safety check missed other languages | Wrong help |
| 12 | Editing a stored report accepted any file path, deleting it removed that file | Loss of files |
| 13 | Scheduled reports, licence reminders and chat clean-up never ran | Missing functions |
| 14 | Quarterly schedule failed from October to December | Error page |
| 15 | Money on the dashboard for people without the right | Confidential figures |
| 16 | Monthly income without today; "last 7 days" showed the next 7 | Wrong figures |
| 17 | Claim status could be set freely | Wrong claims |
| 18 | Some forms without protection against forged requests | Security |
| 19 | Portal: "not found" on short addresses, moved appointments could not be cancelled, notes overwritten, past dates accepted | Daily use |
| 20 | Request limit stopped theme and notifications | Broken display |
| 21 | Similar module names confused (`/Patient`, `/PatientPortal`) | Wrong page closed |
| 22 | Licence unreadable after moving to another server | No sign-in |
| 23 | Module switches not in the audit log | Traceability |
| 24 | Pathologist could not choose a theme | Daily use |
| 25 | Mail password links and SMS texts kept readable in logs | Security |
| 26 | Build check named a project that does not exist | No automatic check |
| 27 | Dead code, old build logs, unused settings | Maintenance |
| 28 | On a Linux server the mobile app got a logo address without the website name | Logo missing in the app |

## 9. Bugs resolved

All 28. No known fault was left open on purpose; limits of the program are in section 14.

A second round on 2026-12-21 found more, above all in security. They are repaired and listed in [SECURITY-AND-PRIVACY-AUSTRALIA.md](SECURITY-AND-PRIVACY-AUSTRALIA.md#2-faults-found-and-repaired). Buttons that only showed a message now work: staff export, change of several people, hand-over of appointments, temporary passwords, the portal's notice settings and two-step sign-in.

## 10. Tests executed and 11. Test results

**247 rule tests and 392 browser checks passed, 0 failed, 0 skipped** on the final code of 2026-12-20.

| Area | Test | Passed | Failed | What it checks |
|---|---|---|---|---|
| Rules (xUnit) | `MedyxHMS.BedManagement.Tests` | 138 | 0 | Beds, clinical safety, payments, schedules, licence, hospitals, portal routes |
| Assistant (xUnit) | `MedyxHMS.Chatbot.Security.Tests` | 106 | 0 | Safety, rights, sources, translation |
| Mobile (xUnit) | `MedyxHMS.MobileApi.Tests` | 3 | 0 | Start-up data |
| Patient journey | `clinical.js` | 55 | 0 | Arrival, admission, orders, alerts, medicine round, handover |
| Operations | `operations.js` | 47 | 0 | Laboratory, imaging, theatre, beds, roster, purchasing, claims, infection, 9 specialist programmes, discharge |
| All menu pages | `pages.js` | 9 | 0 | 9 checks, one per role; together 645 page openings (Admin 176, Accountant 91, Doctor 82, Nurse 69, Receptionist 52, Pharmacist 46, Laboratory 45, Radiologist 43, Pathologist 41) |
| SuperAdmin | `superadmin.js` | 13 | 0 | All pages of the role, modules, security, licence |
| Security | `security.js` | 72 | 0 | Closed pages, other people's records, files, uploads, forged forms and payments, lockout |
| Patient portal | `portal.js` | 24 | 0 | Pages, booking, moving, cancelling, own data only |
| Scheduled reports | `reports.js` | 10 | 0 | Five rhythms, archive, other people refused, file safety |
| Assistant | `assistant.js` | 107 | 0 | 86 questions and page help as several roles |
| Assistant, Spanish and French | `assistant-offline.js` with `ONLINE=1` | 8 | 0 | Answers and refusal of medical advice |
| Assistant without model | `assistant-offline.js` | 4 | 0 | Help texts as written |
| Licence expired | `licence-expired.js` | 43 | 0 | Care pages open, others closed |

Details, method and gaps: [COMPLETE_TEST_REPORT.md](COMPLETE_TEST_REPORT.md).

## 12. Screenshots captured

118 pictures of the running program in [screenshots](screenshots) (list: `index.json`), taken by `tests/browser/screenshots.js` with invented or demonstration records. They show no passwords or keys.

## 13. Documentation updated

38 [user guides](user-guides/INDEX.md) (11 roles, 27 modules), [PRD](reference/PRD.md), [Functionality](reference/Functionality.md), [Modules](reference/Modules.md), [Function list](reference/Function_List.md), [menu](reference/Sidebar.md), [page directory](COMPLETE-PAGE-DIRECTORY.md), [runbook](reference/DEPLOYMENT-RUNBOOK.md), chatbot design, [README](../README.md), [test README](../tests/browser/README.md). The 15 old role guides were replaced. Guides and lists are generated, so they can be refreshed after a change.

## 14. Unresolved issues

1. Clinical approval of triage, alert rules, forms: needs qualified people.
2. No licensed medicine data, so no ready interaction or dose checks.
3. Mail, SMS, payment, video, image archive and analysers not tested with real services.
4. Paytm, Instamojo, Walkingm and EasyPaisa payments must be recorded by hand.
5. No load test, no outside security test, no accessibility check with screen readers; browser tests only with Chrome.
6. Screens need internet access for their styles (public CDN).

All limits: [PRD, section 30](reference/PRD.md#30-known-limitations).

## 15. Deployment requirements

.NET 8, SQL Server 2017 or later, HTTPS, a signed licence, a tested backup **before** the first start of this version, the right to create tables for that start. Optional: Ollama with `qwen2.5:7b`. Steps: [runbook](reference/DEPLOYMENT-RUNBOOK.md#upgrade-of-an-existing-installation-december-2026).

## 16. Remaining risks

| Risk | Answer |
|---|---|
| Rules or forms used without approval | Keep the new clinical modules switched off until approval |
| People trust that "no alert" means "safe" | Training: the program compares names only |
| Online payments of the past | The old program accepted forged confirmations. No payment through a provider was found in the copy of the database; if other installations use one, compare with the provider's account |
| Passwords in the project's history | Old documents and settings in Git contained default and test passwords. Change them on every installation |
| Change for staff | Start with one ward, with the old way ready |

## 17. Recommendations

1. Review the branch and merge it.
2. Clinical review of rules and forms, then a trial on one ward.
3. Daily backups with a practised restore.
4. Local copies of styles and scripts.
5. One payment provider, mail and SMS tested with test accounts.
6. Load test and outside security test before use in the whole hospital.

## Delivery checklist

| Point | State |
|---|---|
| Builds without errors or warnings, starts | Yes |
| Database: upgrade of a copy and new installation | Yes |
| Existing functions kept | Every page opened as each role; main flows tested |
| New modules tested | Yes |
| Pages load, menus work, forms save | Yes for the tested pages and flows; not every field and button was used |
| Rights | Yes |
| Reports | All menu pages open; scheduled reports tested. Figures of the 44 reports were not recalculated by hand |
| Assistant runs, stays with its sources, respects rights | Yes |
| Critical and cross-module flows | Yes |
| Security and repeat tests | Yes |
| Screenshots, guides, PRD, other documents | Yes |
| Limits written down | Yes |
| Approved for use with patients | **No**, needs the hospital |
