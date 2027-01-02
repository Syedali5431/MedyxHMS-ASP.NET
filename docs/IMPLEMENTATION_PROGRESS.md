# Second complete quality check

Branch `qa/second-complete-check`, 27 December 2026. Done.

- **Work:** 13 defects repaired (V67 to V79), five new browser suites, three new groups of rule tests, one new table (`InternalMessageStates`, made by the program itself when it starts).
- **Tests:** 676 rule tests, 1,822 browser and phone checks: [report](FINAL_QA_CERTIFICATION_REPORT.md).
- **Open:** clinical approval, independent security test, real partners and devices, acceptance by the users.

# Progress of version 2.2

Branch `feature/v2.2-completion`, 24 December 2026. Merged into `main` on the same day.

| Stage | State | Work | Tests | Open |
|---|---|---|---|---|
| 1 Audit | Done | [Audit](audit/COMPLETE_SYSTEM_AUDIT.md), [matrix](audit/FEATURE_VERIFICATION_MATRIX.md), [baseline](audit/BASELINE_TEST_RESULTS.md) | 431 unit, 611 browser on 2.1 | – |
| 2 Defects | Done | [Register](testing/DEFECT_REGISTER.md), [repairs](testing/BUG_FIX_REPORT.md) | With a test where practical, see the register | – |
| 3 Clinical safety | Technical part done | Triage scale with versions, release of results | [Report](testing/CLINICAL_SAFETY_TEST_REPORT.md) | **Blocked:** licensed medicine data, [clinical approval](clinical/CLINICAL_APPROVAL_CHECKLIST.md) |
| 4 Interfaces | Technical part done | FHIR checked with the R4 definitions; acceptance steps | [FHIR](integrations/FHIR_CONFORMANCE_REPORT.md), [analysers](integrations/LAB_INTEGRATION_VERIFICATION.md), [archive](integrations/PACS_INTEGRATION_VERIFICATION.md) | **Blocked:** real devices and partners; AU Core |
| 5 Payments, insurance | Technical part done | Bills, salaries and reports corrected and compared | [Payments](finance/PAYMENT_VERIFICATION_REPORT.md), [insurance](finance/INSURANCE_VERIFICATION_REPORT.md) | **Blocked:** accounts and agreements |
| 6 Single sign-on | Done | OpenID Connect | [Report](testing/SSO_TEST_REPORT.md) | Test with a real provider |
| 7 Mobile | Android done | Interface and app | [Report](testing/MOBILE_TEST_REPORT.md) | Real phones; **blocked:** iOS (Mac, account) |
| 8 Assistant | Done | Better choice of the topic | [Report](ai/CHATBOT_IMPROVEMENT_REPORT.md) | Measure with real questions |
| 9 Languages | Technical part done | Spanish, French, Arabic for portal and main pages | [Status](localization/TRANSLATION_STATUS.md) | **Blocked:** review by speakers and doctors |
| 10 Backups | Done | Schedule, retention, notice, restore | [Report](testing/RESTORE_TEST_REPORT.md) | Practice by the hospital |
| 11 Security, load, accessibility | Done | – | [Security](security/SECURITY_TEST_REPORT.md), [load](performance/LOAD_TEST_REPORT.md), [accessibility](accessibility/ACCESSIBILITY_VERIFICATION.md) | Independent test; screen readers |
| 12 Every page and role | Done | – | [Regression](testing/REGRESSION_TEST_REPORT.md), [pages](testing/PAGE_TEST_MATRIX.md), [roles](testing/ROLE_PERMISSION_TESTS.md) | – |
| 13 Pictures | Done | [Screenshots](screenshots) of the running program | – | – |
| 14 Guides, PRD | Done | MD62 to MD68 | Links checked | – |
| 15 Final check | Done | [Report](FINAL_IMPLEMENTATION_REPORT_V2_2.md) | – | – |

**Database:** 4 new tables (`MobileSessions`, `TriageScaleVersions`, `UserLanguages`, `TranslationApprovals`) and new settings; no existing table changed.

# Progress of version 2.1

Branch `feature/v2.1-remaining-features`. Updated after each stage.

## Stage 1: baseline (done)
- **Work:** every item MD1 to MD49 checked in the code. Result: [IMPLEMENTATION_GAP_ANALYSIS_V2_1.md](IMPLEMENTATION_GAP_ANALYSIS_V2_1.md).
- **Tests:** 263 unit tests passed. Browser suites as listed there.

## Stage 2: medication safety (done, clinical approval open)
- **Work:** rules with versions, tests, approval by a second person, rollback; medicine reference import and links; allergy verification and history; two dose-recording faults fixed.
- **Files:** `Services/Clinical/RuleGovernanceService.cs`, `MedicineReferenceService.cs`, `DecisionSupportService*.cs`, `ChartService.cs`, `MedicationAdministrationService.cs`, `Models/Clinical/MedicationSafety.cs`, `Views/DecisionSupport`, `Views/MedicineReference`. 9 new tables, none changed.
- **Tests:** [MEDICATION_SAFETY_TESTS.md](testing/MEDICATION_SAFETY_TESTS.md).
- **Open:** a licensed medicine reference; clinical approval of every rule.

## Stage 3: FHIR (done, read-only)
- **Work:** 14 resource types, access for programs, capability statement, audit, limits.
- **Files:** `Controllers/Integration`, `Services/Integration`, `Models/Integration`, `Views/Integrations`. 1 new table.
- **Tests:** [FHIR_TEST_REPORT.md](testing/FHIR_TEST_REPORT.md).
- **Faults found on the way and fixed:** people signing in at the same moment could get an error page (database deadlock in `ConcurrentSessionService`); one person signing in on two devices at once could too (`AccountController`). Test: `tests/browser/sign-in-together.js`, 0 of 3 rounds before, all after.
- **Open:** AU Core conformance, SMART App Launch, partner agreements.

## Stage 4: laboratory analysers and PACS (done with simulated equipment)
- **Work:** message queue for HL7 v2, ASTM and CSV; network listener, folders, upload; code links, retry, list of open messages. PACS sign-in, patient check, series and previews.
- **Files:** `Services/Integration/AnalyserFormats.cs`, `LabDeviceService.cs`, `LabDeviceListener.cs`, `PacsService.cs`, `Controllers/Integration/LabDevicesController.cs`, `Views/LabDevices`, `Views/Integrations/Pacs.cshtml`. 4 new tables.
- **Tests:** [DIAGNOSTIC_INTEGRATION_TESTS.md](testing/DIAGNOSTIC_INTEGRATION_TESTS.md).
- **Open:** real equipment, live ASTM, vendor protocols, DICOM modality worklist.

