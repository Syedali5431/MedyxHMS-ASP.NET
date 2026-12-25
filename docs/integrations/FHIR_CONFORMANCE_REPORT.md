# FHIR conformance report

24 December 2026, AU Core on 26 December 2026. Interface: [FHIR_API_GUIDE.md](FHIR_API_GUIDE.md).

## Statement

| Question | Answer |
|---|---|
| Are the resources valid FHIR **R4** (4.0.1)? | Yes, for the resources tested: 0 errors |
| Do they meet the **AU Core** 2.0.0 profiles? | The tested sample does: 0 errors with the HL7 validator, when the program has the rights for Australian details and SNOMED CT codes. Without the second right the vital signs do not |
| Does the **whole interface** conform to AU Core? | **Not claimed.** Several codes and parts of the sign-in for apps are missing, see below |
| Was a partner system connected? | No |
| Is there a certificate? | No |

## How it was checked

| Tool | What it checks | Result |
|---|---|---|
| Firely .NET SDK, strict parser | Names, types, required parts, codes | All 14 types |
| Firely validator with the published R4 definitions (`Hl7.Fhir.Specification.Data.R4`), including the profiles for vital signs | Cardinality, rules (invariants), references, value sets | 31 resources of 14 types: **0 errors, 1 note** (the list of MIME types cannot be looked up without a terminology server) |
| HL7 validator 7.0.10 (Java) with the package `hl7.fhir.au.core` 2.0.0 (`au-core.js`) | The AU Core profile of every resource that has one, the codes with the terminology server of HL7 | 0 errors ([report](../testing/FIREFOX_AU_CORE_REPORT.md)) |
| Counter-check | A vital sign damaged on purpose is found | Passed |
| `fhir.js` over HTTP | Access, search, paging, limits, audit | 24 passed, 0 failed |

The checks run with the unit tests (`FhirTests`), so a later change that breaks a resource is noticed.

The Australian fields were checked in the tests against the types, addresses and codes of AU Base 6.0.0. The extensions are defined outside R4, so the R4 definitions cannot check them.

## Fault found and fixed

A dose without a number was sent as a quantity without a value. It is now sent as text.

## What is missing for AU Core

| Item | State |
|---|---|
| IHI, Medicare and DVA numbers; HPI-I, HPI-O, ABN | Recorded, checked and sent since 25 December 2026 ([details](AU_CORE_DATA.md)) |
| SNOMED CT codes of vital signs | Sent since 26 December 2026 with a right of its own |
| SNOMED CT-AU, AMT and LOINC codes for tests, medicines, procedures, allergies | Codes of the hospital only; needs mapping and licences. The validator reports this as warnings |
| Indigenous status, sex at birth, gender identity, pronouns | Recorded and sent since 25 December 2026 |
| SMART App Launch | For doctors and nurses, one patient ([what is supported](SMART_APP_SIGN_IN.md)). Missing: sign-in of patients, `openid`, refresh tokens |

## Acceptance with a partner

1. Agreement, purpose and privacy assessment.
2. Partner names profiles, resource types and searches it needs.
3. Validate a sample of each type with the Java validator and the partner's profiles.
4. Create a client with only the types it needs; the hospital of the client is fixed.
5. Test with invented patients in the partner's test system: patient, search with several pages, updated record, removed right, wrong key.
6. A clinician compares ten records on both sides.
7. Agree who watches errors and how the key is changed.

State: **blocked**, no partner available.
