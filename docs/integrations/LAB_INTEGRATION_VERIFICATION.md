# Laboratory analysers: verification

24 December 2026. How it works: [LAB_ANALYSER_INTEGRATION.md](LAB_ANALYSER_INTEGRATION.md).

**State: tested with simulated analysers. No real analyser was available.**

| Test | Result |
|---|---|
| `diagnostics.js` (analysers and image archive) | 22 passed, 0 failed |
| `DiagnosticIntegrationTests` | part of the unit tests, 397 passed, 0 failed |

Covered: HL7 v2 over the network, ASTM and CSV as files; wrong patient, wrong unit, unknown code, repeated message, connection cut half-way, late sample, unreadable message, quality control rejected, access rights. A result is never completed or signed by the program.

## Acceptance of one analyser

Do this in a test installation. Record device, serial number, software version and the people present.

| No. | Step | Expected | Result |
|---|---|---|---|
| 1 | Connect the device and set address and port | Page shows the last contact | open |
| 2 | Link every code; compare the unit | Only tests of the device | open |
| 3 | Run a control sample | Value under quality control | open |
| 4 | 20 patient samples: low, normal, high, below and above the measuring range | Same value, unit and flag as the print-out | open |
| 5 | Barcode of another patient | Result refused | open |
| 6 | Pull out the network cable during sending | Nothing lost, nothing twice | open |
| 7 | Restart the server during sending | same | open |
| 8 | Repeat measurement of one sample | A person decides | open |
| 9 | Full working day in parallel with the old way | No difference | open |
| 10 | Pathologist signs | | open |

Not built: live ASTM over a serial cable, sending orders to the device, protocols of single makers.