## Stage 5: video consultations (done, tested on one computer)
- **Work:** own video room (browser to browser), consent, waiting room, time window, course, released summary and follow-up, portal page, STUN/TURN settings. Free status texts, missing audit entries and open access for all staff were removed.
- **Files:** `Services/Integration/TelemedicineService.cs`, `Controllers/LiveConsultationController.cs`, `Controllers/PatientPortal/VideoVisitsController.cs`, `Views/Shared/_VideoRoom.cshtml`, `wwwroot/js/video-room.js`. 1 new table.
- **Tests:** [TELEMEDICINE_TEST_REPORT.md](testing/TELEMEDICINE_TEST_REPORT.md).
- **Open:** calls over the internet need a TURN server of the hospital; iPhone and real cameras not tested.

## Stage 6: claims and portal payments (24 December 2026)

- **Done:** online payments on the provider's page, confirmed by the server, booked once, with review, refunds on record and statement comparison; claim files and answers per insurer with checks, resubmission and settlement on the bill.
- **Files:** `Services/Integration/OnlinePaymentService.cs`, `ClaimExchangeService.cs`, `Models/Integration/PaymentOrder.cs`, `ClaimExchange.cs`, `PaymentGatewayService.cs`, `BillingController`, `BillsController`, `ClaimsController`, `TpaController`, views, `Program.cs` (order of the content check).
- **Database:** 5 new tables (179 in all).
- **Tests:** payments 21, claims 10, unit 290, portal 24, security 72, clinical 55, operations 47, FHIR 24, analysers 22, video 27; all passed.
- **Remaining:** provider sandboxes and insurer formats need the hospital's accounts and agreements. See `docs/finance/` and `docs/testing/PAYMENT_TEST_REPORT.md`.

## Stage 7: help assistant (24 December 2026)

- **Done:** the local model finds the topic when words are not clear; limits for busy and slow models; "About this page"; help topics for all new pages (173 topics, 296 pages); a bank of 280 everyday questions with a floor in the unit tests.
- **Files:** `Services/Assistant/*`, `ChatbotService.cs`, `Help/*`, `tests/assistant/*`, `ParaphraseTests.cs`, `AssistantModelTests.cs`, `docs/ai/*`.
- **Tests:** unit 128, browser 123, without a model 4, languages 8; all passed. Everyday questions answered with the right topic: 46% before, 65% with the model.
- **Remaining:** about a third of loosely worded questions still need a second try. See `docs/ai/CHATBOT_EVALUATION_REPORT.md`.

## Stage 8: security, performance, accessibility (24 December 2026)

- **Done:** posted records limited to form fields; checks of insurance, vehicles, stock and insurers; scripts only with a one-time mark; all libraries local; lists paged by the database, patient search in forms, nine indexes; labels, colours for 22 themes, skip link, keyboard.
- **Files:** `Extensions/PostedRecordRules.cs`, `Paging.cs`, `Services/Implementations/ListIndexes.cs`, `Views/Shared/_Pager.cshtml`, `wwwroot/css/accessible-colours.css`, `wwwroot/lib`, list controllers, about 150 views.
- **Database:** nine indexes, no change of tables.
- **Tests:** unit 296; security 74, attack 18, permissions 3, keyboard 6, performance 3, accessibility on 294 pages; clinical 55, operations 47, portal 26, pages 9, payments 21, claims 10, FHIR 24, analysers 22, video 27, medication safety 23, reports 10, superadmin 13; all passed.
- **Reports:** [security](security/SECURITY_AUDIT_REPORT.md), [performance](performance/PERFORMANCE_TEST_REPORT.md), [accessibility](accessibility/ACCESSIBILITY_REPORT.md).
- **Remaining:** independent penetration test; screen reader tests; Firefox, Safari and real phones.

## Stage 9: every page, module and role (24 December 2026)

- **Done:** list of all 803 addresses read from the program; every page and saving action asked for as eleven roles and a visitor; every page opened, its buttons pressed and forms sent; workflows across departments; 16 faults found, repaired and guarded by tests (R1 to R16).
- **Files:** `BillingService.cs`, `BillingController.cs`, `AccountsApprovalController.cs`, `OPDController.cs`, `PatientController.cs`, `AppointmentController.cs`, `ConcurrentSessionService.cs`, `ReportService.cs`, `Extensions/SaveAudit.cs`, `SecurityHeadersMiddleware.cs`, 16 views and two style files; tests `roles.js`, `workflows.js`, `records.js`, `matrices.js`, `PageInventoryTests.cs`.
- **Database:** no change.
- **Tests and results:** [REGRESSION_TEST_REPORT.md](testing/REGRESSION_TEST_REPORT.md).
- **Remaining:** see "Not tested" in that report.

## Stage 10: pictures and guides (24 December 2026)

- **Done:** 138 pictures of the running program, 27 guides by module, 11 by role, function list, menu, page directory.
- **Files:** `docs/screenshots`, `docs/user-guides`, `docs/reference`, `tests/browser/screenshots.js`, `tests/browser/guides`.
- **Tests:** the guide builder stops when a picture or page is missing; it ended without a problem.

## Stage 11: PRD and technical documents (24 December 2026)

- **Done:** PRD with MD50 to MD63; traceability matrix checked by a script; six architecture documents; functionality, modules, README, runbook, index.
- **Files:** `docs/reference`, `docs/architecture`, `tests/browser/guides/traceability.js`.
- **Tests:** all links between the documents checked.

## Stage 12: final verification (24 December 2026)

- **Done:** clean build, rule tests, all browser suites, every page with every theme, large database, database scripts, new installation in an empty database (179 tables, 37 modules, no error in the log).
- **Report:** [FINAL_IMPLEMENTATION_REPORT_V2_1.md](FINAL_IMPLEMENTATION_REPORT_V2_1.md).

## After the release: checklists for the trial (25 December 2026)

- **Done:** one printable page per role for a trial with invented patients. Every step was walked in the program; this found four faults (V27 to V30), all repaired.
- **Files:** `docs/testing/trial`, `tests/browser/trial.js`, `tests/browser/guides/trial.js`, `PatientPortalService`, portal controllers, `StaffController`, `DischargeController`.
- **Tests:** rule tests 399; trial 35, portal 26, clinical 55, operations 47, staff 14, permissions 4.
- **Database:** no change.

