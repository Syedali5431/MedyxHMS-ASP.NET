# Clinical safety: test report

24 December 2026, test copy, invented patients and medicines. **The tests show that the software follows the rules. They do not show that a rule is medically right.**

| Suite | Result |
|---|---|
| `clinical.js` | 55 passed, 0 failed |
| `medication-safety.js` | 23 passed, 0 failed |
| `triage-scale.js` | 8 passed, 0 failed |
| `operations.js` | 47 passed, 0 failed |
| Unit tests (`ClinicalSafetyTests`, `MedicationSafetyTests`, `TriageScaleTests`, `ReleasedResultsTests` and others) | 397 passed, 0 failed |

| Required test | Result | How |
|---|---|---|
| Missing reference data | Passed | Message "Reference data missing", never "no interactions" |
| Invalid medicine identifiers | Passed | Unknown code cannot be linked; broken file refused |
| Duplicate orders | Passed | Stopped until a reason is given; same dose recorded by several people at once counts once |
| Allergy matching | Passed | Whole words, classes of the reference, free text of the registration |
| Rule switched on and off | Passed | No effect before approval; no alert after switching off |
| Changes without the right | Passed | Author cannot approve; administrator cannot approve; other roles have no access |
| Back to an earlier version | Passed | Rules, reference and triage scale |
| Answering an alert | Passed | A critical alert needs a reason; person and time are kept |
| Release of results | Passed | Unsigned values are hidden in the portal, its PDF, the data copy and the app |

## Faults found and fixed

| Fault | Danger | Repair |
|---|---|---|
| One administrator could change the triage scale alone, without a trace | Wrong waiting times | Versions, second doctor, history |
| Patients saw laboratory and imaging values nobody had signed | Wrong or unexplained values | Shown after signature only |

## Not tested

Real medicines data, real wristbands and scanners, use by clinical staff on a ward.
