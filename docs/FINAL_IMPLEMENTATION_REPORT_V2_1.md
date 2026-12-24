# Final implementation report, version 2.1

> Later work: [FINAL_IMPLEMENTATION_REPORT_V2_2.md](FINAL_IMPLEMENTATION_REPORT_V2_2.md).

**Date:** 24 December 2026 · **Branch:** `feature/v2.1-remaining-features`, from `main` at `2a6d90d`

> **Not released for use with patients.** The tests passed on a test copy with invented patients. Clinical approval, real partners, an outside security test and the decision of the hospital are still needed (sections 14 to 17).

## 1. Initial project status

- Works: all 49 requirements at least in part, 8 of them incomplete; 263 rule tests passed, 159 tables, 0 build errors.
- Missing: FHIR, analysers over the network, a real video consultation, payment in the portal, claim files, governance of alert rules.
- Weak: long lists read whole tables (up to 14 seconds), libraries from outside servers, saving accepted fields the form did not show.
- Details: [IMPLEMENTATION_GAP_ANALYSIS_V2_1.md](IMPLEMENTATION_GAP_ANALYSIS_V2_1.md).

## 2. Features implemented

| Feature | ID | Limits |
|---|---|---|
| Medicine reference: import, approval by a second person, links | MD50 | No medical content supplied |
| Alert rules with versions, tests, approval, dates and way back | MD51 | Each rule needs clinical approval |
| Verification and history of allergies | MD52 | – |
| FHIR R4 interface, 14 kinds of resources | MD53 | Reading only; not conformant with AU Core |
| Analysers over HL7 v2, ASTM and files | MD54 | Simulated devices |
| Image archive over DICOMweb | MD55 | Simulated archive |
| Online payments, refunds on record, statement comparison | MD56 | Simulated provider |
| Claim files, answers, settlement | MD57 | Layout and agreement of each insurer needed |
| Video consultation with consent, waiting room and summary | MD45 | Internet calls need a TURN server |

## 3. Existing features improved

- Patient portal: pay bills, join video visits
- Laboratory quality (MD38), imaging (MD39) and claims (MD40) completed
- Lists come in pages from the database; forms find any patient (MD60)
- Labels, readable colours in 22 themes, use by keyboard (MD61)
- Audit entry for every saving action (MD25)
- An approved account request gives the person a staff record and rights (MD26)

## 4. Bugs identified

4 while reading the code (gap analysis, D1 to D4), 7 in the security check ([report](security/SECURITY_AUDIT_REPORT.md)), 5 causes of slow pages ([report](performance/PERFORMANCE_TEST_REPORT.md)), and 16 while testing every page ([report](testing/REGRESSION_TEST_REPORT.md), R1 to R16). Others were found and fixed inside the stages: two when recording doses, two when several people sign in at once. The most important:

| Fault | Danger |
|---|---|
| A bill could be paid twice or with too much | Wrong accounts |
| Saving accepted fields the form did not show | A person could sign off or move records without the right |
| Two people could record the same dose | Patient safety |
| Approved staff had no rights | They could not work |
| Error page when signing in at the same moment | Work stops at shift change |
| Close and Cancel in four dialogs did nothing | Confusing |

## 5. Bugs fixed

All faults named above are fixed and were tested again. Cause, repair and the guarding test are in the reports. No test was removed or made weaker.

## 6. Database changes

20 new tables and nine indexes, made at the first start. No existing table, column or record was changed. 159 tables before, 179 now. The older version still runs with the database. See [DATABASE_ARCHITECTURE.md](architecture/DATABASE_ARCHITECTURE.md).

## 7. API changes

| Interface | Change |
|---|---|
| `/fhir` | New, reading only, with an own sign-in for programs ([guide](integrations/FHIR_API_GUIDE.md)) |
| Analysers | New listener for HL7 v2 and ASTM, own port, off until a device is set up |
| Answers of payment providers | Checked by asking the provider; each payment counts once |
| `/PatientLookup` | New patient search for forms, staff only |
| Mobile start-up data | Unchanged |

## 8. AI chatbot improvements

- The local model names the topic when the words are not clear. It can choose only from topics the person may read.
- 173 topics and all 296 pages; "About this page"; rating of answers.
- 280 everyday questions: the right topic at once for 46% before, **65%** now. A third still needs a second try.
- Clear questions, rights and safety: 123 of 123 checks passed; Spanish and French 8 of 8; without the model 4 of 4.
- No patient data, no medical decision, nothing sent outside.