## Database scripts and complete test run (25 December 2026)

- **Done:** the scripts create the complete database (183 tables, 230 foreign keys); before, 66 tables were added by the program at its first start. A new test database was made with them, and all tests were run on it.
- **Files:** `scripts/New-Database.sql`, `New-Database-Empty.sql`, `Create-Database.ps1` (new database under any name), `Update-DatabaseScripts.ps1` (keeps the scripts equal to the program), `Validate-DatabaseDeployment.ps1`; `ReportEngine`, three portal pages; `tests/browser/figures-reports.js`, `ReportFiguresTests`.
- **Found and repaired:** V31 to V33.
- **Tests:** rule tests 553, browser checks 955, phone 23 ([report](COMPLETE_TEST_REPORT.md)).
- **Database:** no change of the structure.

## Stage 4, second part: Australian data fields (25 December 2026)

- **Done:** IHI, Medicare and DVA number, Indigenous status, sex at birth, gender identity and pronouns of patients; HPI-I of doctors; HPI-O and ABN of hospitals. Numbers are checked by their check digits. FHIR sends them to programs with a separate right only ([details](integrations/AU_CORE_DATA.md)).
- **Files:** `Models/NationalDetails.cs`, `Services/Clinical/AustralianData.cs`, `NationalDataController`, `Views/NationalData`, `FhirMapper`, `FhirService`, database scripts.
- **Tests:** rule tests 582 (29 new); browser: new pages 20, patient journey 55, FHIR 24, permissions 4, menu 12, staff 14, portal 26, keyboard 6; half of the pages of nurse and receptionist with axe-core; the new pages with axe-core without a fault; both database scripts validated. **Not repeated:** the other browser suites, the run through every page, speed and phone. The page and role matrices do not list the new pages yet.
- **Found and repaired:** V34 (an old fault): staff could not open the menu on a phone or narrow window.
- **Database:** three new tables (186 in all, 233 foreign keys); nothing existing is changed.
- **Open:** run of the HL7 validator with AU Core, code mapping, SMART App Launch, a real partner.

## Next

Clinical approval, real partners, outside security test, acceptance by users. These are decisions and tasks of the hospital.

## Rows of the reports (25 December 2026)

- **Done:** every row and total of all 44 reports was worked out a second time from the database and compared with the page and the Excel file: one hospital, another one and all; long and short periods; records at midnight, refunds, failed payments, a closed department, a transfer.
- **Files:** `ReportEngine`, `BillingService`, `OPDController`, `tests/browser/figures-rows.js`, `ReportFiguresTests`.
- **Found and repaired:** V35 to V41.
- **Tests:** rule tests 588 (6 new); browser: rows 302, figures 18 and 71, reports 10, records 76, patient journey 25, staff 14, portal 26, permissions 4. **Not repeated:** the other browser suites and the phone app.
- **Database:** no change.
- **Open:** the charts, the text of the PDF files, own templates; a check by accounting. **A payment for a pharmacy bill cannot be recorded in the program at all**; such bills stay open. Older visits whose bill was paid before this repair still say "Pending". Money of a pharmacy bill is shown on the day of the bill, because the program does not store the day of its payment. Transfers made before the bed history existed (version 2.1) cannot be shown for past days.
- **Test on GitHub:** the first run failed in one FHIR test. Two test groups unpacked the HL7 definitions into the same folder at the same time; they now run one after the other. The program was not the cause.

## Complete quality check (25 December 2026)

- **Done:** all 16 stages of the brief: environment, inventory of 871 addresses, every page, button and form per role, workflows, database, interfaces, assistant, reports, security, failures, screens, repairs, repetition, pictures, guides, reports.
- **Found and repaired:** V42 to V65, among them double beds and wrong stock when several people save at once, changes to authorised imaging reports, and an automatic sign-out that never came.
- **New suites:** `concurrency`, `reliability`, `integrity`, `lists`, `screens`, `actions`, `sessions`, `remaining`; `requests.js` compares the request log with the list of all addresses.
- **Tests:** rule tests 613, browser 1,523, phone 23, 0 failed ([final report](FINAL_QA_CERTIFICATION_REPORT.md)).
- **Database:** no change of the structure. The open point about pharmacy bills above is settled (V50).
- **Open:** clinical approval, independent security test, real partners and devices, Firefox and Safari, screen readers.

## Firefox and AU Core (26 December 2026)

- **Done:** the browser suites in Firefox 162; the FHIR resources with the HL7 validator against AU Core 2.0.0: 0 errors in the sample ([report](testing/FIREFOX_AU_CORE_REPORT.md)).
- **Found and repaired:** V66, an open dose missing on the medication chart around midnight.
- **New:** a right of its own for SNOMED CT codes of vital signs; `au-core.js`; the browser tests can use Firefox.
- **Tests:** rule tests 616; Firefox 838; in Chrome the changed suites again (clinical, medication safety, payments, keyboard, Australian data, FHIR, AU Core, video, menu), 0 failed at the end. The other suites were not repeated in Chrome.
- **Database:** no change.
- **Open:** Safari, Firefox on a phone, codes for tests, medicines and procedures, SMART sign-in.

## Sign-in of people from other apps (26 December 2026)

- **Done:** SMART App Launch for doctors and nurses: an approved app reads one patient for an hour ([guide](integrations/SMART_APP_SIGN_IN.md)). Opened from the chart or from the app.
- **Files:** `SmartAccess`, `ConnectedAppsController`, `FhirController`, `FhirPreflightMiddleware`, `FhirApp`, page **Connections > FHIR**.
- **Database:** two new tables (188 in all, 235 foreign keys); nothing existing is changed. The program creates them at its next start.
- **Found and repaired before the release:** a browser app could not call the interface, and ten simultaneous uses of one code ended in a server error (no second token was given).
- **Tests:** rule tests 659 (43 new); `smart-app.js` 30 in Chrome and 30 in Firefox.
- **Not repeated:** the suites that do not touch the changed parts.
- **Open:** a real app, the official Inferno tests, sign-in of patients (needs a decision of the hospital), `openid`; codes for tests, medicines and procedures.

## Demo data, manual and pictures (26 December 2026)

