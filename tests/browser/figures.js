// The totals of the money reports are worked out a second time, directly from the database, and compared with the page.
const { open, signIn, attempt, finish, visit, sql } = require('./common');
(async () => {
  const browser = await open(), admin = await signIn(browser, 'admin'), h = 'HospitalId = 1';
  const num = q => Number(sql(`SELECT CAST(ISNULL((${q}), 0) AS decimal(18, 2))`));
  const read = async (key, q) => { await visit(admin, `/Report?reportKey=${key}&${q}`); return Object.fromEntries(await admin.$$eval('.rpt-kpi', e => e.map(k => [k.querySelector('.rpt-kpi-label').textContent.trim(), Number(k.querySelector('.rpt-kpi-value').textContent.replace(/[^0-9.-]/g, ''))]))); };
  for (const [from, to] of [['2026-01-01', '2026-12-31'], ['2026-11-01', '2026-11-30'], ['2026-12-05', '2026-12-05']]) {
    const q = `startDate=${from}&endDate=${to}`, when = c => `${c} >= '${from}' AND ${c} < DATEADD(day, 1, '${to}')`;
    const pay = `Payments p JOIN Bills b ON b.Id = p.BillId WHERE b.${h} AND ${when('p.PaymentDate')} AND p.Status <> 'Failed'`, drug = `PharmacyBills WHERE ${h} AND ${when('BillDate')}`, bills = `Bills WHERE ${h} AND ${when('BillDate')}`;
    const plus = `(SELECT ISNULL(SUM(p.Amount), 0) FROM ${pay} AND p.Amount > 0 AND p.Status <> 'Refunded') + (SELECT ISNULL(SUM(PaidAmount), 0) FROM ${drug} AND PaidAmount > 0)`, minus = `(SELECT ISNULL(SUM(ABS(p.Amount)), 0) FROM ${pay} AND (p.Amount < 0 OR p.Status = 'Refunded'))`;
    const cases = {
      R2: { Transactions: `(SELECT COUNT(*) FROM ${pay}) + (SELECT COUNT(*) FROM ${drug} AND PaidAmount <> 0)`, Received: plus, Refunds: minus, Net: `${plus} - ${minus}` },
      R6: { 'Bills with balance': `SELECT COUNT(*) FROM ${bills} AND BillType = 'OPD' AND TotalAmount > PaidAmount`, Outstanding: `SELECT SUM(TotalAmount - PaidAmount) FROM ${bills} AND BillType = 'OPD' AND TotalAmount > PaidAmount` },
      R7: { Billed: `SELECT SUM(TotalAmount) FROM ${bills} AND BillType = 'IPD' AND TotalAmount > PaidAmount`, Paid: `SELECT SUM(PaidAmount) FROM ${bills} AND BillType = 'IPD' AND TotalAmount > PaidAmount` },
      R21: { 'Total income': plus },
      R39: { Bills: `SELECT COUNT(*) FROM ${bills}`, Billed: `SELECT SUM(TotalAmount) FROM ${bills}`, Collected: `SELECT SUM(PaidAmount) FROM ${bills}`, Balance: `SELECT SUM(TotalAmount - PaidAmount) FROM ${bills}` }
    };
    for (const [key, figures] of Object.entries(cases)) await attempt(`${key} ${from} to ${to}`, async () => {
      const page = await read(key, q), wrong = [];
      for (const [label, query] of Object.entries(figures)) { const own = num(query); if (page[label] === undefined || Math.abs(page[label] - own) > 0.005) wrong.push(`${label}: page ${page[label]}, database ${own}`); }
      if (wrong.length) throw new Error(wrong.join('; '));
    });
  }
  await attempt('R28 salaries of a month', async () => {
    const month = sql('SELECT CONVERT(char(7), MAX(PayrollMonth), 126) FROM PayrollRecords').trim(), page = await read('R28', 'month=' + month), own = num(`SELECT SUM(BasicSalary + Allowances - Deductions) FROM PayrollRecords r JOIN Staff s ON s.Id = r.StaffId WHERE PayrollMonth = '${month}-01'`);
    if (!Object.values(page).some(v => Math.abs(v - own) < 0.005)) throw new Error(`database ${own}, page ${JSON.stringify(page)}`);
  });
  await attempt('every salary adds up', async () => { const n = sql('SELECT COUNT(*) FROM PayrollRecords WHERE NetSalary <> BasicSalary + Allowances - Deductions OR NetSalary < 0').trim(); if (n !== '0') throw new Error(n); });
  await attempt('every payment is part of its bill', async () => { const n = sql("SELECT COUNT(*) FROM Bills b WHERE EXISTS (SELECT 1 FROM Payments p WHERE p.BillId = b.Id) AND PaidAmount <> (SELECT SUM(CASE WHEN p.Status = 'Refunded' THEN -ABS(p.Amount) ELSE p.Amount END) FROM Payments p WHERE p.BillId = b.Id AND p.Status <> 'Failed')").trim(); if (n !== '0') throw new Error(n + ' bills'); });
  await browser.close(); finish('figures');
})();
