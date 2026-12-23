# Progress of version 2.1

Branch `feature/v2.1-remaining-features`. Updated after each stage.

## Stage 1: baseline (done)
- **Work:** every item MD1 to MD49 checked in the code. Result: [IMPLEMENTATION_GAP_ANALYSIS_V2_1.md](IMPLEMENTATION_GAP_ANALYSIS_V2_1.md).
- **Tests:** 263 unit tests passed. Browser suites as listed there.

## Stage 2: medication safety (done, clinical approval open)
- **Work:** rules with versions, tests, approval by a second person, rollback; medicine reference import and links; allergy verification and history; two dose-recording faults fixed.
- **Files:** `Services/Clinical/RuleGovernanceService.cs`, `MedicineReferenceService.cs`, `DecisionSupportService*.cs`, `ChartService.cs`, `MedicationAdministrationService.cs`, `Models/Clinical/MedicationSafety.cs`, `Views/DecisionSupport`, `Views/MedicineReference`. 9 new tables, none changed.
- **Tests:** [MEDICATION_SAFETY_TESTS.md](testing/MEDICATION_SAFETY_TESTS.md).
- **Open:** a licensed medicine reference; clinical approval of every rule.

## Stage 3: FHIR (done, read-only)
- **Work:** 14 resource types, access for programs, capability statement, audit, limits.
- **Files:** `Controllers/Integration`, `Services/Integration`, `Models/Integration`, `Views/Integrations`. 1 new table.
- **Tests:** [FHIR_TEST_REPORT.md](testing/FHIR_TEST_REPORT.md).
- **Faults found on the way and fixed:** people signing in at the same moment could get an error page (database deadlock in `ConcurrentSessionService`); one person signing in on two devices at once could too (`AccountController`). Test: `tests/browser/sign-in-together.js`, 0 of 3 rounds before, all after.
- **Open:** AU Core conformance, SMART App Launch, partner agreements.

## Next
Stage 4: laboratory analysers and DICOM.
