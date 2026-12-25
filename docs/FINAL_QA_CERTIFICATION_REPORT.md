# Final report of the complete quality check

> 25 December 2026. **This is an internal QA verification report, not an independent certification.** The same party that repaired the program also tested it. Everything ran on test copies with invented patients. The live system was not tested and not changed.

> **Added on 26 December 2026:** Firefox and AU Core were tested afterwards, and one more defect (V66) was found and repaired: [FIREFOX_AU_CORE_REPORT.md](testing/FIREFOX_AU_CORE_REPORT.md). The text below shows the state of 25 December.

**Result:** on the final program 613 rule tests and 1,546 browser and phone checks passed, 0 failed. 24 defects were found and repaired (8 high, 10 medium, 6 low). No known defect is open. **The program is not declared ready for production:** clinical approval, an independent security test, real partners and an acceptance by the users are missing.

| No. | Item | Result |
|---|---|---|
| 1 | Application version | MedyxHMS 2.2 with the repairs V42 to V65 |
| 2 | Test environment | One computer, SQL Server Express, .NET 8, Chrome and Edge, an emulated Android phone: [QA_ENVIRONMENT.md](testing/QA_ENVIRONMENT.md) |
| 3 | Source commit | Branch `qa/complete-check`, commit `928de76`. State before the check: `650827e`, [QA_BASELINE.md](testing/QA_BASELINE.md) |
| 4 | Modules | 37 in the requirements document, 92 parts in the program: [COMPLETE_MODULE_TEST_MATRIX.md](testing/COMPLETE_MODULE_TEST_MATRIX.md) |
| 5 | Pages | 871 addresses: 454 that open or download something, 417 that save: [COMPLETE_PAGE_INVENTORY.md](testing/COMPLETE_PAGE_INVENTORY.md) |
| 6 | Controls | 4,015 buttons, 12,080 links, 3,076 forms and 7,974 fields on the opened pages, counted again for every role: [BUTTON_TEST_MATRIX.md](testing/BUTTON_TEST_MATRIX.md), [FORM_TEST_MATRIX.md](testing/FORM_TEST_MATRIX.md) |
| 7 | Test cases | 2,159: 613 rule tests, 1,523 browser checks, 23 on the phone |
| 8 | Passed | 2,159 |
| 9 | Failed | 0 at the end. Failures on the way: see below |
| 10 | Blocked | See "What was not tested" |
| 11 | Defects found | 24 (V42 to V65): [DEFECT_REGISTER.md](testing/DEFECT_REGISTER.md) |
| 12 | Defects repaired | 24. 23 have a test that would notice them again; V63 is a sentence on a page |
| 13 | Defects left | None known. Limits of the program are listed below |
| 14 | Security | Found and repaired: no automatic sign-out with an open page (V59), the wrong person in the audit log (V61), a message that showed who is a patient (V65). Attacks with foreign records, scripts, SQL, files and copied cookies were refused: [SECURITY_RELIABILITY_REPORT.md](testing/SECURITY_RELIABILITY_REPORT.md) |
| 15 | Speed | With 40,000 patients: 229 pages, none above one second once they had been opened before (the first opening of the audit log took 1.6 s). 100 people at once without a pause: 80 pages a second, half of them within 1.0 s, 95 of 100 within 3.1 s, none refused |
| 16 | Database | 75 checks of relations, sums, beds and stock without a difference; ten cases of several people at the same moment; loss of the database and a crash while paying: [DATABASE_INTEGRITY_REPORT.md](testing/DATABASE_INTEGRITY_REPORT.md) |
| 17 | Assistant | 131 rule tests, 123 checks with the language model, 8 for other languages, 4 without the model: [CHATBOT_QA_REPORT.md](testing/CHATBOT_QA_REPORT.md) |
| 18 | Pictures | Three new pictures of the running program with invented people. The others were not taken again: their pages did not change visibly |
| 19 | Documents | 14 test reports, defect register, requirements, tracing matrix, page directory, 27 module guides and 11 role guides |
| 20 | Readiness | Suitable for a trial with invented or parallel data. **Not released for patients** |

## Severity of the defects

