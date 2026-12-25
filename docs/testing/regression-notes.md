## Faults found in version 2.2

41 faults, V1 to V41, all repaired: [DEFECT_REGISTER.md](DEFECT_REGISTER.md) and [BUG_FIX_REPORT.md](BUG_FIX_REPORT.md).

## Faults found in version 2.1

Each fault was seen in the running program, repaired, and tested again.

| No. | Fault | Cause | Repair | Test that guards it |
|---|---|---|---|---|
| R1 | A bill could be paid twice, or with more than was owed | The amount was not compared with the rest of the bill, and two payments at the same moment did not see each other | `BillingService.ProcessPaymentAsync` locks the bill and refuses more than is owed; clear message on the page | `workflows.js`, `payments.js` |
| R2 | A payment at the desk left no entry in the audit log | Missing | `BillingController.Pay` writes `PAYMENT` | `workflows.js` |
| R3 | A person whose sign-up was approved could sign in, but had no single rights | Only the Identity role was given, not the staff record and staff role | `AccountsApprovalController.Approve` creates both; an employee number in use is refused | `records.js` |
| R4 | Many saving actions left no audit entry | Each page had to write its own | `Extensions/SaveAudit.cs` writes one when the page wrote none | `workflows.js` |
| R5 | Deleting an outpatient visit left no entry | Missing | `OPDController.Delete` | `workflows.js` |
| R6 | Charts on six dashboards grew without end | No fixed height around them | Frame of 300 pixels | measured in the browser |
| R7 | Low contrast of "in progress" in the theatre plan and in the password box of dark themes | Fixed colours | Colours changed | `everything.js` with `AXE=1` |
| R8 | Empty mail links on patient and staff pages | Link shown without an address | "Not recorded" | `everything.js` with `AXE=1` |
| R9 | A report made by the schedule was missing in the list for up to five minutes | The list was kept in memory | Not kept any more | `reports.js` |
| R10 | The method for the department report listed the staff of all hospitals although one was chosen. No page uses it, so nothing was shown to anyone | The stored procedure does not know the hospital, and the key in memory did not hold it | Own query when a hospital is chosen; hospital in the key | `HospitalGroupTests` |
| R11 | An error page when one person signed in on several devices at the same moment | The database ended one of two transactions that waited for each other | `ConcurrentSessionService` tries again, up to four times | `sign-in-together.js` |
| R12 | Record numbers, texts of empty lists and struck-out measurements were hard to read | Pink and light grey of Bootstrap, transparent rows | Colours of the theme | `everything.js` with `AXE=1` |
| R13 | A request that was too large was answered with an error 500 | The size was not expected while reading | Answer 413 | `SecurityRulesTests` |
| R14 | Close and Cancel did nothing in the delete questions of staff and appointments, in the appointment window of the calendar, and on two warnings | They used the attributes of an older version of Bootstrap | New attributes in six pages | `records.js`, `ThemePaletteTests` |
| R15 | The insurance of a removed patient could be changed; "not found" came only after saving | The page did not ask whether the patient is active | Refused from the start, as in the list | `records.js` |
| R16 | In the theatre plan a finished operation covered the next one | It was drawn at its planned time, although it had ended early | Real times; tiles that overlap get a line of their own | `everything.js` with `AXE=1` |

## Not tested

- Real partners: identity providers, payment providers, insurers, analysers, image archive, mail and SMS accounts. Simulated ones were used.
- Receipt, label and wristband printers; barcode scanners.
- Firefox, Safari, screen readers. The Android app ran on an emulator only, not on a real phone; there is no iPhone version.
- The charts of the reports, the text of their PDF files and own templates. The figures and rows of all 44 reports are compared with the database, on the page and in Excel.
- Many people over a real network; years of data.
- The clinical content of forms, categories and rules. That is the task of qualified staff.