- **Done:** demo records for the clinical and ward modules (`scripts/SeedDemoData-Clinical.sql`), switch `-ClinicalDemo` of `Create-Database.ps1`; one Word document with all modules ([manual](MedyxHMS-Complete-Manual.docx), made by `tests/browser/guides/word.js` from the guides); all pictures of the web pages taken again with the demo data.
- **Checked on copies with this data:** all menu pages of nine roles open without errors; every button as doctor, nurse and administrator; 75 checks of record integrity; video consultations 27; both validations of the database scripts.
- **Program code:** no change.
- **Known:** the times in the demo data stay as they are, so waiting patients and medicine rounds of the demo grow old. Tables that need licensed data, a partner or a device stay empty on purpose.

## Stage 1 of the improvement plan: blood bank safety (30 December 2026)

- **Plan:** thirteen stages, made from a comparison with leading hospital systems ([stages](planning/IMPROVEMENT_STAGES.md)).
- **Done:** numbered bags with expiry date, blood group tested by two people, cross-match, no issue of an unsuitable bag, emergency release by a doctor, check at the bedside, reactions, return of a bag (MD70, repairs V80).
- **Database:** five new tables (`BloodUnits`, `BloodGroupTests`, `BloodCrossMatches`, `BloodTransfusions`, `TransfusionReactions`); nothing existing is changed. The program creates them at its next start.
- **Behaviour that changes with the upgrade:** counted units stay in the stock, but only bags with a number can be issued. Enter the bags with the tick "in the counted stock already". People of the laboratory now see the blood bank.
- **Limits:** the second person at the bedside is chosen from a list and does not sign in; a returned bag does not change the bill by itself; other antibodies than ABO and Rh D are only noted as a screen result; no link to a blood service.
- **Open:** approval of the rules by the transfusion lead ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 15).
- **Tests:** rule tests 711 (559, 131 and 21), 35 of them new for the blood bank; `blood-bank.js` 44, `clinical.js` 55, `operations.js` 47, `pages.js` and `roles.js` without a failure; reports R15 to R17 compared row by row; record integrity 75; the five blood bank pages with axe-core and at 375 pixels; the database scripts run twice without an error. **Correction:** the validation of the scripts ended with "failed" in this stage, because it still expected 189 tables. This was overlooked and repaired in stage 2; the scripts themselves were right.
- **Not repeated:** the suites that do not touch the changed parts. Barcode scanners were not tried.

## Stage 2 of the improvement plan: one patient, one record (30 December 2026)

- **Done:** warning about a similar patient at registration, list of possible double records, comparison, merge by an administrator with reason and audit entry, search and links by the old number, records saved late, taking a merge back, marking two people as different (MD71, repairs V81 and V82). Also repaired: prices, stock and days below zero (V83).
- **Database:** two new tables (`PatientMerges`, `NotSamePatients`); nothing existing is changed. The program creates them at its next start.
- **Behaviour that changes with the upgrade:** the registration form no longer suggests a birth date. A booking on the website needs a fitting name, not only the same phone, to reach an existing record.
- **Limits:** the program compares letters, not sounds, so "Steven" and "Stephen" need a second sign such as the birth date; the list shows at most 500 pairs at a time; entries written after a merge stay at the kept record when it is taken back; notices already sent and printed papers keep the old number; people who register themselves in the portal get no warning, because it would tell strangers who is a patient, but the pair is in the list.
- **Speed:** with 40,000 patients on one computer the list needs under 2 seconds after the first time.
- **Correction to stage 1:** the validation of the database scripts had ended with "failed" there, because it still expected the number of tables from before (189). That was overlooked. The scripts were right; the numbers are corrected (196 tables, 249 foreign keys) and both validations pass.
- **Tests:** rule tests 751 (599, 131 and 21), 40 of them new; `double-records.js` 35, `clinical.js` 55, `blood-bank.js` 44, `operations.js` 47, `security.js` 73, `workflows.js` 25, `concurrency.js` 10, `australian-data.js` 20, `languages.js` 16, `menu.js` 12, `integrity.js` 75, `pages.js`, `roles.js`, `inputs.js`, `permissions.js`, `deletions.js`, `foreign-records.js`; both validations of the database scripts; accessibility of the new pages at 1440 and 375 px. One check of `menu.js` failed while several suites ran at the same time and passed twice afterwards. The check of `blood-bank.js` for a disputed blood group was made exact: O negative red cells and AB plasma are right. **Not tested:** the booking form of the website itself (its sum question is made to keep programs out), only its rule.

## Stage 3 of the improvement plan: medicine reconciliation (30 December 2026)

- **Done:** list of the medicines at home with source; decision of a doctor for every medicine at admission, after a move to another ward and before discharge (continue, change, pause, stop); what is not ordered is marked and the order form is filled in; list of new, changed, unchanged, paused and stopped medicines in the discharge report; reminder as a clinical alert (MD72, repair V84).
- **Database:** three new tables (`HomeMedicines`, `MedicineReconciliations`, `MedicineDecisions`) and the setting `Clinical:ReconciliationHours`; nothing existing is changed. The program creates them at its next start. 199 tables, 256 foreign keys.
- **Behaviour that changes with the upgrade:** at the discharge all open hospital medicine orders of the patient in that hospital end. Orders of a stay that has ended are left out of the medicine round, also old ones. Patients admitted within the last four days without a comparison get one alert each; set the setting to 0 before the upgrade to avoid that. Discharge is not blocked when the medicines were not compared.
- **Limits:** the program orders nothing by itself. It compares names and substances, not effects: two medicines of one kind are two rows, and a brand name that is not in the pharmacy is only recognised by its own name. A salt is ignored when only one side names it. The list is not sent through FHIR, and the patient does not see it in the portal except in the discharge report.
- **Open:** approval by a clinical pharmacist ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 16).
- **Found by the tests on the way and corrected before release:** "metformin" and "Metformin HCl" were taken for two medicines; the comparisons had no hospital filter; on a phone the decisions were off the screen.
- **Tests:** rule tests 783 (631, 131 and 21), 32 of them new; `medicine-comparison.js` 24, `clinical.js` 55, `operations.js` 47, `double-records.js` 35, `workflows.js` 25, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `blood-bank.js` 44, `security.js` 73, `languages.js` 16, `australian-data.js` 20, `medication-safety.js` 24, `portal.js` 26, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1; both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. **Not tested:** the speed with many thousands of open stays; real wards and real medicine packs.

## Stage 4 of the improvement plan: early warning score (30 December 2026)