| Class of the brief | In the register | Found | Repaired |
|---|---|---|---|
| P0, unusable or loss of data on a large scale | – | 0 | – |
| P1 | High | 8 | 8 |
| P2 | Medium | 10 | 10 |
| P3 | Low | 6 | 6 |

The most serious ones appeared only when **several people worked at the same moment**: one bed for four patients, one theatre twice, wrong stock, lost allergies. Others: an authorised imaging report could still be changed; the automatic sign-out never came while a page was open.

## Checklist

| Item | State |
|---|---|
| Every address opened or asked for | **PASSED**, 870 of 871 with success. The message address of the payment providers was tested with wrong messages when opened as a page; real messages arrive as a form and were tested with a simulated provider |
| Every saving action | **PASSED**, 417 of 417 were accepted at least once. For 167 the audit entry was read by the crawler; for the others the suites check the outcomes they name, but not every one of them has a check of its own |
| Buttons and forms | **PASSED**. 222 different forms sent: 167 saved, 55 refused the made-up values with a reason. One button that the crawler could not reach was pressed in `remaining.js` |
| Roles | **PASSED** for eleven roles and visitors. Staff, the twelfth role, was tested as one person in `trial.js`, not address by address |
| Workflows across modules | **PASSED** |
| Reports | **PASSED**: figures and rows of 44 reports against a second calculation. Charts and the text of PDF files were only looked at |
| Interfaces | **PASSED** with simulated partners; **REQUIRES EXTERNAL VALIDATION** |
| Assistant | **PASSED** |
| Security | **PASSED** for the attacks tried; **REQUIRES EXTERNAL VALIDATION** |
| Clinical rules, triage scales, medicine data | Technically **PASSED**; **REQUIRES CLINICAL APPROVAL** |
| Accessibility | **PASSED** for automatic rules in the eleven roles, single records and colour themes; people with a screen reader: **NOT TESTED** |

## What was run when

The suites ran one after the other on 25 December. During the last runs three repairs were made: V63 (a text), V64 (names of report columns, headings of PDF files) and V65 (a message on a page of the portal). After them the rule tests and the suites that touch these places were run again: reports, all comparisons of figures, records, actions, portal, security, sign-in, mobile interface. The other suites, the crawl through all pages, the screens and the accessibility check were **not** run a second time after these three repairs. All times: [FINAL_REGRESSION_REPORT.md](testing/FINAL_REGRESSION_REPORT.md).

**Failures on the way that were not faults of the program:**

- A theme check reported success for "0 pages" because of a wrong setting. The test now fails when it looks at nothing; repeated, 232 pages passed.
- Suites disturbed each other: a request for help that one had left open, an appointment at the same time from the run before, a patient with a confidential chart, an invented hospital the crawler had given to the administrator.
- Expectations changed: deleting the conversations with the assistant leaves those with an open request for help, as the program announces, and the test now expects exactly these; in the medication suite the second nurse is a different person, as the rule demands.
- The phone run was cut off by a time limit after 22 steps. The last step passed in a second run.

## What was not tested

| What | State |
|---|---|
| Firefox | **BLOCKED:** not installed, download not approved |
| Safari, iPhone, real telephones and tablets | **BLOCKED:** no device |
| Real analysers, image archives, payment providers, insurers, sign-in providers, mail and text messages | **REQUIRES EXTERNAL VALIDATION** |
| AU Core conformance | **NOT TESTED:** the validator was not downloaded |
| Several servers, network of a hospital, longer operation | **NOT TESTED** |
| Attack by a professional tester | **REQUIRES EXTERNAL VALIDATION** |
| Medicine data and rules, triage scales, translations | **REQUIRES CLINICAL APPROVAL** |

## Known limits

- Reports show the money for medicines on the day of the bill, not on the day of the payment.
- Existing databases are not corrected. Records saved wrongly before a repair stay as they are.
- Passwords do not expire. This is on purpose; the page no longer says otherwise.
- Many checks prove that a step works with sensible values, not with every combination.

## Before real patients

1. Clinical approval of rules, scales and medicine data: [checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md).
2. A security test by an independent company.
3. A test with each real partner and device.
4. Acceptance by the users: [UAT](testing/UAT.md), and a trial in one ward.
5. A restore from a backup, practised by the hospital on its own computer.
