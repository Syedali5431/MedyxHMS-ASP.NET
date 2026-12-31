# Final report of the complete quality check

> 27 December 2026, second complete check. **This is an internal QA verification report, not an independent certification.** The same party that repaired the program also tested it. Everything ran on test copies with invented patients. No test ran on the live system.

**Result:** on the final program 676 rule tests and 1,822 browser and phone checks passed, 0 failed. 13 defects were found and repaired (2 high, 4 medium, 7 low). No known defect is open. **The program is not declared ready for production:** clinical approval, an independent security test, real partners and an acceptance by the users are missing.

The first complete check of 25 December found 24 defects (V42 to V65). Its results are summed up in [COMPLETE_TEST_REPORT.md](COMPLETE_TEST_REPORT.md).

| No. | Item | Result |
|---|---|---|
| 1 | Application version | MedyxHMS 2.2 with the repairs V1 to V79 |
| 2 | Test environment | One computer, SQL Server Express, .NET 8, Chrome, Edge and Firefox, an emulated Android phone: [QA_ENVIRONMENT.md](testing/QA_ENVIRONMENT.md) |
| 3 | Source commit | Branch `qa/second-complete-check`, program of commit `1849a85`. State before the check: `9aa5839`, [QA_BASELINE.md](testing/QA_BASELINE.md) |
| 4 | Modules | 37 in the requirements document, 93 parts in the program: [COMPLETE_MODULE_TEST_MATRIX.md](testing/COMPLETE_MODULE_TEST_MATRIX.md) |
| 5 | Pages | 877 addresses: 458 that open or download something, 419 that save: [COMPLETE_PAGE_INVENTORY.md](testing/COMPLETE_PAGE_INVENTORY.md) |
| 6 | Controls | 3,388 buttons, 10,916 links, 2,536 forms and 6,625 fields on the opened pages, counted again for every role: [BUTTON_TEST_MATRIX.md](testing/BUTTON_TEST_MATRIX.md), [FORM_TEST_MATRIX.md](testing/FORM_TEST_MATRIX.md) |
| 7 | Test cases | 2,498: 676 rule tests, 1,570 checks in Chrome, 148 in Firefox, 81 in Edge, 23 on the phone |
| 8 | Passed | 2,498 |
| 9 | Failed | 0 at the end. Failures on the way: see below |
| 10 | Blocked | See "What was not tested" |
| 11 | Defects found | 13 (V67 to V79): [DEFECT_REGISTER.md](testing/DEFECT_REGISTER.md) |
| 12 | Defects repaired | 13, each with a test that would notice it again |
| 13 | Defects left | None known. Limits of the program are listed below |
| 14 | Security | Found and repaired: private messages of staff could be read with a forged number (V71), a link of another hospital could be removed (V69), the key of the second sign-in step changed (V67). Attacks with foreign records, odd values, scripts, SQL, files and copied cookies were refused: [SECURITY_RELIABILITY_REPORT.md](testing/SECURITY_RELIABILITY_REPORT.md) |
| 15 | Speed | With 40,000 patients: 230 pages, none above one second once they had been opened before (the first opening of the audit log took 1.4 s). 100 people at once without a pause: 75 pages a second, half of them within 1.0 s, 95 of 100 within 3.3 s, none refused |
| 16 | Database | 75 checks of relations, sums, beds and stock without a difference, before and after the tests; ten cases of several people at the same moment; deletions keep the records of patients; loss of the database and a crash while paying: [DATABASE_INTEGRITY_REPORT.md](testing/DATABASE_INTEGRITY_REPORT.md) |
| 17 | Assistant | 131 rule tests, 123 checks with the language model, 8 for other languages, 4 without the model: [CHATBOT_QA_REPORT.md](testing/CHATBOT_QA_REPORT.md) |
| 18 | Pictures | 164 pictures of the running program with invented people. They were taken on 26 December and not again: the repairs do not visibly change these pages |
| 19 | Documents | Test reports, defect register, requirements, tracing matrix, page directory, 27 module guides, 11 role guides, Word manual |
| 20 | Readiness | Suitable for a demonstration and a trial with invented or parallel data. **Not released for patients** |

## Severity of the defects

| Class of the brief | In the register | Found | Repaired |
|---|---|---|---|
| P0, safety of patients or data exposed | High | 2 (V71, V77) | 2 |
| P1, essential workflow broken | High | 0 | – |
| P2 | Medium | 4 | 4 |
| P3 | Low | 7 | 7 |

- **V77:** deleting a laboratory or imaging test from the list deleted all results of that test, of every patient in every hospital, without a warning. A test that has been used is now switched off instead.
- **V71:** an employee could read a private message of other people by naming its number in an answer.

