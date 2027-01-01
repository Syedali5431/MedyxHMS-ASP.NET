// Ordered laboratory tests and imaging examinations on the bill: once, off again when cancelled, no price, money given back, several orders at the same moment,
// the switch, rights, another hospital, the ledger and the patient portal's view of the bill through the database. Needs a new database (see README.md).
const { base, open, signIn, attempt, finish, visit, send, has, sql } = require('./common');
(async () => {
  const browser = await open(); const [money, admin, doctor, lab, desk] = await Promise.all(['accountant', 'admin', 'doctor', 'lab', 'receptionist'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const patients = one("SELECT STRING_AGG(CAST(Id AS varchar(10)), ',') FROM (SELECT TOP 4 Id FROM Patients WHERE IsActive = 1 AND Id NOT IN (SELECT PatientId FROM PatientRestrictions) ORDER BY Id) x").split(',');
  const tests = one("SELECT STRING_AGG(CONCAT(Id, ':', CAST(Price AS decimal(18, 2))), ',') FROM (SELECT TOP 6 Id, Price FROM LabTests WHERE IsActive = 1 AND Price > 0 ORDER BY Id) x").split(',').map(x => x.split(':').map(Number));
  const images = one("SELECT STRING_AGG(CONCAT(Id, ':', CAST(Price AS decimal(18, 2))), ',') FROM (SELECT TOP 2 Id, Price FROM RadiologyTests WHERE IsActive = 1 AND Price > 0 ORDER BY Id) x").split(',').map(x => x.split(':').map(Number));
  const order = (page, patient, type, test) => visit(page, `/Orders/Create?patientId=${patient}&orderType=${type}`).then(() => send(page, 'main', { [type === 'Laboratory' ? 'LabTestId' : 'RadiologyTestId']: String(test), ClinicalReason: 'Browser charge' }, 'text=Place order'));
  const charge = (patient, test, source = 'Lab') => { const [id, status, bill, number] = one(`SELECT TOP 1 CONCAT(Id, '|', Status, '|', BillId, '|', OrderNumber) FROM TestCharges WHERE PatientId = ${patient} AND TestId = ${test} AND Source = '${source}' ORDER BY Id DESC`).split('|'); return { id, status, bill, number }; };
  const bill = id => one(`SELECT CONCAT(CAST(TotalAmount AS decimal(18, 2)), '|', CAST(PaidAmount AS decimal(18, 2)), '|', CAST(PendingAmount AS decimal(18, 2)), '|', Status, '|', (SELECT COUNT(*) FROM BillItems WHERE BillId = b.Id)) FROM Bills b WHERE Id = ${id}`);
  const f = n => n.toFixed(2);
  const cancel = async (patient, test, type) => { const id = one(`SELECT MAX(Id) FROM ClinicalOrders WHERE PatientId = ${patient} AND ${type === 'Laboratory' ? 'LabTestId' : 'RadiologyTestId'} = ${test}`); await visit(doctor, '/Orders/Details/' + id); return send(doctor, 'Cancel', { reason: 'Browser cancelled' }); };
  const row = (page, number, button) => page.locator(`#charge-open [data-order="${number}"]`);
  try {
    const [p, q, r, s] = patients, [[a, pa], [b, pb], [c, pc]] = tests, [[x, px]] = images;
    await attempt('two ordered tests are on one bill of the day, imaging on its own', async () => {
      has(await order(doctor, p, 'Laboratory', a), 'was placed'); has(await order(doctor, p, 'Laboratory', b), 'was placed'); has(await order(doctor, p, 'Imaging', x), 'was placed');
      const one1 = charge(p, a), two = charge(p, b), pic = charge(p, x, 'Radiology'); expect('same bill', two.bill, one1.bill); expect('bill', bill(one1.bill), `${f(pa + pb)}|0.00|${f(pa + pb)}|Unpaid|2`); expect('imaging', bill(pic.bill), `${f(px)}|0.00|${f(px)}|Unpaid|1`); });
    await attempt('the bill shows the tests and can be found in the list', async () => { await visit(money, '/Billing/Details/' + charge(p, a).bill); const t = await money.locator('main').innerText(); has(t, one(`SELECT TestName FROM LabTests WHERE Id = ${a}`)); await visit(money, '/Billing'); has(await money.locator('main').innerText(), one(`SELECT BillNumber FROM Bills WHERE Id = ${charge(p, a).bill}`)); });
    await attempt('the laboratory order page charges too', async () => {
      const n = +one('SELECT COUNT(*) FROM TestCharges'); await visit(lab, '/Lab/OrderTest'); await lab.evaluate(v => { const e = document.querySelector('[name=PatientId]'); if (![...e.options || []].some(o => o.value === v) && e.options) e.add(new Option('x', v)); e.value = v; }, q);
      await lab.selectOption('[name=LabTestId]', String(a)); await Promise.all([lab.waitForNavigation(), lab.locator('main form button[type=submit]').last().click()]); expect('charges', one('SELECT COUNT(*) FROM TestCharges'), n + 1); expect('bill', bill(charge(q, a).bill), `${f(pa)}|0.00|${f(pa)}|Unpaid|1`); });
    await attempt('a cancelled test comes off the bill', async () => { await cancel(p, b, 'Laboratory'); expect('status', charge(p, b).status, 'Removed'); expect('bill', bill(charge(p, a).bill), `${f(pa)}|0.00|${f(pa)}|Unpaid|1`); });
    await attempt('the last test cancelled: the bill is cancelled and cannot be paid', async () => { await cancel(p, x, 'Imaging'); const id = charge(p, x, 'Radiology').bill; expect('bill', bill(id), '0.00|0.00|0.00|Cancelled|0'); await visit(money, '/Billing/Details/' + id); expect('pay button', await money.locator('a:has-text("Pay Bill")').count(), 0); });
    await attempt('a paid bill takes no further test', async () => {
      const id = charge(p, a).bill; await visit(money, '/Billing/Pay/' + id); await send(money, 'main', { Amount: String(pa), PaymentMethod: { label: 'Cash' } }); expect('paid', bill(id), `${f(pa)}|${f(pa)}|0.00|Paid|1`);
      has(await order(doctor, p, 'Laboratory', c), 'was placed'); if (charge(p, c).bill === id) throw new Error('on the paid bill'); expect('new bill', bill(charge(p, c).bill), `${f(pc)}|0.00|${f(pc)}|Unpaid|1`); expect('old bill', bill(id), `${f(pa)}|${f(pa)}|0.00|Paid|1`); });
    await attempt('a paid test that is cancelled waits for the office; the money given back is booked once', async () => {
      const id = charge(p, a).bill; await cancel(p, a, 'Laboratory'); const ch = charge(p, a); expect('status', ch.status, 'Refund due'); expect('bill untouched', bill(id), `${f(pa)}|${f(pa)}|0.00|Paid|1`);
      await Promise.all([visit(money, '/Billing/TestCharges'), visit(admin, '/Billing/TestCharges')]);
      const give = async page => { const l = row(page, ch.number); await l.locator('[name=reason]').fill('Browser refund'); await Promise.all([page.waitForNavigation(), l.locator('button').click()]); return page.locator('body').innerText(); };
      const texts = await Promise.all([give(money), give(admin)]); expect('done by one', texts.filter(t => /money given back is recorded/.test(t)).length, 1);
      expect('bill', bill(id), '0.00|0.00|0.00|Cancelled|0'); expect('payments', one(`SELECT CONCAT(COUNT(*), '|', CAST(SUM(Amount) AS decimal(18, 2))) FROM Payments WHERE BillId = ${id}`), '2|0.00'); });
    await attempt('a test without a price is listed, the office enters the price', async () => {
      const t = tests[3][0], t2 = tests[4][0]; sql(`UPDATE LabTests SET Price = 0 WHERE Id IN (${t}, ${t2})`);
      has(await order(doctor, q, 'Laboratory', t), 'was placed'); has(await order(doctor, q, 'Laboratory', t2), 'was placed'); expect('status', charge(q, t).status, 'No price'); expect('no bill', charge(q, t).bill, '');
      if (!+one(`SELECT COUNT(*) FROM SystemNotifications WHERE RelatedEntityType = 'TestCharge' AND RelatedEntityId = '${charge(q, t).id}'`)) throw new Error('the office was not told');
      await visit(money, '/Billing/TestCharges'); let l = row(money, charge(q, t).number); await l.locator('[name=amount]').fill('77.50'); await Promise.all([money.waitForNavigation(), l.locator('button:has-text("Put on the bill")').click()]); expect('status', charge(q, t).status, 'Charged'); expect('bill', bill(charge(q, t).bill), `${f(pa + 77.5)}|0.00|${f(pa + 77.5)}|Unpaid|2`);
      l = row(money, charge(q, t2).number); await l.locator('[name=reason]').fill('Browser free'); await Promise.all([money.waitForNavigation(), l.locator('button:has-text("Do not charge")').click()]); expect('status', charge(q, t2).status, 'Not charged'); });
    await attempt('eight orders at the same moment: every test once, sums right, no double number', async () => {
      const from = +one('SELECT MAX(Id) FROM TestCharges'), pages = await Promise.all([0, 1, 2, 3, 4, 5, 6, 7].map(async () => { const t = await doctor.context().newPage(); t.problems = []; return t; }));
      const jobs = [[r, a], [r, b], [r, c], [r, tests[5][0]], [s, a], [s, b], [s, c], [s, tests[5][0]]];
      await Promise.all(jobs.map(([who], i) => visit(pages[i], `/Orders/Create?patientId=${who}&orderType=Laboratory`)));
      const texts = await Promise.all(jobs.map(([, t], i) => send(pages[i], 'main', { LabTestId: String(t), ClinicalReason: 'Browser together' }, 'text=Place order'))); expect('placed', texts.filter(t => t.includes('was placed')).length, 8); await Promise.all(pages.map(t => t.close()));
      expect('charges', one(`SELECT COUNT(*) FROM TestCharges WHERE Id > ${from} AND Status = 'Charged'`), 8); expect('bills', one(`SELECT COUNT(DISTINCT BillId) FROM TestCharges WHERE Id > ${from}`), 2); });
    await attempt('every charged test has one line, every sum fits its lines, no number twice', async () => {
      expect('lines', one("SELECT COUNT(*) FROM TestCharges c WHERE Status = 'Charged' AND NOT EXISTS (SELECT 1 FROM BillItems i WHERE i.Id = c.BillItemId AND i.BillId = c.BillId AND i.TotalPrice = c.Amount)"), 0);
      expect('sums', one("SELECT COUNT(*) FROM Bills b WHERE BillNumber LIKE 'TST%' AND (TotalAmount <> (SELECT ISNULL(SUM(TotalPrice), 0) FROM BillItems WHERE BillId = b.Id) OR PendingAmount <> TotalAmount - PaidAmount)"), 0);
      expect('numbers', one('SELECT COUNT(*) FROM (SELECT BillNumber FROM Bills GROUP BY BillNumber HAVING COUNT(*) > 1) x'), 0); });
    await attempt('the office takes a charge off with a reason', async () => { const ch = charge(r, a); await visit(money, '/Billing/TestCharges'); const l = money.locator(`#charges tr[data-order="${ch.number}"]`); await l.locator('summary').click(); await l.locator('[name=reason]').fill('Browser on another bill'); await Promise.all([money.waitForNavigation(), l.locator('button').click()]); expect('status', charge(r, a).status, 'Not charged'); });
    await attempt('doctor, laboratory and reception cannot open the page or decide', async () => {
      const id = charge(s, a).id;
      for (const page of [doctor, lab, desk]) { await visit(page, '/Billing/TestCharges'); if (await page.locator('#charges').count()) throw new Error('open'); expect('link', await page.locator('a[href="/Billing/TestCharges"]').count(), 0); }
      await visit(desk, '/Billing/Create'); const token = await desk.locator('[name=__RequestVerificationToken]').first().inputValue(); await desk.context().request.post(base + '/Billing/WaiveTest', { form: { id, reason: 'forged', __RequestVerificationToken: token } }); expect('status', charge(s, a).status, 'Charged');
      await visit(money, '/Billing/TestCharges'); expect('switch for the accountant', await money.locator('form[action*=SwitchTestCharges]').count(), 0); });
    await attempt('a charge of another hospital is not shown and cannot be changed', async () => {
      const ch = charge(s, b); sql(`UPDATE TestCharges SET HospitalId = 2 WHERE Id = ${ch.id}`); await visit(money, '/Billing/TestCharges'); expect('row', await money.locator(`[data-order="${ch.number}"]`).count(), 0);
      const token = await money.locator('[name=__RequestVerificationToken]').first().inputValue(); await money.context().request.post(base + '/Billing/WaiveTest', { form: { id: ch.id, reason: 'forged', __RequestVerificationToken: token } }); expect('status', charge(s, b).status, 'Charged'); sql(`UPDATE TestCharges SET HospitalId = 1 WHERE Id = ${ch.id}`); });
    await attempt('the ledger takes the bills and agrees', async () => {
      if (one('SELECT COUNT(*) FROM LedgerBooks') !== '0') throw new Error('needs a new database'); await visit(money, '/Ledger'); await send(money, 'Ledger/Open', { startsOn: one('SELECT CONVERT(char(10), DATEADD(day, -60, GETDATE()), 23)') }); for (let i = 0; i < 40 && (await send(money, 'Collect', {})).includes('are left'); i++); has(await money.locator('main').innerText(), 'Books and bills agree');
      await cancel(s, c, 'Laboratory'); await visit(money, '/Ledger'); has(await send(money, 'Collect', {}), '1 document posted'); has(await money.locator('main').innerText(), 'Books and bills agree'); });
    await attempt('switched off nothing is charged, and that order stays uncharged', async () => {
      await visit(admin, '/Billing/TestCharges'); await send(admin, 'SwitchTestCharges', {}); has(await admin.locator('#charge-state').innerText(), 'Switched off'); const n = one('SELECT COUNT(*) FROM TestCharges'); has(await order(doctor, s, 'Imaging', x), 'was placed'); await cancel(s, x, 'Imaging'); expect('charges', one('SELECT COUNT(*) FROM TestCharges'), n); await visit(admin, '/Billing/TestCharges'); await send(admin, 'SwitchTestCharges', {}); has(await admin.locator('#charge-state').innerText(), 'goes on the patient'); });
    await attempt('the page fits a phone', async () => { await money.setViewportSize({ width: 390, height: 800 }); await visit(money, '/Billing/TestCharges'); const wide = await money.evaluate(() => document.documentElement.scrollWidth - innerWidth); if (wide > 1) throw new Error(wide + ' px too wide'); await money.setViewportSize({ width: 1440, height: 900 }); });
    await attempt('no page errors', async () => { const e = [money, admin, doctor, lab, desk].flatMap(x => x.problems).filter(x => !/40[034]/.test(x)); if (e.length) throw new Error(e.join(' | ')); });
  } finally { await browser.close(); finish('test-charges'); }
})().catch(e => { console.error(e); process.exit(1); });
