# Browser tests

They open the running program in Chrome or Edge, sign in as each role and work like a person. They **create records**: run them only against a copy of the database. `common.js` refuses other computers and port 5000.

## Once

```
npm install --no-save playwright        (in a folder outside the repository, then set NODE_PATH to its node_modules)
scripts\Create-Database.ps1 -Database MedyxHMS_Test -DemoData     (a new database with invented patients)
scripts\Start-TestCopy.ps1 -Database MedyxHMS_Test                (starts the program on http://localhost:5600)
$env:MEDYX_DB = 'MedyxHMS_Test'                                   (the tests also read the database)
```

The test accounts are the ones of `Seeding:UatAccounts`. Administrators need two-step sign-in: the tests set it up and keep the key in `results/`, which is not in git. `superadmin-account.sql` adds a test SuperAdmin to the copy.

Two runs at the same time need two databases, two ports (`MEDYX_URL`) and two folders for the results (`MEDYX_RESULTS`). More than two at once overload one computer, and tests fail for lack of time.

**Firefox:** set `MEDYX_BROWSER=firefox`, and `MEDYX_FIREFOX` to the path of `firefox.exe` when it is not installed. For `telemedicine.js` also set `MEDYX_URL` to `http://127.0.0.1:<port>`: a page from the address `[::1]`, which `localhost` can mean, gets no network address for calls in Firefox.

## Suites

Run with `node tests/browser/<file>`. Each writes `results/<name>.json`.

