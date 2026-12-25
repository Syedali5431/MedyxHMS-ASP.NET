# State before the quality check

> 25 December 2026, branch `qa/complete-check`, starting from commit `650827e`.

- The program built without errors and started on a new database.
- 588 rule tests passed. The browser suites of release 2.2 passed.
- The register held 41 defects, V1 to V41, all repaired.
- The requirements document speaks of 37 modules and 305 pages. The program lists 870 addresses: 454 that open or download something and 416 that save, in 90 controllers. The help knows 307 pages.

## What the earlier tests did not cover

| Gap | What was added |
|---|---|
| Several people at the same moment | `concurrency.js`. On the old program 8 of 9 cases failed |
| Loss of the database, a crash while saving | `reliability.js` |
| Do all records fit together | `integrity.js`, 75 checks |
| Search, sort, pages and export of every list | `lists.js` |
| Nine screen sizes, a second browser | `screens.js` |
| Saving actions that no test had carried out: 107 of 416 | `actions.js` and the request log |

The quality check found 24 defects, V42 to V65: [DEFECT_REGISTER.md](DEFECT_REGISTER.md).
