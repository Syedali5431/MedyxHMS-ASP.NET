// Every row of every report is worked out a second time directly from the database and compared with the page and the
// Excel file: no row may be missing, twice or different. figures.js and figures-reports.js check the figures above the tables.
const zlib = require('zlib');
const { open, signIn, attempt, finish, visit, sql, base } = require('./common');
const only = process.env.ONLY && process.env.ONLY.split(','); // e.g. ONLY=R1,R43
const edge = ['2025-03-10', '2025-03-12']; // a period of its own for the records at its edges

// ── Records at the edges ─────────────────────────────────────
// Copies of real rows of the test database, just inside and just outside the period and in another hospital.
function addEdges() {
  if (sql("SELECT COUNT(*) FROM Bills WHERE BillNumber LIKE 'EDGE%'") !== '0') return;
  const dates = { Appointments: 'AppointmentDate', OPDVisits: 'VisitDate', OTSchedules: 'ScheduledDate', LiveConsultationSessions: 'ScheduledAt', Referrals: 'ReferralDate', LabResults: 'OrderDate', RadiologyResults: 'OrderDate', BloodIssues: 'IssueDate',
    AmbulanceDispatches: 'DispatchTime', BirthRecords: 'DateOfBirth', DeathRecords: 'DateOfDeath', TpaClaims: 'ClaimDate', Bills: 'BillDate', PharmacyBills: 'BillDate', IPDAdmissions: 'AdmissionDate', Payments: 'PaymentDate', VendorPayments: 'PaymentDate',
    InventoryTransactions: 'TransactionDate', NotificationDeliveryLogs: 'CreatedAt', AuditLogs: 'Timestamp', StaffAttendances: 'AttendanceDate' };
  const moments = ['2025-03-09T23:59:59.99', '2025-03-10T00:00:00', '2025-03-11T10:30:00', '2025-03-12T23:59:59.99', '2025-03-13T00:00:00'];
  const copy = (table, where, set, top = 1) => {
    const cols = sql(`SELECT STRING_AGG(CAST(name AS nvarchar(max)), ',') FROM sys.columns WHERE object_id = OBJECT_ID('${table}') AND is_identity = 0 AND is_computed = 0`, true).split(',');
    sql(`INSERT INTO [${table}] (${cols.map(c => `[${c}]`)}) SELECT TOP ${top} ${cols.map(c => set[c] ?? `[${c}]`)} FROM [${table}] WHERE ${where} ORDER BY 1`);
  };
  let n = 0;
  for (const [table, column] of Object.entries(dates)) moments.forEach((moment, i) => {
    const own = table === 'Payments' ? 'BillId IN (SELECT Id FROM Bills WHERE HospitalId = 1)' : table === 'VendorPayments' ? 'PurchaseBillId IN (SELECT Id FROM PurchaseBills WHERE HospitalId = 1)' : table === 'InventoryTransactions' ? 'InventoryItemId IN (SELECT Id FROM InventoryItems WHERE HospitalId = 1)'
      : table === 'AuditLogs' ? "Action = 'LOGIN_SUCCESS'" : ['NotificationDeliveryLogs', 'StaffAttendances'].includes(table) ? '1 = 1' : 'HospitalId = 1';
    const set = { [column]: `'${moment}'` }, number = `'EDGE${++n}'`;
    if (table === 'Bills') Object.assign(set, { BillNumber: number, BillType: i % 2 ? "'IPD'" : "'OPD'", TotalAmount: '1000.55', PaidAmount: i === 2 ? '1000.55' : '100.05', PendingAmount: '0' });
    if (table === 'Payments') set.BillId = "(SELECT MAX(Id) FROM Bills WHERE HospitalId = 1 AND BillNumber LIKE 'EDGE%')";
    if (table === 'PharmacyBills') Object.assign(set, { BillNumber: number, TotalAmount: '300.10', PaidAmount: i === 3 ? '0' : '100.10', PaymentMethod: i === 1 ? "''" : 'PaymentMethod' });
    if (table === 'LabResults') Object.assign(set, { AccessionNumber: 'NULL', OrderNumber: number });
    if (table === 'TpaClaims') Object.assign(set, { ClaimNumber: number, ApprovedAmount: i === 1 ? 'NULL' : 'ApprovedAmount' });
    if (table === 'IPDAdmissions') Object.assign(set, { DischargeDate: `DATEADD(hour, ${i * 24 + 1}, '${moment}')`, Status: "'Discharged'", BedId: i === 1 ? 'NULL' : 'BedId' });
    if (table === 'StaffAttendances') Object.assign(set, { [column]: `'${moment.slice(0, 10)}'`, Status: i === 2 ? "'Half Day'" : i === 1 ? "'Leave'" : "'Present'", CheckInTime: `'${moment.slice(0, 10)}T08:15:00'`, CheckOutTime: i === 3 ? 'NULL' : `'${moment.slice(0, 10)}T16:40:00'` });
    copy(table, own, set);
    if (i === 2) { // the same in another hospital, and special cases in the middle of the period
      if (own === 'HospitalId = 1') copy(table, 'HospitalId = 2', { ...set, ...(set.BillNumber ? { BillNumber: `'EDGE${++n}'` } : {}) });
      if (table === 'Payments') copy(table, own, { ...set, BillId: "(SELECT MAX(Id) FROM Bills WHERE HospitalId = 2 AND BillNumber LIKE 'EDGE%')" });
      if (table === 'Payments') for (const [status, amount] of [['Failed', 77], ['Refunded', 25.5], ['Completed', -10.25]]) copy(table, own, { ...set, Status: `'${status}'`, Amount: String(amount) });
      if (table === 'InventoryTransactions') { copy(table, own, { ...set, TransactionType: "'ADJUST'" }); copy(table, own, { ...set, TransactionType: "'OUT'", Quantity: '2.5', UnitCost: '3.33', Department: "''" }); }
      if (table === 'AuditLogs') for (const action of ['LOGIN_FAILED', 'LOGIN_REFUSED_INACTIVE', 'LOGIN_SUCCESS_MOBILE', 'LOGOUT_MOBILE', 'LOGOUT', 'MFA_LOGIN_FAILED']) copy(table, own, { ...set, Action: `'${action}'` });
    }
  });
  sql(`INSERT INTO BillItems (BillId, ItemType, ItemName, Description, Quantity, UnitPrice, Amount, TotalPrice, CreatedDate) SELECT Id, v.t, 'Synthetic', '', 1, 500.25, 500.25, 500.25, GETDATE() FROM Bills CROSS JOIN (VALUES ('Service'), ('Bed'), ('')) v(t) WHERE BillNumber LIKE 'EDGE%'`);
  sql("UPDATE b SET PaidAmount = p.paid, TotalAmount = p.paid + 900.50, PendingAmount = 900.50 FROM Bills b CROSS APPLY (SELECT SUM(CASE WHEN Status = 'Refunded' THEN -ABS(Amount) ELSE Amount END) paid FROM Payments WHERE BillId = b.Id AND Status <> 'Failed') p WHERE b.BillNumber LIKE 'EDGE%' AND p.paid IS NOT NULL");
  // A department that was closed after its doctor saw a patient.
  sql(`UPDATE d SET IsActive = 0 FROM Departments d WHERE d.Id = (SELECT TOP 1 x.DepartmentId FROM OPDVisits v JOIN Doctors x ON x.Id = v.DoctorId WHERE v.HospitalId = 1 AND v.VisitDate = '${moments[2]}')`);
  // A patient who changed from one ward to another on the second day.
  const beds = sql('SELECT TOP 2 MIN(b.Id) FROM Beds b JOIN Wards w ON w.Id = b.WardId WHERE w.HospitalId = 1 AND b.IsActive = 1 GROUP BY b.WardId ORDER BY b.WardId DESC').split(/\s+/);
  copy('IPDAdmissions', 'HospitalId = 1', { PatientId: '(SELECT MAX(Id) FROM Patients)', AdmissionDate: "'2025-03-10T09:00:00'", DischargeDate: "'2025-03-12T15:00:00'", Status: "'Discharged'", BedId: beds[1] });
  sql(`INSERT INTO BedEvents (BedId, PatientId, EventType, Details, UserName, OccurredAt) SELECT v.b, (SELECT MAX(Id) FROM Patients), v.e, 'Synthetic', 'test', v.t FROM (VALUES (${beds[0]}, 'Occupied', '2025-03-10T09:00:00'), (${beds[1]}, 'Occupied', '2025-03-11T12:00:00'), (${beds[0]}, 'Cleaning', '2025-03-11T12:00:00')) v(b, e, t)`);
}

