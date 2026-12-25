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

V27 to V41 were found on 25 December 2026, after the release of 2.2.

Open defects known to the developer: **none**. Known limits are not defects and are listed in the [PRD](../reference/PRD.md#30-known-limitations).
