# Baseline before version 2.2

Measured on 24 December 2026 on the unchanged version 2.1 (commit `81dcaca`), against a copy of the database with invented patients.

| Check | Result |
|---|---|
| Working tree | Clean |
| Build | 0 errors, 0 warnings |
| Unit tests | 431 passed, 0 failed |
| Packages with a known weakness | None |
| Browser suites | 611 checks passed, 0 failed |

| Suite | Passed | Suite | Passed |
|---|---:|---|---:|
| assistant | 123 | operations | 47 |
| attack | 18 | pages | 9 |
| claims | 10 | payments | 21 |
| clinical | 55 | permissions | 3 |
| diagnostics | 22 | portal | 26 |
| fhir | 24 | records | 76 |
| keyboard | 6 | reports | 10 |
| medication-safety | 23 | security | 74 |
| superadmin | 13 | telemedicine | 27 |
| workflows | 24 | | |

Not run for the baseline, but run at the end: every page as every role (`roles.js`, `everything.js`), accessibility, load, sign-in together, assistant without a model, expired licence.

**All tests passed, and still faults were found** by reading the code and comparing figures with the database: see the [defect register](../testing/DEFECT_REGISTER.md). Green tests show only what they look at.
