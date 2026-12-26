# MedyxHMS test report

# Second complete quality check, 27 December 2026

Branch `qa/second-complete-check`. New databases made from the scripts, with invented patients; no test ran on the live system.

**676 rule tests, 1,799 browser checks and 23 checks on the emulated phone passed, 0 failed at the end.** 13 defects were found and repaired, V67 to V79. The two most serious: deleting a laboratory or imaging test deleted all its results, and private messages of staff could be read with a forged number.

New suites: `foreign-records.js`, `deletions.js`, `messages.js`, `odd-values.js`, `empty.js`. Summary, limits and readiness: [Final report](FINAL_QA_CERTIFICATION_REPORT.md). The reports in the table below now show this check.

# First complete quality check, 25 December 2026

Branch `qa/complete-check`. New databases made from the scripts, with invented patients; the live system was not tested.

**613 rule tests, 1,523 browser checks and 23 checks on the emulated phone passed, 0 failed at the end.** 24 defects were found and repaired, V42 to V65.

| Subject | Report |
|---|---|
| Summary, limits, readiness | [Final report](FINAL_QA_CERTIFICATION_REPORT.md) |
| Environment, state before | [Environment](testing/QA_ENVIRONMENT.md), [baseline](testing/QA_BASELINE.md) |
| Pages, buttons, forms | [Inventory](testing/COMPLETE_PAGE_INVENTORY.md), [times](testing/PAGE_LOAD_TEST_RESULTS.md), [buttons](testing/BUTTON_TEST_MATRIX.md), [forms](testing/FORM_TEST_MATRIX.md) |
| Modules, roles, workflows | [Modules](testing/COMPLETE_MODULE_TEST_MATRIX.md), [roles](testing/ROLE_PERMISSION_TEST_REPORT.md), [workflows](testing/END_TO_END_WORKFLOW_REPORT.md) |
| Database, interfaces, reports | [Database](testing/DATABASE_INTEGRITY_REPORT.md), [interfaces](testing/API_INTEGRATION_TEST_REPORT.md), [reports](testing/REPORT_ACCURACY_REPORT.md) |
| Assistant, security, screens | [Assistant](testing/CHATBOT_QA_REPORT.md), [security](testing/SECURITY_RELIABILITY_REPORT.md), [screens](testing/UI_ACCESSIBILITY_REPORT.md) |
| Defects, all suites | [Register](testing/DEFECT_REGISTER.md), [regression](testing/FINAL_REGRESSION_REPORT.md) |

# Version 2.2 with repairs, 25 December 2026

Branch `fix/portal-own-record`. A **new database made from the scripts**, with invented patients; the live system was not tested.

**553 rule tests, 955 browser checks and 23 checks on the emulated phone passed, 0 failed at the end.**

| Check | Result |
|---|---|
| New database from `New-Database.sql` | 183 tables; the program starts on it, the licence is accepted. No difference to a database completed by the program itself |
| Every page, button and form per role | 11 roles, 2,795 page visits, 372 buttons pressed, 589 forms sent: no fault. At most 500 pages per role; the administrator and SuperAdmin reached this limit |
| Main figures of all 44 reports against a second calculation | They agree, after two repairs (V31, V33) |
| Speed with 40,000 patients | 228 pages, none above one second; the first opening of the audit log after a start took 1.1 s. 100 people at once: 77 pages a second, no error |
| Android app on the emulated phone | 23 checks; run in two parts, because the first run was cut off by a time limit |
| All suites with numbers | [Regression](testing/REGRESSION_TEST_REPORT.md) |

**Added later on the same day:** every row and total of the 44 reports, on the page and in Excel, against a second calculation: 302 comparisons, about 27,000 rows, no difference after the repair of V35 to V39 (`figures-rows.js`). Following the figures back to the forms showed V40 and V41, repaired too.

Faults found: three (V31 to V33), all repaired ([register](testing/DEFECT_REGISTER.md)).

**What was repeated after the repairs:** all rule tests, reports, records, portal, narrow screen, themes, record pages, expired licence, sign-in, speed and phone. The run through every page was made before the repairs of V32 and V33; ten of the eleven roles also before V31. These repairs change figures of two reports and the wrapping of buttons on three portal pages.

**Failures on the way that were not faults of the program:** the test administrator of a new database had no staff record and therefore no single rights; the test helper took the page with recovery codes for a refused code; it did not wait when the program said "too many requests"; one administrator was used by two runs at once. The tools were corrected.

**Not tested:** the same as below.


# Version 2.2, 24 December 2026