- **Done:** the scale of the hospital with points, ages and steps, as versions with the approval of a second doctor; score of each set of observations with its points, missing values and course; alert with a time for the answer, reminders (from the second one also to the managers), a task to repeat the observations and one notice when they are late; list of all patients by urgency; another scale or none for one patient (MD73, repairs V85 and V86).
- **Database:** three new tables (`EarlyWarningScales`, `EarlyWarningScores`, `EarlyWarningChoices`); nothing existing is changed. The program creates them at its next start. 202 tables, 264 foreign keys.
- **Behaviour that changes with the upgrade:** none until a scale is approved. The program brings no scale; the demo data hold one invented scale as a draft that is not approved.
- **Limits:** the right to use a published scale lies with the hospital. The steps use fixed times. Diastolic pressure, pain and glucose cannot get points; the alerts for single limits work as before, so one set of observations can raise both. Reminders come once a minute at the earliest and only while the program runs. The score is not sent through FHIR and is not shown in the phone app. Two sets saved in the same second can raise two alerts; the next set leaves one.
- **Open:** the scale, its steps and its times ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 17).
- **Tests:** rule tests 821 (669, 131 and 21), 38 of them new; `early-warning.js` 21, `clinical.js` 55, `operations.js` 47, `medicine-comparison.js` 24, `medication-safety.js` 24, `australian-data.js` 20, `triage-scale.js` 8, `blood-bank.js` 44, `double-records.js` 35, `workflows.js` 25, `mobile-api.js` 35, `fhir.js` 24, `portal.js` 26, `security.js` 73, `languages.js` 16, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1, `odd-values.js` 1 (after V85 and V86 were repaired); both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. The scales in the tests are invented. **Not tested:** a real published scale, real wards, and the speed with many thousands of patients in the hospital.

## Stage 5 of the improvement plan: register of controlled medicines (30 December 2026)

- **Done:** the hospital marks which medicines are controlled; one register for each medicine and place with a running balance; every entry signed by a second person with their own password on the same screen; delivery, movement between places, dose from the medication chart (chart and register in one step) or without a chart, giving out to a patient with the bill, discarding, correction by a new entry; counts per shift, day or week without showing the expected number; late counts and differences are reported, and somebody who did not count settles a difference (MD74, repair V87).
- **Database:** six new tables (`ControlledMedicines`, `ControlledPlaces`, `ControlledRegisters`, `ControlledEntries`, `ControlledCounts`, `ControlledCountLines`); nothing existing is changed. The program creates them at its next start. 208 tables, 274 foreign keys.
- **Behaviour that changes with the upgrade:** none until a medicine is marked. After that its stock changes only through the register: the medicine page and the usual prescription page refuse it, and a dose on the chart asks for the register and a second person. The demo data hold one invented medicine with a pharmacy and a ward register.
- **Limits:** the register does not replace one that the law asks for in another form, unless the responsible authority accepts it. The program brings no list of controlled medicines. A dose without a second person is possible with a reason and has to be checked later. A medicine brought by the patient has no register. There is no interface to electronic cupboards, no batch number in the entries, and no report to an authority. The phone app does not record doses. Reminders come once a minute at the earliest and only while the program runs.
- **Open:** the decision about medicines, signatures, counts and the legal use ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 18).
- **Tests:** rule tests 858 (706, 131 and 21), 37 of them new; `controlled-medicines.js` 27, `clinical.js` 55, `operations.js` 47, `early-warning.js` 21, `medicine-comparison.js` 24, `medication-safety.js` 24, `australian-data.js` 20, `triage-scale.js` 8, `blood-bank.js` 44, `double-records.js` 35, `workflows.js` 25, `mobile-api.js` 35, `fhir.js` 24, `portal.js` 26, `security.js` 73, `languages.js` 16, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1 and `odd-values.js` 1 (after V87 was repaired; `foreign-records.js` was repeated for the repaired pages only); both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. **Not tested:** real wards and shifts, and years of entries.

## Stage 6 of the improvement plan: order sets (30 December 2026)

- **Done:** doctors write sets of laboratory, imaging, medicine and procedure orders with their clinical source; a doctor who did not write on the version approves it with a review date or sends it back; an approved version is never changed, a new one replaces it; a set can be switched off at once. Placing a set shows the notes of the checks at every line before anything is ordered; every line can be left out, and dose, frequency, times and priority can be changed; the medicines of the set are also compared with each other; all or nothing is saved, and the same page orders once only; the orders of a nurse are authorised together by a doctor; what was changed or left out is kept (MD75).
- **Database:** five new tables (`OrderSets`, `OrderSetVersions`, `OrderSetLines`, `OrderSetUses`, `OrderSetUseLines`); nothing existing is changed. The program creates them at its next start. 213 tables, 284 foreign keys.
- **Behaviour that changes with the upgrade:** none. The single order works as before; both ways now use the same steps in `OrderService`. No set exists after the installation. The demo data hold two invented sets, one that can be used and one that waits for an approval.
- **Limits:** the program cannot judge the content of a set. The dose is not calculated from weight or kidney function; a line can ask for it instead. The orders of a set are cancelled one by one. Sets belong to one hospital and cannot be copied to another. A set whose review is due can still be used; the page says so, and the authors and the approving doctor are told once. The phone app does not place sets.
- **Open:** the content of the sets and who may write and approve them ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 19).
- **Tests:** rule tests 888 (736, 131 and 21), 30 of them new; `order-sets.js` 23, `clinical.js` 55, `operations.js` 47, `early-warning.js` 21, `medicine-comparison.js` 24, `medication-safety.js` 24 (its first run took the controlled demo medicine by chance; it now takes an ordinary one), `australian-data.js` 20, `triage-scale.js` 8, `controlled-medicines.js` 27, `blood-bank.js` 44, `double-records.js` 35, `workflows.js` 25, `mobile-api.js` 35, `fhir.js` 24, `portal.js` 26, `security.js` 73, `languages.js` 16, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1 and `odd-values.js` 1; both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. **Not tested:** real wards, and sets with real clinical content.

## Stage 7 of the improvement plan: microbiology and resistance (30 December 2026)

