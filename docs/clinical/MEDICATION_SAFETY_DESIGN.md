# Medication safety: design

## Principle

MedyxHMS contains **no medical knowledge**. It ships no interaction list, no dose limits and no allergy relations, and nothing was written by a language model. What it does:

1. It compares names that are already in the record (recorded allergy against ordered medicine, the same medicine twice).
2. It applies rules the hospital wrote, tested and approved.
3. It applies reference data the hospital imported under its own licence, approved and put in use.
4. It says so when it could **not** check something. Silence never means "checked".

It advises. The clinician decides, and the decision is stored with its reason.

## Reference data

### Sources that were looked at (December 2026)

| Source | Content | Use in a hospital product | Judgement |
|---|---|---|---|
| Interaction service of RxNav (US National Library of Medicine) | Interactions | [Ended on 2 January 2024](https://lhncbc.nlm.nih.gov/RxNav/information/FAQs.html) | Not available |
| [DDInter 2.0](https://ddinter2.scbdd.com/download/) | Interactions | Published for non-commercial use (secondary sources quote CC BY-NC-SA 4.0; the original terms page must be read before any use) | Not usable without the owners' written permission |
| DrugBank | Interactions, identifiers | Commercial use needs a paid licence | Possible with a contract |
| [Australian Medicines Terminology](https://implementer.digitalhealth.gov.au/ncts/the-amt-focusing-on-medicines) | Codes, products, ingredients | Free after registration and acceptance of two licences | Good for **codes** in Australia. It describes products; it is not an interaction source |
| Commercial knowledge bases (for example MIMS, AusDI, First Databank, Medi-Span) | Interactions, contraindications, allergies, duplicate therapy | Contract with the supplier | The usual way for a hospital. Ask for coverage of the country, update interval and permission to load the data into this program |

None of them is included. The choice, the licence and the clinical assessment belong to the hospital.

### Import file

One JSON file per edition, at most 30 MB and 200,000 entries. A supplier's own format is converted to it outside the program. A file with a mistake is refused as a whole, with the place of the mistake.

```json
{
  "name": "…", "publisher": "…", "version": "2026-12", "releasedOn": "2026-12-01", "region": "Australia", "licence": "Contract number …",
  "items": [
    { "codeSystem": "…", "code": "…", "name": "…", "ingredients": ["…"], "classes": ["…"], "duplicateGroup": "…" }
  ],
  "facts": [
    { "type": "Interaction", "subjectA": "…", "subjectB": "…", "severity": "Critical", "message": "…", "source": "…" }
  ]
}
```

| Type of statement | subjectA | subjectB |
|---|---|---|
| `Interaction` | ingredient, class or code | ingredient, class or code |
| `Contraindication` | ingredient, class or code | condition as `system:code`, compared with the coded problems of the patient |
| `Cross-sensitivity` | the medicine to avoid | the recorded allergy |
| `Warning` | ingredient, class or code | – |

Severity is `Information`, `Warning` or `Critical`. Every statement needs a source; it is shown with the alert.

### Life of an edition

Imported → approved (by a doctor or pharmacist who did not import it, for a named authority, with a review date) → in use → retired. Only one edition of a reference is in use. Putting a new one in use retires the old one in the same step; the old one can be put back at once. Editions are never deleted. The file's SHA-256 fingerprint is kept.

### Identifying a medicine

A pharmacist confirms for each medicine of the hospital which entry of the reference it is (**Medicine Reference > Link medicines**). Names are not matched automatically, because a wrong match would be worse than none. A medicine without a link produces the note *Reference data missing* on every order.

## Rules of the hospital

Four types: medicine interaction, duplicate therapy group, critical laboratory limit, vital sign limit.

| Property | Where |
|---|---|
| Identifier | R-0001 and so on |
| Description | Name and message |
| Clinical source | Required on every version |
| Version | Numbered; an approved version is never changed |
| Approval status | Draft, Approved, Rejected |
| Approving authority | Required at approval |
| Effective date, review date | Required at approval; overdue reviews are marked in the list |

* A draft cannot be approved before at least one test in which it must alert and one in which it must stay silent have passed. A failed test must be repeated. Tests run the same code as real orders.
* The author cannot approve.
* A new version waits for its effective date while the old one keeps working.
* A doctor can put an earlier approved version back in force at once. This makes a new version with the old wording.
* Switching off and on needs a reason. Switching on needs a doctor.
* Everything is in the history of the rule and in the audit log.

A rule whose review is overdue **keeps working** and is marked. Switching off a safety rule silently would be the greater danger.

## Allergies

Each entry has substance, type, reaction, severity, status, recorder, date, responsible clinician and a verification state: *Unverified*, *Verified* or *Refuted* with who, when and on what basis. Doctors and pharmacists verify. A change of reaction or severity makes the entry unverified again. The history lists every step.

* An unverified or refuted entry **still raises alerts** as long as it is active. To stop the alerts, a clinician sets it to *Inactive* or *Entered in error* with a reason.
* The same substance cannot be active twice for a patient, also when written with other capitals or punctuation. The database keeps this rule when two people save at the same moment.
* Free text of the registration form is never converted by the program. It is shown as unverified and raises alerts; a clinician can add it to the list with one click, and it stays unverified.
* Allergies recorded before version 2.1 were given the state *Unverified*.

## Giving medicines

| Check | How |
|---|---|
| Patient, medicine | Wristband and dose label must match, or the nurse confirms the check by hand; the method is stored |
| Order | Must be authorised and active |
| Time | Only times on the schedule, inside the time window |
| Dose | A dose that differs from the order needs a reason |
| Route | Shown from the order; part of the manual confirmation |
| Missed, refused, withheld | Needs a reason |
| Twice | A scheduled dose has a unique key in the database. For as-needed medicines the order is locked while a dose is saved, and a second record within two minutes is refused |
| Allergy recorded later | Stops the dose until the prescriber has decided |

## Code and tables

| Part | File | Tables |
|---|---|---|
| Rules | `Services/Clinical/RuleGovernanceService.cs` | `ClinicalRules`, `ClinicalRuleVersions`, `ClinicalRuleTests`, `ClinicalRuleEvents` |
| Checks | `DecisionSupportService.cs`, `DecisionSupportService.Reference.cs` | `ClinicalAlerts` |
| Reference | `MedicineReferenceService.cs` | `MedicineReferenceSets`, `MedicineReferenceItems`, `MedicineReferenceFacts`, `MedicineLinks` |
| Allergies | `ChartService.cs` | `PatientAllergies`, `PatientAllergyReviews`, `PatientAllergyEvents` |
| Doses | `MedicationAdministrationService.cs` | `MedicationOrders`, `MedicationAdministrations` |

The nine new tables stand beside the existing ones. At the first start, existing rules and allergies get their first version or state; the existing records are not changed.
