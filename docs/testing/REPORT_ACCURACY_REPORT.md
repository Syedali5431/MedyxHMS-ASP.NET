# Accuracy of the reports

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

- **`figures.js`** adds up money, visits and stock directly in the database and compares them with the pages.
- **`figures-reports.js`** compares the totals of the 44 reports with the database.
- **`figures-rows.js`** compares every row, for several time spans, roles and the Excel and CSV files.
- **`reports.js`** checks filters, wrong and empty time spans, printouts and rights.

**Limits.** Charts were looked at, not calculated again. PDF files were opened and their size and pages checked; their text was not compared number by number. Templates a hospital makes itself cannot be compared with anything. The money for medicines counts on the day of the bill, not on the day of the payment.

## figures.js: 18 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| R2 2026-01-01 to 2026-12-31 | PASSED |
| R6 2026-01-01 to 2026-12-31 | PASSED |
| R7 2026-01-01 to 2026-12-31 | PASSED |
| R21 2026-01-01 to 2026-12-31 | PASSED |
| R39 2026-01-01 to 2026-12-31 | PASSED |
| R2 2026-11-01 to 2026-11-30 | PASSED |
| R6 2026-11-01 to 2026-11-30 | PASSED |
| R7 2026-11-01 to 2026-11-30 | PASSED |
| R21 2026-11-01 to 2026-11-30 | PASSED |
| R39 2026-11-01 to 2026-11-30 | PASSED |
| R2 2026-12-05 to 2026-12-05 | PASSED |
| R6 2026-12-05 to 2026-12-05 | PASSED |
| R7 2026-12-05 to 2026-12-05 | PASSED |
| R21 2026-12-05 to 2026-12-05 | PASSED |
| R39 2026-12-05 to 2026-12-05 | PASSED |
| R28 salaries of a month | PASSED |
| every salary adds up | PASSED |
| every payment is part of its bill | PASSED |

## figures-reports.js: 71 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| R3 2026-01-01 to 2026-12-31 | PASSED |
| R4 2026-01-01 to 2026-12-31 | PASSED |
| R5 2026-01-01 to 2026-12-31 | PASSED |
| R8 2026-01-01 to 2026-12-31 | PASSED |
| R9 2026-01-01 to 2026-12-31 | PASSED |
| R10 2026-01-01 to 2026-12-31 | PASSED |
| R12 2026-01-01 to 2026-12-31 | PASSED |
| R13 2026-01-01 to 2026-12-31 | PASSED |
| R14 2026-01-01 to 2026-12-31 | PASSED |
| R15 2026-01-01 to 2026-12-31 | PASSED |
| R16 2026-01-01 to 2026-12-31 | PASSED |
| R18 2026-01-01 to 2026-12-31 | PASSED |
| R19 2026-01-01 to 2026-12-31 | PASSED |
| R20 2026-01-01 to 2026-12-31 | PASSED |
| R23 2026-01-01 to 2026-12-31 | PASSED |
| R22 2026-01-01 to 2026-12-31 | PASSED |
| R24 2026-01-01 to 2026-12-31 | PASSED |
| R25 2026-01-01 to 2026-12-31 | PASSED |
| R26 2026-01-01 to 2026-12-31 | PASSED |
| R27 2026-01-01 to 2026-12-31 | PASSED |
| R29 2026-01-01 to 2026-12-31 | PASSED |
| R30 2026-01-01 to 2026-12-31 | PASSED |
| R31 2026-01-01 to 2026-12-31 | PASSED |
| R33 2026-01-01 to 2026-12-31 | PASSED |
| R35 2026-01-01 to 2026-12-31 | PASSED |
| R36 2026-01-01 to 2026-12-31 | PASSED |
| R38 2026-01-01 to 2026-12-31 | PASSED |
| R40 2026-01-01 to 2026-12-31 | PASSED |
| R41 2026-01-01 to 2026-12-31 | PASSED |
| R42 2026-01-01 to 2026-12-31 | PASSED |
| R44 2026-01-01 to 2026-12-31 | PASSED |
| R50 2026-01-01 to 2026-12-31 | PASSED |
| R3 2026-11-01 to 2026-11-30 | PASSED |
| R4 2026-11-01 to 2026-11-30 | PASSED |
| R5 2026-11-01 to 2026-11-30 | PASSED |
| R8 2026-11-01 to 2026-11-30 | PASSED |
| R9 2026-11-01 to 2026-11-30 | PASSED |
| R10 2026-11-01 to 2026-11-30 | PASSED |
| R12 2026-11-01 to 2026-11-30 | PASSED |
| R13 2026-11-01 to 2026-11-30 | PASSED |
| R14 2026-11-01 to 2026-11-30 | PASSED |
| R15 2026-11-01 to 2026-11-30 | PASSED |
| R16 2026-11-01 to 2026-11-30 | PASSED |
| R18 2026-11-01 to 2026-11-30 | PASSED |
| R19 2026-11-01 to 2026-11-30 | PASSED |
| R20 2026-11-01 to 2026-11-30 | PASSED |
| R23 2026-11-01 to 2026-11-30 | PASSED |
| R22 2026-11-01 to 2026-11-30 | PASSED |
| R24 2026-11-01 to 2026-11-30 | PASSED |
| R25 2026-11-01 to 2026-11-30 | PASSED |
| R26 2026-11-01 to 2026-11-30 | PASSED |
| R27 2026-11-01 to 2026-11-30 | PASSED |
| R29 2026-11-01 to 2026-11-30 | PASSED |
| R30 2026-11-01 to 2026-11-30 | PASSED |
| R31 2026-11-01 to 2026-11-30 | PASSED |
| R33 2026-11-01 to 2026-11-30 | PASSED |
| R35 2026-11-01 to 2026-11-30 | PASSED |
| R36 2026-11-01 to 2026-11-30 | PASSED |
| R38 2026-11-01 to 2026-11-30 | PASSED |
| R40 2026-11-01 to 2026-11-30 | PASSED |
| R41 2026-11-01 to 2026-11-30 | PASSED |
| R42 2026-11-01 to 2026-11-30 | PASSED |
| R44 2026-11-01 to 2026-11-30 | PASSED |
| R50 2026-11-01 to 2026-11-30 | PASSED |
| R1 the day with the most payments | PASSED |
| R28 every figure of a month | PASSED |
| R11 medicines that expire | PASSED |
| R43 beds on a day and in 30 days | PASSED |
| R17 blood in stock | PASSED |
| R32 accounts of patients | PASSED |
| R34 stock | PASSED |

