# FHIR interface: mapping

Only recorded values are sent. A value without a known code is sent as text.

| Resource | Source | Id | Notes |
|---|---|---|---|
| Patient | Patients | `12` | Patient number as identifier. With the right **Also Australian details**: IHI, Medicare, DVA, Indigenous status, gender identity, pronouns, sex at birth ([AU_CORE_DATA.md](AU_CORE_DATA.md)) |
| Practitioner | Doctors | `3` | Licence number as identifier; HPI-I with the same right |
| Organization | Hospitals | `1` | HPI-O and ABN with the same right |
| Encounter | OPD visits, admissions, emergency visits | `opd-5`, `ipd-7`, `ed-2` | Class AMB, IMP, EMER |
| Appointment | Appointments | `40` | FHIR requires an end. It comes from the slot length in the doctor's schedule; without one the end equals the start and a comment says that the length was not recorded |
| Observation | Vital signs, laboratory results | `vital-9-pulse`, `lab-31` | Vital signs with LOINC and UCUM codes, and SNOMED CT codes with the right for them; blood glucose without a LOINC code, because the sample type is not recorded. Laboratory: the code of the test catalogue |
| Condition | Problems of the chart | `4` | Code only for a known code system |
| AllergyIntolerance | Allergies of the chart; free text of the registration form | `6`, `text-12-1` | Free text is always `unconfirmed` |
| MedicationRequest | Medicine orders | `8` | Code from the confirmed medicine link |
| MedicationAdministration | Recorded doses | `15` | Refused or held doses are `not-done` with the reason |
| DiagnosticReport | Laboratory results, imaging reports | `lab-31`, `imaging-6` | Imaging only after authorisation |
| ServiceRequest | Orders except medicines | `21` | |
| Procedure | Theatre schedule | `2` | |
| DocumentReference | Discharge summaries | `3` | Completed ones only, as text inside the resource |

**Status of laboratory results:** signed off = `final`, completed without signature = `preliminary`. A result still in work is not sent.

**Left out:** entries made in error, struck-out vital signs, drafts, reports that are not authorised, and clinical notes.

**Code systems recognised:** SNOMED CT, ICD-10, ICD-10-AM, ICD-10-CM, LOINC, RxNorm.
