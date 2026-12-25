// The figures of the reports that figures.js does not cover, worked out a second time directly from the database.
const { open, signIn, attempt, finish, visit, sql } = require('./common');
(async () => {
  const browser = await open(), admin = await signIn(browser, 'admin'), h = 'HospitalId = 1';
  const num = q => Number(sql(`SELECT CAST(ISNULL((${q}), 0) AS decimal(18, 4))`));
  const read = async (key, q) => { await visit(admin, `/Report?reportKey=${key}&${q}`); return Object.fromEntries(await admin.$$eval('.rpt-kpi', e => e.map(k => [k.querySelector('.rpt-kpi-label').textContent.trim(), k.querySelector('.rpt-kpi-value').textContent.trim()]))); };
  // The page rounds; the figure may differ by half of its last digit.
  const compare = async (key, q, figures) => {
    const page = await read(key, q), wrong = [];
    for (const [label, query] of Object.entries(figures)) {
      if (query === SKIP) continue;
      const own = num(query), text = page[label], shown = text === undefined ? NaN : Number(text.replace(/[^0-9.-]/g, '')), digits = (text || '').match(/\.(\d+)/)?.[1].length || 0;
      if (!(Math.abs(shown - own) <= 0.5 / 10 ** digits + 1e-6)) wrong.push(`${label}: page ${text}, database ${own}`);
    }
    const unread = Object.keys(page).filter(l => !(l in figures)); if (unread.length) wrong.push('no second calculation for ' + unread.join(', '));
    if (wrong.length) throw new Error(wrong.join('; '));
  };
  const SKIP = null; // the number of groups follows from the names the program gives them
  const count = (from, extra = '') => `SELECT COUNT(*) FROM ${from}${extra && ' AND ' + extra}`, sum = (what, from, extra = '') => `SELECT SUM(${what}) FROM ${from}${extra && ' AND ' + extra}`;
  const only = process.env.ONLY; // one report, e.g. ONLY=R43
  let filled = {};
  for (const [from, to] of [['2026-01-01', '2026-12-31'], ['2026-11-01', '2026-11-30']]) {
    const q = `startDate=${from}&endDate=${to}`, when = c => `${c} >= '${from}' AND ${c} < DATEADD(day, 1, '${to}')`, own = (t, c) => `${t} WHERE ${h} AND ${when(c)}`;
    const app = own('Appointments', 'AppointmentDate'), opd = own('OPDVisits', 'VisitDate'), ipd = own('IPDAdmissions', 'AdmissionDate'), out = `IPDAdmissions WHERE ${h} AND Status = 'Discharged' AND ${when('DischargeDate')}`;
    const sums = own('DischargeSummaries', 'DischargeDate'), ot = own('OTSchedules', 'ScheduledDate'), live = own('LiveConsultationSessions', 'ScheduledAt'), withPatient = "(PatientId IS NOT NULL OR PatientName <> '')";
    const refs = own('Referrals', 'ReferralDate'), lab = own('LabResults', 'OrderDate'), xray = own('RadiologyResults', 'OrderDate'), blood = own('BloodIssues', 'IssueDate'), trips = own('AmbulanceDispatches', 'DispatchTime'), births = own('BirthRecords', 'DateOfBirth'), deaths = own('DeathRecords', 'DateOfDeath');
    const drug = own('PharmacyBills', 'BillDate') + ' AND TotalAmount > PaidAmount', claims = own('TpaClaims', 'ClaimDate'), bills = own('Bills', 'BillDate'), drugs = own('PharmacyBills', 'BillDate');
    const vendor = `VendorPayments v JOIN PurchaseBills b ON b.Id = v.PurchaseBillId WHERE b.${h} AND ${when('v.PaymentDate')}`, wages = `PayrollRecords WHERE Status = 'Paid' AND ${when('PaymentDate')}`;
    const vendorSum = `(SELECT ISNULL(SUM(v.Amount), 0) FROM ${vendor})`, wageSum = `(SELECT ISNULL(SUM(NetSalary), 0) FROM ${wages})`, spent = `${vendorSum} + ${wageSum}`;
    const pay = `Payments p JOIN Bills b ON b.Id = p.BillId WHERE b.${h} AND ${when('p.PaymentDate')} AND p.Status <> 'Failed'`, received = `(SELECT ISNULL(SUM(CASE WHEN p.Status = 'Refunded' THEN -ABS(p.Amount) ELSE p.Amount END), 0) FROM ${pay}) + (SELECT ISNULL(SUM(PaidAmount), 0) FROM ${drugs})`;
    const roll = `PayrollRecords WHERE PayrollMonth BETWEEN '${from}' AND '${to}'`, present = `StaffAttendances WHERE ${when('AttendanceDate')}`, moves = `InventoryTransactions t JOIN InventoryItems i ON i.Id = t.InventoryItemId WHERE i.${h} AND ${when('t.TransactionDate')}`, issued = moves + " AND t.TransactionType = 'OUT'";
    const log = `AuditLogs WHERE ${when('[Timestamp]')}`, mail = `NotificationDeliveryLogs WHERE ${when('CreatedAt')}`;
    const cases = {
      R3: { Appointments: count(app), Completed: count(app, "Status = 'Completed'"), 'Scheduled / confirmed': count(app, "Status IN ('Scheduled', 'Confirmed', 'Pending')"), Cancelled: count(app, "Status = 'Cancelled'"), 'No-show': count(app, "Status IN ('No-Show', 'NoShow', 'No Show')") },
      R4: { 'OPD visits': count(opd), 'Different patients': `SELECT COUNT(DISTINCT PatientId) FROM ${opd}`, 'Consultation fees': sum('ConsultationFee', opd), 'Fees pending': sum('ConsultationFee', opd, "ISNULL(PaymentStatus, '') <> 'Paid'") },
      R5: { Admissions: count(ipd), 'Still admitted': count(ipd, "Status = 'Admitted'"), Discharged: count(ipd, "Status = 'Discharged'"), 'Average stay (days)': null },
      R8: { 'Patients seen': count(opd), 'Different patients': `SELECT COUNT(DISTINCT PatientId) FROM ${opd}`, 'Consultation fees': sum('ConsultationFee', opd), 'Fees pending': sum('ConsultationFee', opd, "ISNULL(PaymentStatus, '') <> 'Paid'") },
      R9: { 'Patients discharged': count(out), 'Average stay (days)': null, 'Longest stay (days)': null },
      R10: { 'Bills with balance': count(drug), Billed: sum('TotalAmount', drug), Paid: sum('PaidAmount', drug), Outstanding: sum('TotalAmount - PaidAmount', drug) },
      R12: { 'Tests ordered': count(lab), Completed: count(lab, "Status = 'Completed'"), Pending: count(lab, "Status NOT IN ('Completed', 'Cancelled')"), 'Test value': `SELECT SUM(t.Price) FROM LabResults r JOIN LabTests t ON t.Id = r.LabTestId WHERE r.${h} AND ${when('r.OrderDate')}` },
      R13: { Examinations: count(xray), Completed: count(xray, "Status = 'Completed'"), Pending: count(xray, "Status NOT IN ('Completed', 'Cancelled')"), 'Examination value': `SELECT SUM(t.Price) FROM RadiologyResults r JOIN RadiologyTests t ON t.Id = r.RadiologyTestId WHERE r.${h} AND ${when('r.OrderDate')}` },
      R14: { Operations: count(ot), Completed: count(ot, "Status = 'Completed'"), Emergency: count(ot, 'IsEmergency = 1'), Cancelled: count(ot, "Status = 'Cancelled'"), 'Theatre time (hours)': sum('EstimatedDurationMinutes / 60.0', ot) },
      R15: { Issues: count(blood), 'Units issued': sum('UnitsIssued', blood), Patients: `SELECT COUNT(DISTINCT PatientId) FROM ${blood}` },
      R16: { 'Units issued': sum('UnitsIssued', blood), 'Units in stock': `SELECT SUM(UnitsAvailable) FROM BloodInventories WHERE ${h}` },
      R18: { Consultations: count(live, withPatient), Completed: count(live, `Status = 'Completed' AND ${withPatient}`), Cancelled: count(live, `Status = 'Cancelled' AND ${withPatient}`), 'Total minutes': sum('DurationMinutes', live, withPatient) },
      R19: { Sessions: count(live), Completed: count(live, "Status = 'Completed'"), Cancelled: count(live, "Status = 'Cancelled'"), 'Total minutes': sum('DurationMinutes', live) },
      R20: { Claims: count(claims), Claimed: sum('ClaimedAmount', claims), Approved: sum('ApprovedAmount', claims), Settled: sum('SettledAmount', claims) },
      R23: { 'Total expenses': spent, 'Vendor payments': vendorSum, Salaries: wageSum, Payments: `(SELECT COUNT(*) FROM ${vendor}) + (SELECT COUNT(*) FROM ${wages})` },
      R22: { 'Total billed': `(SELECT ISNULL(SUM(i.TotalPrice), 0) FROM BillItems i JOIN Bills b ON b.Id = i.BillId WHERE b.${h} AND ${when('b.BillDate')}) + (SELECT ISNULL(SUM(TotalAmount), 0) FROM ${drugs})`, 'Billed items': `(SELECT COUNT(*) FROM BillItems i JOIN Bills b ON b.Id = i.BillId WHERE b.${h} AND ${when('b.BillDate')}) + (SELECT COUNT(*) FROM ${drugs})`, 'Income heads': SKIP },
      R24: { 'Total expenses': spent, 'Expense heads': SKIP },
      R25: { Trips: count(trips), 'Distance (km)': sum('DistanceKm', trips), Charges: sum('Charges', trips) },
      R26: { Births: count(births), Boys: count(births, "Gender = 'Male'"), Girls: count(births, "Gender = 'Female'"), 'Average weight (kg)': `SELECT AVG(CAST(WeightKg AS decimal(18, 6))) FROM ${births}` },
      R27: { Deaths: count(deaths), 'Certificates issued': count(deaths, 'CertificateIssued = 1') },
      R29: { Months: `SELECT COUNT(DISTINCT PayrollMonth) FROM ${roll}`, 'Net pay': sum('BasicSalary + Allowances - Deductions', roll), Deductions: sum('Deductions', roll) },
      R30: { Employees: `SELECT COUNT(DISTINCT StaffId) FROM ${present}`, 'Present days': count(present, "Status = 'Present'"), 'Absent days': count(present, "Status = 'Absent'"), 'Attendance rate': `SELECT AVG(CASE Status WHEN 'Present' THEN 100.0 WHEN 'HalfDay' THEN 50.0 ELSE 0 END) FROM ${present}` },
      R31: { 'Sign-ins': count(log, "Action LIKE 'LOGIN[_]SUCCESS%'"), 'Failed sign-ins': count(log, "(Action LIKE 'LOGIN[_]FAILED%' OR Action LIKE 'LOGIN[_]BLOCKED%' OR Action LIKE 'LOGIN[_]REFUSED%' OR Action = 'MFA_LOGIN_FAILED')"), Users: null },
      R33: { Messages: count(mail), Sent: count(mail, "Status IN ('Sent', 'Delivered', 'Success')"), Failed: count(mail, "Status IN ('Failed', 'Error')") },
      R35: { Items: `SELECT COUNT(*) FROM InventoryItems WHERE ${h} AND IsActive = 1`, Movements: count(moves), 'Value received': sum('t.Quantity * t.UnitCost', moves, "t.TransactionType = 'IN'"), 'Value issued': sum('t.Quantity * t.UnitCost', issued) },
      R36: { Issues: count(issued), 'Value issued': sum('t.Quantity * t.UnitCost', issued), Departments: `SELECT COUNT(DISTINCT NULLIF(LTRIM(t.Department), '')) FROM ${issued}` },
      R38: { Patients: `SELECT COUNT(*) FROM (SELECT PatientId FROM ${app} UNION SELECT PatientId FROM ${opd} UNION SELECT PatientId FROM ${ipd}) x`, Appointments: count(app), 'OPD visits': count(opd), Admissions: count(ipd) },
      R40: { Referrals: count(refs), 'Approved amount': sum('ApprovedAmount', refs) },
      R41: { Departments: 'SELECT COUNT(*) FROM Departments WHERE IsActive = 1', Appointments: count(app), 'OPD visits': count(opd), Admissions: count(ipd), 'Consultation fees': sum('ConsultationFee', opd) },
      R42: { Billed: `(SELECT ISNULL(SUM(TotalAmount), 0) FROM ${bills}) + (SELECT ISNULL(SUM(TotalAmount), 0) FROM ${drugs})`, Collected: received, Outstanding: `(SELECT ISNULL(SUM(TotalAmount - PaidAmount), 0) FROM ${bills}) + (SELECT ISNULL(SUM(TotalAmount - PaidAmount), 0) FROM ${drugs})`, Expenses: spent, 'Net (collected – expenses)': `${received} - (${spent})` },
      R44: { Records: count(present), Present: count(present, "Status = 'Present'"), Absent: count(present, "Status = 'Absent'"), 'Hours worked': sum('CASE WHEN CheckOutTime > CheckInTime THEN ROUND(DATEDIFF_BIG(microsecond, CheckInTime, CheckOutTime) / 3600000000.0, 2) ELSE 0 END', present) },
      R50: { 'Discharge reports': count(sums), Completed: count(sums, "Status = 'Completed'"), Drafts: count(sums, "Status <> 'Completed'"), 'Discharges without a report': `SELECT COUNT(*) FROM ${out} AND NOT EXISTS (SELECT 1 FROM DischargeSummaries s WHERE s.IPDAdmissionId = IPDAdmissions.Id)` }
    };
    // Every day of 24 hours that was started counts, at least one; an open stay counts until now.
    const stay = "CASE WHEN ISNULL(DischargeDate, GETDATE()) <= AdmissionDate THEN 1 ELSE CEILING(DATEDIFF(second, AdmissionDate, ISNULL(DischargeDate, GETDATE())) / 86400.0) END";
    cases.R5['Average stay (days)'] = `SELECT AVG(1.0 * ${stay}) FROM ${ipd}`; cases.R9['Average stay (days)'] = `SELECT AVG(1.0 * ${stay}) FROM ${out}`; cases.R9['Longest stay (days)'] = `SELECT MAX(${stay}) FROM ${out}`;
    cases.R31.Users = `SELECT COUNT(DISTINCT UserId) FROM ${log} AND (Action LIKE 'LOGIN%' OR Action LIKE 'LOGOUT%' OR Action IN ('HOSPITAL_SELECTED', 'MFA_LOGIN_FAILED'))`;
    for (const [key, figures] of Object.entries(cases)) { if (only && only !== key) continue; if (num(Object.values(figures)[0]) > 0) filled[key] = true; else filled[key] ||= false; await attempt(`${key} ${from} to ${to}`, () => compare(key, q, figures)); }
  }
  const busy = sql("SELECT TOP 1 CONVERT(char(10), PaymentDate, 126) FROM Payments GROUP BY CONVERT(char(10), PaymentDate, 126) ORDER BY COUNT(*) DESC").trim(), of = c => `${c} >= '${busy}' AND ${c} < DATEADD(day, 1, '${busy}')`;
  const paid = `(SELECT CASE WHEN p.Status = 'Refunded' THEN -ABS(p.Amount) ELSE p.Amount END a FROM Payments p JOIN Bills b ON b.Id = p.BillId WHERE b.${h} AND ${of('p.PaymentDate')} AND p.Status <> 'Failed' UNION ALL SELECT PaidAmount FROM PharmacyBills WHERE ${h} AND ${of('BillDate')} AND PaidAmount <> 0) x WHERE 1 = 1`;
  if (!only || only === 'R1') await attempt('R1 the day with the most payments', () => compare('R1', 'reportDate=' + busy, { Transactions: count(paid), Received: sum('a', paid, 'a > 0'), Refunds: sum('-a', paid, 'a < 0'), Net: sum('a', paid) }));
  const month = sql('SELECT CONVERT(char(7), MAX(PayrollMonth), 126) FROM PayrollRecords').trim(), wages = `PayrollRecords WHERE PayrollMonth = '${month}-01'`;
  if (!only || only === 'R28') await attempt('R28 every figure of a month', () => compare('R28', 'month=' + month, { Employees: count(wages), 'Gross pay': sum('BasicSalary + Allowances', wages), Deductions: sum('Deductions', wages), 'Net pay': sum('BasicSalary + Allowances - Deductions', wages), Paid: count(wages, "Status = 'Paid'") }));
  const old = `Medicines WHERE ${h} AND IsActive = 1 AND ExpiryDate <= '2027-06-30'`;
  if (!only || only === 'R11') await attempt('R11 medicines that expire', () => compare('R11', 'endDate=2027-06-30', { Medicines: count(old), 'Already expired': count(old, 'ExpiryDate < CAST(GETDATE() AS date)'), Expiring: count(old, 'ExpiryDate >= CAST(GETDATE() AS date)'), 'Stock value at risk': sum('StockQuantity * UnitPrice', old) }));
  const beds = `Beds b JOIN Wards w ON w.Id = b.WardId WHERE w.${h} AND b.IsActive = 1`, inUse = d => `EXISTS (SELECT 1 FROM IPDAdmissions a WHERE a.BedId = b.Id AND a.AdmissionDate < DATEADD(day, 1, ${d}) AND (a.DischargeDate IS NULL OR a.DischargeDate >= ${d}))`;
  const day = "CAST('2026-11-30' AS date)", all = `(SELECT COUNT(*) FROM ${beds})`, used = `(SELECT COUNT(*) FROM ${beds} AND ${inUse(day)})`;
  if (!only || only === 'R43') await attempt('R43 beds on a day and in 30 days', () => compare('R43', 'reportDate=2026-11-30', { Beds: all, Occupied: used, Occupancy: `${used} * 100.0 / ${all}`,
    '30-day average': `SELECT COUNT(*) * 100.0 / NULLIF(30 * ${all}, 0) FROM Beds b JOIN Wards w ON w.Id = b.WardId CROSS JOIN (SELECT DATEADD(day, -v.number, ${day}) x FROM master..spt_values v WHERE v.type = 'P' AND v.number < 30) d WHERE w.${h} AND b.IsActive = 1 AND ${inUse('d.x')}` }));
  const store = `InventoryItems WHERE ${h} AND IsActive = 1`, groups = `(SELECT BloodGroup, SUM(UnitsAvailable) a, SUM(UnitsReserved) r, SUM(MinimumLevel) m FROM BloodInventories WHERE ${h} GROUP BY BloodGroup) g WHERE 1 = 1`;
  if (!only || only === 'R17') await attempt('R17 blood in stock', () => compare('R17', '', { 'Units available': sum('a', groups), 'Units reserved': sum('r', groups), 'Groups below minimum': count(groups, 'a - r < m') }));
  const accounts = 'Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE 1 = 1';
  if (!only || only === 'R32') await attempt('R32 accounts of patients', () => compare('R32', '', { 'Portal accounts': count(accounts), Active: count(accounts, 'u.IsActive = 1'), 'Never signed in': count(accounts, 'u.LastLoginDate IS NULL') }));
  if (!only || only === 'R34') await attempt('R34 stock', () => compare('R34', '', { Items: count(store), 'Stock value': sum('CurrentStock * UnitCost', store), 'To reorder': count(store, 'CurrentStock > 0 AND (CurrentStock <= ReorderLevel OR CurrentStock <= MinimumStock)'), 'Out of stock': count(store, 'CurrentStock <= 0') }));
  await browser.close(); console.log('Only compared as empty, no records in both periods: ' + (Object.keys(filled).filter(k => !filled[k]).join(', ') || 'none')); finish('figures-reports');
})();