## reports.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| schedules a daily report | PASSED |
| schedules a weekly report | PASSED |
| schedules a monthly report | PASSED |
| schedules a quarterly report | PASSED |
| schedules a yearly report | PASSED |
| the server produces it when it is due | PASSED |
| the owner is told and downloads the PDF | PASSED |
| others cannot download it | PASSED |
| a file path that is sent along is ignored | PASSED |
| no script or server errors | PASSED |

## figures-rows.js: 305 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| R2 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R3 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R4 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R8 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R5 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R6 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R7 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R9 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R10 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R12 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R13 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R14 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R15 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R16 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R18 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R19 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R20 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R21 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R22 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R23 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R24 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R25 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R26 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R27 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R29 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R30 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R31 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R33 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R35 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R36 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R38 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R39 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R40 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R41 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R42 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R44 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R50 hospital 1 2026-01-01 to 2026-12-31 | PASSED |
| R2 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R3 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R4 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R8 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R5 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R6 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R7 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R9 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R10 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R12 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R13 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R14 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R15 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R16 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R18 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R19 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R20 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R21 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R22 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R23 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R24 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R25 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R26 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R27 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R29 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R30 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R31 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R33 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R35 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R36 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R38 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R39 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R40 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R41 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R42 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R44 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R50 hospital 1 2026-11-15 to 2026-12-05 | PASSED |
| R2 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R3 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R4 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R8 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R5 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R6 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R7 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R9 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R10 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R12 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R13 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R14 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R15 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R16 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R18 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R19 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R20 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R21 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R22 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R23 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R24 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R25 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R26 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R27 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R29 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R30 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R31 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R33 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R35 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R36 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R38 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R39 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R40 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R41 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R42 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R44 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R50 hospital 1 2025-03-10 to 2025-03-12 | PASSED |
| R1 hospital 1 reportDate=2026-01-28 | PASSED |
| R11 hospital 1 endDate=2027-06-30 | PASSED |
| R17 hospital 1 | PASSED |
| R28 hospital 1 month=2026-12 | PASSED |
| R32 hospital 1 | PASSED |
| R34 hospital 1 | PASSED |
| R43 hospital 1 reportDate=2026-01-28 | PASSED |
| R1 hospital 1 reportDate=2026-12-27 | PASSED |
| R43 hospital 1 reportDate=2026-12-27 | PASSED |
| R1 hospital 1 reportDate=2025-03-10 | PASSED |
| R43 hospital 1 reportDate=2025-03-10 | PASSED |
| R1 hospital 1 reportDate=2025-03-11 | PASSED |
| R43 hospital 1 reportDate=2025-03-11 | PASSED |
| R1 hospital 1 reportDate=2025-03-12 | PASSED |
| R43 hospital 1 reportDate=2025-03-12 | PASSED |
| R2 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R3 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R4 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R8 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R5 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R6 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R7 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R9 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R10 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R12 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R13 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R14 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R15 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R16 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R18 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R19 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R20 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R21 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R22 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R23 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R24 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R25 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R26 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R27 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R29 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R30 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R31 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R33 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R35 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R36 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R38 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R39 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R40 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R41 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R42 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R44 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R50 hospital 2 2026-01-01 to 2026-12-31 | PASSED |
| R2 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R3 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R4 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R8 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R5 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R6 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R7 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R9 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R10 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R12 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R13 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R14 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R15 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R16 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R18 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R19 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R20 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R21 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R22 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R23 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R24 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R25 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R26 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R27 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R29 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R30 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R31 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R33 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R35 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R36 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R38 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R39 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R40 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R41 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R42 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R44 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R50 hospital 2 2025-03-10 to 2025-03-12 | PASSED |
| R1 hospital 2 reportDate=2026-01-28 | PASSED |
| R11 hospital 2 endDate=2027-06-30 | PASSED |
| R17 hospital 2 | PASSED |
| R28 hospital 2 month=2026-12 | PASSED |
| R32 hospital 2 | PASSED |
| R34 hospital 2 | PASSED |
| R43 hospital 2 reportDate=2026-01-28 | PASSED |
| R1 hospital 2 reportDate=2026-12-27 | PASSED |
| R43 hospital 2 reportDate=2026-12-27 | PASSED |
| R1 hospital 2 reportDate=2025-03-10 | PASSED |
| R43 hospital 2 reportDate=2025-03-10 | PASSED |
| R1 hospital 2 reportDate=2025-03-11 | PASSED |
| R43 hospital 2 reportDate=2025-03-11 | PASSED |
| R1 hospital 2 reportDate=2025-03-12 | PASSED |
| R43 hospital 2 reportDate=2025-03-12 | PASSED |
| R2 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R3 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R4 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R8 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R5 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R6 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R7 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R9 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R10 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R12 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R13 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R14 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R15 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R16 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R18 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R19 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R20 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R21 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R22 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R23 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R24 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R25 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R26 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R27 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R29 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R30 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R31 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R33 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R35 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R36 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R38 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R39 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R40 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R41 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R42 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R44 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R50 all hospitals 2026-01-01 to 2026-12-31 | PASSED |
| R2 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R3 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R4 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R8 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R5 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R6 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R7 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R9 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R10 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R12 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R13 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R14 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R15 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R16 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R18 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R19 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R20 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R21 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R22 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R23 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R24 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R25 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R26 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R27 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R29 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R30 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R31 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R33 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R35 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R36 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R38 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R39 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R40 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R41 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R42 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R44 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R50 all hospitals 2025-03-10 to 2025-03-12 | PASSED |
| R1 all hospitals reportDate=2026-01-28 | PASSED |
| R11 all hospitals endDate=2027-06-30 | PASSED |
| R17 all hospitals | PASSED |
| R28 all hospitals month=2026-12 | PASSED |
| R32 all hospitals | PASSED |
| R34 all hospitals | PASSED |
| R43 all hospitals reportDate=2026-01-28 | PASSED |
| R1 all hospitals reportDate=2026-12-27 | PASSED |
| R43 all hospitals reportDate=2026-12-27 | PASSED |
| R1 all hospitals reportDate=2025-03-10 | PASSED |
| R43 all hospitals reportDate=2025-03-10 | PASSED |
| R1 all hospitals reportDate=2025-03-11 | PASSED |
| R43 all hospitals reportDate=2025-03-11 | PASSED |
| R1 all hospitals reportDate=2025-03-12 | PASSED |
| R43 all hospitals reportDate=2025-03-12 | PASSED |
| R44 one person | PASSED |
