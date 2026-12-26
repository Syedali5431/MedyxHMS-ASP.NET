# MedyxHMS documents

> Last updated: 2026-12-26

**Start here:** using the program → [user guides](../user-guides/INDEX.md) · requirements → [PRD](PRD.md) · installing → [DEPLOYMENT-RUNBOOK](DEPLOYMENT-RUNBOOK.md) · programming → [ProgrammerTrainingGuide](../training/ProgrammerTrainingGuide.md)

## State of the project

| Document | Purpose |
|---|---|
| [FINAL_IMPLEMENTATION_REPORT_V2_2.md](../FINAL_IMPLEMENTATION_REPORT_V2_2.md) | Version 2.2: changes, faults, tests, limits, readiness |
| [Audit](../audit/COMPLETE_SYSTEM_AUDIT.md), [state of each requirement](../audit/FEATURE_VERIFICATION_MATRIX.md), [baseline](../audit/BASELINE_TEST_RESULTS.md) | What was found before version 2.2 |
| [FINAL_IMPLEMENTATION_REPORT_V2_1.md](../FINAL_IMPLEMENTATION_REPORT_V2_1.md) | Version 2.1: changes, faults, tests, limits, checklist |
| [FINAL_IMPLEMENTATION_REPORT.md](../FINAL_IMPLEMENTATION_REPORT.md) | The same for version 2.0 |
| [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md) | Each requirement with code, tables, tests, guide and state |
| [IMPLEMENTATION_PROGRESS.md](../IMPLEMENTATION_PROGRESS.md) | The stages of versions 2.1 and 2.2 |
| [MEDYX_EPIC_GAP_ANALYSIS.md](../MEDYX_EPIC_GAP_ANALYSIS.md) | Comparison with the functions of a large hospital system |
| [COMPLETE_TEST_REPORT.md](../COMPLETE_TEST_REPORT.md) | Tests that were run, with results |
| [SECURITY-AND-PRIVACY-AUSTRALIA.md](../SECURITY-AND-PRIVACY-AUSTRALIA.md) | Security check, Australian requirements, plan for a data breach |

## Using the program

| Document | Purpose |
|---|---|
| [MedyxHMS-Complete-Manual.docx](../MedyxHMS-Complete-Manual.docx) | One Word document with all modules, functions, steps and pictures |
| [user-guides](../user-guides/INDEX.md) | 11 guides by role, 27 by module, with pictures |
| [screenshots](../screenshots) | 164 pictures of the running program (invented records) |
| [MOBILE_USER_GUIDE.md](../mobile/MOBILE_USER_GUIDE.md) | The app for patients and staff |
| [ADMIN-GUIDE.md](ADMIN-GUIDE.md) | Checklist for administrators |
| [LICENCE-TOOL.md](LICENCE-TOOL.md), [LICENCE-GUIDE.md](../design/LICENCE-GUIDE.md) | Making and loading a licence |

## Reference

| Document | Purpose |
|---|---|
| [PRD.md](PRD.md) | Requirements and their state |
| [Functionality.md](Functionality.md) | What each part does and where the code is |
| [Modules.md](Modules.md) | The 37 modules |
| [Sidebar.md](Sidebar.md) | Menu and who sees what (generated) |
| [Function_List.md](Function_List.md) | Every page, action and service (generated) |
| [COMPLETE-PAGE-DIRECTORY.md](../COMPLETE-PAGE-DIRECTORY.md) | Every page with fields and buttons (generated) |
| [DEPLOYMENT-RUNBOOK.md](DEPLOYMENT-RUNBOOK.md) | Installing, upgrade, going back |

## Running the system

| Document | Purpose |
|---|---|
| [BACKUP_AND_RECOVERY.md](../operations/BACKUP_AND_RECOVERY.md), [DISASTER_RECOVERY_PLAN.md](../operations/DISASTER_RECOVERY_PLAN.md) | Backups, restore, plan for a failure |
| [SSO_CONFIGURATION_GUIDE.md](../security/SSO_CONFIGURATION_GUIDE.md) | Setting up single sign-on |
| [CLINICAL_APPROVAL_CHECKLIST.md](../clinical/CLINICAL_APPROVAL_CHECKLIST.md) | What qualified people must approve before use |
| [TRANSLATION_STATUS.md](../localization/TRANSLATION_STATUS.md) | State of the languages |

