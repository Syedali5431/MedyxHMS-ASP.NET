# State before the quality check

> Second complete check, 26 and 27 December 2026, branch `qa/second-complete-check`, starting from commit `9aa5839`.

- The program built without errors and started on a new database.
- 659 rule tests passed.
- The register held 66 defects, V1 to V66, all repaired.
- No package of the program has a known vulnerability.

## What the earlier tests did not cover

| Gap | What was added |
|---|---|
| Does an action with the number of a foreign record change another hospital | `foreign-records.js`. On the old program it failed: medicine links and results disappeared |
| What disappears together with a deleted record | `deletions.js`. On the old program 3 of 6 checks failed |
| Who can read which staff message | `messages.js`. On the old program 6 of 8 checks failed |
| Odd values in every field of every address, sent past the page | `odd-values.js`. The first run found about 60 addresses with a server error |
| Every page of a hospital without any records | `empty.js`. No fault found |
| The set-up of the second sign-in step, loaded twice | `sessions.js`, `TwoStepSetupTests` |

The second check found 13 defects, V67 to V79: [DEFECT_REGISTER.md](DEFECT_REGISTER.md).

## First complete check, 25 December 2026

It started from commit `650827e` with 588 rule tests and the defects V1 to V41, and found 24 defects, V42 to V65. V66 was found on 26 December.
