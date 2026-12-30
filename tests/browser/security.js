// Security: other hospitals' records, other patients' records, closed pages, files, forms without a token, redirects,
// headers, cookies and locking after wrong passwords. Reads and prepares rows in the test copy with sqlcmd (MEDYX_DB).
const fs = require('fs'), path = require('path');
const { base, open, signIn, attempt, check, finish, visit, sql, root } = require('./common');
const one = query => sql(query).split('\n')[0].trim();
const shut = page => /AccessDenied|FeatureLocked|Account\/Login/.test(page.url());

(async () => {
  const browser = await open();
  const doctor = await signIn(browser, 'doctor'), patient = await signIn(browser, 'patient'), admin = await signIn(browser, 'admin');
  const accountant = await signIn(browser, 'accountant');

  // ── Hospitals are kept apart ──
  const home = one("SELECT TOP 1 a.HospitalId FROM UserHospitalAccesses a JOIN AspNetUsers u ON u.Id=a.UserId WHERE u.Email='doctor.uat@hospital.com'") || '1';
  const foreign = (table, where = '1=1') => one(`SELECT TOP 1 Id FROM ${table} WHERE HospitalId<>${home} AND ${where} ORDER BY Id DESC`);
  for (const [who, page, url, table] of [['doctor', doctor, '/IPD/Details/', 'IPDAdmissions'], ['doctor', doctor, '/OPD/Details/', 'OPDVisits'], ['doctor', doctor, '/Lab/ResultDetails/', 'LabResults'], ['doctor', doctor, '/Radiology/ResultDetails/', 'RadiologyResults'],
    ['doctor', doctor, '/Appointment/Details/', 'Appointments'], ['accountant', accountant, '/Billing/Details/', 'Bills'], ['accountant', accountant, '/PurchaseBills/Details/', 'PurchaseBills']]) {
    const same = one(`SELECT TOP 1 Id FROM ${table} WHERE HospitalId=${home}${table === 'PurchaseBills' ? '' : ' AND PatientId NOT IN (SELECT PatientId FROM PatientRestrictions)'} ORDER BY Id DESC`); // a confidential chart asks for a reason first
    if (same) await attempt(`${who} opens ${url}{id} of the own hospital`, async () => { const r = await visit(page, url + same); if (r.status() !== 200 || shut(page) || !page.url().toLowerCase().includes((url + same).toLowerCase())) throw new Error(r.status() + ' ' + page.url()); });
    const id = foreign(table); if (!id) { console.log('SKIP  no row of another hospital in ' + table); continue; }
    await attempt(`${who} cannot open ${url}{id} of another hospital`, async () => {
      const r = await visit(page, url + id); if (r.status() === 200 && !shut(page) && page.url().toLowerCase().includes((url + id).toLowerCase())) throw new Error('opened ' + page.url());
    });
  }

  // ── A patient sees only their own record ──
  const own = one("SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id=p.UserId WHERE u.Email='patient.uat@hospital.com'");
  // An appointment that is over cannot be moved, so one ahead is needed.
  one(`UPDATE Appointments SET AppointmentDate = DATEADD(day, 7, CAST(GETDATE() AS date)) WHERE Id = (SELECT TOP 1 Id FROM Appointments WHERE PatientId = ${own} AND Status = 'Pending' ORDER BY Id DESC)`);
  // Two documents and an appointment or bill each: the own one opens, somebody else's does not.
  for (const [url, table, where] of [['/PatientPortal/Appointments/Details?id=', 'Appointments'], ['/PatientPortal/Appointments/Reschedule?id=', 'Appointments', "Status NOT IN ('Cancelled','Completed') AND AppointmentDate > GETDATE()"], ['/PatientPortal/Bills/Details?id=', 'Bills'], ['/PatientPortal/Bills/Download?id=', 'Bills'], ['/PatientPortal/Documents/Download/', 'PatientDocuments']]) {
    const pick = other => one(`SELECT TOP 1 Id FROM ${table} WHERE PatientId${other ? '<>' : '='}${own} AND ${other ? '1=1' : where || '1=1'} ORDER BY Id DESC`);
    const get = async id => { const r = await patient.request.get(base + url + id, { maxRedirects: 0 }); return r.status(); };
    const mine = pick(false), theirs = pick(true);
    if (mine && table !== 'PatientDocuments') await attempt(`patient opens the own ${url}{id}`, async () => { const s = await get(mine); if (s !== 200) throw new Error(mine + ': ' + s); });
    else console.log('NOTE  no own row to compare for ' + url);
    if (theirs) await attempt(`patient cannot open ${url}{id} of somebody else`, async () => { const s = await get(theirs); if (s === 200) throw new Error('opened ' + theirs); });
  }
  for (const url of ['/Patient', '/ClinicalChart', '/Billing', '/Staff', '/Orders', '/Results', '/Emergency', '/Nursing', '/Quality', '/Report', '/Chatbotadmin/Settings'])
    await attempt(`patient: ${url} is closed`, async () => { await visit(patient, url); if (!shut(patient) && !patient.url().includes('/PatientPortal')) throw new Error(patient.url()); });

  // ── Roles ──
  for (const [name, page, urls] of [['doctor', doctor, ['/Payroll', '/Staff/Create', '/SecuritySettings', '/UserManagement', '/ChatbotAdmin/Settings', '/Audit', '/Claims/Create']], ['accountant', accountant, ['/ClinicalChart', '/Emar', '/Orders', '/Results', '/Nursing', '/Staff/Create', '/SecuritySettings']]])
    for (const url of urls) await attempt(`${name}: ${url} is closed`, async () => { const r = await visit(page, url); if (!shut(page) && r.status() === 200) throw new Error(page.url()); });
  await attempt('without signing in every staff page asks for it', async () => {
    const page = await (await browser.newContext()).newPage(), wrong = [];
    for (const url of ['/Dashboard', '/Patient', '/ClinicalChart', '/Orders', '/Emar', '/Billing', '/Quality', '/Specialty', '/Procurement', '/api/beds', '/Chatbot/Sessions']) { const r = await visit(page, url); if (r.status() === 200 && !/Login/.test(page.url())) wrong.push(url); }
    await page.context().close(); if (wrong.length) throw new Error(wrong.join(', '));
  });

  // ── Files ──
  const folder = path.join(root, 'wwwroot/uploads/radiology-images'), file = `synthetic-${Date.now()}.png`, web = '/uploads/radiology-images/' + file;
  const row = one(`SELECT TOP 1 Id FROM RadiologyResults WHERE PatientId<>${own} AND HospitalId=${home} AND PatientId NOT IN (SELECT PatientId FROM PatientRestrictions WHERE IsActive = 1) ORDER BY Id DESC`), before = one(`SELECT ISNULL(ImagePath,'') FROM RadiologyResults WHERE Id=${row}`);
  fs.mkdirSync(folder, { recursive: true }); fs.writeFileSync(path.join(folder, file), Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==', 'base64'));
  try {
    sql(`UPDATE RadiologyResults SET ImagePath='${web.slice(1)}' WHERE Id=${row}`);
    const status = async context => (await context.request.get(base + web)).status();
    await attempt('radiology image: the treating side opens it', async () => { const s = await status(doctor.context()); if (s !== 200) throw new Error(String(s)); });
    await attempt('radiology image: closed without signing in', async () => { const c = await browser.newContext(), s = await status(c); await c.close(); if (s !== 404) throw new Error(String(s)); });
    await attempt('radiology image: closed to another patient', async () => { const s = await status(patient.context()); if (s !== 404) throw new Error(String(s)); });
    await attempt('radiology image: closed to finance', async () => { const s = await status(accountant.context()); if (s !== 404) throw new Error(String(s)); });
  } finally { sql(`UPDATE RadiologyResults SET ImagePath='${before}' WHERE Id=${row}`); fs.rmSync(path.join(folder, file)); }
  await attempt('download files are not served directly', async () => { const s = (await doctor.request.get(base + '/uploads/downloads/anything.pdf')).status(); if (s !== 404) throw new Error(String(s)); });

  // ── Forms, redirects, headers, cookies ──
  for (const url of ['/Patient/Create', '/Orders/Create', '/Chatbot/AskJson', '/Billing/Create', '/BedManagement/SetStatus', '/Emar/Administer'])
    await attempt(`form without a token is refused: ${url}`, async () => { const s = (await (url.startsWith('/Orders') || url.startsWith('/Emar') ? doctor : admin).request.post(base + url, { form: { x: '1' }, maxRedirects: 0 })).status(); if (![400, 404, 405].includes(s)) throw new Error(String(s)); });
  await attempt('sign-in does not forward to another website', async () => {
    const r = await doctor.request.get(base + '/SystemManagement/SetTheme?theme=light&returnUrl=https://example.com', { maxRedirects: 0 }); if ((r.headers().location || '').includes('example.com')) throw new Error(r.headers().location);
  });
  await attempt('a posted record cannot be signed, dated or placed in another hospital by its sender', async () => {
    const stamp = 'FORGED' + Date.now(), patient = sql('SELECT TOP 1 Id FROM Patients ORDER BY Id').trim(), test = sql('SELECT TOP 1 Id FROM LabTests ORDER BY Id').trim(), other = sql('SELECT MAX(Id) FROM Hospitals').trim();
    await visit(doctor, '/Lab/OrderTest'); const token = await doctor.locator('main form [name=__RequestVerificationToken]').first().inputValue();
    await doctor.request.post(base + '/Lab/OrderTest', { form: { __RequestVerificationToken: token, PatientId: patient, LabTestId: test, OrderNumber: stamp, HospitalId: other, SignedOffAt: '2026-01-01', SignedOffBy: 'Dr Forged', SignatureHash: 'x', AccessionNumber: 'x', 'Patient.FirstName': 'Forged' } });
    const row = sql(`SELECT CONCAT(HospitalId, '|', SignedOffAt, '|', SignedOffBy, '|', SignatureHash, '|', PatientId) FROM LabResults WHERE OrderNumber = '${stamp}'`).trim(); if (!row) throw new Error('the order itself was not saved');
    const [hospital, at, by, hash, who] = row.split('|'); if (at || by || hash || who !== patient) throw new Error(row); if (hospital === other && sql('SELECT COUNT(*) FROM Hospitals').trim() !== '1') { const own = sql("SELECT TOP 1 a.HospitalId FROM UserHospitalAccesses a JOIN AspNetUsers u ON u.Id = a.UserId WHERE u.Email = 'doctor.uat@hospital.com' ORDER BY a.IsDefault DESC").trim(); if (own && own !== other) throw new Error('placed in hospital ' + other); }
  });
  await attempt('a posted record brings no list of other records: the claims of an insurer and the movements of a stock item stay', async () => {
    const claim = sql("SELECT TOP 1 CONCAT(c.Id, '|', c.TpaProviderId, '|', c.PatientId, '|', c.HospitalId) FROM TpaClaims c WHERE c.HospitalId <> 1 ORDER BY c.Id DESC").trim().split('|'), read = () => sql('SELECT CONCAT(ClaimNumber, ClaimedAmount, Status, HospitalId, Remarks) FROM TpaClaims WHERE Id = ' + claim[0]).trim(), before = read(); if (!before) throw new Error('no claim of another hospital to test with');
    const count = () => sql("SELECT CONCAT((SELECT COUNT(*) FROM TpaClaims), '|', (SELECT COUNT(*) FROM InventoryTransactions))").trim(), rows = count();
    const list = { 'Claims[0].Id': claim[0], 'Claims[0].TpaProviderId': claim[1], 'Claims[0].PatientId': claim[2], 'Claims[0].ClaimNumber': 'FORGED', 'Claims[0].ClaimedAmount': '1', 'Claims[0].ClaimDate': '2026-01-01', 'Claims[0].Remarks': 'Forged' };
    const post = async (open, extra) => { await visit(admin, open); const form = await admin.evaluate(() => Object.fromEntries(new FormData([...document.querySelectorAll('main form')].find(f => f.querySelector('[name=Name],[name=ItemName]'))))); const r = await admin.request.post(base + open, { form: { ...form, ...extra }, maxRedirects: 0 }); if (r.status() !== 302) throw new Error(open + ' was not saved: ' + r.status()); };
    await post('/Tpa/Edit/' + claim[1], list);
    const item = sql('SELECT TOP 1 Id FROM InventoryItems WHERE HospitalId = 1 OR HospitalId IS NULL ORDER BY Id').trim();
    await post('/Inventory/Edit/' + item, { 'Transactions[0].InventoryItemId': item, 'Transactions[0].Quantity': '99', 'Transactions[0].TransactionType': 'StockIn', 'Transactions[0].TransactionDate': '2026-01-01' });
    if (read() !== before) throw new Error('the claim of another hospital was changed: ' + read()); if (count() !== rows) throw new Error('records were added: ' + rows + ' -> ' + count());
  });
  await attempt('insurance of one patient cannot be moved to another by its number', async () => {
    const [a, b] = sql('SELECT TOP 2 Id FROM Patients ORDER BY Id').trim().split(/\s+/); const id = sql(`INSERT INTO PatientInsurances (PatientId, ProviderName, PolicyNumber, InsurancePlan, HolderName, ContactNumber, Notes, IsActive, CreatedAtUtc) VALUES (${a}, 'Synthetic', 'KEEP', '', '', '', '', 1, GETUTCDATE()); SELECT SCOPE_IDENTITY()`).trim();
    await visit(admin, '/Patient/InsuranceEdit/' + id); const token = await admin.locator('main form [name=__RequestVerificationToken]').first().inputValue();
    const send = f => admin.request.post(base + '/Patient/InsuranceEdit', { form: { __RequestVerificationToken: token, Id: id, ProviderName: 'Synthetic', IsActive: 'true', ...f } });
    if ((await send({ PatientId: b, PolicyNumber: 'STOLEN' })).status() !== 404) throw new Error('accepted'); await send({ PatientId: a, PolicyNumber: 'NEW' });
    const now = sql(`SELECT CONCAT(PatientId, '|', PolicyNumber) FROM PatientInsurances WHERE Id = ${id}`).trim(); sql('DELETE FROM PatientInsurances WHERE Id = ' + id); if (now !== a + '|NEW') throw new Error(now);
  });
  await attempt('security headers are set', async () => {
    const h = (await visit(doctor, '/Dashboard')).headers(), missing = ['content-security-policy', 'x-content-type-options', 'x-frame-options', 'referrer-policy'].filter(x => !h[x]); if (missing.length) throw new Error('missing ' + missing);
  });
  await attempt('the sign-in cookie is closed to scripts and other sites', async () => {
    const c = (await doctor.context().cookies()).find(x => x.name.includes('Identity.Application')); if (!c?.httpOnly || c.sameSite === 'None') throw new Error(JSON.stringify({ httpOnly: c?.httpOnly, sameSite: c?.sameSite }));
  });
  await attempt('typed HTML is shown as text', async () => {
    await visit(doctor, '/Patient?searchTerm=' + encodeURIComponent('"><img src=x id=injected onerror=1>')); if (await doctor.locator('#injected').count()) throw new Error('HTML was rendered');
  });

  // ── What a page tells ──
  await attempt('allergies of the chart are on the patient, visit and admission pages', async () => {
    for (const [url, from] of [['/Patient/Details/', 'PatientAllergies a'], ['/IPD/Details/', 'IPDAdmissions i JOIN PatientAllergies a ON a.PatientId=i.PatientId']]) {
      const [id, substance] = one(`SELECT TOP 1 CONCAT(${from.startsWith('IPD') ? 'i.Id' : 'a.PatientId'},'|',a.Substance) FROM ${from} JOIN Patients p ON p.Id=a.PatientId WHERE a.Status='Active' AND ${from.startsWith('IPD') ? 'i.HospitalId=' + home : '1=1'} ORDER BY a.Id DESC`).split('|');
      await visit(doctor, url + id); const text = await doctor.locator('main').innerText(); if (!text.includes(substance) || /No known allergies/.test(text)) throw new Error(url + id + ' does not show ' + substance);
    }
  });
  await attempt('the dashboard shows money only to people who may see bills', async () => {
    const nurse = await signIn(browser, 'nurse'); await visit(nurse, '/Dashboard'); if (/Monthly Revenue|Billed –|Pending Bills/i.test(await nurse.locator('main').innerText())) throw new Error('nurse sees revenue'); await nurse.context().close();
    await visit(accountant, '/Dashboard'); if (!/Monthly Revenue/i.test(await accountant.locator('main').innerText())) throw new Error('accountant does not');
  });

  // ── Beds ──
  await attempt('a reserved bed cannot be changed past the reservation', async () => {
    const bed = one(`SELECT TOP 1 b.Id FROM Beds b JOIN Wards w ON w.Id=b.WardId WHERE w.HospitalId=${home} AND b.Status='Available' AND b.IsActive=1`);
    sql(`UPDATE Beds SET Status='Reserved' WHERE Id=${bed}`);
    try {
      await visit(admin, '/BedManagement');
      const r = await admin.evaluate(async bed => { const f = new FormData(); f.append('__RequestVerificationToken', document.querySelector('[name=__RequestVerificationToken]').value); f.append('bedId', bed); f.append('status', 'Cleaning'); const x = await fetch('/BedManagement/ChangeStatus', { method: 'POST', body: f }); return x.status + ' ' + await x.text(); }, bed);
      if (!r.startsWith('400') || !r.includes('reserved')) throw new Error(r); if (one(`SELECT Status FROM Beds WHERE Id=${bed}`) !== 'Reserved') throw new Error('changed');
    } finally { sql(`UPDATE Beds SET Status='Available' WHERE Id=${bed}`); }
  });

  // ── Wrong passwords lock the account ──
  await attempt('five wrong passwords lock the account', async () => {
    const context = await browser.newContext(), page = await context.newPage();
    try {
      await visit(page, '/Account/Login'); let text = '';
      for (let i = 0; i < 6; i++) { await page.fill('#emailInput', 'radiologist.uat@hospital.com'); await page.fill('#passwordInput', 'wrong-' + i); await page.click('#checkRolesBtn'); await page.waitForTimeout(900); text = await page.locator('#ajaxError').innerText().catch(() => ''); }
      if (!/lock/i.test(text)) throw new Error(text);
    } finally { sql("UPDATE AspNetUsers SET LockoutEnd=NULL, AccessFailedCount=0 WHERE Email='radiologist.uat@hospital.com'"); await context.close(); }
  });

  // ── A bill cannot be marked as paid by opening the return address of a payment provider ──
  await attempt('forged payment confirmations are not booked', async () => {
    const bill = sql("SELECT TOP 1 Id FROM Bills WHERE PendingAmount > 0").trim(), count = () => sql('SELECT COUNT(*) FROM Payments').trim(), before = count();
    const stranger = await (await browser.newContext()).newPage();
    for (const g of ['walkingm', 'easypaisa', 'instamojo', 'paytm', 'midtrans', 'razorpay', 'payu', 'stripe', 'sslcommerz']) {
      const q = `gateway=${g}&status=success&transaction_id=F1&transactionId=F1&amount=1&transactionAmount=1&ref=BILL${bill}&orderId=BILL${bill}&responseCode=0000&payment_status=Credit&payment_id=F1`;
      await stranger.request.get(`${base}/Billing/GatewayReturn/${bill}?${q}`);
      for (const a of ['GatewayReturn/' + bill, 'GatewayCallback']) await stranger.request.post(`${base}/Billing/${a}?gateway=${g}`, { form: { STATUS: 'TXN_SUCCESS', status: 'success', TXNID: 'F1', TXNAMOUNT: '1', ORDERID: `BILL-${bill}-1`, transaction_status: 'settlement', transaction_id: 'F1', order_id: 'BILL' + bill, gross_amount: '1', razorpay_payment_id: 'F1', razorpay_order_receipt: 'BILL' + bill, mihpayid: 'F1', amount: '1', txnid: 'BILL' + bill } });
    }
    if (count() !== before) throw new Error('a payment was booked');
  });

  for (const [n, p] of Object.entries({ doctor, patient, admin, accountant })) check(`no script or server errors for ${n}`, !p.problems.filter(x => !/status of 40/.test(x)).length, [...new Set(p.problems)].join('; '));
  await browser.close(); finish('security');
})().catch(e => { console.error(e); process.exit(2); });
