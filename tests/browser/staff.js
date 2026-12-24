// The way of a working month: attendance, leave and salary. Who sees whose records, and what is refused.
const { base, open, signIn, attempt, finish, visit, send, message, has, sql } = require('./common');
(async () => {
  const browser = await open(), stamp = String(Date.now()).slice(-6);
  const [nurse, doctor, admin, accountant] = [await signIn(browser, 'nurse'), await signIn(browser, 'doctor'), await signIn(browser, 'admin'), await signIn(browser, 'accountant')];
  const id = role => sql(`SELECT Id FROM AspNetUsers WHERE Email = '${role}.uat@hospital.com'`).trim(), me = id('nurse'), other = id('doctor');
  const one = q => sql(q).trim(), expect = (now, wanted) => { if (String(now) !== String(wanted)) throw new Error(`expected ${wanted}, got ${now}`); };
  const token = async (page, url) => { await visit(page, url); return page.locator('[name=__RequestVerificationToken]').first().inputValue(); };
  const post = async (page, from, to, form) => { const r = await page.request.post(base + to, { form: { __RequestVerificationToken: await token(page, from), ...form } }); if (r.status() >= 500) throw new Error('HTTP ' + r.status()); return r; };
  // A type of its own, so that balances start full. Free days far enough ahead.
  await visit(admin, '/Leave/Types'); await send(admin, 'CreateType', { 'NewLeaveType.Name': 'Synthetic ' + stamp, 'NewLeaveType.DefaultDaysPerYear': 10 });
  const type = one(`SELECT Id FROM LeaveTypes WHERE Name = 'Synthetic ${stamp}'`), year = new Date().getFullYear() + 1;
  const used = new Set(sql(`SELECT CONVERT(char(10), StartDate, 23) FROM LeaveRequests WHERE StaffId = '${me}'`).split(/\s+/));
  let month = 1 + Number(stamp) % 11; for (let i = 0; i < 12 && [...used].some(d => d.startsWith(`${year}-${String(month).padStart(2, '0')}`)); i++) month = month % 12 + 1;
  sql(`DELETE FROM LeaveRequests WHERE Reason LIKE 'Synthetic staff test%' AND StaffId = '${me}'`);
  const day = n => `${year}-${String(month).padStart(2, '0')}-${String(n).padStart(2, '0')}`;
  const ask = (from, to, more = {}) => ({ 'LeaveRequest.StaffId': me, 'LeaveRequest.LeaveTypeId': type, 'LeaveRequest.StartDate': from, 'LeaveRequest.EndDate': to, 'LeaveRequest.Reason': 'Synthetic staff test ' + stamp, ...more });
  const count = () => one(`SELECT COUNT(*) FROM LeaveRequests WHERE LeaveTypeId = ${type}`);
  let request;

  await attempt('a nurse checks in and out for today; twice makes no second record', async () => {
    for (const step of ['CheckIn', 'CheckIn', 'CheckOut']) { await visit(nurse, '/Attendance'); has(await send(nurse, '/Attendance/' + step, {}), 'recorded successfully'); }
    expect(one(`SELECT CONCAT(COUNT(*), '|', COUNT(CheckInTime), '|', COUNT(CheckOutTime)) FROM StaffAttendances WHERE StaffId = '${me}' AND AttendanceDate = CAST(GETDATE() AS date)`), '1|1|1');
  });
  await attempt('nobody checks in for another day', async () => { const n = `SELECT COUNT(*) FROM StaffAttendances WHERE StaffId = '${me}'`, before = one(n); await post(nurse, '/Attendance', '/Attendance/CheckIn', { date: '2025-01-06' }); expect(one(n), before); });
  await attempt('a nurse cannot write the attendance of others', async () => { const n = `SELECT COUNT(*) FROM StaffAttendances WHERE StaffId = '${other}' AND AttendanceDate = '2025-01-07'`; await post(nurse, '/Attendance', '/Attendance/MarkAttendance', { 'ManualAttendance.StaffId': other, 'ManualAttendance.AttendanceDate': '2025-01-07', 'ManualAttendance.Status': 'Absent' }); expect(one(n), 0); });
  await attempt('the administrator corrects a day; the end cannot be before the start', async () => {
    const row = `FROM StaffAttendances WHERE StaffId = '${me}' AND AttendanceDate = '2025-01-08'`; sql('DELETE ' + row);
    const mark = async (from, to) => { await visit(admin, '/Attendance'); return send(admin, 'MarkAttendance', { 'ManualAttendance.StaffId': me, 'ManualAttendance.AttendanceDate': '2025-01-08', 'ManualAttendance.Status': 'HalfDay', 'ManualAttendance.CheckInTime': from, 'ManualAttendance.CheckOutTime': to }); };
    has(await mark('2025-01-08T12:00', '2025-01-08T08:00'), 'cannot be before'); expect(one('SELECT COUNT(*) ' + row), 0);
    has(await mark('2025-01-08T08:00', '2025-01-08T12:00'), 'saved'); expect(one('SELECT Status ' + row), 'HalfDay');
  });
  await attempt('a nurse asks for leave; the same days are refused', async () => {
    const go = async (a, b) => { await visit(nurse, '/Leave/CreateRequest'); return send(nurse, 'main', ask(a, b)); };
    has(await go(day(5), day(8)), 'submitted'); expect(count(), 1); has(await go(day(8), day(9)), 'already a request'); expect(count(), 1);
    request = one(`SELECT Id FROM LeaveRequests WHERE LeaveTypeId = ${type}`);
  });
  await attempt('five clicks at the same moment make one request', async () => { const t = await token(nurse, '/Leave/CreateRequest'); await Promise.all([1, 2, 3, 4, 5].map(() => nurse.request.post(base + '/Leave/CreateRequest', { form: { __RequestVerificationToken: t, ...ask(day(15), day(15)) } }))); expect(count(), 2); });
  await attempt('wrong, empty and too long requests are refused with a message', async () => {
    const bad = { 'end before start': ask(day(20), day(19)), 'more than the balance': ask(day(16), day(28)), 'no reason': ask(day(20), day(20), { 'LeaveRequest.Reason': '' }), 'too long': ask(day(20), day(20), { 'LeaveRequest.Reason': 'x'.repeat(5000) }), 'no such type': ask(day(20), day(20), { 'LeaveRequest.LeaveTypeId': 999999 }), 'no dates': ask('', ''), empty: {} };
    for (const [name, form] of Object.entries(bad)) { const r = await post(nurse, '/Leave/CreateRequest', '/Leave/CreateRequest', form); if (count() !== '2') throw new Error(name + ' was saved'); if (!/alert-danger|validation-summary-errors|field-validation-error/.test(await r.text())) throw new Error(name + ': no message'); }
  });
  await attempt('a request in the name of somebody else counts for the sender only', async () => { await post(nurse, '/Leave/CreateRequest', '/Leave/CreateRequest', ask(day(22), day(22), { 'LeaveRequest.StaffId': other })); expect(one(`SELECT COUNT(*) FROM LeaveRequests WHERE LeaveTypeId = ${type} AND StaffId = '${other}'`), 0); });
  await attempt('a colleague sees neither the request nor the attendance nor the balance', async () => {
    for (const url of ['/Leave', '/Leave?staffId=' + me, '/Attendance?staffId=' + me, '/Leave/Balances?year=' + year + '&staffId=' + me]) { await visit(doctor, url); const text = await doctor.locator('main').innerHTML(); if (text.includes('Synthetic staff test ' + stamp) || text.includes(me)) throw new Error(url); }
    await visit(admin, '/Leave'); has(await admin.locator('main').innerText(), 'Synthetic staff test ' + stamp);
  });
  await attempt('a nurse cannot approve her or his own leave', async () => { await post(nurse, '/Leave', '/Leave/UpdateStatus', { id: request, status: 'Approved' }); expect(one(`SELECT Status FROM LeaveRequests WHERE Id = ${request}`), 'Pending'); });
  await attempt('the administrator approves once and the days leave the balance once', async () => {
    const t = await token(admin, '/Leave'); await Promise.all([1, 2, 3].map(() => admin.request.post(base + '/Leave/UpdateStatus', { form: { __RequestVerificationToken: t, id: request, status: 'Approved', remarks: 'Synthetic' } })));
    expect(one(`SELECT CONCAT((SELECT Status FROM LeaveRequests WHERE Id = ${request}), '|', UsedDays, '|', RemainingDays) FROM LeaveBalances WHERE LeaveTypeId = ${type} AND StaffId = '${me}'`), 'Approved|4|6');
    await visit(nurse, '/Leave/Balances?year=' + year); has((await nurse.locator('main').innerText()).replace(/\s+/g, ' '), 'Synthetic ' + stamp);
  });
  await attempt('the salary is made once a month and paid once', async () => {
    const m = `${2010 + Number(stamp.slice(0, 1))}-${String(1 + Number(stamp) % 12).padStart(2, '0')}`, row = `FROM PayrollRecords WHERE StaffId = '${me}' AND CONVERT(char(7), PayrollMonth, 126) = '${m}'`; sql('DELETE ' + row);
    const make = async () => { await visit(admin, '/Payroll/Generate'); return send(admin, 'main', { StaffId: me, PayrollMonth: m, Allowances: 700, Deductions: 50 }); };
    await make(); await make(); expect(one(`SELECT CONCAT(COUNT(*), '|', SUM(NetSalary - BasicSalary)) ${row}`), '1|650.00');
    const pay = one('SELECT Id ' + row), t = await token(admin, '/Payroll?month=' + m + '-01'); await admin.request.post(base + '/Payroll/MarkPaid', { form: { __RequestVerificationToken: t, id: pay } }); expect(one(`SELECT COUNT(PaymentDate) ${row}`), 1);
    await visit(accountant, '/Payroll?month=' + m + '-01'); has(await accountant.locator('main').innerText(), '650'); sql('DELETE ' + row);
  });
  await attempt('salaries and other sensitive reports are closed for the front desk and open for the accounts office', async () => {
    const desk = await signIn(browser, 'receptionist'), seen = async (page, key) => { await visit(page, '/Report?reportKey=' + key); return page.locator(`main a[href*="reportKey=${key}"]`).count().then(n => n > 0); };
    for (const key of ['R28', 'R31', 'R12']) if (await seen(desk, key)) throw new Error('the front desk sees ' + key);
    const file = await desk.request.get(base + '/Report/Export?reportKey=R28&format=csv'); if (file.ok() && /csv|sheet|pdf/.test(file.headers()['content-type'] || '')) throw new Error('export is open');
    if (!await seen(accountant, 'R28')) throw new Error('the accountant does not see R28');
  });
  await attempt('no errors in the browser', async () => { const p = [nurse, doctor, admin, accountant].flatMap(x => x.problems).filter(x => !/ 40[03]| 429/.test(x)); if (p.length) throw new Error(p.join(' ; ')); });
  await browser.close(); finish('staff');
})();