## Design

| Document | Purpose |
|---|---|
| Architecture: [application](../architecture/APPLICATION_ARCHITECTURE.md), [database](../architecture/DATABASE_ARCHITECTURE.md), [assistant](../architecture/AI_ARCHITECTURE.md), [integration](../architecture/INTEGRATION_ARCHITECTURE.md), [security](../architecture/SECURITY_ARCHITECTURE.md), [deployment](../architecture/DEPLOYMENT_ARCHITECTURE.md) | How the program is built |
| [Medicine reference](../clinical/MEDICATION_SAFETY_DESIGN.md), [alert rules](../clinical/CLINICAL_RULE_VALIDATION.md) | Clinical content and its approval |
| [FHIR](../integrations/FHIR_ARCHITECTURE.md), [Australian data fields](../integrations/AU_CORE_DATA.md), [analysers](../integrations/LAB_ANALYSER_INTEGRATION.md), [image archive](../integrations/DICOM_PACS_INTEGRATION.md), [payments](../finance/PATIENT_PORTAL_PAYMENTS.md), [claim files](../finance/INSURANCE_INTEGRATION.md), [video](../telemedicine/TELEMEDICINE_GUIDE.md) | Links to other systems |
| [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md) | Help assistant |
| [Single sign-on](../security/SSO_ARCHITECTURE.md), [mobile app](../mobile/MOBILE_ARCHITECTURE.md) and its [interface](../mobile/MOBILE_API_GUIDE.md), [languages](../localization/LOCALIZATION_ARCHITECTURE.md) | New in 2.2 |
| [LICENSING-DESIGN.md](../design/LICENSING-DESIGN.md) | Licence |
| [MOBILE-API-COMPATIBILITY.md](../design/MOBILE-API-COMPATIBILITY.md) | Mobile start-up interface |
| [SECURITY-PERFORMANCE-VALIDATION.md](../design/SECURITY-PERFORMANCE-VALIDATION.md) | Checklists |

## Testing and training

Results of version 2.2: [regression](../testing/REGRESSION_TEST_REPORT.md), [defects](../testing/DEFECT_REGISTER.md) and [repairs](../testing/BUG_FIX_REPORT.md), [clinical safety](../testing/CLINICAL_SAFETY_TEST_REPORT.md), [security](../security/SECURITY_TEST_REPORT.md), [load](../performance/LOAD_TEST_REPORT.md), [accessibility](../accessibility/ACCESSIBILITY_VERIFICATION.md), [assistant](../testing/CHATBOT_TEST_REPORT.md), [single sign-on](../testing/SSO_TEST_REPORT.md), [app](../testing/MOBILE_TEST_REPORT.md), [restore](../testing/RESTORE_TEST_REPORT.md), [FHIR](../integrations/FHIR_CONFORMANCE_REPORT.md), [analysers](../integrations/LAB_INTEGRATION_VERIFICATION.md), [image archive](../integrations/PACS_INTEGRATION_VERIFICATION.md), [payments](../finance/PAYMENT_VERIFICATION_REPORT.md), [insurance](../finance/INSURANCE_VERIFICATION_REPORT.md).

Results of version 2.1: [regression](../testing/REGRESSION_TEST_REPORT.md), [pages](../testing/PAGE_TEST_MATRIX.md), [modules](../testing/MODULE_TEST_MATRIX.md), [roles](../testing/ROLE_PERMISSION_TESTS.md), [security](../security/SECURITY_AUDIT_REPORT.md), [performance](../performance/PERFORMANCE_TEST_REPORT.md), [accessibility](../accessibility/ACCESSIBILITY_REPORT.md).

[UAT.md](../testing/UAT.md) and [SAT.md](../testing/SAT.md) are the acceptance scripts for people (the Word files are the first edition of April 2026). [tests/browser/README.md](../../tests/browser/README.md) explains the automatic tests. [TRAINING-SUPPORT-PLAN.md](../training/TRAINING-SUPPORT-PLAN.md) plans the training.

## History

[planning](../planning) holds the plans of June 2026, [migration-evidence](../migration-evidence) the move from the PHP program. They describe the state of their time.