- **Done:** tests of the category Microbiology are entered as cultures with growth, site, microscopy, organisms and a table of antibiotics (S, I, R and the concentration). Preliminary, final and corrected reports are given out; each is kept as it was, and the pathologist signs the final one. "Resistant" cannot be kept off a report. A current or new medicine that the hospital has linked to a resistant antibiotic gives a critical note. Alert rules, approved by a second person, ask infection control for a decision. The overview of resistance counts the first organism of each patient in a period and can be downloaded (MD76).
- **Database:** eight new tables (`MicroOrganisms`, `Antibiotics`, `AntibioticMedicines`, `CultureAlertRules`, `CultureReports`, `CultureIsolates`, `CultureSensitivities`, `CultureReleases`); nothing existing is changed. The program creates them at its next start. 221 tables, 295 foreign keys.
- **Behaviour that changes with the upgrade:** a result of the category Microbiology that has no text yet is entered as a culture and no longer as free text; analysers and the CSV import do not write into a sample that has a culture; signing needs the final report. Results entered as text before stay as they are. No organism, antibiotic, standard or rule exists after the installation. The demo data hold invented ones with nine cultures.
- **Limits:** the program does not read the test: the laboratory decides S, I and R. It does not conclude from one antibiotic to another of the same class, and it does not know natural resistance. Without a link to the medicine there is no warning. It recommends no treatment. Analysers cannot deliver cultures. Lists belong to one hospital. The portal, the phone app and the interface for other systems show the summary as text, not the table.
- **Open:** lists, standard, links and alert rules ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 20).
- **Tests:** rule tests 934 (782, 131 and 21), 46 of them new; `microbiology.js` 24, `clinical.js` 55, `operations.js` 47, `order-sets.js` 23, `early-warning.js` 21, `medicine-comparison.js` 24, `medication-safety.js` 24, `australian-data.js` 20, `triage-scale.js` 8, `controlled-medicines.js` 27, `blood-bank.js` 44, `double-records.js` 35, `workflows.js` 25, `mobile-api.js` 35, `fhir.js` 24, `portal.js` 26, `security.js` 73, `languages.js` 16, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1 and `odd-values.js` 1 (its first run could not sign in: the wrong passwords that `foreign-records.js` sends on purpose had locked the account; that test now lifts the lock at its end); both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. **Not tested:** a real laboratory, real cultures and real lists.

## Stage 8 of the improvement plan: waiting list and reminders by SMS (31 December 2026)

- **Done:** patients wait for a doctor or for any doctor of a department, with urgency, latest day and availability. The order is urgency, then passed days, then the longest wait. A cancelled time, or any other free time, is offered to the next patient; an offer to somebody else needs a reason. The time is kept until the answer is due, in the staff pages, the portal and the phone app. The answer is written down at the desk or given in the portal; an offer without an answer ends by itself. Patients who agreed get one SMS on the day before an appointment and one with an offer (MD77).
- **Database:** five new tables (`WaitingListEntries`, `WaitingListOffers`, `WaitingListEvents`, `PatientSmsChoices`, `AppointmentSms`); nothing existing is changed. The program creates them at its next start. 226 tables, 304 foreign keys.
- **Behaviour that changes with the upgrade:** a time that is offered cannot be booked by others until the answer is due. SMS about appointments are off after the installation and need three switches: SMS, live sending of the provider, and SMS about appointments. No patient counts as having agreed. The test SMS of the settings page now says when the provider refused it. The confirmation of a booking request of the website reaches the patient again (V89).
- **Limits:** the urgencies are plain words, not an official classification. Times of cancelled appointments are found by the program; it knows no working hours of doctors, so other free times are entered by hand. Answers to an SMS, also STOP, are not read. The phone app shows the notice about an offer but has no buttons for the answer. Numbers without a country code are used only when the hospital has set one.
- **Open:** meaning of the urgencies, periods and texts ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 21); an account with an SMS provider.
- **Tests:** rule tests 971 (819, 131 and 21), 37 of them new; `waiting-list.js` 17, `clinical.js` 55, `operations.js` 47, `order-sets.js` 23, `early-warning.js` 21, `medicine-comparison.js` 24, `medication-safety.js` 24, `australian-data.js` 20, `triage-scale.js` 8, `controlled-medicines.js` 27, `microbiology.js` 24, `blood-bank.js` 44, `double-records.js` 35, `workflows.js` 25, `mobile-api.js` 35, `fhir.js` 24, `portal.js` 26, `security.js` 73, `languages.js` 16, `concurrency.js` 10, `integrity.js` 75, `deletions.js` 6, `inputs.js` 4, `menu.js` 12, `pages.js` 9, `keyboard.js` 6, `permissions.js` 4, `roles.js` 2, `foreign-records.js` 1 and `odd-values.js` 1; both validations of the database scripts; accessibility of the new and changed pages at 1440 and 375 px. **Not tested:** sending a real SMS, because there is no account with a provider. The rules around it were tested with a stand-in for the provider.

## Stage 9 of the improvement plan: messages and carers in the patient portal (31 December 2026)

- **Done:** patients write to the hospital by subject, and every page says that messages are not for emergencies. Clinical subjects are answered by clinical staff only. Staff can answer, write notes that the patient does not see, pass on, take, finish and write first. A question without an answer is reported once after the time the hospital has set. The hospital gives parents and carers access to the portal of a patient, with basis, checked papers, chosen parts and a last day. The access of parents ends at the age limit (MD78).
- **Database:** three new tables (`PatientConversations`, `PatientMessages`, `PortalAccesses`); nothing existing is changed. The program creates them at its next start. 229 tables, 307 foreign keys.
- **Behaviour that changes with the upgrade:** the portal has two more menu entries, Messages and People. Patients can write from the first day, so the hospital must decide before the installation who reads the messages. Nobody has access to the portal of another person until an administrator gives it. The starting values are 14 years, 12 months, 48 hours and the emergency number 000.
- **Limits:** messages have no attachments; documents go through My Documents. Reminders and SMS go to the account and the phone of the patient, not to the carer. The phone app shows the own record only and has no messages. An access is paused while the chart is confidential.
- **Open:** the age limit, the papers, the subjects and the time for an answer ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 22). The law on the age differs between places.
- **Tests:** 999 rule tests (847, 131 and 21) and 31 browser suites with 721 checks passed on new databases, both script validations passed. The new pages had no findings in the accessibility check at 1440 and 375 pixels. `portal.js` first opened the page of a conversation without its number (a fault of the test, corrected). `foreign-records.js` found an older fault, V90: a forged request of an administrator could change insurance claims of another hospital. It was proven on the unrepaired program and repaired for all forms, and all suites were run again. **Not tested:** use by real patients and carers.

## Stage 10 of the improvement plan: growth charts, free beds ahead and ledger (31 December 2026)

