# FHIR test report

Run on 24 December 2026 against a test copy of the database, with synthetic patients.

| Suite | Result |
|---|---|
| `FhirTests` (xUnit) | 26 passed, 0 failed |
| `tests/browser/fhir.js` (over HTTP) | 24 passed, 0 failed; repeated on 25 December 2026 |
| `AustralianDataTests` (xUnit), 25 December 2026 | 29 passed, 0 failed |
| `tests/browser/australian-data.js`, 25 December 2026 | 20 passed, 0 failed |

| Required test | What is checked |
|---|---|
| Valid retrieval | All 14 types are parsed by the strict R4 model of HL7 for .NET, which refuses unknown elements, wrong codes and missing required parts |
| Invalid requests | Unknown types, ids, parameters and formats, wrong dates: an OperationOutcome without internal details |
| Missing fields | Records without optional values stay valid resources |
| Authentication | No token, wrong token, token of another key, switched-off and expired client, website sign-in: refused |
| Cross-hospital | A client of another hospital finds neither the patient nor any of the records |
| Confidential charts | Closed while the restriction is active |
| Pagination | The links lead through every entry exactly once |
| Validation | Search values are checked; an unknown parameter is refused |
| Concurrency | 20 requests at once give the same answer |
| Limits and audit | More than 300 requests a minute are refused; reads, searches, tokens and refusals are in the audit log |

## Not tested

- The HL7 validator with the AU Core profiles. The interface does not claim AU Core conformance.
- A connection to a real partner system.
