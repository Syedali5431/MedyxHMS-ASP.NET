# Defect register, version 2.2

Defects found on 24 December 2026 while auditing 2.1 and building 2.2. Those of version 2.1 (R1 to R16): [REGRESSION_TEST_REPORT.md](REGRESSION_TEST_REPORT.md). Cause and repair: [BUG_FIX_REPORT.md](BUG_FIX_REPORT.md).

Severity: **high** = danger for patients, money or privacy; **medium** = wrong or misleading; **low** = inconvenient.

| No. | Defect | Found by | In | Severity | State | Guarded by |
|---|---|---|---|---|---|---|
| V1 | Patients could see laboratory and imaging results that nobody had signed | Reading the code | 2.1 | High | Fixed | `ReleasedResultsTests`, `mobile-api.js` |
| V2 | One administrator could change the triage scale alone, without a trace | Audit | 2.1 | High | Fixed | `TriageScaleTests`, `triage-scale.js` |
| V3 | The bill of a hospital stay left out charges that were added by hand | Comparing figures | 2.1 | High | Fixed | `MoneyRulesTests`, `figures.js` |
| V4 | A part-paid bill of a stay was shown as unpaid | Comparing figures | 2.1 | High | Fixed | `MoneyRulesTests`, `figures.js` |
| V5 | The bill of admission 1 could be taken for that of admission 12 | Reading the code | 2.1 | High | Fixed | `MoneyRulesTests` |
| V6 | A salary could be negative or be marked as paid twice | Reading the code | 2.1 | Medium | Fixed | `MoneyRulesTests` |
| V7 | Failed payments would have counted as income in transaction reports | Reading the code | 2.1 | Medium | Fixed | `figures.js` |
| V8 | An old report service returned made-up figures. No page used it | Audit | 2.1 | Medium | Removed | `ReportServiceTests` |
| V9 | FHIR: a dose without a number was sent as an empty quantity | Firely validator | 2.1 | Medium | Fixed | `FhirTests` |
| V10 | Assistant: repairing typing errors changed short, correct words | Question set | 2.1 | Low | Fixed | `ParaphraseTests` |
| V11 | Unsigned token of an identity provider accepted | Attack test | new part | High | Fixed before release | `sso.js` |
| V12 | Error page when the identity provider cannot be reached | Test | new part | Medium | Fixed before release | `sso.js` |
| V13 | App gave no reason when a session had ended | Phone test | new part | Low | Fixed before release | `android.js` |
| V14 | Every form with a "maximum length" field answered with an error page after the languages were added | `records.js` in the final round | new part | High | Fixed before release | `LanguageTests` (every field of every form), `records.js` |
| V15 | Doctors, nurses and general staff could read the leave requests with reasons, balances and attendance of everybody; general staff also all salaries | Writing the staff work flow test | 2.1 | High | Fixed | `staff.js` |
| V16 | Doctors, nurses and general staff could write the attendance of others and check in for another day | `staff.js` | 2.1 | Medium | Fixed | `staff.js` |
| V17 | Until an administrator had chosen the roles, the front desk and others could open reports with salaries, sign-ins, diagnoses and results | `staff.js` | 2.1 | High | Fixed | `staff.js` |
| V18 | The same days of leave could be asked for twice, and two approvals at the same moment took the days twice | Reading the code | 2.1 | Medium | Fixed | `LeaveRulesTests`, `staff.js` |
| V19 | Leave without dates was saved for today | `staff.js` | 2.1 | Medium | Fixed | `staff.js` |
| V20 | Too long texts or too large numbers led to an error page on five forms (beds, ambulances, theatre blocks, purchase bills, vital signs) | `inputs.js` | 2.1 | Medium | Fixed for all forms | `RefusedInputTests`, `inputs.js` |
| V21 | A double click could send older forms twice (patient, appointment, bill) | Reading the code | 2.1 | Medium | Fixed for all forms | `inputs.js` |
| V22 | The error page showed instructions for developers | Reading the code | 2.1 | Low | Fixed | – |
| V23 | Assistant: "patient fell out of bed" led to the steps for vital signs instead of the incident report | `assistant-offline.js` with the model | new part | Medium | Fixed before release | `ParaphraseTests` |
| V24 | An ambulance could be saved without a number | Every-button run | 2.1 | Low | Fixed | `inputs.js` |
| V25 | Three links led nowhere: a confidential patient in the list of the front desk, "Book an appointment" for nurses, notices about deleted appointments | Every-button run | 2.1 | Low | Fixed | `permissions.js` |
| V26 | Check boxes touched their labels | Looking at the pictures | 2.1 | Low | Fixed | – |
| V27 | The portal could open the record of another patient, when the number of the account equalled a patient number | Walking the trial checklists | 1.x | High | Fixed | `PortalOwnRecordTests`, `trial.js` |
| V28 | A patient could not be discharged in the minute of the admission | Walking the trial checklists | 2.1 | Low | Fixed | `trial.js` |
| V29 | Pharmacists may add and change medicines, but saw no button for it | Walking the trial checklists | 2.1 | Medium | Fixed | `trial.js` |
| V30 | After a refused user name, e-mail or employee number the staff form showed no roles any more | Walking the trial checklists | 1.x | Medium | Fixed | `trial.js` |
| V31 | Occupancy report: in the 30-day average a bed counted twice on a day when one patient left it and the next one took it, so the figure could exceed 100%; closed beds counted too | Comparing the report figures with the database | 2.0 | Medium | Fixed | `ReportFiguresTests`, `figures-reports.js` |
| V32 | Patient portal: the page of a bill with a long number scrolled sideways on a narrow phone | `accessibility.js` with the new database | 2.1 | Low | Fixed | `accessibility.js` |
| V33 | Financial report: "Outstanding" left out unpaid pharmacy bills, although "Billed" contains them | Comparing the report figures with the database | 2.0 | Medium | Fixed | `ReportFiguresTests`, `figures-reports.js` |
| V34 | On a phone or narrow window staff could not open the menu: its button waited outside the screen together with the menu. Opened by other means it would have shown icons without names, and its hidden links took the keyboard focus | Accessibility check of the new pages at 320 px | before 2.0 | High | Fixed | `menu.js` |
| V35 | User log: with more than 5,000 records in the period, the numbers of sign-ins, failed sign-ins and users counted only the latest 5,000, without a word about it. The e-mail and SMS log had the same limit | Comparing every row of the reports with the database | before 2.0 | High | Fixed | `ReportFiguresTests`, `figures-rows.js` |
| V36 | User log: wrong two-step codes and sign-outs of the mobile app were missing, refused sign-ins did not count as failed, and some events showed internal codes | Comparing every row of the reports with the database | 2.1 | Medium | Fixed | `ReportFiguresTests`, `figures-rows.js` |
| V37 | Department report: the work of a closed department was in the figures above the table but not in the table, so the table did not add up | Comparing every row of the reports with the database | before 2.0 | Medium | Fixed | `ReportFiguresTests`, `figures-rows.js` |
| V38 | Staff attendance report: the attendance rate above the table left out half days that are stored as "Half Day" | Comparing every row of the reports with the database | before 2.0 | Low | Fixed | `ReportFiguresTests`, `figures-rows.js` |
| V39 | Occupancy report for a past day: after a transfer the patient was shown in the new ward instead of the ward they lay in on that day | Comparing every row of the reports with the database | before 2.0 | Medium | Fixed | `ReportFiguresTests`, `figures-rows.js` |
| V40 | A consultation marked as paid when it was recorded made a bill that said "Unpaid" with the whole fee both paid and owed; no payment was booked, so the income reports missed the money | Following the figures of the reports back to the forms | before 2.0 | High | Fixed | `workflows.js` 6a, `BillingVisitTests` |
| V41 | After the bill of a consultation was paid, the visit still said "Pending", so the OPD report showed too many open fees; the status could also be set to "Paid" without a payment | Following the figures of the reports back to the forms | before 2.0 | Medium | Fixed | `workflows.js` 6a, `BillingVisitTests` |
| V42 | Beds and admissions: when several people admitted patients at the same moment, one bed took four patients, and one patient was admitted three times | `concurrency.js` | before 2.0 | High | Fixed | `concurrency.js` |
| V43 | The same time of a doctor was booked four times, and one theatre twice, when people booked at the same moment | `concurrency.js` | before 2.0 | High | Fixed | `concurrency.js` |
| V44 | Medicine and supplies: with several uses at the same moment the stock was wrong. 25 in stock, 60 given out, 15 left | `concurrency.js` | before 2.0 | High | Fixed | `concurrency.js` |
| V45 | Two people had the same record open: the second one to save removed what the first had saved, for example a new allergy | `concurrency.js` | before 2.0 | High | Fixed | `SameMomentTests`, `concurrency.js` |
| V46 | A form sent several times over a slow network could be saved several times | `concurrency.js` | 2.1 | Medium | Fixed | `SameMomentTests`, `concurrency.js` |
| V47 | An ambulance that was away could be sent out again; one left four times at the same moment | `concurrency.js` | before 2.0 | Medium | Fixed | `concurrency.js` |
| V48 | While the database was away, the browser showed an empty error instead of a page | `reliability.js` | before 2.0 | Medium | Fixed | `PlainErrorPageTests`, `reliability.js` |
| V49 | `/health` said that all is well while the database was away | `reliability.js` | before 2.0 | Medium | Fixed | `reliability.js` |
| V50 | A payment for a pharmacy bill could not be recorded anywhere, so an unpaid bill stayed unpaid | Comparing the reports | before 2.0 | Medium | Fixed | `PharmacyBillPaymentTests`, `concurrency.js` |
| V51 | On a tablet held upright, pages of administrators and the portal scrolled sideways, and an amount in the portal ran into the next box | `screens.js` | before 2.0 | Low | Fixed | `screens.js` |
| V52 | Doctors were offered three forms of an imaging examination that only radiology staff may use; the answer was a refusal | Every-button run | 2.1 | Low | Fixed | `everything.js` |
| V53 | Demo data: seven beds were taken without a patient, and three pharmacy bills did not equal their medicines | `integrity.js` | before 2.0 | Low | Fixed | `integrity.js` |
| V54 | On two payment forms (pharmacy bill, bill of a supplier) a second click while the first was on its way sent the form again; the server then had to stop it | `actions.js` | 2.1 | Medium | Fixed | `actions.js` (fails with the old script: sent 2 times) |
| V55 | Website bookings: a state that does not exist was refused, but the message was shown as a success | `actions.js` | before 2.0 | Low | Fixed | `actions.js` |
| V56 | The edit page of a laboratory or imaging result offered states that no list knows ("Pending", "InProgress"). Saving a note on an open order took it out of the lists and counters of waiting work | Reading the code of actions no test had used | before 2.0 | High | Fixed | `ResultStateTests`, `actions.js` |
| V57 | An authorised imaging report could still be changed, given another picture or deleted by every role with access to imaging, and stayed marked as authorised | Reading the code of actions no test had used | 2.1 | High | Fixed | `ResultStateTests`, `actions.js` |
| V58 | A patient could be put in two beds; a transfer reached a bed that needs an administrator's approval without it; after the transfer of an emergency patient the new bed stayed taken when the visit ended | Reading the code of actions no test had used | before 2.0 | High | Fixed | `BedServiceTests`, `actions.js` |
| V59 | The automatic sign-out after a time without activity never came while a page was open: the page asks for new notices every minute, and each question prolonged the sign-in | Comparing the report texts with the tests | before 2.0 | High | Fixed | `sessions.js`, `SignInRuleTests` |
| V60 | An administrator could not set the password of a member of staff in the staff list: the form was refused without a reason, the key button led to a refusal, and the promised change at the next sign-in was not asked for. Password Mgmt worked | `sessions.js` | before 2.0 | Medium | Fixed | `actions.js`, `SignInRuleTests` |
| V61 | The audit log named the changed member of staff, not the administrator, as the person who changed a staff record, role or password | Reading the code after V60 | before 2.0 | Medium | Fixed | `sessions.js` |
| V62 | In Excel files a text that begins with an apostrophe, for example the name 't Hooft, lost it | `figures-rows.js` after the crawler had entered such a text | before 2.0 | Low | Fixed | `ExcelTextTests`, `figures-rows.js` |
| V63 | The page for setting a staff password promised rules the program does not have: expiry after 90 days and no repeat of the last five passwords | Looking at the new screenshot | before 2.0 | Low | Fixed: the page names the real rules | Looked at in the program |
| V64 | A report template with a column name (or title) of several thousand characters could be saved. Its PDF file then ended with a server error 500 | Records suite, after the test with endless texts | before 2.0 | Medium | Fixed: names up to 100 characters; headings of all PDF files are shortened | `PdfFileTests`, `records.js` |
| V65 | On the page for a new portal password a wrong link was refused with other words when the address had an account. A stranger could find out who is a patient | Checking the addresses without a test | before 2.0 | Medium | Fixed: the same words in both cases | `remaining.js` |
| V66 | Around midnight an open dose was missing on the medication chart: the ward list counted a late dose of yesterday, but its link led to today's chart without it. The same happened shortly before midnight with a dose due just after it | A test that ran at 23:56 | before 2.0 | High | Fixed: today's chart shows open doses of the last 24 hours and those that can be recorded already, with their date | `ClinicalSafetyTests`, `medication-safety.js` |
| V67 | Setting up the second step of the sign-in: every request of the page made a new key. When the page was loaded twice, the code from the phone did not fit | Reading the code, then `sessions.js` | before 2.0 | Medium | Fixed | `TwoStepSetupTests`, `sessions.js` |
| V68 | The same page could end with a server error when the code was missing, and refused a code typed with a space ("123 456") | `TwoStepSetupTests` | before 2.0 | Low | Fixed | `TwoStepSetupTests` |
| V69 | A pharmacist could remove the link between a medicine of another hospital and the reference data, by its number. The safety check of that hospital then missed the medicine | Reading the code | 2.1 | Medium | Fixed | `TwoStepSetupTests` (records below a hospital), `foreign-records.js` |
| V70 | The form for a new account, sent empty, ended with a server error | `odd-values.js` | before 2.0 | Low | Fixed | `odd-values.js` |
| V71 | Messages between staff: with the number of a message as "answer to", any signed-in employee could read a private message of other people | Reading the code, then `messages.js` | before 2.0 | High | Fixed; answers saved before do not show it either | `messages.js`, `StaffMessageTests` |
| V72 | When one person deleted an announcement, it disappeared for all staff. It stayed "unread" for everybody for ever | `messages.js` | before 2.0 | Medium | Fixed: each person has marks of their own | `messages.js`, `StaffMessageTests` |
| V73 | The list of colleagues for a message contained patients; an empty message was saved or refused without a reason | `messages.js` | before 2.0 | Low | Fixed | `messages.js` |
| V74 | About 40 addresses answered with a server error when a tick box held another word or a date lay at the edge of the calendar (years 1 or 9999) | `odd-values.js` | before 2.0 | Low | Fixed at one place for the whole program | `odd-values.js`, `StaffMessageTests` |
| V75 | New ambulance trips, vehicles, births, deaths, insurers, messages and columns of a report could end with a server error when the number of the record was forged; so did editing an appointment that does not exist | `odd-values.js` | before 2.0 | Low | Fixed | `odd-values.js` |
| V76 | Page numbers and periods of many digits ended with a server error in the public web pages, the assistant and the list of expiring medicines | `odd-values.js` | before 2.0 | Low | Fixed: limits | `odd-values.js` |
| V77 | **Deleting a laboratory or imaging test from the list deleted all results of that test, of every patient and every hospital, signed ones too, without a warning** | `foreign-records.js` | before 2.0 | High | Fixed: a test that has been used is switched off instead | `deletions.js`, `DeletionKeepsRecordsTests`, `foreign-records.js` |
| V78 | Any doctor or employee could delete an outpatient visit with diagnosis and notes. Their text and the history of the notes were lost | Reading every deletion after V77 | before 2.0 | Medium | Fixed: only an administrator, and the audit log keeps the text | `deletions.js` |
| V79 | A quality document without any version, as in the demo data, could not get a file: uploading one ended with a server error | `actions.js` on a database with the clinical demo data | before 2.0 | Low | Fixed | `actions.js` |
| V80 | Blood could be issued without comparing the blood group of the patient, and with the cross-match still pending; the program also knew no bag numbers and no expiry dates | Reading the code for the comparison with other hospital systems | before 2.0 | High | Fixed | `BloodSafetyTests`, `blood-bank.js` |
| V81 | **A booking on the public website was put on the record of another person** when only the phone number or the e-mail was the same, for example in a family; closed records were used too | Reading the code for double records | before 2.0 | High | Fixed | `PatientIdentityTests` (names, not the website form itself) |
| V82 | The registration form put in a birth date of 30 years ago, also after an error message, where it replaced the date that had been typed. A wrong birth date was saved easily | Reading the page | before 2.0 | Medium | Fixed | `double-records.js` |
| V83 | The forms for stock items, laboratory tests, imaging tests, beds and leave types saved amounts below zero, for example a price of -5, which would have lowered a bill | `integrity.js` after `inputs.js` on the same database | before 2.0 | Medium | Fixed | `inputs.js` (searches the database after sending -5 everywhere) |
| V84 | **Hospital medicine orders stayed active after the discharge**, so patients who had left still appeared in the medicine round as overdue, and the old orders were active again at their next stay | Reading the code for the medicine comparison | 2.0 | High | Fixed | `MedicineReconciliationTests` (discharge, and orders left from before), `medicine-comparison.js` |
| V85 | Observations with a number of twenty digits, for example in the temperature, ended with a server error instead of a refusal. Nothing was saved. The same was possible for the transaction fee of a payment method | `odd-values.js` | before 2.0 | Low | Fixed | `RefusedInputTests`, `odd-values.js` |
| V86 | Sending the registration of a patient without any field ended with a server error. No person could do that with the page itself | `odd-values.js` | new part (V81, V82) | Low | Fixed before release | `odd-values.js` |
| V87 | Saving a count of controlled medicines without any number ended with a server error. No person could do that with the page itself. Nothing was saved | `odd-values.js`, `foreign-records.js` | new part (MD74) | Low | Fixed before release | `odd-values.js` |
| V88 | The form that places an order set was sent without its security token, so the program refused it and no set could be placed. Nothing was saved | `order-sets.js` | new part (MD75) | High | Fixed before release | `order-sets.js` |

V66 was found on 26 December 2026 during the test with Firefox.

V27 to V65 were found on 25 December 2026, after the release of 2.2; V42 to V65 in the first complete quality check. V42 to V47 were proven on the old program (8 of 9 cases failed) and pass on the repaired one. V54 and V59 to V61 were proven on the old program too.

V67 to V79 were found on 26 and 27 December 2026 in the second complete check, V80 to V88 on 30 December 2026. V69, V71 to V73, V77 and V78 were proven on the old program with the same tests that pass now.

In the scale P0 to P3 of the quality brief: P0: V71 (private text shown) and V77 (loss of results), all other high ones = P1, medium = P2, low = P3. Steps to repeat a defect are the steps of the test named in the last column; the expected result is the name of the test case.

Open defects known to the developer: **none**. Known limits are not defects and are listed in the [PRD](../reference/PRD.md#30-known-limitations).