// ── The second calculation ───────────────────────────────────
// Each column: kind (s text, d date, t date and time, i whole number, n number, m money, p percent; + is added up) and its SQL.
const P = "CONCAT(p.FirstName, ' ', p.LastName)", DR = "CONCAT('Dr. ', d.FirstName, ' ', d.LastName)", ST = "CONCAT(s.FirstName, ' ', s.LastName)", dash = c => `ISNULL(NULLIF(LTRIM(RTRIM(${c})), ''), '-')`;
const clock = c => `FORMAT(CAST(${c} AS datetime2(0)), 'hh:mm tt', 'en-US')`;
const days = (a, b) => `CASE WHEN ${b} <= ${a} THEN 1 ELSE CEILING(DATEDIFF_BIG(millisecond, ${a}, ${b}) / 86400000.0) END`;
function reports(h, from, to) {
  const at = a => h ? `${a}.HospitalId = ${h}` : '1 = 1', in_ = c => `${c} >= '${from}' AND ${c} < DATEADD(day, 1, CAST('${to}' AS datetime2))`;
  const person = 'LEFT JOIN Patients p ON p.Id = x.PatientId', doctor = 'LEFT JOIN Doctors d ON d.Id = x.DoctorId', ward = 'LEFT JOIN Beds b ON b.Id = x.BedId LEFT JOIN Wards w ON w.Id = b.WardId', bed = "CASE WHEN w.Id IS NULL THEN '-' ELSE CONCAT(w.Name, ' / ', b.BedNumber) END";
  const own = (table, date) => `${table} x ${person} WHERE ${at('x')} AND ${in_('x.' + date)}`;
  const money = `(SELECT y.PaymentDate a, CASE WHEN y.Status = 'Refunded' OR y.Amount < 0 THEN 'Refund' ELSE 'Bill payment' END k, b.BillNumber r, b.PatientId q, y.PaymentMethod w, y.Status s, y.ProcessedBy u, CASE WHEN y.Status = 'Refunded' THEN -ABS(y.Amount) ELSE y.Amount END v
      FROM Payments y JOIN Bills b ON b.Id = y.BillId WHERE ${at('b')} AND y.Status <> 'Failed'
    UNION ALL SELECT BillDate, 'Pharmacy sale', BillNumber, PatientId, ISNULL(NULLIF(PaymentMethod, ''), 'Cash'), Status, CreatedBy, PaidAmount FROM PharmacyBills b WHERE ${at('b')} AND PaidAmount <> 0) x LEFT JOIN Patients p ON p.Id = x.q WHERE ${in_('x.a')}`;
  const spent = `(SELECT v.PaymentDate a, 'Vendor payment' k, CONCAT(b.BillNumber, CASE WHEN ISNULL(v.Reference, '') <> '' THEN ' / ' + v.Reference END) r, n.Name q, v.Method w, v.Amount v, CASE WHEN ISNULL(n.Category, '') = '' THEN 'Purchases' ELSE N'Purchases – ' + n.Category END g FROM VendorPayments v JOIN PurchaseBills b ON b.Id = v.PurchaseBillId LEFT JOIN Vendors n ON n.Id = b.VendorId WHERE ${at('b')}
    UNION ALL SELECT r.PaymentDate, 'Salary', CONCAT('Payroll ', FORMAT(r.PayrollMonth, 'MMM yyyy', 'en-US'), N' · ', s.EmployeeId), ${ST}, 'Bank / cash', r.NetSalary, 'Salaries & wages' FROM PayrollRecords r LEFT JOIN Staff s ON s.Id = r.StaffId WHERE r.Status = 'Paid') x WHERE ${in_('x.a')}`;
  const billed = `(SELECT BillDate a, TotalAmount t, PaidAmount q FROM Bills b WHERE ${at('b')} UNION ALL SELECT BillDate, TotalAmount, PaidAmount FROM PharmacyBills b WHERE ${at('b')}) x WHERE ${in_('x.a')}`;
  const balance = type => ({ order: 1, cols: { 'Bill No.': 's x.BillNumber', 'Bill date': 'd x.BillDate', 'Due date': 'd x.DueDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Phone: 's p.Phone', Total: 'm+ x.TotalAmount', Paid: 'm+ x.PaidAmount', Balance: 'm+ x.TotalAmount - x.PaidAmount', Status: 's x.Status' }, from: own('Bills', 'BillDate') + ` AND x.BillType = '${type}' AND x.TotalAmount > x.PaidAmount` });
  const share = (inner, first, second) => ({ order: -3, cols: { [first]: 's g.k', [second]: 'i+ g.n', [second === 'Payments' ? 'Amount' : 'Amount billed']: 'm+ g.v', Share: 'p g.v * 100.0 / NULLIF(SUM(g.v) OVER (), 0)' }, from: inner });
  const visits = extra => ({ order: 0, from: `OPDVisits x ${person} ${doctor} WHERE ${at('x')} AND ${in_('x.VisitDate')}`, cols: { Date: 'd x.VisitDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Doctor: 's ' + DR, Diagnosis: 's x.Diagnosis', ...extra } });
  const sessions = extra => ({ order: 0, from: `LiveConsultationSessions x WHERE ${at('x')} AND ${in_('x.ScheduledAt')}${extra}`, cols: { Scheduled: 't x.ScheduledAt', Patient: 's ' + dash('x.PatientName'), Doctor: 's x.DoctorName', Platform: 's x.Platform', 'Meeting ID': 's x.MeetingId', Minutes: 'i+ x.DurationMinutes', Status: 's x.Status' } });
  const count = (table, date, what = 'COUNT(*)') => `(SELECT ${what} FROM ${table} v JOIN Doctors q ON q.Id = v.DoctorId WHERE q.DepartmentId = x.Id AND ${at('v')} AND ${in_('v.' + date)})`;
  const mine = (table, date, what = 'COUNT(*)') => `(SELECT ${what} FROM ${table} v WHERE v.PatientId = p.Id AND ${at('v')} AND ${in_('v.' + date)})`;
  const came = [mine('Appointments', 'AppointmentDate'), mine('OPDVisits', 'VisitDate'), mine('IPDAdmissions', 'AdmissionDate')];
  const event = "CASE x.Action WHEN 'LOGIN_SUCCESS' THEN 'Signed in' WHEN 'LOGIN_SUCCESS_MFA' THEN 'Signed in (two-step)' WHEN 'LOGIN_SUCCESS_SSO' THEN 'Signed in (single sign-on)' WHEN 'LOGIN_SUCCESS_MOBILE' THEN 'Signed in (mobile)' WHEN 'LOGOUT' THEN 'Signed out' WHEN 'LOGOUT_MOBILE' THEN 'Signed out (mobile)' WHEN 'HOSPITAL_SELECTED' THEN 'Hospital chosen' WHEN 'LOGIN_FAILED' THEN 'Failed sign-in' WHEN 'LOGIN_FAILED_USER_NOT_FOUND' THEN 'Failed sign-in' WHEN 'LOGIN_FAILED_SSO' THEN 'Failed sign-in (single sign-on)' WHEN 'LOGIN_FAILED_LOCKOUT' THEN 'Locked out' WHEN 'LOGIN_BLOCKED_CONCURRENT_LIMIT' THEN 'Blocked (user limit)' WHEN 'LOGIN_REFUSED_INACTIVE' THEN 'Refused (account closed)' WHEN 'LOGIN_REFUSED_PUBLISHED_PASSWORD' THEN 'Refused (published password)' WHEN 'LOGIN_LICENSE_CONTINUITY' THEN 'Care records only (no valid licence)' WHEN 'MFA_LOGIN_FAILED' THEN 'Wrong two-step code' ELSE x.Action END";
  const monthly = `(SELECT DATEADD(month, v.number, DATEFROMPARTS(YEAR('${from}'), MONTH('${from}'), 1)) m FROM master..spt_values v WHERE v.type = 'P' AND DATEADD(month, v.number, DATEFROMPARTS(YEAR('${from}'), MONTH('${from}'), 1)) <= '${to}') z`;
  const inMonth = 'x.a >= z.m AND x.a < DATEADD(month, 1, z.m)', of = (what, source, extra = '') => `ISNULL((SELECT SUM(${what}) FROM ${source}${extra}), 0)`;
  const B = of('x.t', billed), C = of('x.v', money), O = of('x.t - x.q', billed), V = of('x.v', spent, " AND x.k = 'Vendor payment'"), W = of('x.v', spent, " AND x.k = 'Salary'"), part = v => `(${v}) * 100.0 / NULLIF(${B}, 0)`;
  const attended = `StaffAttendances x LEFT JOIN Staff s ON s.Id = x.StaffId WHERE ${in_('x.AttendanceDate')}`, some = (...s) => `SUM(CASE WHEN x.Status IN (${s.map(v => `'${v}'`)}) THEN 1 ELSE 0 END)`;
  const moved = (type, what) => `ISNULL((SELECT ${what} FROM InventoryTransactions t WHERE t.InventoryItemId = x.Id AND ${in_('t.TransactionDate')} AND ${type}), 0)`;
  const group = `(SELECT BloodGroup g FROM BloodIssues x WHERE ${at('x')} AND ${in_('x.IssueDate')} UNION SELECT BloodGroup FROM BloodInventories x WHERE ${at('x')}) k`, issue = what => `ISNULL((SELECT ${what} FROM BloodIssues x WHERE x.BloodGroup = k.g AND ${at('x')} AND ${in_('x.IssueDate')}), 0)`, stock = what => `ISNULL((SELECT SUM(${what}) FROM BloodInventories x WHERE x.BloodGroup = k.g AND ${at('x')}), 0)`;
  return {
    R2: { order: 0, from: money, cols: { 'Date & time': 't x.a', Type: 's x.k', Reference: 's x.r', Patient: 's ' + P, Method: 's x.w', Status: 's x.s', 'Processed by': 's x.u', Amount: 'm+ x.v' } },
    R3: { order: 0, from: `Appointments x ${person} ${doctor} WHERE ${at('x')} AND ${in_('x.AppointmentDate')}`, cols: { Date: 'd x.AppointmentDate', Time: 's ' + clock('x.AppointmentTime'), 'Patient ID': 's p.PatientId', Patient: 's ' + P, Doctor: 's ' + DR, Type: 's x.AppointmentType', Priority: 's x.Priority', Status: 's x.Status' } },
    R4: visits({ Fee: 'm+ x.ConsultationFee', Payment: 's x.PaymentStatus' }), R8: visits({ Treatment: 's x.Treatment', Fee: 'm+ x.ConsultationFee' }),
    R5: { order: 0, from: `IPDAdmissions x ${person} ${doctor} ${ward} WHERE ${at('x')} AND ${in_('x.AdmissionDate')}`, cols: { Admitted: 'd x.AdmissionDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Doctor: 's ' + DR, 'Ward / bed': 's ' + bed, Type: 's x.AdmissionType', Diagnosis: 's x.Diagnosis', Discharged: 'd x.DischargeDate', Days: 'i ' + days('x.AdmissionDate', 'ISNULL(x.DischargeDate, SYSDATETIME())'), Status: 's x.Status' } },
    R6: balance('OPD'), R7: balance('IPD'),
    R9: { order: 5, from: `IPDAdmissions x ${person} ${doctor} ${ward} WHERE ${at('x')} AND x.Status = 'Discharged' AND ${in_('x.DischargeDate')}`, cols: { 'Patient ID': 's p.PatientId', Patient: 's ' + P, Doctor: 's ' + DR, 'Ward / bed': 's ' + bed, Admitted: 'd x.AdmissionDate', Discharged: 'd x.DischargeDate', Days: 'i ' + days('x.AdmissionDate', 'x.DischargeDate'), Diagnosis: 's x.Diagnosis', Treatment: 's x.Treatment' } },
    R10: { order: 1, from: own('PharmacyBills', 'BillDate') + ' AND x.TotalAmount > x.PaidAmount', cols: { 'Bill No.': 's x.BillNumber', Date: 'd x.BillDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Items: 'i (SELECT COUNT(*) FROM Prescriptions r WHERE r.PharmacyBillId = x.Id)', Total: 'm+ x.TotalAmount', Paid: 'm+ x.PaidAmount', Balance: 'm+ x.TotalAmount - x.PaidAmount', Status: 's x.Status' } },
    R12: { order: 1, from: `LabResults x ${person} LEFT JOIN LabTests t ON t.Id = x.LabTestId WHERE ${at('x')} AND ${in_('x.OrderDate')}`, cols: { 'Order No.': 's x.OrderNumber', Ordered: 'd x.OrderDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Test: 's t.TestName', Result: `s CASE WHEN ISNULL(LTRIM(x.ResultValue), '') = '' THEN '-' ELSE CONCAT(x.ResultValue, ' ', x.Unit) END`, Status: 's x.Status', 'Performed by': 's x.PerformedBy', Price: 'm+ t.Price' } },
    R13: { order: 1, from: `RadiologyResults x ${person} LEFT JOIN RadiologyTests t ON t.Id = x.RadiologyTestId WHERE ${at('x')} AND ${in_('x.OrderDate')}`, cols: { 'Order No.': 's x.OrderNumber', Ordered: 'd x.OrderDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Examination: 's t.TestName', Impression: 's ' + dash('x.Impression'), Status: 's x.Status', 'Performed by': 's x.PerformedBy', Price: 'm+ t.Price' } },
    R14: { order: 0, from: `OTSchedules x ${person} LEFT JOIN Doctors d ON d.Id = x.SurgeonDoctorId LEFT JOIN OperationTheatres o ON o.Id = x.OperationTheatreId WHERE ${at('x')} AND ${in_('x.ScheduledDate')}`, cols: { 'Date & time': 't x.ScheduledDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Procedure: 's x.ProcedureName', Surgeon: `s CASE WHEN d.Id IS NULL THEN x.SurgeonName ELSE ${DR} END`, Theatre: 's CASE WHEN o.Id IS NULL THEN x.OperationTheatreNumber ELSE o.Name END', Minutes: 'i+ x.EstimatedDurationMinutes', Emergency: "s IIF(x.IsEmergency = 1, 'Yes', 'No')", Status: 's x.Status' } },
    R15: { order: 0, from: own('BloodIssues', 'IssueDate'), cols: { Date: 't x.IssueDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, 'Blood group': 's x.BloodGroup', Units: 'i+ x.UnitsIssued', 'Cross-match': 's x.CrossMatchStatus', 'Requested by': 's x.RequestedBy' } },
    R16: { from: group, cols: { 'Blood group': 's k.g', Issues: 'i+ ' + issue('COUNT(*)'), 'Units issued': 'i+ ' + issue('SUM(x.UnitsIssued)'), Patients: 'i+ ' + issue('COUNT(DISTINCT x.PatientId)'), 'Units in stock': 'i+ ' + stock('x.UnitsAvailable'), Reserved: 'i+ ' + stock('x.UnitsReserved') } },
    R18: sessions(" AND (x.PatientId IS NOT NULL OR x.PatientName <> '')"), R19: sessions(''),
    R20: { order: 1, from: `TpaClaims x ${person} LEFT JOIN TpaProviders t ON t.Id = x.TpaProviderId WHERE ${at('x')} AND ${in_('x.ClaimDate')}`, cols: { 'Claim No.': 's x.ClaimNumber', Date: 'd x.ClaimDate', TPA: 's t.Name', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Claimed: 'm+ x.ClaimedAmount', Approved: 'm+ ISNULL(x.ApprovedAmount, 0)', Settled: 'm+ ISNULL(x.SettledAmount, 0)', Status: 's x.Status', 'Settled on': 'd x.SettlementDate' } },
    R21: { order: 0, from: money + ' AND x.v > 0', cols: { Date: 't x.a', Source: 's x.k', Reference: 's x.r', Patient: 's ' + P, Method: 's x.w', 'Received by': 's x.u', Amount: 'm+ x.v' } },
    R22: share(`(SELECT k, SUM(n) n, SUM(v) v FROM (SELECT CASE WHEN ISNULL(LTRIM(i.ItemType), '') = '' THEN 'Other' WHEN i.ItemType = 'Bed' THEN 'Room / bed charges' WHEN i.ItemType = 'Service' THEN IIF(b.BillType = 'IPD', 'IPD services', 'OPD services') ELSE i.ItemType END k, 1 n, i.TotalPrice v FROM BillItems i JOIN Bills b ON b.Id = i.BillId WHERE ${at('b')} AND ${in_('b.BillDate')} UNION ALL SELECT 'Pharmacy', 1, TotalAmount FROM PharmacyBills b WHERE ${at('b')} AND ${in_('b.BillDate')}) q GROUP BY k) g`, 'Income head', 'Items / bills'),
    R23: { order: 0, from: spent, cols: { Date: 'd x.a', Head: 's x.k', Reference: 's x.r', 'Paid to': 's x.q', Method: 's x.w', Amount: 'm+ x.v' } },
    R24: share(`(SELECT x.g k, COUNT(*) n, SUM(x.v) v FROM ${spent} GROUP BY x.g) g`, 'Expense head', 'Payments'),
    R25: { order: 0, from: `AmbulanceDispatches x LEFT JOIN AmbulanceVehicles v ON v.Id = x.AmbulanceVehicleId WHERE ${at('x')} AND ${in_('x.DispatchTime')}`, cols: { Dispatched: 't x.DispatchTime', Vehicle: 's v.VehicleNumber', Driver: 's v.DriverName', Patient: 's x.PatientName', 'Pick-up': 's x.PickupAddress', Purpose: 's x.Purpose', Km: 'n+ ISNULL(x.DistanceKm, 0)', Charges: 'm+ ISNULL(x.Charges, 0)', Status: 's x.Status' } },
    R26: { order: 0, from: `BirthRecords x WHERE ${at('x')} AND ${in_('x.DateOfBirth')}`, cols: { Date: 'd x.DateOfBirth', Time: 's x.TimeOfBirth', Baby: 's x.BabyName', Gender: 's x.Gender', 'Weight kg': 'n x.WeightKg', Mother: 's x.MotherName', Father: 's x.FatherName', Delivery: 's x.DeliveryType', Doctor: 's x.AttendingDoctorName', Certificate: "s IIF(x.CertificateIssued = 1, x.CertificateNumber, 'Not issued')" } },
    R27: { order: 0, from: `DeathRecords x WHERE ${at('x')} AND ${in_('x.DateOfDeath')}`, cols: { Date: 'd x.DateOfDeath', Time: 's x.TimeOfDeath', Name: 's x.PatientName', Gender: 's x.Gender', 'Cause of death': 's x.CauseOfDeath', Doctor: 's x.AttendingDoctorName', 'Next of kin': 's x.NextOfKinName', Contact: 's x.NextOfKinContact', Certificate: "s IIF(x.CertificateIssued = 1, x.CertificateNumber, 'Not issued')" } },
    R29: { from: `(SELECT FORMAT(PayrollMonth, 'MMMM yyyy', 'en-US') m, COUNT(DISTINCT StaffId) e, SUM(BasicSalary) b, SUM(Allowances) a, SUM(Deductions) d, SUM(NetSalary) n, SUM(IIF(Status = 'Paid', 1, 0)) p FROM PayrollRecords WHERE PayrollMonth >= DATEFROMPARTS(YEAR('${from}'), MONTH('${from}'), 1) AND PayrollMonth <= '${to}' GROUP BY FORMAT(PayrollMonth, 'MMMM yyyy', 'en-US')) x`, cols: { Month: 's x.m', Employees: 'i x.e', Basic: 'm+ x.b', Allowances: 'm+ x.a', Deductions: 'm+ x.d', 'Net pay': 'm+ x.n', Paid: 'i+ x.p' } },
    R30: { from: `(SELECT s.EmployeeId e, ${ST} n, s.Department d, ${some('Present')} a, ${some('HalfDay', 'Half Day')} h, ${some('Absent')} b, COUNT(*) c FROM ${attended} GROUP BY x.StaffId, s.EmployeeId, s.FirstName, s.LastName, s.Department) y`, cols: { 'Employee ID': 's y.e', Name: 's y.n', Department: 's y.d', Present: 'i+ y.a', 'Half day': 'i+ y.h', Absent: 'i+ y.b', 'Leave / other': 'i+ y.c - y.a - y.h - y.b', 'Days recorded': 'i+ y.c', Attendance: 'p (y.a + y.h / 2.0) * 100 / y.c' },
      kpi: { 'Attendance rate': `SELECT (${some('Present')} + ${some('HalfDay', 'Half Day')} / 2.0) * 100 / NULLIF(COUNT(*), 0) FROM ${attended}` } },
    R31: { most: 5000, order: -1, from: `AuditLogs x LEFT JOIN AspNetUsers u ON u.Id = x.UserId WHERE ${in_('x.[Timestamp]')} AND (x.Action LIKE 'LOGIN%' OR x.Action LIKE 'LOGOUT%' OR x.Action IN ('HOSPITAL_SELECTED', 'MFA_LOGIN_FAILED'))`, latest: 'x.[Timestamp]', cols: { Time: 't x.[Timestamp]', User: "s ISNULL(u.UserName, '-')", Name: "s CASE WHEN u.Id IS NULL THEN '-' ELSE CONCAT(u.FirstName, ' ', u.LastName) END", Event: 's ' + event, Details: "s CASE WHEN x.Action = 'HOSPITAL_SELECTED' OR x.Action LIKE 'LOGIN[_]FAILED[_]USER%' THEN x.NewValues END", 'IP address': 's x.IpAddress' },
      kpi: { 'Sign-ins': `SELECT COUNT(*) FROM AuditLogs x WHERE ${in_('x.[Timestamp]')} AND x.Action LIKE 'LOGIN[_]SUCCESS%'`, 'Failed sign-ins': `SELECT COUNT(*) FROM AuditLogs x WHERE ${in_('x.[Timestamp]')} AND (x.Action LIKE 'LOGIN[_]FAILED%' OR x.Action LIKE 'LOGIN[_]BLOCKED%' OR x.Action LIKE 'LOGIN[_]REFUSED%' OR x.Action = 'MFA_LOGIN_FAILED')` } },
    R33: { most: 5000, order: -1, from: `NotificationDeliveryLogs x WHERE ${in_('x.CreatedAt')}`, latest: 'x.CreatedAt', cols: { Time: 't x.CreatedAt', Channel: 's x.Channel', Provider: 's x.Provider', Recipient: 's x.Recipient', Subject: 's x.Subject', Status: 's x.Status', Test: "s IIF(x.IsTest = 1, 'Yes', '')" }, kpi: { Messages: `SELECT COUNT(*) FROM NotificationDeliveryLogs x WHERE ${in_('x.CreatedAt')}` } },
    R35: { from: `InventoryItems x WHERE ${at('x')} AND x.IsActive = 1`, cols: { Code: 's x.ItemCode', Item: 's x.Name', Category: 's x.Category', Unit: 's x.Unit', Received: 'n+ ' + moved("t.TransactionType = 'IN'", 'SUM(t.Quantity)'), Issued: 'n+ ' + moved("t.TransactionType = 'OUT'", 'SUM(t.Quantity)'), Adjustments: 'i+ ' + moved("t.TransactionType NOT IN ('IN', 'OUT')", 'COUNT(*)'), 'In stock now': 'n x.CurrentStock', 'Unit cost': 'm x.UnitCost', 'Stock value': 'm+ x.CurrentStock * x.UnitCost' } },
    R36: { order: 0, from: `InventoryTransactions x JOIN InventoryItems i ON i.Id = x.InventoryItemId ${person} WHERE ${at('i')} AND x.TransactionType = 'OUT' AND ${in_('x.TransactionDate')}`, cols: { Date: 't x.TransactionDate', Code: 's i.ItemCode', Item: 's i.Name', Quantity: 'n x.Quantity', Unit: 's i.Unit', Department: 's ' + dash('x.Department'), Patient: `s CASE WHEN p.Id IS NULL THEN '-' ELSE CONCAT(${P}, ' (', p.PatientId, ')') END`, Reference: 's x.ReferenceNumber', Value: 'm+ x.Quantity * x.UnitCost' } },
    R38: { order: -8, from: `Patients p WHERE ${came.join(' + ')} > 0`, cols: { 'Patient ID': 's p.PatientId', Patient: 's ' + P, Gender: 's p.Gender', Phone: 's p.Phone', Appointments: 'i+ ' + came[0], 'OPD visits': 'i+ ' + came[1], Admissions: 'i+ ' + came[2], Total: 'i+ ' + came.join(' + '), 'Last visit': `d (SELECT MAX(q.a) FROM (VALUES (${mine('Appointments', 'AppointmentDate', 'MAX(v.AppointmentDate)')}), (${mine('OPDVisits', 'VisitDate', 'MAX(v.VisitDate)')}), (${mine('IPDAdmissions', 'AdmissionDate', 'MAX(v.AdmissionDate)')})) q(a))` } },
    R39: { order: 1, from: own('Bills', 'BillDate'), cols: { 'Bill No.': 's x.BillNumber', Date: 'd x.BillDate', Type: 's x.BillType', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Total: 'm+ x.TotalAmount', Paid: 'm+ x.PaidAmount', Balance: 'm+ x.TotalAmount - x.PaidAmount', Status: 's x.Status' } },
    R40: { order: 0, from: own('Referrals', 'ReferralDate'), cols: { Date: 'd x.ReferralDate', 'Patient ID': 's p.PatientId', Patient: 's ' + P, Type: 's x.ReferralType', 'Referred to': 's x.ReferredTo', Reason: 's x.ReferralReason', TPA: 's ' + dash('x.TpaProvider'), Approved: 'm+ ISNULL(x.ApprovedAmount, 0)', Status: 's x.Status' } },
    R41: { from: `Departments x WHERE x.IsActive = 1 OR ${count('Appointments', 'AppointmentDate')} + ${count('OPDVisits', 'VisitDate')} + ${count('IPDAdmissions', 'AdmissionDate')} > 0`, cols: { Department: "s CONCAT(x.Name, IIF(x.IsActive = 1, '', ' (closed)'))", Head: 's x.HeadOfDepartment', Doctors: 'i+ (SELECT COUNT(*) FROM Doctors q WHERE q.DepartmentId = x.Id AND q.IsActive = 1)', Appointments: 'i+ ' + count('Appointments', 'AppointmentDate'), 'OPD visits': 'i+ ' + count('OPDVisits', 'VisitDate'), Admissions: 'i+ ' + count('IPDAdmissions', 'AdmissionDate'), 'Consultation fees': `m+ ISNULL(${count('OPDVisits', 'VisitDate', 'SUM(v.ConsultationFee)')}, 0)` } },
    R42: [{ from: `(VALUES (N'Amount billed (patient bills and pharmacy)', ${B}, IIF(${B} = 0, 0, 100.0)), (N'Money collected (payments, refunds deducted)', ${C}, ISNULL(${part(C)}, 0)), (N'Outstanding on bills of the period', ${O}, ISNULL(${part(O)}, 0)), (N'Vendor payments', ${V}, NULL), (N'Salaries paid', ${W}, NULL), (N'Net result (collected – expenses)', ${C} - ${V} - ${W}, NULL)) q(a, b, c)`, cols: { Item: 's q.a', Amount: 'm q.b', '% of billed': 'p q.c' } },
      { from: monthly, cols: { Month: "s FORMAT(z.m, 'MMM yyyy', 'en-US')", Billed: 'm+ ' + of('x.t', billed, ' AND ' + inMonth), Collected: 'm+ ' + of('x.v', money, ' AND ' + inMonth), Expenses: 'm+ ' + of('x.v', spent, ' AND ' + inMonth), Net: `m+ ${of('x.v', money, ' AND ' + inMonth)} - ${of('x.v', spent, ' AND ' + inMonth)}` } }],
    R44: { order: 0, from: attended, cols: { Date: 'd x.AttendanceDate', 'Employee ID': 's s.EmployeeId', Name: 's ' + ST, Department: 's s.Department', Status: 's x.Status', 'Check-in': `s ISNULL(${clock('x.CheckInTime')}, '-')`, 'Check-out': `s ISNULL(${clock('x.CheckOutTime')}, '-')`, Hours: 'n+ CASE WHEN x.CheckOutTime > x.CheckInTime THEN ROUND(DATEDIFF_BIG(millisecond, x.CheckInTime, x.CheckOutTime) / 3600000.0, 2) ELSE 0 END' } },
    R50: { order: 4, from: own('DischargeSummaries', 'DischargeDate'), cols: { 'Report no.': "s CONCAT('DS-', YEAR(x.DischargeDate), '-', FORMAT(x.Id, '000000'))", 'Patient ID': 's p.PatientId', Patient: 's ' + P, Admitted: 'd x.AdmissionDate', Discharged: 'd x.DischargeDate', Days: 'i ' + days('x.AdmissionDate', 'x.DischargeDate'), Condition: 's x.ConditionAtDischarge', 'Final diagnosis': 's x.FinalDiagnosis', 'Attending doctor': 's x.AttendingDoctor', Status: 's x.Status' } }
  };
}
// Reports that do not follow a period.
function single(h, day, month, expiry) {
  const at = a => h ? `${a}.HospitalId = ${h}` : '1 = 1', left = 'DATEDIFF(day, CAST(GETDATE() AS date), x.ExpiryDate)', R1 = reports(h, day, day).R2;
  // The bed a patient lay in on that day: the last move until the end of the day, else the first one after it, else the bed of the admission.
  const moves = `FROM BedEvents e WHERE e.PatientId = a.PatientId AND e.EventType = 'Occupied' AND e.OccurredAt >= DATEADD(minute, -5, a.AdmissionDate) AND (a.DischargeDate IS NULL OR e.OccurredAt <= a.DischargeDate)`;
  const lay = `COALESCE((SELECT TOP 1 e.BedId ${moves} AND e.OccurredAt < DATEADD(day, 1, CAST('${day}' AS datetime2)) ORDER BY e.OccurredAt DESC, e.Id DESC), (SELECT TOP 1 e.BedId ${moves} ORDER BY e.OccurredAt, e.Id), a.BedId)`;
  const used = `(SELECT COUNT(DISTINCT q.b) FROM (SELECT ${lay} b FROM IPDAdmissions a WHERE ${at('a')} AND a.AdmissionDate < DATEADD(day, 1, CAST('${day}' AS datetime2)) AND (a.DischargeDate IS NULL OR a.DischargeDate >= '${day}')) q JOIN Beds b ON b.Id = q.b AND b.IsActive = 1 WHERE b.WardId = x.Id)`;
  const beds = (...s) => `(SELECT COUNT(*) FROM Beds b WHERE b.WardId = x.Id AND b.IsActive = 1${s.length ? ` AND b.Status IN (${s.map(v => `'${v}'`)})` : ''})`;
  return {
    R1: ['reportDate=' + day, { ...R1, cols: Object.fromEntries(Object.entries(R1.cols).map(([k, v]) => [k === 'Date & time' ? 'Time' : k, v])) }],
    R11: ['endDate=' + expiry, { order: 4, from: `Medicines x WHERE ${at('x')} AND x.IsActive = 1 AND x.ExpiryDate <= '${expiry}'`, cols: { Medicine: 's x.Name', 'Generic name': 's x.GenericName', Strength: 's x.Strength', Batch: 's x.BatchNumber', Expiry: 'd x.ExpiryDate', 'Days left': 'i ' + left, Stock: 'i+ x.StockQuantity', 'Unit price': 'm x.UnitPrice', 'Stock value': 'm+ x.StockQuantity * x.UnitPrice', Status: `s CASE WHEN ${left} < 0 THEN 'Expired' WHEN ${left} <= 30 THEN N'Expires ≤ 30 days' ELSE 'Expiring' END` } }],
    R17: ['', { from: `(SELECT BloodGroup g, SUM(UnitsAvailable) a, SUM(UnitsReserved) r, SUM(MinimumLevel) m, MAX(LastUpdatedDate) t FROM BloodInventories x WHERE ${at('x')} GROUP BY BloodGroup) y`, cols: { 'Blood group': 's y.g', Available: 'i+ y.a', Reserved: 'i+ y.r', Free: 'i+ y.a - y.r', 'Minimum level': 'i y.m', Status: "s IIF(y.a - y.r < y.m, N'Below minimum – arrange donors', 'OK')", 'Last updated': 't y.t' } }],
    R28: ['month=' + month, { from: `PayrollRecords x LEFT JOIN Staff s ON s.Id = x.StaffId WHERE x.PayrollMonth >= '${month}-01' AND x.PayrollMonth < DATEADD(month, 1, '${month}-01')`, cols: { 'Employee ID': 's s.EmployeeId', Name: 's ' + ST, Department: 's s.Department', Designation: 's s.Designation', Basic: 'm+ x.BasicSalary', Allowances: 'm+ x.Allowances', Deductions: 'm+ x.Deductions', 'Net pay': 'm+ x.NetSalary', Status: 's x.Status', 'Paid on': 'd x.PaymentDate' } }],
    R32: ['', { from: 'Patients p JOIN AspNetUsers u ON u.Id = p.UserId', cols: { 'Patient ID': 's p.PatientId', Patient: 's ' + P, 'User name': 's u.UserName', 'E-mail': 's u.Email', Phone: 's p.Phone', Account: "s IIF(u.IsActive = 1, 'Active', 'Inactive')", 'Last sign-in': 't u.LastLoginDate', Created: 'd u.CreatedDate' } }],
    R34: ['', { from: `InventoryItems x LEFT JOIN Vendors v ON v.Id = x.VendorId WHERE ${at('x')} AND x.IsActive = 1`, cols: { Code: 's x.ItemCode', Item: 's x.Name', Category: 's x.Category', Unit: 's x.Unit', Location: 's x.StorageLocation', Supplier: 's IIF(v.Id IS NULL, x.Supplier, v.Name)', 'In stock': 'n x.CurrentStock', 'Reorder at': 'n x.ReorderLevel', 'Unit cost': 'm x.UnitCost', 'Stock value': 'm+ x.CurrentStock * x.UnitCost', Status: "s CASE WHEN x.CurrentStock <= 0 THEN 'Out of stock' WHEN x.CurrentStock <= x.ReorderLevel OR x.CurrentStock <= x.MinimumStock THEN 'Reorder' ELSE 'OK' END" } }],
    R43: ['reportDate=' + day, { from: `Wards x WHERE ${at('x')} AND ${beds()} > 0`, cols: { Ward: 's x.Name', Beds: 'i+ ' + beds(), 'Occupied on date': 'i+ ' + used, 'Available now': 'i+ ' + beds('Available'), 'Cleaning now': 'i+ ' + beds('Cleaning'), 'Maint./Blocked now': 'i+ ' + beds('Maintenance', 'Blocked'), Occupancy: `p ${used} * 100.0 / ${beds()}` } }]
  };
}

// ── Comparing ────────────────────────────────────────────────
const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'], two = n => String(n).padStart(2, '0'), text = v => String(v ?? '').replace(/\s+/g, ' ').trim();
const digits = { i: 0, m: 2, n: 2, p: 1 }, round = (v, d) => { const f = 10 ** d, r = Math.sign(v) * Math.round(Math.abs(v) * f + 1e-6) / f; return (r === 0 ? 0 : r).toFixed(d); };
const fromPage = (kind, v) => {
  v = text(v); if (v === '' || kind === 's') return v;
  if (kind === 'd' || kind === 't') { const m = v.match(/^(\d\d)-(\w{3})-(\d{4})(?: (\d\d):(\d\d) (AM|PM))?$/); if (!m) return '?' + v; return `${m[3]}-${two(months.indexOf(m[2]) + 1)}-${m[1]}` + (kind === 't' ? `T${two(m[4] % 12 + (m[6] === 'PM' ? 12 : 0))}:${m[5]}` : ''); }
  return round(Number((v.startsWith('-') ? '-' : '') + v.replace(/[^\d.]/g, '')), digits[kind]);
};
const fromSql = (kind, v) => v === null || v === undefined ? '' : kind === 's' ? text(v) : kind === 'd' ? v.slice(0, 10) : kind === 't' ? v.slice(0, 16) : round(Number(v), digits[kind]);
const fromExcel = (kind, v) => {
  if (v === undefined || v === '') return ''; if (kind === 's') return text(v);
  if (kind === 'd' || kind === 't') { const iso = new Date(Math.round((Number(v) - 25569) * 864e5) + 3).toISOString(); return iso.slice(0, kind === 'd' ? 10 : 16); }
  return round(Number(v) * (kind === 'p' ? 100 : 1), digits[kind]);
};
const parse = section => Object.entries(section.cols).map(([header, c]) => { const m = c.match(/^([sdtinmp])(\+?) ([\s\S]+)$/); return { header, kind: m[1], total: !!m[2], sql: m[3] }; });
function ask(section) {
  const cols = parse(section), as = c => c.kind === 'd' || c.kind === 't' ? `CONVERT(varchar(30), ${c.sql}, 126)` : c.kind === 's' ? c.sql : `CAST(${c.sql} AS decimal(28, 6))`;
  const top = section.most ? `TOP ${section.most} ` : '', order = section.latest ? ` ORDER BY ${section.latest} DESC` : '';
  const out = sql(`SELECT (SELECT ${top}${cols.map((c, i) => `${as(c)} AS c${i}`).join(', ')} FROM ${section.from}${order} FOR JSON PATH, INCLUDE_NULL_VALUES)`, true);
  return { cols, raw: out && out !== 'NULL' ? JSON.parse(out).map(r => cols.map((_, i) => r['c' + i])) : [] };
}
const unzip = file => { // the few parts of an .xlsx that are needed
  const parts = {}; let at = file.readUInt32LE(file.lastIndexOf(Buffer.from('PK\x05\x06', 'latin1')) + 16);
  while (file.readUInt32LE(at) === 0x02014b50) {
    const [size, name, extra, note, start] = [file.readUInt32LE(at + 20), file.readUInt16LE(at + 28), file.readUInt16LE(at + 30), file.readUInt16LE(at + 32), file.readUInt32LE(at + 42)];
    const data = start + 30 + file.readUInt16LE(start + 26) + file.readUInt16LE(start + 28), body = file.subarray(data, data + size);
    parts[file.toString("utf8", at + 46, at + 46 + name)] = () => (file.readUInt16LE(start + 8) ? zlib.inflateRawSync(body) : body).toString('utf8'); at += 46 + name + extra + note;
  }
  return parts;
};
const plain = s => s.replace(/&#x([0-9a-f]+);/gi, (_, h) => String.fromCodePoint(parseInt(h, 16))).replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&amp;/g, '&');
function sheet(file) {
  const parts = unzip(file), words = [...(parts['xl/sharedStrings.xml']?.() || '').matchAll(/<(?:x:)?si>([\s\S]*?)<\/(?:x:)?si>/g)].map(m => plain([...m[1].matchAll(/<(?:x:)?t(?:\s[^>]*)?>([\s\S]*?)<\/(?:x:)?t>/g)].map(t => t[1]).join('')));
  return [...parts['xl/worksheets/sheet1.xml']().matchAll(/<(?:x:)?row\s[^>]*?(?:\/>|>([\s\S]*?)<\/(?:x:)?row>)/g)].map(r => {
    const row = []; for (const c of (r[1] || '').matchAll(/<(?:x:)?c\s([^>]*?)(?:\/>|>([\s\S]*?)<\/(?:x:)?c>)/g)) { const col = [...c[1].match(/r="([A-Z]+)/)[1]].reduce((n, l) => n * 26 + l.charCodeAt(0) - 64, 0), v = c[2]?.match(/<(?:x:)?v>([\s\S]*?)<\/(?:x:)?v>/)?.[1]; if (v !== undefined) row[col - 1] = /t="s"/.test(c[1]) ? words[v] : plain(v); } return row;
  });
}
const excels = file => { const tables = []; let current = null; for (const row of sheet(file)) { if (row[0] === '#') { current = { headers: row.slice(1).map(text), rows: [] }; tables.push(current); } else if (current && /^\d+$/.test(row[0] ?? '') && Number(row[0]) === current.rows.length + 1) current.rows.push(row.slice(1)); else current = null; } return tables; };

const filled = {}; let rows = 0;
async function compare(page, key, query, section) {
  const sections = Array.isArray(section) ? section : [section], own = sections.map(ask), wrong = [];
  await visit(page, `/Report?reportKey=${key}&${query}`);
  const shown = await page.evaluate(() => ({ kpi: Object.fromEntries([...document.querySelectorAll('.rpt-kpi')].map(k => [k.querySelector('.rpt-kpi-label').textContent.trim(), k.querySelector('.rpt-kpi-value').textContent.trim()])), notes: [...document.querySelectorAll('.rpt-notes li')].map(l => l.textContent).join(' '),
    tables: [...document.querySelectorAll('.rpt-section')].map(s => ({ headers: [...s.querySelectorAll('thead th')].slice(1).map(t => t.textContent.trim()), rows: [...s.querySelectorAll('tbody tr')].map(r => [...r.cells].slice(1).map(c => c.textContent)), total: [...s.querySelectorAll('tfoot td')].slice(1).map(c => c.textContent) })) }));
  const reply = await page.context().request.get(`${base}/Report/Export?reportKey=${key}&format=excel&${query}`); if (!reply.ok()) throw new Error('Excel: HTTP ' + reply.status());
  const files = excels(await reply.body());
  if (shown.tables.length !== sections.length) throw new Error(`${shown.tables.length} tables instead of ${sections.length}`);
  sections.forEach((s, n) => {
    const { cols, raw } = own[n], table = shown.tables[n], names = cols.map(c => c.header).join('|'); rows += raw.length; if (raw.length) filled[key] = true; else filled[key] ??= false;
    if (raw.length && table.headers.join('|') !== names) return wrong.push(`columns ${table.headers.join('|')}`);
    const wanted = raw.map(r => r.map((v, i) => fromSql(cols[i].kind, v))), seen = table.rows.map(r => r.map((v, i) => fromPage(cols[i].kind, v))), left = new Map();
    for (const r of wanted) { const k = r.join(' ¦ '); left.set(k, (left.get(k) || 0) + 1); }
    const extra = []; for (const r of seen) { const k = r.join(' ¦ '), c = left.get(k) || 0; if (c) left.set(k, c - 1); else extra.push(k); }
    const missing = [...left].filter(([, c]) => c > 0).map(([k]) => k);
    if (extra.length || missing.length || seen.length !== wanted.length) wrong.push(`page ${seen.length} rows, database ${wanted.length}; ${missing.length} different, database: ${missing[0]} / page: ${extra[0]}`);
    if (s.order !== undefined) { const down = s.order < 0 || Object.is(s.order, -0), c = down ? -s.order - 1 : s.order, num = 'inmp'.includes(cols[c].kind); for (let i = 1; i < seen.length; i++) { const [a, b] = [seen[i - 1][c], seen[i][c]].map(v => num ? Number(v) : v); if (down ? a < b : a > b) { wrong.push(`order: ${a} before ${b}`); break; } } }
    if (table.total.length) cols.forEach((c, i) => { if (!c.total) return; const sum = round(raw.reduce((t, r) => t + Number(r[i] ?? 0), 0), digits[c.kind]), page = fromPage(c.kind, table.total[i]);
      if (sum !== page) wrong.push(`total ${c.header}: page ${page}, database ${sum}`);
      const above = shown.kpi[c.header]; if (above !== undefined && fromPage(c.kind, above) !== page) wrong.push(`${c.header}: ${above} above the table, ${table.total[i]} below it`); });
    const file = files[n]; if (!file || file.headers.join('|') !== names) return wrong.push('Excel: columns ' + file?.headers.join('|'));
    if (file.rows.length !== seen.length) wrong.push(`Excel ${file.rows.length} rows, page ${seen.length}`);
    else for (let i = 0; i < seen.length; i++) { const c = cols.findIndex((x, j) => fromExcel(x.kind, file.rows[i][j]) !== seen[i][j]); if (c >= 0) { wrong.push(`Excel row ${i + 1} ${cols[c].header}: ${file.rows[i][c]}, page ${seen[i][c]}`); break; } }
    for (const [label, q] of Object.entries(s.kpi || {})) { const v = Number(sql(`SELECT CAST(ISNULL((${q}), 0) AS decimal(28, 6))`)), k = /rate/.test(label) ? 'p' : 'i'; if (round(v, digits[k]) !== fromPage(k, shown.kpi[label])) wrong.push(`${label}: page ${shown.kpi[label]}, database ${round(v, digits[k])}`); }
    if (s.most) { const all = Number(sql(`SELECT COUNT(*) FROM ${s.from}`)); if (all > s.most && !/latest 5,000 of/.test(shown.notes)) wrong.push(`${all} records, but no word that only ${s.most} are listed`); }
  });
  if (wrong.length) throw new Error(wrong.join('; '));
}

(async () => {
  addEdges();
  const browser = await open(), admin = await signIn(browser, 'superadmin'), month = sql('SELECT CONVERT(char(7), MAX(PayrollMonth), 126) FROM PayrollRecords');
  const today = sql('SELECT CONVERT(char(10), GETDATE(), 126)');
  const busy = sql('SELECT TOP 1 CONVERT(char(10), PaymentDate, 126) FROM Payments GROUP BY CONVERT(char(10), PaymentDate, 126) ORDER BY COUNT(*) DESC');
  const hospitals = (process.env.HOSPITAL || '1,2,0').split(',').map(Number); // 0 = all
  for (const h of hospitals) {
    const where = h ? 'hospital ' + h : 'all hospitals';
    await admin.evaluate(async h => { const form = document.querySelector('#hospitalSwitchForm'), data = new URLSearchParams(new FormData(form)); data.set('hospital', h || 'all'); await fetch('/Hospital/Switch', { method: 'POST', body: data }); }, h);
    for (const [from, to] of h === 1 ? [['2026-01-01', '2026-12-31'], ['2026-11-15', '2026-12-05'], edge] : [['2026-01-01', '2026-12-31'], edge])
      for (const [key, section] of Object.entries(reports(h, from, to))) if (!only || only.includes(key)) await attempt(`${key} ${where} ${from} to ${to}`, () => compare(admin, key, `startDate=${from}&endDate=${to}`, section));
    for (const day of [busy, '2025-03-10', '2025-03-11', '2025-03-12']) for (const [key, [query, section]] of Object.entries(single(h, day, month, '2027-06-30'))) if ((!only || only.includes(key)) && (day === busy || ['R1', 'R43'].includes(key))) await attempt(`${key} ${where} ${query}`, () => compare(admin, key, query, section));
  }
  if (!only || only.includes('R43')) await attempt('R43 today', () => { const [query, section] = single(hospitals.at(-1), today, month, '2027-06-30').R43; const { 'Occupied on date': _, ...cols } = section.cols; return compare(admin, 'R43', query, { ...section, cols: { Ward: cols.Ward, Beds: cols.Beds, Occupied: "i+ (SELECT COUNT(*) FROM Beds b WHERE b.WardId = x.Id AND b.IsActive = 1 AND b.Status = 'Occupied')", 'Available now': cols['Available now'], 'Cleaning now': cols['Cleaning now'], 'Maint./Blocked now': cols['Maint./Blocked now'], Occupancy: "p (SELECT SUM(IIF(b.Status = 'Occupied', 100.0, 0)) / COUNT(*) FROM Beds b WHERE b.WardId = x.Id AND b.IsActive = 1)" } }); });
  if (!only || only.includes('R44')) await attempt('R44 one person', () => { const id = sql('SELECT TOP 1 StaffId FROM StaffAttendances GROUP BY StaffId ORDER BY COUNT(*) DESC'), section = reports(0, '2026-01-01', '2026-12-31').R44; return compare(admin, 'R44', `startDate=2026-01-01&endDate=2026-12-31&staffId=${id}`, { ...section, from: `${section.from} AND x.StaffId = '${id}'` }); });
  await browser.close();
  console.log(`${rows} rows compared. Never any records: ` + (Object.keys(filled).filter(k => !filled[k]).join(', ') || 'none')); finish('figures-rows');
})();
