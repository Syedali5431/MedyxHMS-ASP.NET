# Database integrity report

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

- **`integrity.js`** only reads: relations between tables, double numbers, beds and patients, sums of bills and payments, stock, dates, hospitals.
- **`concurrency.js`** lets several people save at the same moment. On the program before this check 8 of 9 cases failed: one bed held four patients (V42 to V47).
- **`reliability.js`** takes the database away and gives it back, and ends the program while payments are being saved. Afterwards every bill still equals its payments.
- **Structure:** a new database has 189 tables. The upgrade of a database of the version before was tested for release 2.2.

Existing databases are not corrected. Demo data made before this check can still contain the small mistakes of V53.

## integrity.js: 75 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 168 of 189 tables hold records | PASSED |
| the database file is sound (DBCC CHECKDB) | PASSED |
| every relation is checked by the database and holds (DBCC CHECKCONSTRAINTS) | PASSED |
| Bills.AppointmentId always names an existing record | PASSED |
| BedEvents.PatientId always names an existing record | PASSED |
| InventoryTransactions.PatientId always names an existing record | PASSED |
| InventoryTransactions.BillId always names an existing record | PASSED |
| InventoryTransactions.PurchaseBillId always names an existing record | PASSED |
| EmergencyVisits.IPDAdmissionId always names an existing record | PASSED |
| EmergencyVisits.BillId always names an existing record | PASSED |
| ClinicalFormEntries.OTScheduleId always names an existing record | PASSED |
| ClinicalNotes.RootNoteId always names an existing record | PASSED |
| StockTransfers.FromItemId always names an existing record | PASSED |
| StockTransfers.ToItemId always names an existing record | PASSED |
| RosterEntries.StaffId always names an existing record | PASSED |
| PatientAllergyReviews.PatientId always names an existing record | PASSED |
| TrainingRecords.StaffId always names an existing record | PASSED |
| ClinicalOrders.HospitalId always names an existing record | PASSED |
| CareTasks.HospitalId always names an existing record | PASSED |
| ClinicalAlerts.HospitalId always names an existing record | PASSED |
| InfectionCases.HospitalId always names an existing record | PASSED |
| SpecialtyCases.HospitalId always names an existing record | PASSED |
| RosterEntries.HospitalId always names an existing record | PASSED |
| LabQcRuns.HospitalId always names an existing record | PASSED |
| ClaimBatches.HospitalId always names an existing record | PASSED |
| PaymentOrders.HospitalId always names an existing record | PASSED |
| MedicationOrders: the stay belongs to the same patient | PASSED |
| ClinicalOrders: the stay belongs to the same patient | PASSED |
| VitalSigns: the stay belongs to the same patient | PASSED |
| ClinicalNotes: the stay belongs to the same patient | PASSED |
| ClinicalFormEntries: the stay belongs to the same patient | PASSED |
| Patients: every PatientId is there once | PASSED |
| Bills: every BillNumber is there once | PASSED |
| PharmacyBills: every BillNumber is there once | PASSED |
| LabResults: every OrderNumber is there once | PASSED |
| TpaClaims: every ClaimNumber is there once | PASSED |
| Payments: every TransactionId is there once | PASSED |
| StockTransfers: every TransferNumber is there once | PASSED |
| one bed, one patient | PASSED |
| one patient, one open stay | PASSED |
| an occupied bed has a patient, a free one has none | PASSED |
| the bed of an admitted patient is taken by this patient | PASSED |
| nobody leaves before they came | PASSED |
| a doctor has one appointment at a time | PASSED |
| bill: owed is total less paid | PASSED |
| bill: paid is the sum of its payments | PASSED |
| bill: money never appears without a payment | PASSED |
| bill: the state fits the amounts | PASSED |
| bill item: total is number times price | PASSED |
| purchase bill: total is the sum with tax | PASSED |
| pharmacy bill: total is the sum of its medicines | PASSED |
| claim: not more settled than approved, not more approved than claimed | PASSED |
| salary adds up | PASSED |
| no stock below zero | PASSED |
| 281 payments to compare | PASSED |
| an admission and its ward are in the same hospital | PASSED |
| a medicine comes from the pharmacy of the bill | PASSED |
| Appointments: every record names its hospital | PASSED |
| Bills: every record names its hospital | PASSED |
| BloodIssues: every record names its hospital | PASSED |
| InventoryItems: every record names its hospital | PASSED |
| IPDAdmissions: every record names its hospital | PASSED |
| LabResults: every record names its hospital | PASSED |
| Medicines: every record names its hospital | PASSED |
| OPDVisits: every record names its hospital | PASSED |
| OTSchedules: every record names its hospital | PASSED |
| PharmacyBills: every record names its hospital | PASSED |
| RadiologyResults: every record names its hospital | PASSED |
| Referrals: every record names its hospital | PASSED |
| TpaClaims: every record names its hospital | PASSED |
| Wards: every record names its hospital | PASSED |
| audit: every saving entry names a person | PASSED |
| audit: no entry lies in the future | PASSED |
| a note or form has one current version | PASSED |
| a given dose names the nurse and the time | PASSED |

## concurrency.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| one bed: four admissions at the same moment, one patient gets it | PASSED |
| one patient: four admissions at the same moment, admitted once | PASSED |
| one time of a doctor: four bookings at the same moment, one is kept | PASSED |
| medicine: six prescriptions at the same moment, the stock is right afterwards | PASSED |
| a pharmacy bill: paid by four people at the same moment, the money is recorded once | PASSED |
| supplies: six uses at the same moment, the stock is right afterwards | PASSED |
| one ambulance: four calls at the same moment, it leaves once | PASSED |
| one theatre and time: four bookings at the same moment, one is kept | PASSED |
| two people open the same patient: the second one cannot wipe out what the first one saved | PASSED |
| one patient is registered once when the button is pressed four times | PASSED |

## deletions.js: 6 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| Lab: a test with a result in another hospital is switched off, the result stays | PASSED |
| Lab: a test nobody has used is deleted | PASSED |
| Radiology: a test with a result in another hospital is switched off, the result stays | PASSED |
| Radiology: a test nobody has used is deleted | PASSED |
| a visit with a diagnosis and notes is not deleted by a doctor | PASSED |
| a visit nobody has written in is deleted by a doctor | PASSED |

## empty.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the copy holds no records of patients | PASSED |
| every page, file and list without any data (2311 requests, 1690 opened): no server error | PASSED |

## reliability.js: 9 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the program starts with the settings of an installation | PASSED |
| the person is signed in | PASSED |
| the database is away: a plain error page, no technical details, the program keeps running | PASSED |
| the database is back: work goes on without a restart, the person is still signed in | PASSED |
| the program is killed while it takes payments: every bill still adds up | PASSED |
| after the restart the person is still signed in and the rest can be paid | PASSED |
| the browser hangs up while it sends: a patient is saved once or not at all | PASSED |
| two copies of a page out of date: a form without a valid token is refused with a message | PASSED |
| nothing technical is shown for an address that does not exist or a number that makes no sense | PASSED |
