# Tests of analyser and PACS connections

Run on 24 December 2026 with **simulated** equipment and invented patients: a program that talks HL7 over the network like an analyser, and a small DICOMweb server. No real analyser, PACS or scanner was connected.

| Suite | Result |
|---|---|
| `DiagnosticIntegrationTests` (xUnit) | all passed |
| `tests/browser/diagnostics.js` | 22 passed, 0 failed |
| `tests/browser/operations.js` (imaging and laboratory work by hand) | 47 passed, 0 failed |

| Required test | What is checked |
|---|---|
| Valid messages | HL7, ASTM with and without frames, CSV; the result is entered and stays open for a person |
| Invalid messages | Wrong type, missing parts, wrong checksum, incomplete text: kept as failed and answered with `AE` |
| Duplicates | The same message twice: acknowledged, counted, entered once |
| Interruptions | A connection cut half-way stores nothing; the repeat works. A silent PACS gives a message, not an error page |
| Wrong patient | Result refused; study not linked |
| Unsupported tests and units | Refused with the reason |
| Retry | A sample that arrives late is entered at the next attempt; after six attempts a person decides |
| Unauthorised | Nurses cannot open the pages; laboratory staff cannot set up analysers; a preview needs a sign-in |
| Secrets | The PACS password is encrypted, not shown, and not sent over plain http |

## To do at the hospital before use

1. Connect each real analyser to a test installation.
2. Compare every linked test with the analyser's own print-out, including high, low and unusual values.
3. Have a pathologist approve the comparison.