- **Growth charts (MD79):** weight, length or height, head circumference and body mass index with percentiles. The CDC tables of 2000 come with the program ([source and terms](../Resources/Growth/README.md)); others can be loaded. A reference is used only after a second doctor approved it. Children born before 37 weeks are compared by their corrected age.
- **Free beds ahead (MD80):** free beds per ward for 7, 14 or 28 days from expected discharges and planned admissions. Nothing is estimated from earlier patients.
- **Ledger (MD81):** books per hospital with postings from bills, payments, pharmacy bills, purchases and salaries, postings by hand, reversal, closed days, balance, statement and Excel.
- **Database:** nine new tables; nothing existing is changed. The program creates them at its next start. 238 tables, 314 foreign keys.
- **Behaviour that changes with the upgrade:** new menu entries. Growth charts show no percentiles until a reference is approved, and the ledger is empty until an accountant opens the books. Bills and payments are only read by it, never changed.
- **Limits:** the tables of the WHO are not included, because commercial use needs its permission. The page does not warn when a child crosses the lines. Above the 97th percentile the body mass index has no exact number. The ledger does not post the use of stock, does not split the tax on sales and makes no tax returns. Staff belong to one hospital each when salaries are posted. One press posts up to 3000 documents.
- **Open:** the growth reference and its ages ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 23); the accounts and the method need the agreement of the accountant.
- **Tests:** 1050 rule tests passed, 51 of them new; they compare every row of the CDC files with the percentiles printed there. All 34 browser suites passed on synthetic copies, 756 checks, 35 of them new. Both database scripts were validated and lead to the same structure as the upgrade. With 52,694 bills in one hospital the ledger page took 1.7 seconds and one press of posting 4 to 5 seconds, on one computer.

## Stage 12 of the improvement plan: drafts of notes (1 January 2027)

- **Drafts (MD82):** a doctor can ask for a draft of a progress note or of the course in hospital. A language model on the hospital's own computer writes lines from the record. Rules compare every sentence with the entry it names. The doctor marks lines, changes the text and saves it. Nothing is saved by itself ([how it works](architecture/AI_ARCHITECTURE.md#drafts-of-notes)).
- **Patient data stays in the hospital:** a model at another address is refused. Names, numbers, addresses and telephone numbers known to the program are taken out before the model reads the entries.
- **Switched off after the upgrade.** An administrator switches it on under Patient Charts > Drafts of Notes and names who approved it. The change is recorded.
- **Database:** one new table and three settings; nothing existing is changed. 239 tables, 316 foreign keys.
- **Also corrected:** the year at the bottom of the pages was fixed at 2026.
- **Limits:** the rules find foreign numbers, medicines and acts, not every error. A line can be true and unimportant, and important entries can be missing; those are listed. A name that somebody typed into a note and that the program does not know can reach the model, but not leave the hospital. A draft of a long stay took up to 72 seconds on a card with 6 GB. The model writes English.
- **Open:** whether doctors may use drafts, for what, and which law applies ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 24). The quality on real records is unknown; it needs a trial.
- **Tests:** 1115 rule tests passed (963, 131 and 21), 65 of them new. 35 browser suites with 772 checks passed on synthetic copies, 16 of them new; the new suite uses a stand-in for the language model. Real drafts by `qwen2.5:7b` were read for three synthetic patients. That showed plans told as done and an interpretation of a result; both are now left out. Both script validations passed and lead to the same structure as the upgrade. The new pages had no findings in the accessibility check at 1440 and 320 pixels. While the computer was busy, `microbiology.js` and `double-records.js` ran into a time limit; both passed when repeated. `foreign-records.js` counted a reminder that the program writes by itself after 24 hours; the test now leaves out that one kind. **Not tested:** real patient records, use by real doctors, a server without a graphics card.

## Charges for laboratory tests and imaging (1 January 2027)

- **Charges for tests (MD83):** an ordered laboratory test or imaging examination goes on a bill of the patient by itself, once, at the price of that day. Tests of one day share a bill until money is paid on it; laboratory and imaging have a bill each. A cancelled or deleted test comes off. When nothing is left, the bill is cancelled.
- **Decisions of the office:** a test without a price and a test that was cancelled after payment wait under Billing > Charges for Tests. The refund is recorded there; the program moves no money.
- **Starts with the upgrade.** Hospitals that add tests by hand stop doing so, or an administrator switches the charges off on the page. Orders placed before are not charged, because they may be on a bill already.
- **Database:** one new table and one setting; nothing existing is changed. 240 tables, 318 foreign keys.
- **Also corrected:** two orders saved at the same moment could choose the same sample number, and one was refused (V91).
- **Limits:** one price per test, without prices per insurer or ward. Single services of doctors and nurses are still added by hand. A test with a sample that was rejected stays on the bill until it is cancelled.
- **Open:** the hospital checks its price lists before it starts.
- **Tests:** 1132 rule tests passed (980, 131 and 21), 17 of them new. 27 browser suites that touch orders, money, records and rights passed on synthetic copies, one of them new with 17 checks; the demo passed both ways (17 and 17). Both script validations passed. Suites for parts that did not change were not repeated: growth, beds, messages to patients by SMS, video, drafts, sign-in by other systems and the like. The automatic charges were not tried in a hospital.

## Account for testers, and new pictures (1 January 2027)

