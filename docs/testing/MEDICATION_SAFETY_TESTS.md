# Medication safety tests

Run on 24 December 2026 against a test copy of the database. All patients, medicines, rules and reference entries are invented. **These tests show that the software does what it is told. They do not show that a clinical rule is right**: see [CLINICAL_RULE_VALIDATION.md](../clinical/CLINICAL_RULE_VALIDATION.md).

| Suite | Result |
|---|---|
| `tests/MedyxHMS.BedManagement.Tests` (`MedicationSafetyTests`, `ClinicalSafetyTests` and others) | 180 passed, 0 failed |
| `tests/browser/clinical.js` | 55 passed, 0 failed |
| `tests/browser/medication-safety.js` | 23 passed, 0 failed |

## What is covered

| Required test | Where | What is checked |
|---|---|---|
| Interactions | Both | A rule or an entry of the reference stops the order until the prescriber gives a reason |
| Allergy matching | Unit | Whole words only, medicine classes of the reference, free text of the registration form |
| Duplicates | Both | Same medicine or ingredient ordered twice; the same allergy recorded by two people at once |
| Missing reference data | Unit | The prescriber is told "Reference data missing"; the program never says "no interactions" |
| Invalid identifiers | Both | A code that is not in the reference in use cannot be linked; a broken file is refused |
| Activation and deactivation | Both | A new edition or rule has no effect before approval; taken out of use, it stops alerting |
| Unauthorised changes | Both | Author or importer cannot approve; an administrator cannot approve; reception cannot open the pages |
| Audit | Unit | Each step of a rule, a reference and an allergy leaves a record with person and time |
| Concurrent administration | Browser | Four simultaneous requests for one dose: one is kept, three are refused. The same for an as-needed dose |

## Faults found and fixed

| Fault | Fix |
|---|---|
| Two nurses could record the same as-needed dose at the same moment | The order is locked while a dose is recorded; the same dose within two minutes is refused |
| A dose different from the ordered one needed no reason | A reason is required |

## Not tested

- Real reference data: none is licensed for this installation.
- Barcode scanners as devices. The number they type is tested.