| File | Checks |
|---|---|
| `clinical.js` | Registration to the ward: emergency, chart, orders, alerts, medicine round, handover. Creates the patient the others use |
| `patient-stay.js` | One patient through every department: registration, bed, observations, notes of the doctor, medicine, blood count, X-ray, review, discharge report, discharge medicine, all invoices paid, and the reports. `MEDYX_SHOTS=<folder>` keeps a picture of each step (about one minute) |
| `operations.js` | Laboratory, imaging, theatre, beds, roster, purchasing, claims, infection, specialist cases, and the discharge of that patient. Run `clinical.js` before it |
| `blood-bank.js` | Bags, blood group by two people, cross-match, refusals, emergency release, bedside check, reaction, return |
| `medicine-comparison.js` | Home medicines, comparison at admission, after a move and at discharge, order form, two doctors at once, list in the discharge report, end of the hospital orders |
| `early-warning.js` | Early warning score: scale from draft to approval, score with missing values, alert, reminder, late observations, strike-out, choice for one patient, way back (runs two to three minutes, because it waits for the reminders) |
| `controlled-medicines.js` | Register of controlled medicines: marking, second person, deliveries, movements, dose on the chart, giving out with the bill, counts, differences, two people at the same moment, end (about one and a half minutes, because it waits for a reminder) |
| `order-sets.js` | Order sets: writing, approval by another doctor, placing with allergy, double medicine and open dose, orders of a nurse authorised together, new version, switching off, the same page sent twice, phone (about one minute) |
| `microbiology.js` | Cultures: lists, alert rule approved by another person, table of antibiotics, preliminary and final report, signature and seal, warning about a current and a new medicine, infection control, correction, resistance overview and CSV, phone (about half a minute) |
| `waiting-list.js` | Waiting list: rights, order, change with a reason, free time after a cancellation, offer to the next patient, kept time, answers at the desk, in the portal and by two people at once, withdrawal, SMS choice and settings; sends no SMS (about half a minute) |
| `portal-care.js` | Patient portal: messages with the no-emergency notice, rights by subject, notes, an old page, passing on, finishing; access of a parent with age limit, opened parts, two windows, confidential chart, end of the access (just under a minute) |
| `patient-safety.js` | Resuscitation decisions and care plans, dose limits with approval by two people, kidney values, as-needed doses added up over a day, diets, food allergies, kitchen list with the role Staff |
| `prescription-safety.js` | Prescriptions of outpatients: allergy, double medicine, interaction and dose, reason of a doctor, what general staff see, words that cannot be read, confidential chart, an order on the chart beside a prescription (under a minute) |
| `growth.js` | Growth charts: loading and approving a reference by two doctors, the published CDC example, wrong units, corrected age, striking out, no percentiles without a sex |
| `bed-forecast.js` | Free beds ahead: expected days, planned admissions, two nurses at once, the numbers of each day |
| `ledger.js` | Ledger: opening, posting once, a real payment, changes and cancelling, balance against the bills, postings by hand, reversal, closed days, two hospitals, Excel. Removes the books of the test copy |
| `test-charges.js` | Ordered tests on the bill: once, cancelled, paid and cancelled, without a price, eight orders at the same moment, rights, another hospital, the ledger, the switch. Needs a new database |
| `drafts.js` | Drafts of notes with a stand-in for the language model: rights, switched off, lines left out and marked, nothing personal sent, taking over, saving, another doctor, failures, phone. Start the test copy with `Assistant__BaseUrl=http://127.0.0.1:5698` |
| `double-records.js` | Warning at registration, list of double records, merge, old number, records saved late, taking a merge back. Searches every table of the database for the closed record |
| `medication-safety.js` | Reference data, allergy verification, two people recording the same dose at once. Run `clinical.js` before it |
| `fhir.js` | The FHIR interface over HTTP. Run `clinical.js` before it |
| `smart-app.js` | Sign-in of a doctor or nurse from another app (SMART App Launch) with a simulated app. Run `clinical.js` before it |
| `au-core.js` | The FHIR resources against AU Core with the HL7 validator (a download from HL7, needs Java). Set `MEDYX_VALIDATOR` and `MEDYX_JAVA`. Run `clinical.js` and `australian-data.js` before it. Invented patients only: the validator asks a server on the internet about codes |
| `menu.js` | The staff menu on a phone and folded on a computer, with axe-core |
| `australian-data.js` | Australian numbers and background details: pages, rights, FHIR, audit. Run `clinical.js` before it |
| `diagnostics.js` | A simulated analyser (HL7 over the network) and a simulated PACS |
| `telemedicine.js` | A video call between two browsers with an artificial camera |
| `sign-in-together.js` | Ten people sign in at the same moment, one person on four devices. Run it alone: it is heavy |
| `pages.js` | Every page of every role opens without errors |
| `security.js` | Closed pages, other people's records, files, uploads, forged forms and payments, lockout |
| `attack.js` | Tries to break in: every page without an account and as a patient, SQL, scripts in names, guessed codes, copied cookies, forged fields and pictures |
| `roles.js` | Asks for every page and every saving action of the program as eleven roles and as a visitor, and compares the answer with the roles in the code. Needs `results/inventory.json` (below). Run it alone |
| `workflows.js` | Registration to payment, double payment, audit trail, a complete operation |
| `concurrency.js` | Several people at the same moment: bed, admission, appointment, theatre, stock, ambulance, payment, two people editing one record |
| `reliability.js` | The database goes away and comes back, the program is killed while it saves, a browser hangs up. Starts the program itself: set `MEDYX_BUILD`. Nothing else may use this copy |
| `integrity.js` | Do the records fit together: relations, numbers, beds, money, stock, hospitals. Reads only; run it before and after the others |
| `actions.js` | Saving actions no other suite reaches: stopping, rejecting, withdrawing, deciding, passwords, printers, beds, rules. Run `telemedicine.js`, `assistant.js` and `claims.js` on the same copy first |
| `remaining.js` | The addresses no other suite asks for: beds for other programs, provider settings and messages, portal sign-in and password, columns of an own report |
| `sessions.js` | An open sign-in: no activity, a changed role, a changed password, recovery codes. `LONG=1` waits until the ten minutes are over |
| `odd-values.js` | Every address with eleven kinds of odd values in its fields: no server error. Needs `inventory.json`. Use a copy of its own |
| `foreign-records.js` | Every saving action with the numbers of records of other hospitals: nothing of theirs may change. Needs `inventory.json`. Use a copy of its own |
| `deletions.js` | What goes with a deleted record: results of a test, notes of a visit |
| `messages.js` | Messages between staff: who may read, answer, delete and announce |
| `empty.js` | Every page, file and list of a new hospital without a single record. Use a copy whose tables were emptied |
| `lists.js` | Search, sorting, next page and exports of every list. `SHARD=1/3` for a part |
| `screens.js` | The main pages on nine screens from 360 to 2560 px. `MEDYX_BROWSER=msedge` repeats it in Edge |
| `trial.js` | Every step of the trial checklists with one patient, from sign-up to discharge and bill. The sheets are made by `guides/trial.js` |
| `demo.js` | The demo of `docs/demo` with checks in the database and, with `MEDYX_DEMO_SHOTS`, a picture of each step |
| `demo-clicks.js` | The same demo with visible clicks only, on a database just made by `scripts/Start-Demo.ps1`. The script is made by `guides/demo.js` |
| `records.js` | Pages of single records, exports, all 44 reports as PDF, sign-up to first work |
| `permissions.js` | An account that is switched off, or loses a right, is stopped at once. Run it alone |
| `sso.js` | Single sign-on with a simulated identity provider |
| `backups.js` | Schedule, retention, failure and a real restore under a new name |
| `mobile-api.js` | The interface of the mobile app, compared with the database |
| `../mobile/android.js` | The built app on an emulated phone (`adb` and a started emulator needed) |
| `triage-scale.js` | Draft, approval by a second doctor, way back |
| `languages.js` | Offer, choice, right to left, approval of clinical words |
| `figures.js` | Totals of money reports, salaries and bills against the database |
| `figures-rows.js` | Every row and total of all 44 reports, on the page and in Excel, for one hospital, another one and all; adds records at the edges of a period. Needs the test SuperAdmin. `ONLY=R31,R43` and `HOSPITAL=1` (0 = all) shorten it; run it once with `ONLY=none` before two runs side by side |
| `figures-reports.js` | Every figure at the top of all other reports, worked out a second time from the database. `ONLY=R43` checks one report |
| `payments.js`, `claims.js` | See the end of this page |
| `keyboard.js`, `accessibility.js`, `performance.js` | Use without a mouse; axe-core on every page; speed with the large copy |
| `everything.js` | Opens every page a role can reach, presses every button and sends every form once. `ROLES=doctor` for one role, `PAGES=700` for the limit, `AXE=1` checks each page with axe-core too. Changes many records of the copy |
| `portal.js` | Patient portal |
| `reports.js` | Scheduled reports and their archive |
| `reports-all-dates.js` | Every report without a date: all records, the same as the widest period; PDF, Excel, one date, back to all |
| `reports-not-empty.js` | Every report in the three demo hospitals has records (database from `Create-Database.ps1 -DemoData`) |
| `superadmin.js` | Pages of the SuperAdmin |
| `assistant.js` | Questions of `tests/assistant/questions.json`, rights, safety |
| `assistant-offline.js` | Assistant without the model (start with `Assistant__BaseUrl=http://localhost:9`). With `ONLINE=1`: Spanish and French |
| `licence-expired.js` | What stays open after expiry. Set the licence of the copy to expired first, and back afterwards |