Both had been in the program for a long time. The first check missed them, because it asked whether an action works, not what else it changes. That gap is closed by the new suites: `foreign-records.js`, `deletions.js`, `messages.js`, `odd-values.js` and `empty.js`.

**Results that were deleted in this way before the repair do not come back.** A hospital that has deleted tests from its list should compare with an older backup.

## Checklist

| Item | State |
|---|---|
| Every address opened or asked for | **PASSED**, 457 of 458 that open something answered with success. The last one is the message address of the payment providers opened as a page; real messages arrive as a form and were tested with a simulated provider |
| Every saving action | **PASSED**, 419 of 419 were accepted at least once. For 166 the crawler read the audit entry; for the others the suites check the outcomes they name, but not every one of them has a check of its own |
| Buttons and forms | **PASSED**. 202 different forms sent: 166 saved, 36 refused the made-up values with a reason. One button that the crawler could not reach was pressed in `remaining.js` |
| Odd values | **PASSED**: eleven kinds of wrong values in 770 addresses, about 7,200 requests, no server error |
| Roles | **PASSED** for eleven roles and visitors. Staff, the twelfth role, was tested as one person in `trial.js`, not address by address |
| Separation of hospitals | **PASSED**: 341 saving actions with the numbers of records of other hospitals, about 24,000 requests; no record of theirs changed |
| Workflows across modules | **PASSED** in Chrome, Firefox and Edge |
| Reports | **PASSED**: figures and rows of 44 reports against a second calculation. Charts and the text of PDF files were only looked at |
| Empty hospital | **PASSED**: every page on a database without any records |
| Interfaces | **PASSED** with simulated partners; **REQUIRES EXTERNAL VALIDATION**. A sample of 305 resources met AU Core 2.0.0 without an error; this is no certificate |
| Assistant | **PASSED** |
| Security | **PASSED** for the attacks tried; **REQUIRES EXTERNAL VALIDATION** |
| Clinical rules, triage scales, medicine data | Technically **PASSED**; **REQUIRES CLINICAL APPROVAL** |
| Accessibility | **PASSED** for automatic rules on 710 pages in the eleven roles, single records and colour themes; people with a screen reader: **NOT TESTED** |

## What was run when

The final runs were made on 27 December on new databases. During them one more fault was found and repaired: V79, one line in the upload of quality documents. After it the rule tests, all actions, messages, deletions, triage scale, sign-in, the interface of the phone, Firefox, Edge, the phone and the speed were run on the repaired program. The other suites, among them the crawl through all pages for five of the eleven roles, were **not** run a second time after this one line. All times: [FINAL_REGRESSION_REPORT.md](testing/FINAL_REGRESSION_REPORT.md).

**Failures on the way that were not faults of the program:**

- The new test with foreign records first reported success although it had tried nothing, because of a wrong setting. It now fails when no request was accepted.
- One repair (V69) at first hid the codes of medicines in the FHIR interface and would have hidden links of other hospitals from the safety check. The rule tests noticed it; it was corrected and has a test.
- The comparison of all relations failed after the test that writes extreme records on purpose. It now runs before it.
- Firefox could not sign in as administrator, because the test copy did not have the key of the second step. Repeated with the key.
- Two groups of tests were stopped by mistake and repeated.
- The emulated phone closed the app at the moment it was started again. With a short pause the same steps passed. The phone was therefore run in two parts.
- The first measurement of all pages had one above a second, the audit log. The second measurement had none.

## What was not tested

| What | State |
|---|---|
| Safari, iPhone, real telephones and tablets | **BLOCKED:** no device |
| Real analysers, image archives, payment providers, insurers, sign-in providers, mail and text messages | **REQUIRES EXTERNAL VALIDATION** |
| All suites in Firefox | Eight suites were repeated in Firefox and four in Edge. All others ran in Chrome only; the wider Firefox run of 26 December: [FIREFOX_AU_CORE_REPORT.md](testing/FIREFOX_AU_CORE_REPORT.md) |
| Several servers, network of a hospital, longer operation | **NOT TESTED** |
| Attack by a professional tester | **REQUIRES EXTERNAL VALIDATION** |
| Medicine data and rules, triage scales, translations | **REQUIRES CLINICAL APPROVAL** |

## Known limits

- Reports show the money for medicines on the day of the bill, not on the day of the payment.
- Existing databases are not corrected. Records saved or deleted wrongly before a repair stay as they are.
- Passwords do not expire. This is on purpose.
- Many checks prove that a step works with sensible values, not with every combination.

## Before real patients

1. Clinical approval of rules, scales and medicine data: [checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md).
2. A security test by an independent company.
3. A test with each real partner and device.
4. Acceptance by the users: [UAT](testing/UAT.md), and a trial in one ward.
5. A restore from a backup, practised by the hospital on its own computer.
