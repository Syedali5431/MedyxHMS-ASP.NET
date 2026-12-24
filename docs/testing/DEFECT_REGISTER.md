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

{{defects-more}}Open defects known to the developer: **none**. Known limits are not defects and are listed in the [PRD](../reference/PRD.md#30-known-limitations).
