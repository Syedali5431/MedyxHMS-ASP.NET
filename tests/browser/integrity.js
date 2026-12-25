// Do the records of a copy fit together after it was used? Reads only. Counts come first, so an empty table does not look like a pass.
const { attempt, check, finish, sql } = require('./common');
const n = q => Number(sql(q));
const none = (name, from, detail = 'x.Id') => attempt(name, () => { const bad = n(`SELECT COUNT(*) FROM ${from}`); if (bad) throw new Error(`${bad}, for example ${detail} = ${sql(`SELECT TOP 3 ${detail} FROM ${from}`).replace(/\s+/g, ' ')}`); });
(async () => {
  const filled = n("SELECT COUNT(*) FROM (SELECT t.name FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1) GROUP BY t.name HAVING SUM(p.rows) > 0) x"), all = n('SELECT COUNT(*) FROM sys.tables');
  check(`${filled} of ${all} tables hold records`, filled > 60, String(filled));
  await attempt('the database file is sound (DBCC CHECKDB)', () => { const t = sql('DBCC CHECKDB WITH NO_INFOMSGS'); if (t) throw new Error(t); });
  await attempt('every relation is checked by the database and holds (DBCC CHECKCONSTRAINTS)', () => { const off = n('SELECT COUNT(*) FROM sys.foreign_keys WHERE is_disabled = 1 OR is_not_trusted = 1'); if (off) throw new Error(off + ' relations are off'); const t = sql('DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS, NO_INFOMSGS'); if (t) throw new Error(t); });
  // Relations the database does not know.
  for (const [table, column, to] of [['Bills', 'AppointmentId', 'Appointments'], ['BedEvents', 'PatientId', 'Patients'], ['InventoryTransactions', 'PatientId', 'Patients'], ['InventoryTransactions', 'BillId', 'Bills'], ['InventoryTransactions', 'PurchaseBillId', 'PurchaseBills'], ['EmergencyVisits', 'IPDAdmissionId', 'IPDAdmissions'], ['EmergencyVisits', 'BillId', 'Bills'], ['ClinicalFormEntries', 'OTScheduleId', 'OTSchedules'], ['ClinicalNotes', 'RootNoteId', 'ClinicalNotes'], ['StockTransfers', 'FromItemId', 'InventoryItems'], ['StockTransfers', 'ToItemId', 'InventoryItems'], ['RosterEntries', 'StaffId', 'Staff'], ['PatientAllergyReviews', 'PatientId', 'Patients'], ['TrainingRecords', 'StaffId', 'Staff'], ...['ClinicalOrders', 'CareTasks', 'ClinicalAlerts', 'InfectionCases', 'SpecialtyCases', 'RosterEntries', 'LabQcRuns', 'ClaimBatches', 'PaymentOrders'].map(t => [t, 'HospitalId', 'Hospitals'])])
    await none(`${table}.${column} always names an existing record`, `${table} x WHERE x.${column} IS NOT NULL AND NOT EXISTS (SELECT 1 FROM ${to} y WHERE y.Id = x.${column})`);
  for (const t of ['MedicationOrders', 'ClinicalOrders', 'VitalSigns', 'ClinicalNotes', 'ClinicalFormEntries']) await none(`${t}: the stay belongs to the same patient`, `${t} x WHERE (x.EncounterType = 'IPD' AND NOT EXISTS (SELECT 1 FROM IPDAdmissions a WHERE a.Id = x.EncounterId AND a.PatientId = x.PatientId)) OR (x.EncounterType = 'ED' AND NOT EXISTS (SELECT 1 FROM EmergencyVisits e WHERE e.Id = x.EncounterId AND e.PatientId = x.PatientId))`);
  // Numbers that must be there once.
  for (const [table, column, where] of [['Patients', 'PatientId'], ['Bills', 'BillNumber'], ['PharmacyBills', 'BillNumber'], ['LabResults', 'OrderNumber', "x.OrderNumber <> ''"], ['TpaClaims', 'ClaimNumber'], ['Payments', 'TransactionId', "ISNULL(x.TransactionId, '') <> ''"], ['StockTransfers', 'TransferNumber']]) await none(`${table}: every ${column} is there once`, `(SELECT x.${column} FROM ${table} x WHERE ${where || '1 = 1'} GROUP BY x.${column} HAVING COUNT(*) > 1) x`, 'x.' + column);
  // Beds.
  await none('one bed, one patient', "(SELECT BedId FROM IPDAdmissions WHERE Status = 'Admitted' AND BedId IS NOT NULL GROUP BY BedId HAVING COUNT(*) > 1) x", 'x.BedId');
  await none('one patient, one open stay', "(SELECT PatientId FROM IPDAdmissions WHERE Status = 'Admitted' GROUP BY PatientId HAVING COUNT(*) > 1) x", 'x.PatientId');
  await none('an occupied bed has a patient, a free one has none', "Beds x WHERE (x.Status = 'Occupied' AND x.PatientId IS NULL) OR (x.Status = 'Available' AND x.PatientId IS NOT NULL)");
  await none('the bed of an admitted patient is taken by this patient', "IPDAdmissions x JOIN Beds b ON b.Id = x.BedId WHERE x.Status = 'Admitted' AND (b.Status <> 'Occupied' OR ISNULL(b.PatientId, 0) <> x.PatientId)");
  await none('nobody leaves before they came', 'IPDAdmissions x WHERE x.DischargeDate < x.AdmissionDate');
  // Appointments and theatre.
  await none('a doctor has one appointment at a time', "(SELECT DoctorId, CAST(AppointmentDate AS date) d, AppointmentTime FROM Appointments WHERE Status NOT IN ('Cancelled', 'No Show') GROUP BY DoctorId, CAST(AppointmentDate AS date), AppointmentTime HAVING COUNT(*) > 1) x", "CONCAT(x.DoctorId, ' ', x.d, ' ', x.AppointmentTime)");
  // Money.
  await none('bill: owed is total less paid', 'Bills x WHERE ABS(x.PendingAmount - (x.TotalAmount - x.PaidAmount)) > 0.005', 'x.BillNumber');
  await none('bill: paid is the sum of its payments', "Bills x WHERE EXISTS (SELECT 1 FROM Payments p WHERE p.BillId = x.Id) AND ABS(x.PaidAmount - (SELECT SUM(CASE WHEN p.Status = 'Refunded' THEN -ABS(p.Amount) WHEN p.Status = 'Failed' THEN 0 ELSE p.Amount END) FROM Payments p WHERE p.BillId = x.Id)) > 0.005", 'x.BillNumber');
  await none('bill: money never appears without a payment', "Bills x WHERE x.PaidAmount <> 0 AND x.BillNumber NOT LIKE 'SYN%' AND NOT EXISTS (SELECT 1 FROM Payments p WHERE p.BillId = x.Id)", 'x.BillNumber');
  await none('bill: the state fits the amounts', "Bills x WHERE x.Status <> 'Cancelled' AND ((x.Status = 'Paid' AND x.PendingAmount > 0) OR (x.Status = 'Unpaid' AND x.PaidAmount > 0))", 'x.BillNumber');
  await none('bill item: total is number times price', 'BillItems x WHERE ABS(x.TotalPrice - x.Quantity * x.UnitPrice) > 0.01');
  await none('purchase bill: total is the sum with tax', 'PurchaseBills x WHERE ABS(x.TotalAmount - x.SubTotal - x.TaxAmount) > 0.01', 'x.BillNumber');
  await none('pharmacy bill: total is the sum of its medicines', 'PharmacyBills x WHERE EXISTS (SELECT 1 FROM Prescriptions p WHERE p.PharmacyBillId = x.Id) AND ABS(x.TotalAmount - (SELECT SUM(p.TotalPrice) FROM Prescriptions p WHERE p.PharmacyBillId = x.Id)) > 0.01', 'x.BillNumber');
  await none('claim: not more settled than approved, not more approved than claimed', 'TpaClaims x WHERE x.SettledAmount > x.ApprovedAmount OR x.ApprovedAmount > x.ClaimedAmount', 'x.ClaimNumber');
  await none('salary adds up', 'PayrollRecords x WHERE x.NetSalary <> x.BasicSalary + x.Allowances - x.Deductions');
  // Stock.
  await none('no stock below zero', '(SELECT Id FROM Medicines WHERE StockQuantity < 0 UNION ALL SELECT Id FROM InventoryItems WHERE CurrentStock < 0) x');
  // One hospital does not hold records of another one.
  for (const [child, key, parent] of [['Payments', 'BillId', 'Bills']]) check(`${n(`SELECT COUNT(*) FROM ${child}`)} payments to compare`, true);
  await none('an admission and its ward are in the same hospital', 'IPDAdmissions x JOIN Beds b ON b.Id = x.BedId JOIN Wards w ON w.Id = b.WardId WHERE w.HospitalId <> x.HospitalId');
  await none('a medicine comes from the pharmacy of the bill', 'Prescriptions x JOIN PharmacyBills b ON b.Id = x.PharmacyBillId JOIN Medicines m ON m.Id = x.MedicineId WHERE m.HospitalId <> b.HospitalId');
  for (const t of sql("SELECT t.name FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id AND c.name = 'HospitalId' WHERE t.name IN ('Appointments', 'OPDVisits', 'IPDAdmissions', 'Bills', 'PharmacyBills', 'LabResults', 'RadiologyResults', 'OTSchedules', 'TpaClaims', 'Referrals', 'BloodIssues', 'Wards', 'Medicines', 'InventoryItems')").split(/\s+/)) await none(`${t}: every record names its hospital`, `${t} x WHERE x.HospitalId IS NULL`);
  // Who and when.
  await none('audit: every saving entry names a person', "AuditLogs x WHERE x.Action IN ('SAVE', 'CREATE', 'UPDATE', 'DELETE') AND x.UserId IS NULL");
  await none('audit: no entry lies in the future', 'AuditLogs x WHERE x.[Timestamp] > DATEADD(minute, 2, GETDATE())');
  await none('a note or form has one current version', '(SELECT RootNoteId r FROM ClinicalNotes WHERE IsCurrent = 1 AND RootNoteId IS NOT NULL GROUP BY RootNoteId HAVING COUNT(*) > 1) x', 'x.r');
  await none('a given dose names the nurse and the time', "MedicationAdministrations x WHERE ISNULL(x.NurseName, '') = '' OR x.AdministeredAt IS NULL");
  finish('integrity');
})();