- **Account for testers:** `scripts/New-DemoAdmin.ps1` makes an account with the role Admin, never SuperAdmin, in all hospitals of a database. The random password is written only into a file outside the repository. Two-step sign-in stays required. `-Reset` gives a new password and lets two-step sign-in be set up again ([how to use it](reference/ADMIN-GUIDE.md#an-account-for-testers)).
- **Pictures:** the pictures of the guides and the manual were taken again from the present version, because older ones did not show the newer menu entries.
- **Also corrected:** `screenshots.js` opened the record of a child before it took the pictures of the patient's own settings, which are closed then.
- **Database:** nothing changed.
- **Tests:** on a copy, signed in as if from the internet: two-step sign-in was asked and set up, all 188 menu entries of the account opened, the licence page of the SuperAdmin was refused. The script refused a password file in the repository, an existing account and an account it had not made.

## Reports show all records until a date is chosen (2 January 2027)

- **Reports:** all 44 reports open without a date and show every record. One date alone leaves the other side open; **All dates** goes back. Before, they opened with the last month and looked empty when older records were wanted. The Payroll Month Report then shows all months with a column for the month. The Occupancy Report shows one day, so it still starts with today.
- **Also:** the emergency report, the consumption report, the quality indicators and the download of own reports. The consumption report counted only the latest 1,000 lines; it now counts all.
- **Unchanged:** scheduled reports keep their period. Work lists (charges for tests, online payments, audit log), the ledger, the registers of controlled medicines and the resistance overview keep their own periods.
- **Demo:** a demo can keep a SuperAdmin password of its own, set outside git (`Start-Demo.ps1`).
- **Database:** nothing changed.
- **Tests:** two new rule tests; new browser suite `reports-all-dates.js` (6 checks); `figures.js`, `figures-reports.js`, `figures-rows.js` (one hospital), `records.js` and `staff.js` passed.

## Demo data for every report (2 January 2027)

- **Done:** `scripts/SeedDemoData-Reports.sql` adds a few invented records in each hospital where a report has none, so that none of the 44 reports is empty in a demo. `Create-Database.ps1 -DemoData` and the script validation run it.
- **Limits:** for demo databases only; it refuses a database with other patients. The message log entries are marked as tests; nothing is sent.
- **Database:** no change to the tables.
- **Tests:** new suite `reports-not-empty.js` (every report in three hospitals); `figures-reports.js` 71 checks; script validation with all scripts run twice.

## Test of the whole program (2 January 2027)

- **Patient stay:** new suite `patient-stay.js`: one patient from registration over bed, notes, medicine, laboratory, imaging and discharge report to the paid invoices and the reports (19 checks).
- **Every button:** `everything.js` opened every page each of the eleven roles can reach, pressed every button and sent every form.
- **Corrected:** three links were shown to roles that may not open them (controlled medicines, hospital stay, order set). The Help button covered *Next* at the end of long lists. In 22 help topics *Open the page* led nowhere, because the topic named the menu instead of the address; a rule test now checks this. An order, a note, a form or vital signs sent for a stay that is missing or belongs to another patient were saved; they are refused now.
- **Database:** nothing changed.
- **Tests:** 1136 rule tests (983, 132 and 21) and 41 browser suites on synthetic copies.

## Patient safety: resuscitation, dose limits and diets (2 January 2027)

- **Resuscitation and care plans (MD84):** a doctor records whether the patient is resuscitated, which treatment is given, the reason, the discussion and the day of review. The decision stands at the top of every page of the patient for everybody who may read charts; the front desk does not see it. A late review, a decision from before this stay and two different decisions after a merge are marked. Nothing ends by itself. Advance care directives and the person who decides are on the same page.
- **Dose limits (MD85):** highest doses by age, weight, kidney value and route, entered by a pharmacist or doctor and approved by another. Orders, order sets and the release of a nurse's order are compared; doses of the same substance are added. A new weight, kidney value or chosen laboratory result checks the present medicines again. As-needed doses are added up over 24 hours on the medication chart. A dose that cannot be read is reported as not checked.
- **Diets (MD86):** diet, special needs, texture, drinks, fluid limit, nil by mouth with its reason, changes planned for later. Food allergies must be confirmed and are on the kitchen list, which shows no diagnosis. An account with the role Staff sees this list and no chart.
- **Behaviour that changes with the upgrade:** three new menu entries and a line at the top of the pages of admitted patients. Dose limits are empty, so no dose is checked until the hospital has approved some.
- **Database:** five new tables and four settings; nothing existing is changed. 245 tables, 324 foreign keys.
- **Limits:** no dose limits are supplied, and medicines without one are not checked; the page lists them. Prescriptions of outpatients were added afterwards (next section). The program does not calculate the kidney function and does not know what is in a meal. Signed forms are not stored here; they belong to the documents of the patient.
- **Open:** the words and the legal form of the decisions, every dose limit and the diets need the approval of the hospital ([checklist](clinical/CLINICAL_APPROVAL_CHECKLIST.md), items 25 to 27).
- **Also corrected:** the traceability table called the bed forecast, the ledger and the charges for tests "not implemented".
- **Tests:** 1195 rule tests (1042, 132 and 21), 59 of them new. New suite `patient-safety.js` (26 checks) and 23 other browser suites on synthetic copies. Both script validations passed. The new pages had no findings in the accessibility check at 1440 and 320 pixels. Nothing was tried in a hospital.

## Safety checks for prescriptions of outpatients (2 January 2027)

- **Checks (MD85):** a prescription under Pharmacy gets the checks of an order on the chart before it is saved: allergies, the same medicine twice, interactions, resistance, reference data and dose limits. It is compared with the open orders and with earlier prescriptions whose days are not over.
- **The other way round:** a new order on the chart, an order set, the release of a nurse's order and the comparison of medicines look at these prescriptions too. The alert names the day of the prescription. The medicine comparison leaves out the double medicine, because there the same medicine stands beside it.
- **Decision:** a critical alert or a double medicine stops the prescription. Nothing is saved, not even an empty bill. Only a doctor continues, with a reason, and the reason counts only for the alerts that were on the page. Administrators and general staff may still write prescriptions, but need a doctor for these. Every alert is kept with the prescription and shown on its page.
- **Privacy:** general staff see that there is an alert and its kind, not what it says about the patient. For a confidential chart emergency access is needed first, as for an order.
- **Not guessed:** dosage and frequency are words. What is not understood in full is shown as "Dose not checked". A prescription has no route, so a limit for one route is shown as not checked too.
- **Behaviour that changes with the upgrade:** a renewal before the last day of the earlier prescription is over counts as a double medicine and needs the reason of a doctor. The same holds for an order on the chart while the patient has a prescription of this medicine from before the admission.
- **Database:** nothing changed.
- **Limits:** the checks run when the prescription is written. An allergy, weight or kidney value recorded later checks the orders again, not the prescriptions. The program knows what was prescribed, not what the patient takes. A controlled medicine that the pharmacy gives out, and the prescription text of an outpatient visit, are not checked.
- **Also corrected:** the form lost what was typed when it was shown again, and too little stock left an empty pharmacy bill behind.
- **Tests:** 1217 rule tests (1064, 132 and 21), 22 of them new. New suite `prescription-safety.js` (21 checks, with axe-core on the two pages). Also passed on synthetic copies: `patient-stay.js`, `patient-safety.js`, `concurrency.js`, `order-sets.js`, `medicine-comparison.js`, `controlled-medicines.js`, `integrity.js`, `deletions.js`, `clinical.js` and `medication-safety.js`. The pictures and the Word manual were not made again. Nothing was tried in a hospital.
