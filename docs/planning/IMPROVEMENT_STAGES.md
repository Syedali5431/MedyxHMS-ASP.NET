# Improvement stages

**Date:** 30 December 2026. Made from the comparison of MedyxHMS with leading hospital systems (public information about them, and the code of MedyxHMS).

**Way of working:** one stage at a time. A stage is finished when it is built, tested on a test copy with invented patients, described in the guides and committed. Then the push is asked for, and only after that the next stage starts.

**Clinical content:** every scale, limit and medical rule stays off, or is marked as not approved, until the hospital's own clinicians approve it.

| Stage | Subject | State |
|---|---|---|
| 1 | Blood bank safety | Built and tested, 30 December 2026; the rules need the approval of the transfusion lead |
| 2 | One patient, one record | Built and tested, 30 December 2026 |
| 3 | Medicine reconciliation | Built and tested, 30 December 2026; the matching of names needs the approval of a clinical pharmacist |
| 4 | Early warning score | Built and tested, 30 December 2026; the hospital has to enter and approve its scale |
| 5 | Register of controlled medicines | Built and tested, 30 December 2026; the pharmacist in charge decides which medicines are controlled |
| 6 | Order sets | Built and tested, 30 December 2026; the hospital writes and approves its own sets |
| 7 | Microbiology and resistance | Built and tested, 30 December 2026; the hospital enters and approves its lists, standard and alert rules |
| 8 | Waiting list and reminders by SMS | Built and tested, 31 December 2026; sending real SMS needs an account with a provider |
| 9 | Portal: messages and access for parents and carers | Built and tested, 31 December 2026; the age limit needs the approval of the hospital |
| 10 | Growth charts, bed forecast, ledger | Built and tested, 31 December 2026; the growth reference needs the approval of the medical board |
| 11 | Australian connections | Needs outside partners |
| 12 | Drafts of notes by a local model | Built and tested, 1 January 2027; switched off until the hospital approves its use |
| 13 | Proof in use | Needs the hospital |

## Stage 1: Blood bank safety

1. **Bags:** number, component, blood group, expiry date, source; expired bags cannot be given out
2. **Blood group of the patient:** tested by the laboratory and confirmed by a second person
3. **Cross-match:** per bag, with sample and end of validity; a compatible bag is kept for the patient
4. **Issue:** the program refuses a bag of the wrong group, without a cross-match, or expired; emergency release by a doctor with a reason
5. **Transfusion:** check at the bedside by two people, start, end, return of a bag
6. **Reactions:** report, stop, notice to the care team and the laboratory, investigation
7. Tests, demo data, scripts, guides

## Stage 2: One patient, one record

1. Warning at registration about the same or a similar name with the same birth date, phone or e-mail
2. List of possible double records for administrators
3. Merging two records with a preview, a reason, an audit entry and the possibility to look up the old number
4. Tests, guides

## Stage 3: Medicine reconciliation

1. List of the medicines a patient takes at home, with source
2. Decision for each medicine at admission: continue, change, stop
3. The same at transfer and discharge; the list goes into the discharge report
4. Reminder when an admission has no reconciliation
5. Tests, guides

## Stage 4: Early warning score

1. Scales as versions with a second approval, as with the triage scale; none is in force after the installation
2. Score calculated from the vital signs, shown with its parts and its course
3. Steps that follow from the score: notice, repeat time, escalation when nobody answers
4. Tests, guides

## Stage 5: Register of controlled medicines

1. Mark a medicine as controlled
2. Register per ward and pharmacy: received, given, discarded, with a second person and a running balance
3. Count at the change of shift, differences are reported
4. Tests, guides

## Stage 6: Order sets

1. Sets of laboratory, imaging and medicine orders, written by one doctor and approved by another
2. Placing a set: every line can be left out, all safety checks run for every line
3. Tests, guides

## Stage 7: Microbiology and resistance

1. Culture results: material, growth, organism
2. Table of antibiotics with sensitive, intermediate, resistant
3. Link to infection control; overview of resistance for a period
4. Tests, guides

## Stage 8: Waiting list and reminders by SMS

1. Waiting list per doctor and department, with urgency
2. Offer of a free time to the next patient
3. Reminders by SMS with the existing provider settings and the patient's choice
4. Tests, guides

## Stage 9: Portal

1. Messages between patient and care team, with the notice that they are not for emergencies
2. Access for parents and carers, granted and ended by the hospital, with an age limit
3. Tests, guides

## Stage 10: Growth charts, bed forecast, ledger

1. Growth charts with published reference data, when their licence allows it
2. Expected discharges and free beds per day
3. Ledger with accounts, postings and balance
4. Tests, guides

## Stage 11: Australian connections (needs outside partners)

1. Upload to My Health Record: registration and conformance with the Australian Digital Health Agency
2. Electronic prescriptions: conformance scheme and a prescription exchange
3. Licensed medicine data

## Stage 12: Drafts of notes (built; the use needs a decision of the hospital)

1. Draft of a note or discharge report by a model on the hospital's own computer; patient data does not leave the hospital
2. Nothing is saved without the doctor's review

## Stage 13: Proof in use (needs the hospital)

1. Clinical approval ([checklist](../clinical/CLINICAL_APPROVAL_CHECKLIST.md))
2. Trial on one ward
3. Outside security test
4. Tests with real partners and devices
