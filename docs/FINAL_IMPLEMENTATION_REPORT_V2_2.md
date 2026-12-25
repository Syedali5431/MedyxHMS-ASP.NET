# Final implementation report, version 2.2

**Date:** 24 December 2026 · **Branch:** `feature/v2.2-completion`, from `81dcaca` (version 2.1). Since then merged into `main` (24 December 2026). The numbers below are those of that day. Later: seven more faults, V27 to V33, all repaired ([register](testing/DEFECT_REGISTER.md)); complete new test run on 25 December 2026 with 553 rule tests and 955 browser checks ([test report](COMPLETE_TEST_REPORT.md)); the scripts now create the complete database.

> **Not released for use with patients.** All tests ran on test copies with invented patients. Clinical approval, real partners, an independent security test and the acceptance by the hospital are open (sections 19 to 21).

## Six levels of "done"

| Level | What reached it |
|---|---|
| **Technically implemented** | 68 requirements in the PRD; exceptions and limits stand there with each one |
| **Automatically tested** | 549 rule tests and 853 browser checks, every page as eleven roles |
| **Manually verified** | By the developer only: pictures of the pages and of the app looked at, faults reproduced. **No user has tried it** |
| **Externally validated** | FHIR R4 format only, with the published definitions and the Firely validator. **No partner, device or provider** |
| **Clinically approved** | **Nothing** |
| **Production approved** | **Nothing** |

## 1. Initial assessment

Version 2.1 built without errors and passed 431 rule tests and 611 browser checks. Missing were single sign-on, a mobile app, planned backups and other languages. The audit also found faults that the green tests had not shown, for example unsigned results visible to patients. [Audit](audit/COMPLETE_SYSTEM_AUDIT.md), [matrix of features](audit/FEATURE_VERIFICATION_MATRIX.md), [baseline](audit/BASELINE_TEST_RESULTS.md).

## 2. Features implemented

| Feature | ID | Limits |
|---|---|---|
| Mobile interface and Android app for patients and staff | MD62 | Emulator only; iOS not built; no push messages |
| Single sign-on with OpenID Connect | MD63 | Simulated provider |
| Planned backups with check, retention, notice and restore test | MD64 | Backups are not encrypted and must be copied elsewhere by the hospital |
| Triage scale with source, second approval, versions | MD65 | The supplied scale is an example, not an official one |
| Results reach patients after signature only | MD66 | – |
| Portal and main pages in Spanish, French and Arabic | MD67 | Computer translation, not reviewed, therefore off |

## 3. Existing features improved

- Bills of hospital stays, salaries and reports: corrected and compared with the data
- Staff see their own leave, attendance and salary; sensitive reports by role (MD68)
- Assistant: finds the topic more often (section 8)
- Every form: a clear message when an entry is refused, and no double sending
- Load and accessibility checks extended

## 4. Bugs discovered

26 (V1 to V26): 21 in version 2.1, 5 in new parts before release. The most important:

| Fault | Danger |
|---|---|
| Patients saw results that nobody had signed (V1) | Harm, wrong conclusions |
| One person could change the triage scale without a trace (V2) | Patient safety |
| Bills of stays left out charges, forgot part payments, could belong to another stay (V3 to V5) | Wrong accounts |
| Staff could read the leave reasons, attendance and partly the salaries of others; the front desk could open sensitive reports (V15, V17) | Privacy |

All: [DEFECT_REGISTER.md](testing/DEFECT_REGISTER.md).

## 5. Bugs fixed

All 26. Cause, repair and guarding test: [BUG_FIX_REPORT.md](testing/BUG_FIX_REPORT.md). No test was removed. One expectation of the assistant test was widened: for a doctor's request for a laboratory test it now also accepts the topic about orders, which is the right way for doctors.

## 6. Database changes

Four new tables: `MobileSessions`, `TriageScaleVersions`, `UserLanguages`, `TranslationApprovals`; 183 in all. No existing table, column or record is changed.

## 7. API changes

| Interface | Change |
|---|---|
| `/api/mobile/v1` | New sign-in, patient and staff addresses ([guide](mobile/MOBILE_API_GUIDE.md)) |
| `/signin-oidc` | New, only when single sign-on is on |
| `/fhir` | A dose without a number is sent as text |

## 8. Chatbot

| Frozen set of 178 questions | Right topic at once |
|---|---|
| Without the model | 71.9% |
| With the local model | **95.5%** |

A harder set, written by a model, reached 83%. Real questions of staff have not been measured. [Report](ai/CHATBOT_IMPROVEMENT_REPORT.md).

## 9. Security