## 9. Security improvements

Protection of posted fields, scripts only with a one-time mark, all libraries local, size limits for messages, checks of the hospital on all changes, audit of all saving actions. No package with a known weakness on the day of the check. This was a check by the developer, **not** an independent penetration test.

## 10. Performance improvements

With 40,000 patients and 100,000 bills on one computer: before, 23 of 219 pages took longer than a second (the slowest 14 seconds); now none. 50 simulated people at once were served without a refusal. A test on the hospital's own server and network is still needed.

## 11. Testing results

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

Full lists: [regression](testing/REGRESSION_TEST_REPORT.md), [pages](testing/PAGE_TEST_MATRIX.md), [modules](testing/MODULE_TEST_MATRIX.md), [roles](testing/ROLE_PERMISSION_TESTS.md).

## 12. Screenshots captured

138 pictures of the running program with invented patients, in [docs/screenshots](screenshots) and in the guides.

## 13. Documentation updated

- PRD with MD50 to MD63, [traceability matrix](reference/TRACEABILITY_MATRIX.md), function list, module list, page directory, menu
- 27 guides by module and 11 by role
- Six [architecture documents](architecture/APPLICATION_ARCHITECTURE.md), deployment runbook
- Reports for FHIR, analysers, video, payments, medicine safety, assistant, security, performance, accessibility

## 14. Remaining limitations

[PRD, section 30](reference/PRD.md#30-known-limitations). The most important:

1. Nothing was tested with a real device, provider, insurer or archive.
2. Firefox, Safari, real phones, scanners, receipt printers and screen readers were not tested.
3. The figures of all 44 reports and of payroll were not calculated by hand.
4. One application server only. Backups are not scheduled by the program.
5. No mobile app and no single sign-on.

## 15. External integration dependencies

| Link | Needed from the hospital |
|---|---|
| Medicine reference | Licence and data of a provider |
| Payments | Merchant account, test in the sandbox of the provider |
| Insurers | File description and agreement |
| Analysers, image archive | Device, address, protocol of the vendor |
| Video over the internet | TURN server |
| Mail, SMS | Accounts |
| FHIR partners | Agreement and privacy assessment |

## 16. Clinical validation requirements

Qualified staff must check and approve before use: the triage scale, every alert rule, the medicine reference and its links, codes and units of each analyser, theatre and specialist forms, the medicine round with real wristbands, and the help texts for clinical work. Method for rules: [CLINICAL_RULE_VALIDATION.md](clinical/CLINICAL_RULE_VALIDATION.md).

## 17. Deployment readiness assessment

| Use | Assessment |
|---|---|
| Demonstration, training, acceptance tests | Ready |
| Pilot of non-clinical parts (appointments, billing, stock, staff) | Possible after acceptance by the users, a practised restore and the security set-up |
| Clinical use | **Not ready.** Section 16 must be done first |
| Links to outside systems | **Not ready.** Section 15 must be done first |

Before real data is entered: two-step sign-in for all administrators, own passwords, no demonstration accounts, HTTPS, daily backup with a practised restore, an independent security test, approval of the privacy texts. Steps: [DEPLOYMENT-RUNBOOK.md](reference/DEPLOYMENT-RUNBOOK.md).

## Acceptance checklist

| Item | State |
|---|---|
| All accessible modules reviewed | Yes |
| All documented pages reviewed | Yes; the few addresses not opened are named in the page matrix |
| New functionality implemented | Yes, within the limits of section 2 |
| Existing functionality preserved | Yes, all earlier suites pass |
| Automated tests executed | Yes |
| Critical defects resolved | Yes, all known ones |
| AI chatbot verified | Yes; a third of loosely worded questions needs a second try |
| Security checks completed | Yes, by the developer. **Independent test: open** |
| Performance tests executed | Yes, on one computer. **Hospital network: open** |
| Screenshots captured | Yes |
| User guides updated | Yes |
| PRD updated | Yes |
| Known limitations documented | Yes |
| Deployment requirements documented | Yes |
| Clinical approval | **Open, task of the hospital** |
| Test with real partners | **Open** |
| Acceptance by users (UAT, SAT) | **Open** |