## Tools

| File | Makes |
|---|---|
| `build-help-index.js` | `Help/pages.json`, the assistant's knowledge of the pages |
| `screenshots.js` | `docs/screenshots` and `guides/access.json` (menu per role) |
| `guides/build.js` | `docs/user-guides` |
| `guides/word.js <folder>` | `docs/MedyxHMS-Complete-Manual.docx`, from the guides and the pictures as jpg in the folder. Needs the npm package `docx`. Afterwards open the file in Word and update the table of contents |
| `guides/reference.js` | Function list, menu and page directory |
| `guides/traceability.js` | `docs/reference/TRACEABILITY_MATRIX.md`; stops when a named file, table or test does not exist |
| `translation-coverage.js` | A list of texts that are still English |
| `matrices.js` | The four reports in `docs/testing` from `results/`. Notes written by people are in `docs/testing/regression-notes.md` |

The list of all addresses: `MEDYX_INVENTORY=<path>/results/inventory.json dotnet test tests/MedyxHMS.BedManagement.Tests --filter PageInventoryTests`.

After changing a page run the four tools in this order. Restart the program after `build-help-index.js`.

## Payments and claims

`payments.js` starts a simulated provider on port 5699. Start the test copy with `Payments__Simulator=http://127.0.0.1:5699` (Development only). It changes the payment settings and puts them back. `claims.js` needs nothing extra.