Every page and saving action was asked for as eleven roles and as a visitor; attacks on sign-in, records, files, payments, sign-on and app were tried and refused. No package with a known weakness on the day of the check. Made by the developer, **not** an independent test. [Report](security/SECURITY_TEST_REPORT.md).

## 10. Performance

10 to 100 people at once without pauses on one computer: about 80 pages a second, no error, half of the pages within 1.1 seconds at 100. The database is the limit. No test on a hospital network or over days. [Report](performance/LOAD_TEST_REPORT.md).

## 11. Test cases executed

| Check | Result |
|---|---|
| Rule tests (xUnit) | 549 passed |
| Browser suites | 853 checks passed |
| Every page, button and form per role | 11 roles, 3,083 page visits, 343 buttons pressed, 637 forms sent: no fault in the last run. At most 500 pages per role; the administrator and SuperAdmin reached this limit. Eight roles were run before the last repair (three links, spacing of check boxes), the three roles concerned after it |
| Adding forms with empty, too long, wrong and negative values | 69 forms as every staff role: no error page, no double record |
| Android app by tapping | 24 passed (before the last repairs of the website; the app itself did not change) |
| Accessibility with axe-core, WCAG 2.2 A and AA | 231 pages for staff, 28 for patients and visitors, 22 themes, Arabic: no violation found. The automatic check sees only a part of the rules |

Work flows from start to end: outpatient, hospital stay, laboratory, surgery, money, staff. Lists: [regression](testing/REGRESSION_TEST_REPORT.md), [pages](testing/PAGE_TEST_MATRIX.md), [modules](testing/MODULE_TEST_MATRIX.md), [roles](testing/ROLE_PERMISSION_TESTS.md).

## 12. Test cases passed

All in the table above, in the last run after the last change of the program that touches them.

## 13. Test cases failed

None at the end. On the way, tests failed because of V11, V12, V14, V15 to V17, V19, V20 and V23 to V25; these faults were repaired. Other failures came from the test tools and were corrected there.

## 14. Test cases blocked

| Not possible | Missing |
|---|---|
| Real analysers, archive, payment providers, insurers, mail, SMS, identity provider | Devices, accounts, agreements |
| iOS app | Mac, Apple account |
| Conformance with AU Core | Validator and package of HL7, code mapping. The data fields were added on 25 December 2026 |
| Medicine interactions and doses with real content | Licensed data |
| Clinical content, translations | Qualified people |
| Firefox, Safari, real phones, scanners, receipt printers, screen readers | Devices, time |

## 15. Screenshots

159 pictures of the running program and the app with invented people: [docs/screenshots](screenshots).

## 16. User guides

Guides by module and by role renewed from the program, new: app, sign-on, backups, triage scale, languages. [Start](user-guides/INDEX.md).

## 17. PRD updates

MD1 to MD63 kept, MD64 to MD68 added; [PRD](reference/PRD.md), [traceability](reference/TRACEABILITY_MATRIX.md).

## 18. Remaining limitations

[PRD, section 30](reference/PRD.md#30-known-limitations). The most important: nothing was tried with a real partner or device; one application server; backups stay on the chosen disk unless the hospital copies them; the main figures of the reports were compared by script, not by accounting.

## 19. External dependencies

| Link | Needed |
|---|---|
| Medicine reference | Licence and data |
| Payments, insurers | Accounts, file descriptions, agreements |
| Analysers, archive | Devices, addresses, protocols |
| Single sign-on | Registration at the provider of the hospital |
| App | Signing key, shop accounts, Mac for iOS |
| Video over the internet | TURN server |
| Mail, SMS | Accounts |

## 20. Clinical validation

**Open: all 14 items** of the [checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md). The program supplies no medicine data and no official triage scale, and none was made up.

## 21. Deployment readiness

| Use | Assessment |
|---|---|
| Demonstration, training, acceptance tests | Ready |
| Pilot of non-clinical parts | Possible after acceptance by the users, a practised restore and the security set-up |
| Clinical use | **Not ready**: section 20 |
| Links to outside systems | **Not ready**: section 19 |

**Behaviour that changes with the upgrade** (unsigned results, reports by role, own staff records) and all steps: [DEPLOYMENT-RUNBOOK.md](reference/DEPLOYMENT-RUNBOOK.md#upgrade-to-version-22).

## Acceptance checklist

| Item | State |
|---|---|
| Pages, buttons, forms, roles and work flows tested | Yes, the few addresses not opened are named in the page matrix |
| Known critical faults repaired | Yes |
| Tests for new functions | Yes |
| Pictures, guides, PRD | Yes |
| Clinical approval | **Open** |
| Real partners and devices | **Open** |
| Independent security test | **Open** |
| Acceptance by users | **Open** |
