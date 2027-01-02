# State of every requirement

> Written by `node tests/browser/guides/traceability.js`. Code, tables and tests of each line: [TRACEABILITY_MATRIX.md](../reference/TRACEABILITY_MATRIX.md).

"2.1" is the state the audit found, "2.2" the state now. **Verified complete** means: works in the running program and is covered by a test that was run. It does not mean approved for patients. "Implemented, not fully tested" was added to the words of the order, for functions whose tests leave something out.

| State | 2.1 | 2.2 |
|---|---:|---:|
| VERIFIED COMPLETE | 43 | 55 |
| IMPLEMENTED BUT BROKEN | 5 | 0 |
| NOT IMPLEMENTED | 18 | 0 |
| REQUIRES CLINICAL VALIDATION | 8 | 19 |
| IMPLEMENTED, NOT FULLY TESTED | 5 | 5 |
| PARTIALLY IMPLEMENTED | 2 | 1 |
| BLOCKED BY EXTERNAL DEPENDENCY | 5 | 6 |

| ID | Requirement | 2.1 | 2.2 | Remark |
|---|---|---|---|---|
| MD1 | Sign-in and dashboard | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD2 | Patient registration, insurance, documents, search, export | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD3 | Appointments, conflicts, website requests | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD4 | Outpatient visits with fee and bill | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD5 | Admissions, transfers, charges, discharge report | IMPLEMENTED BUT BROKEN: bill of a stay left out charges added by hand | VERIFIED COMPLETE |  |
| MD6 | Bills, payments, receipts | IMPLEMENTED BUT BROKEN: part-paid bill of a stay shown as unpaid | VERIFIED COMPLETE | Never more than is owed, also with two cashiers at once |
| MD7 | Prescriptions, medicines, stock, expiry | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD8 | Laboratory from order to signature | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD9 | Radiology from order to report | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD10 | Blood stock and issue | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD72 | Medicine comparison: home medicines, decision at admission, transfer and discharge, list in the discharge report, reminder | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | A clinical pharmacist approves how names are matched, which salts count as one medicine and the time of the reminder |
| MD73 | Early warning score: approved scales, score with parts and course, alert with time for the answer, reminders, task to repeat | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The hospital enters the scale it has adopted; a doctor and the responsible committee approve it, its steps and its times |
| MD74 | Register of controlled medicines: signed by two people, running balance per place, doses from the chart, counts, differences settled | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The pharmacist in charge decides which medicines are controlled and whether the register may replace the one the law asks for |
| MD75 | Order sets: written by one doctor and approved by another, versions, every line can be left out and is checked, orders of a nurse authorised together | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The hospital writes and approves the content of every set |
| MD76 | Microbiology: cultures with growth, organisms and table of antibiotics, reports that are never changed, signature, warning about resistant medicines, decision of infection control, overview of resistance | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The hospital enters its organisms, antibiotics, standard and alert rules |
| MD77 | Waiting list with urgency, free times offered to the next patient, answers at the desk and in the portal, reminders by SMS to patients who agreed | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | Real SMS were not sent: that needs an account with an SMS provider |
| MD78 | Messages between patients and the hospital, answered by subject and reported when overdue; access of parents and carers to the portal, given and ended by the hospital, with an age limit | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The age limit, the subjects and the time for an answer need the approval of the hospital |
| MD79 | Growth charts with an approved, published reference; corrected age for children born early | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | Which reference is used at which ages needs the approval of the medical board |
| MD80 | Free beds of the coming days from expected discharges and planned admissions | NOT IMPLEMENTED | VERIFIED COMPLETE |  |
| MD81 | Ledger of each hospital: accounts, postings from bills, payments, purchases and salaries, balance, closed days | NOT IMPLEMENTED | VERIFIED COMPLETE | The accounts and the way of posting need the agreement of the accountant |
| MD82 | Drafts of notes by a model on the own computer: every line compared with the record by rules, marked, changed and saved by the doctor | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | Switched off until the hospital approves it; the quality on real records needs a trial |
| MD83 | Ordered laboratory tests and imaging on the bill by themselves: once, off again when cancelled, decision of the office for missing prices and paid tests | VERIFIED COMPLETE | VERIFIED COMPLETE | The hospital checks its price lists before it starts |
| MD84 | Resuscitation decisions, limits of treatment and advance care plans, shown at the top of every page of the patient for those who may read charts | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | The words, the review and the legal form need the approval of the hospital |
| MD85 | Dose limits by age, weight and kidney value, entered and approved by two people; comparison of orders, order sets and as-needed doses | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | No limits are supplied; prescriptions of outpatients are not compared |
| MD86 | Diets with food allergies, nil by mouth, textures and drinks; list for the kitchen | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | The hospital approves the diets and the way to the kitchen |
| MD71 | One patient, one record: warning at registration, list of double records, merge and way back | NOT IMPLEMENTED | VERIFIED COMPLETE |  |
| MD70 | Blood bank safety: bags, tested groups, cross-match, bedside check, reactions | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | The transfusion lead approves the compatibility rules and the validity of the cross-match |
| MD11 | Theatre schedule without double booking | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD12 | Front office, births and deaths, ambulance | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD13 | Attendance | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD14 | Leave | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD15 | Payroll | IMPLEMENTED BUT BROKEN: negative salary and second payment possible | VERIFIED COMPLETE | Totals compared with the database; tax rules are not part of the program |
| MD16 | Certificates and identity cards | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD17 | Referrals | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD18 | Reports, own templates, schedule | IMPLEMENTED, NOT FULLY TESTED: figures not compared | VERIFIED COMPLETE | All 44 reports are made as PDF; every figure, row and total was worked out a second time from the database and compared with the page and the Excel file. Not checked: charts, text of the PDF files, own templates, a check by accounting |
| MD19 | Patient portal | IMPLEMENTED BUT BROKEN: unsigned results visible to patients | VERIFIED COMPLETE |  |
| MD20 | Start-up data for mobile apps | PARTIALLY IMPLEMENTED: start-up data only | VERIFIED COMPLETE | Replaced by MD62 |
| MD21 | Help assistant | VERIFIED COMPLETE | VERIFIED COMPLETE | 95.5% of a frozen set of questions with the local model, 71.9% without |
| MD22 | Website and its content | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD23 | Signed licence | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD24 | Messages, mail and SMS | BLOCKED BY EXTERNAL DEPENDENCY | BLOCKED BY EXTERNAL DEPENDENCY | Works inside the program; mail and SMS need the accounts of the hospital |
| MD25 | Audit log | VERIFIED COMPLETE | VERIFIED COMPLETE | Since 2.1 every saving action leaves an entry (Extensions/SaveAudit.cs) |
| MD26 | Staff and accounts with approval | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD27 | Module switches | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD28 | Several hospitals in one installation | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD29 | Patient chart | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD30 | Orders with history | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD31 | Result review and escalation | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD32 | Clinical alerts | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | The program ships no rules. Each rule needs tests and the approval of a second doctor |
| MD33 | Emergency department | REQUIRES CLINICAL VALIDATION: scale changeable by one person | REQUIRES CLINICAL VALIDATION | The triage scale must be approved by the hospital |
| MD34 | Nursing | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD35 | Medicine rounds | VERIFIED COMPLETE | VERIFIED COMPLETE | Real wristband scanners were not available |
| MD36 | Beds: plan, reservation, cleaning | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD37 | Theatre team and records | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | Works; the forms must be approved by the hospital |
| MD38 | Laboratory quality control and import | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD39 | Imaging worklist and authorisation | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD40 | Claims with allowed steps | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD41 | Purchasing and transfers | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD42 | Shift roster | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD43 | Quality, incidents, infection control | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD44 | Specialist programmes | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | The content of the forms needs approval |
| MD45 | Telemedicine | VERIFIED COMPLETE | VERIFIED COMPLETE | Tested with artificial cameras in one network. Calls over the internet need a TURN server of the hospital |
| MD46 | Care goes on after licence expiry | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD47 | Privacy requests, breach register | IMPLEMENTED, NOT FULLY TESTED | IMPLEMENTED, NOT FULLY TESTED | The legal texts need the approval of the hospital |
| MD48 | Staff dashboard and bulk changes | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD49 | Account security in the portal | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD50 | Medicine reference: import with licence, approval by a second person, link to own medicines | REQUIRES CLINICAL VALIDATION | REQUIRES CLINICAL VALIDATION | No medical content is supplied: a licensed source and approval are needed |
| MD51 | Versions, tests, approval and way back for alert rules | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD52 | Verification and history of allergies | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD53 | FHIR R4 interface for reading | IMPLEMENTED, NOT FULLY TESTED: checked with the data model only | IMPLEMENTED, NOT FULLY TESTED | R4 checked with the Firely validator, no error. Australian identifiers and background details are recorded and sent; no AU Core claim before the HL7 validator was run, no real partner |
| MD54 | Analysers over HL7 v2 and ASTM | BLOCKED BY EXTERNAL DEPENDENCY | BLOCKED BY EXTERNAL DEPENDENCY | Works with simulated analysers; no real device was available |
| MD55 | Image archive over DICOMweb | BLOCKED BY EXTERNAL DEPENDENCY | BLOCKED BY EXTERNAL DEPENDENCY | Works with a simulated archive; no real one was available |
| MD56 | Online payments with proof, refunds and statement comparison | BLOCKED BY EXTERNAL DEPENDENCY | BLOCKED BY EXTERNAL DEPENDENCY | Works with a simulated provider; needs the merchant account of the hospital |
| MD57 | Claim files and answers of insurers | BLOCKED BY EXTERNAL DEPENDENCY | BLOCKED BY EXTERNAL DEPENDENCY | Needs the file layout and agreement of each insurer |
| MD58 | Assistant: topic search with the local model, page help, rating | VERIFIED COMPLETE | VERIFIED COMPLETE |  |
| MD59 | Posted records limited to the fields of the form | VERIFIED COMPLETE | VERIFIED COMPLETE | Extensions/PostedRecordRules.cs |
| MD60 | Lists paged in the database, patient search in forms | VERIFIED COMPLETE | VERIFIED COMPLETE | Measured with 40,000 patients on one computer; 100 simulated people at once, not over a network |
| MD61 | Accessibility: labels, colours of all themes, keyboard | IMPLEMENTED, NOT FULLY TESTED | IMPLEMENTED, NOT FULLY TESTED | No WCAG A or AA fault found by axe-core; not tested by people with a screen reader |
| MD62 | Mobile interface and Android app for patients and staff | NOT IMPLEMENTED | IMPLEMENTED, NOT FULLY TESTED | Emulated Android phone; no real phone, no iOS, no push messages |
| MD63 | Single sign-on with OpenID Connect | NOT IMPLEMENTED | BLOCKED BY EXTERNAL DEPENDENCY | Works with a simulated provider; needs the provider of the hospital |
| MD64 | Backups on a schedule with check, retention, notice and restore test | PARTIALLY IMPLEMENTED: by hand only | VERIFIED COMPLETE | A copy on another machine is the task of the hospital |
| MD65 | Triage scale with versions and approval by a second doctor | NOT IMPLEMENTED | REQUIRES CLINICAL VALIDATION | No official scale is supplied |
| MD66 | Results reach patients only after signature | NOT IMPLEMENTED | VERIFIED COMPLETE | Setting for hospitals that do not sign results |
| MD67 | Interface in Spanish, French and Arabic | NOT IMPLEMENTED | PARTIALLY IMPLEMENTED | Portal and main pages; translations not reviewed, clinical words closed until a doctor approves them |
| MD68 | Own leave, attendance and salary only; sensitive reports by role | IMPLEMENTED BUT BROKEN: records of all staff open to doctors, nurses and general staff | VERIFIED COMPLETE |  |
| MD69 | Doctors and nurses allow another app to read one patient (SMART App Launch) | IMPLEMENTED, NOT FULLY TESTED | IMPLEMENTED, NOT FULLY TESTED | Tested with a simulated app; no app of another company, no Inferno test |
