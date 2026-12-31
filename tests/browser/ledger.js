// The ledger: opening the books, posting bills and payments once, a real payment through the billing page, postings by hand, reversal, closed days,
// a second hospital, the Excel file and who may open it. The books of the test hospitals are removed at the end and earlier ones put aside before.
const { base, open, signIn, attempt, finish, visit, send, has, sql } = require('./common');
(async () => {
  const browser = await open(); const [money, admin, doctor, desk, group] = await Promise.all(['accountant', 'admin', 'doctor', 'receptionist', 'superadmin'].map(r => signIn(browser, r)));
  const one = q => sql(q).trim(), expect = (what, is, wanted) => { if (String(is) !== String(wanted)) throw new Error(`${what}: ${is} instead of ${wanted}`); };
  const body = p => p.locator('main').innerText(), day = n => one(`SELECT CONVERT(char(10), DATEADD(day, ${n}, GETDATE()), 23)`), number = t => Number(t.replace(/,/g, ''));
  const books = 'LedgerBooks', bills = +one('SELECT MAX(Id) FROM Bills'), pays = +one('SELECT ISNULL(MAX(Id), 0) FROM Payments');
  if (one(`SELECT COUNT(*) FROM ${books}`) !== '0') { console.log('The books of this copy are removed: it is a test copy.'); sql('DELETE LedgerLines; DELETE LedgerEntries; DELETE LedgerAccounts; DELETE LedgerBooks'); }
  const balance = async code => { await visit(money, '/Ledger'); const cells = await money.locator('main tr', { has: money.locator(`a:text-is("${code}")`) }).locator('td').allInnerTexts(); return number(cells[6] || '0') - number(cells[7] || '0'); };
  // The administrator of the group chooses the hospital like the switch at the top of the page does.
  const user = one("SELECT Id FROM AspNetUsers WHERE Email = 'superadmin.uat@hospital.com'"), choose = async id => group.context().addCookies([{ name: 'MedyxHMS.Hospital', value: encodeURIComponent(user + '|' + id), url: base }]);
  try {
    await attempt('who may open the ledger', async () => { for (const p of [doctor, desk]) { await visit(p, '/Ledger'); if (new URL(p.url()).pathname === '/Ledger') throw new Error('open'); expect('link', await p.locator('nav a[href="/Ledger"], aside a[href="/Ledger"]').count(), 0); } });
    await attempt('no page works before the books are open', async () => { for (const u of ['/Ledger/Entries', '/Ledger/Create', '/Ledger/Accounts', '/Ledger/Export']) { await visit(money, u); expect('address', new URL(money.url()).pathname, '/Ledger'); } });
    await attempt('opening the books and posting everything', async () => {
      has(await send(money, 'Ledger/Open', { startsOn: day(-60) }), 'books are open'); for (let i = 0; i < 40 && (await send(money, 'Collect', {})).includes('are left'); i++); has(await body(money), 'Books and bills agree');
      expect('unbalanced postings', one('SELECT COUNT(*) FROM (SELECT LedgerEntryId FROM LedgerLines GROUP BY LedgerEntryId HAVING SUM(Debit) <> SUM(Credit)) x'), 0);
      // Counted a second way, straight from the bills.
      const owed = one("SELECT CAST((SELECT ISNULL(SUM(TotalAmount), 0) FROM Bills WHERE HospitalId = 1 AND Status <> 'Cancelled' AND CAST(BillDate AS date) <= CAST(GETDATE() AS date)) - (SELECT ISNULL(SUM(p.Amount), 0) FROM Payments p JOIN Bills b ON b.Id = p.BillId WHERE b.HospitalId = 1 AND p.Status = 'Completed' AND CAST(p.PaymentDate AS date) <= CAST(GETDATE() AS date)) + (SELECT ISNULL(SUM(TotalAmount - PaidAmount), 0) FROM PharmacyBills WHERE HospitalId = 1 AND Status <> 'Cancelled' AND CAST(BillDate AS date) <= CAST(GETDATE() AS date)) AS decimal(18,2))");
      expect('owed by patients', (await balance('1100')).toFixed(2), Number(owed).toFixed(2)); has(await send(money, 'Collect', {}), 'already posted'); });
    await attempt('a bill and its payment reach the books with the next posting', async () => {
      const patient = one('SELECT TOP 1 Id FROM Patients WHERE IsActive = 1 ORDER BY Id'), before = { cash: await balance('1000'), owed: await balance('1100') };
      sql(`INSERT Bills (HospitalId, BillNumber, PatientId, BillDate, DueDate, TotalAmount, PaidAmount, PendingAmount, Status, BillType, Notes, CreatedDate, CreatedBy) VALUES (1, 'B-LEDGER-1', ${patient}, GETDATE(), GETDATE(), 90, 0, 90, 'Unpaid', 'OPD', '', GETDATE(), 'test')`);
      const bill = one('SELECT MAX(Id) FROM Bills'); sql(`INSERT BillItems (BillId, ItemName, ItemType, Quantity, UnitPrice, TotalPrice, Amount, Description, CreatedDate) VALUES (${bill}, 'Browser visit', 'Service', 1, 90, 90, 90, '', GETDATE())`);
      await visit(money, '/Billing/Pay/' + bill); await send(money, 'main', { Amount: 50, PaymentMethod: { label: 'Cash' } });
      expect('paid', one(`SELECT CAST(PaidAmount AS int) FROM Bills WHERE Id = ${bill}`), 50); await visit(money, '/Ledger'); has(await body(money), 'Post bills and payments (2)'); has(await send(money, 'Collect', {}), '2 documents posted');
      expect('cash', (await balance('1000') - before.cash).toFixed(2), '50.00'); expect('owed', (await balance('1100') - before.owed).toFixed(2), '40.00');
      sql(`UPDATE Bills SET Status = 'Cancelled' WHERE Id = ${bill}`); has(await send(money, 'Collect', {}), '1 document posted'); expect('owed after cancelling', (await balance('1100') - before.owed).toFixed(2), '-50.00'); });
    const account = code => one(`SELECT Id FROM LedgerAccounts WHERE HospitalId = 1 AND Code = '${code}'`);
    await attempt('an unbalanced posting is refused and stays on the page', async () => {
      await visit(money, '/Ledger/Create'); has(await send(money, 'Ledger/Create', { text: 'Browser rent', 'lines[0].AccountId': account('5900'), 'lines[0].Debit': '100', 'lines[1].AccountId': account('1010'), 'lines[1].Credit': '99' }), 'are not the same');
      expect('text', await money.inputValue('#c-text'), 'Browser rent'); expect('amount', Number(await money.inputValue('[name="lines[0].Debit"]')), 100); has(await send(money, 'Ledger/Create', { 'lines[1].Credit': '100' }), 'Posted as J-'); expect('rent', await balance('5900'), 100); });
    await attempt('a posting is reversed, once', async () => {
      const id = one("SELECT Id FROM LedgerEntries WHERE Text = 'Browser rent'"); await visit(money, '/Ledger/Entry/' + id); has(await send(money, 'Reverse', { reason: 'Browser wrong month' }), 'Reversed with'); expect('rent', await balance('5900'), 0); await visit(money, '/Ledger/Entry/' + id); expect('button', await money.locator('form[action*=Reverse]').count(), 0); });
    await attempt('two people posting at the same moment post once', async () => {
      sql(`UPDATE Bills SET Status = 'Unpaid' WHERE BillNumber = 'B-LEDGER-1'`); await Promise.all([visit(money, '/Ledger'), visit(admin, '/Ledger')]); const texts = await Promise.all([send(money, 'Collect', {}), send(admin, 'Collect', {})]); expect('posted by one', texts.filter(t => t.includes('1 document posted')).length, 1); expect('same number twice', one('SELECT COUNT(*) FROM (SELECT Number FROM LedgerEntries WHERE HospitalId = 1 GROUP BY Number HAVING COUNT(*) > 1) x'), 0); });
    await attempt('closed days', async () => {
      await visit(money, '/Ledger'); has(await send(money, 'Ledger/Close', { until: day(-1) }), 'are closed'); await visit(money, '/Ledger/Create'); has(await send(money, 'Ledger/Create', { on: day(-1), text: 'Browser late', 'lines[0].AccountId': account('5900'), 'lines[0].Debit': '1', 'lines[1].AccountId': account('1010'), 'lines[1].Credit': '1' }), 'closed until');
      await visit(money, '/Ledger'); expect('the accountant cannot open days', await money.locator('form[action*=Reopen]').count(), 0); await visit(admin, '/Ledger'); has(await send(admin, 'Reopen', { reason: 'Browser auditor' }), 'open again'); });
    await attempt('statement, list and account pages', async () => { await visit(money, '/Ledger/Account/' + account('1000') + '?from=' + day(-60)); has(await body(money), 'Before'); await visit(money, '/Ledger/Entries?source=Payment'); has(await body(money), 'Payment for bill'); await visit(money, '/Ledger/Accounts'); has(await send(money, 'SaveAccount', { code: '5200', name: 'Browser rent' }, undefined), ''); });
    await attempt('the Excel file', async () => { const r = await money.context().request.get(base + '/Ledger/Export?from=' + day(-60)); expect('status', r.status(), 200); const b = await r.body(); expect('kind', b.slice(0, 2).toString(), 'PK'); if (b.length < 5000) throw new Error('too small'); });
    await attempt('another hospital has its own books; all hospitals together have none', async () => {
      const id = one("SELECT Id FROM LedgerEntries WHERE Text = 'Browser rent'"); await choose(2); await visit(group, '/Ledger'); has(await body(group), 'have not been opened yet'); has(await send(group, 'Ledger/Open', { startsOn: day(-1) }), 'are open'); const r = await visit(group, '/Ledger/Entry/' + id); expect('posting of the other hospital', r.status(), 404);
      await choose('all'); await visit(group, '/Ledger'); has(await body(group), 'Choose one hospital'); });
    await attempt('no page errors', async () => { const p = [money, admin, group].flatMap(x => x.problems).filter(x => !/40[034]/.test(x)); if (p.length) throw new Error(p.join(' | ')); });
  } finally {
    sql(`DELETE LedgerLines; DELETE LedgerEntries; DELETE LedgerAccounts; DELETE LedgerBooks; DELETE Payments WHERE Id > ${pays}; DELETE BillItems WHERE BillId > ${bills}; DELETE Bills WHERE Id > ${bills}`);
    await browser.close(); finish('ledger');
  }
})();