Branch `feature/v2.2-completion`. Test copies with invented patients; the live system was not tested.

**549 rule tests and 853 browser checks passed, 0 failed.** After the last change of the program each suite that touches it was run again.

| Check | Result | Report |
|---|---|---|
| All suites with numbers | 0 failed | [Regression](testing/REGRESSION_TEST_REPORT.md) |
| Every page, button and form per role | 11 roles, 3,083 page visits, 343 buttons pressed, 637 forms sent: no fault in the last run. At most 500 pages per role; the administrator and SuperAdmin reached this limit | [Pages](testing/PAGE_TEST_MATRIX.md), [modules](testing/MODULE_TEST_MATRIX.md) |
| Empty, too long, wrong and negative values | 69 forms as every staff role: no error page, no double record | `inputs.js` |
| Rights | No difference | [Roles](testing/ROLE_PERMISSION_TESTS.md), [security](security/SECURITY_TEST_REPORT.md) |
| Clinical safety | Passed; approval open | [Report](testing/CLINICAL_SAFETY_TEST_REPORT.md) |
| Sign-on, app, assistant | Passed | [Sign-on](testing/SSO_TEST_REPORT.md), [app](testing/MOBILE_TEST_REPORT.md), [assistant](testing/CHATBOT_TEST_REPORT.md) |
| Payments, insurance | Passed with simulated partners | [Payments](finance/PAYMENT_VERIFICATION_REPORT.md), [insurance](finance/INSURANCE_VERIFICATION_REPORT.md) |
| Restore | Passed | [Report](testing/RESTORE_TEST_REPORT.md) |
| Load, accessibility | No error, no violation found | [Load](performance/LOAD_TEST_REPORT.md), [accessibility](accessibility/ACCESSIBILITY_VERIFICATION.md) |

Faults found: 26, all repaired ([register](testing/DEFECT_REGISTER.md)).

**Not tested:** real devices and partners, iOS and real phones, Firefox, Safari, screen readers, printers and scanners, many people over a real network, every report figure by hand. The acceptance tests by users ([UAT](testing/UAT.md), [SAT](testing/SAT.md)) were not carried out.

# Version 2.1, 24 December 2026

Branch `feature/v2.1-remaining-features`. Test copy of the database with invented patients; the live system was not tested.

**431 rule tests and 706 browser checks passed, 0 failed**, after the last change of the program each suite that touches it was run again.

| Check | Result |
|---|---|
| Rule tests (xUnit) | 431 passed |
| Browser suites | 706 checks passed |
| Every page as eleven roles, buttons pressed, forms sent | 3,363 page visits, 397 buttons, 728 forms, no fault left |
| Every page and saving action against the rights of twelve kinds of visitor | No difference |
| WCAG 2.2 A and AA with axe-core, 22 colour themes | No fault left |
| Speed with 40,000 patients, 219 pages | None above one second; the first opening after a start took up to 1.4 s |
| Database scripts and a new installation | 179 tables, 37 modules, no error |
| Clean build of program and licence tool | 0 errors, 0 warnings |

| Report | Content |
|---|---|
| [REGRESSION_TEST_REPORT.md](testing/REGRESSION_TEST_REPORT.md) | All suites with numbers, faults found and fixed, what was not tested |
| [PAGE_TEST_MATRIX.md](testing/PAGE_TEST_MATRIX.md) | Every page and who opened it |
| [MODULE_TEST_MATRIX.md](testing/MODULE_TEST_MATRIX.md) | Every module |
| [ROLE_PERMISSION_TESTS.md](testing/ROLE_PERMISSION_TESTS.md) | Every role against every page and saving action |
| [Medicine safety](testing/MEDICATION_SAFETY_TESTS.md), [FHIR](testing/FHIR_TEST_REPORT.md), [analysers and archive](testing/DIAGNOSTIC_INTEGRATION_TESTS.md), [video](testing/TELEMEDICINE_TEST_REPORT.md), [payments and claims](testing/PAYMENT_TEST_REPORT.md) | Tests of the new parts |
| [Assistant](ai/CHATBOT_EVALUATION_REPORT.md), [security](security/SECURITY_AUDIT_REPORT.md), [performance](performance/PERFORMANCE_TEST_REPORT.md), [accessibility](accessibility/ACCESSIBILITY_REPORT.md) | Checks across the program |

**Not tested:** real devices and partners, printers and scanners, Firefox, Safari, real phones, screen readers, all report figures by hand, many people over a real network. The acceptance tests by users ([UAT](testing/UAT.md), [SAT](testing/SAT.md)) were not carried out.

