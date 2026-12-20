# MedyxHMS test report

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