# Version 2.0, 20 and 21 December 2026

**Date:** 2026-12-20 · **Branch:** `feature/clinical-modules-and-local-ai`

**247 rule tests and 392 browser checks passed, 0 failed, 0 skipped** on the final code of 2026-12-20.

> **Second round, 2026-12-21:** the security and privacy repairs, 263 rule tests and 405 browser checks, plus a run that presses every button and sends every form in ten roles; 0 failed at the end. Method and gaps: [SECURITY-AND-PRIVACY-AUSTRALIA.md, section 4](SECURITY-AND-PRIVACY-AUSTRALIA.md#4-what-was-tested). The figures below are the first round.

> **Third round, 2026-12-21 (documentation refresh):** on the merged code, clinical 55, operations 47, portal 24, security 72, superadmin 13, attack 17, reports 10, assistant 107 and pages 9 checks passed, 0 failed. The every-button run in ten roles opened 2,756 pages, pressed 339 buttons and sent 629 forms (counting the second run of the two roles). It found one fault: an order page offered a medication-chart link to radiologists and pathologists, who may not open it. The link is now shown only to roles that can open it; both roles were run again and passed. `Validate-DatabaseDeployment.ps1 -Full -AllScripts` and `-Empty` passed; `Run-RoleModuleSmoke.ps1` passed in 13 accounts (two administrators correctly stopped at two-step sign-in). 126 screenshots were taken again from the running program.

## 1. How it was tested

- The program ran on Windows 11 with SQL Server Express against `MedyxHMS_Upgrade`, a restored copy of the database. The live database was not used.
- Browser tests work in Chrome like a person: sign in, open, fill in, save, read the message. Patients are invented ("Synthetic Journey").
- Passwords and keys are not in the tests or results.
- Everything was run again after the last change of the program. How to repeat: [tests/browser/README.md](../tests/browser/README.md).

## 2. Results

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

Other checks:

| Check | Result |
|---|---|
| Build of the program and the licence tool | 0 errors, 0 warnings |
| Publish (Release) | Works, help texts included |
| New database from `New-Database.sql` | Script and first start without errors; 156 tables, 37 modules |
| New database from `New-Database-Empty.sql` | The same |
| First start without any database | The program creates it; the same |
| Copy of the existing database | Upgraded at start, records kept |
| Links in the documents | All targets exist (`docs/planning` not checked) |

## 3. Work flows across departments

| Flow | Result |
|---|---|
| Register → emergency → triage → admit → orders → medicine round → handover → discharge | Passed |
| Order → sample → result → signature → critical result answered by the doctor | Passed |
| Imaging request → report → authorised → answered | Passed |
| Operation: team and safety checklist (the recovery form was not filled in) | Passed |
| Purchase request → approval → order → draft purchase bill; nurses refused | Passed |
| Claim: allowed steps only, never above the claimed amount (a new submission after rejection was not tried) | Passed |
| Roster: planning, overlap left out, own shifts | Passed |
| Portal: book → move → cancel | Passed |

## 4. Failures during the work

Failures found faults in the program: the 28 of [FINAL_IMPLEMENTATION_REPORT.md](FINAL_IMPLEMENTATION_REPORT.md), section 8. A few times the test itself was wrong and was corrected, for example:

- The portal test opened a page without its number and expected a success.
- In the last round the patient journey failed at admission (42 passed, 13 failed) because patients of earlier test runs filled every bed. The test now sends its own old patients home first. The repeat passed completely.

- The first build on GitHub, which runs on Linux, failed in one mobile test (logo address, fault 28). It had only been run on Windows before. The program was corrected, not the test.

No test was removed or weakened to get a good result.

## 5. Not tested

1. Mail, SMS, payment providers, video, image archive and analysers with real services. Refusing forged payments was tested; accepting a real one was tested only for the signature of Midtrans, with invented data.
2. Many users at once, years of data, long running time.
3. Firefox, Safari, real phones and tablets; barcode scanners and receipt printers.
4. Screen readers.
5. Attack by outside experts.
6. Every field and button of every page. All menu pages were opened; saving was tested in the flows above.
7. Figures of the 44 reports against a manual calculation.
8. Medical correctness. That needs qualified clinical staff.
9. Restoring a backup in an emergency with the hospital's own staff.

## 6. Acceptance by people

[UAT.md](testing/UAT.md) and [SAT.md](testing/SAT.md) are ready, but were **not** carried out by users of the hospital.
