// Online payments with a simulated payment provider. The test copy must run with Payments__Simulator=http://127.0.0.1:5699 (see README.md).
const http = require('http'), crypto = require('crypto');
const { open, signIn, attempt, finish, visit, send, has, sql, base, message } = require('./common');
const expect = (got, wanted, what = '') => { if (String(got) !== String(wanted)) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const stamp = Date.now().toString().slice(-6), secret = 'synthetic-webhook-' + stamp;
const sessions = new Map(); let up = true, next = {}, lookups = 0, posted = null, last;
const provider = http.createServer((q, r) => {
  let body = ''; q.on('data', d => body += d).on('end', () => {
    const reply = (code, value, type = 'application/json') => { r.writeHead(code, { 'Content-Type': type }); r.end(type === 'text/html' ? value : JSON.stringify(value)); };
    if (!up && !q.url.startsWith('/pay')) return reply(503, {});
    if (q.url === '/api.stripe.com/v1/checkout/sessions') {
      const f = new URLSearchParams(body), id = 'cs_' + stamp + sessions.size;
      last = { id, status: 'open', payment_status: 'unpaid', amount_total: Number(f.get('line_items[0][price_data][unit_amount]')), currency: f.get('line_items[0][price_data][currency]'), client_reference_id: f.get('client_reference_id'), payment_intent: null, back: f.get('success_url'), cancel: f.get('cancel_url'), key: q.headers['idempotency-key'], raw: body };
      sessions.set(id, last); return reply(200, { id, url: `http://127.0.0.1:5699/pay/${id}` });
    }
    const m = q.url.match(/sessions\/(\w+)$/); if (m) { lookups++; const s = sessions.get(m[1]); return s ? reply(200, s) : reply(404, {}); }
    const p = q.url.match(/^\/pay\/(\w+)/); if (p) { const s = sessions.get(p[1]); return reply(200, `<h1>Simulated provider</h1><p>${s.amount_total / 100} ${s.currency}</p><a id="pay" href="/pay/${s.id}/done">Pay</a> <a id="cancel" href="${s.cancel}">Cancel</a>` + (q.url.endsWith('/done') ? (pay(s), `<script>location.href=${JSON.stringify(s.back)}</script>`) : ''), 'text/html'); }
    reply(404, {});
  });
});
function pay(s) { Object.assign(s, { status: 'complete', payment_status: 'paid', payment_intent: 'pi_' + s.id }, next); next = {}; }
const signature = (body, key = secret, t = Math.floor(Date.now() / 1000)) => `t=${t},v1=${crypto.createHmac('sha256', key).update(`${t}.${body}`).digest('hex')}`;
const hook = (s, key) => { const body = JSON.stringify({ type: 'checkout.session.completed', data: { object: { id: s.id, client_reference_id: s.client_reference_id } } }); return fetch(`${base}/Billing/GatewayCallback?gateway=stripe`, { method: 'POST', body, headers: { 'Content-Type': 'application/json', 'Stripe-Signature': signature(body, key) } }); };

(async () => {
  await new Promise(done => provider.listen(5699, '127.0.0.1', done));
  const browser = await open(); const people = []; for (const r of ['patient', 'accountant', 'admin', 'nurse']) people.push(await signIn(browser, r));
  const [patient, office, admin, nurse] = people;
  const patientId = sql("SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient.uat@hospital.com'");
  const hospital = sql("SELECT TOP 1 a.HospitalId FROM UserHospitalAccesses a JOIN AspNetUsers u ON u.Id = a.UserId WHERE u.Email = 'accountant.uat@hospital.com' ORDER BY a.IsDefault DESC") || sql('SELECT TOP 1 Id FROM Hospitals WHERE IsDefault = 1');
  let n = 0;
  const bill = (total = 125.5, owner = patientId) => { const values = { HospitalId: hospital, BillNumber: `'SYN${stamp}${++n}'`, PatientId: owner, BillDate: 'GETDATE()', DueDate: 'DATEADD(day, 14, GETDATE())', TotalAmount: total, PaidAmount: 0, PendingAmount: total, Status: "'Unpaid'", BillType: "'OPD'", CreatedDate: 'GETDATE()', Notes: "'Synthetic'", CreatedBy: "'test'" }; return sql(`INSERT INTO Bills (${Object.keys(values).join(',')}) VALUES (${Object.values(values).join(',')}); SELECT SCOPE_IDENTITY()`).trim(); };
  const state = id => sql(`SELECT CONCAT(CAST(PaidAmount AS decimal(10,2)), '/', Status, '/', (SELECT COUNT(*) FROM Payments WHERE BillId = Bills.Id)) FROM Bills WHERE Id = ${id}`);
  const order = id => sql(`SELECT TOP 1 Status FROM PaymentOrders WHERE BillId = ${id} ORDER BY Id DESC`);
  const start = async (id, page = patient) => { await visit(page, '/PatientPortal/Bills/Pay?id=' + id); await page.getByRole('button', { name: 'Go to secure payment' }).click(); await page.waitForURL(/127\.0\.0\.1:5699\/pay/); return last; };
  const back = (page = patient) => page.waitForURL(/PatientPortal\/Bills\/Payment\//);
  const saved = sql("SELECT STRING_AGG(CAST([Key] + CHAR(1) + ISNULL([Value], '') AS nvarchar(700)), CHAR(2)) FROM Settings WHERE [Key] IN ('Payment:ActiveGateway','Payment:Currency','Payment:Stripe:SecretKey','Payment:Stripe:WebhookSecret','Payment:PayU:Salt','Payment:PayU:MerchantKey')");
  const set = (key, value) => sql(`IF EXISTS (SELECT 1 FROM Settings WHERE [Key] = '${key}') UPDATE Settings SET [Value] = '${value}' WHERE [Key] = '${key}' ELSE INSERT INTO Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy) VALUES ('${key}', '${value}', 'string', 'Payment', '', 0, GETDATE(), 'test')`);
  try {
    set('Payment:ActiveGateway', 'none');
    await attempt('without a provider the portal says so and takes nothing', async () => { const b = bill(); await visit(patient, '/PatientPortal/Bills/Pay?id=' + b); has(await patient.locator('main').innerText(), 'not available'); });
    set('Payment:Stripe:SecretKey', 'synthetic-key'); set('Payment:Stripe:WebhookSecret', secret); set('Payment:Currency', 'USD'); set('Payment:ActiveGateway', 'stripe');

    // ── Portal ──
    let paid;
    await attempt('a patient pays; the bill is paid once and a receipt is there', async () => {
      const b = bill(); const s = await start(b); expect(s.amount_total, 12550); expect(s.key, s.client_reference_id, 'idempotency'); if (/Patient|name/i.test(new URLSearchParams(s.raw).get('line_items[0][price_data][product_data][name]').replace('Bill', ''))) throw new Error('too much is sent');
      await patient.click('#pay'); await back(); has(await patient.locator('main').innerText(), 'Payment received'); expect(state(b), '125.50/Paid/1'); paid = [b, s];
      const [file] = await Promise.all([patient.waitForEvent('download'), patient.getByRole('link', { name: 'Receipt' }).click()]); has(file.suggestedFilename(), '.pdf');
      await visit(patient, '/PatientPortal/Bills/Payments'); has(await patient.locator('main').innerText(), 'SYN' + stamp);
    });
    await attempt('the same confirmation again, from browser and server at once, books nothing more', async () => { const [b, s] = paid; const all = await Promise.all([...Array(5)].flatMap(() => [hook(s), fetch(s.back, { redirect: 'manual' })])); expect(all.filter(r => r.status >= 400).length, 0); expect(state(b), '125.50/Paid/1'); });
    await attempt('a cancelled payment changes nothing and can be continued', async () => { const b = bill(); const s = await start(b); await patient.click('#cancel'); await back(); has(await patient.locator('main').innerText(), 'not confirmed'); expect(state(b), '0.00/Unpaid/0'); const again = await start(b); expect(again.id, s.id, 'same attempt'); });
    await attempt('a declined payment is shown as not completed', async () => { const b = bill(); await start(b); last.status = 'expired'; await patient.goto(last.back); await back(); has(await patient.locator('main').innerText(), 'not completed'); expect(state(b), '0.00/Unpaid/0'); });
    await attempt('the browser never comes back; the server message books it', async () => { const b = bill(); const s = await start(b); pay(s); expect((await hook(s)).status, 200); expect(state(b), '125.50/Paid/1'); });
    await attempt('neither comes; the regular check finds the payment', async () => { const b = bill(); const s = await start(b); pay(s); sql(`UPDATE PaymentOrders SET NextCheckAt = GETDATE() WHERE BillId = ${b}`); for (let i = 0; i < 80 && order(b) !== 'Paid'; i++) await new Promise(r => setTimeout(r, 1000)); expect(state(b), '125.50/Paid/1'); });
    await attempt('the provider is down when the patient returns; nothing is lost', async () => { const b = bill(); const s = await start(b); pay(s); up = false; await patient.goto(s.back); await back(); has(await patient.locator('main').innerText(), 'do not pay again'); up = true; await patient.getByRole('link', { name: 'Check again' }).click(); await patient.waitForLoadState(); has(await patient.locator('main').innerText(), 'Payment received'); expect(state(b), '125.50/Paid/1'); });
    await attempt('two starts at once lead to one attempt or a clear answer, never to two payments', async () => { const b = bill(); const s = await start(b); pay(s); await visit(patient, '/PatientPortal/Bills/Details?id=' + b); await visit(patient, '/PatientPortal/Bills/Pay?id=' + b); await patient.getByRole('button', { name: 'Go to secure payment' }).click(); await patient.waitForURL(/Details/); has(await message(patient), 'just been paid'); expect(state(b), '125.50/Paid/1'); });

    // ── Forgery ──
    await attempt('forged messages and returns book nothing', async () => {
      const b = bill(); const s = await start(b); const before = lookups; expect((await hook(s, 'guessed')).status, 400, 'wrong signature'); expect((await fetch(`${base}/Billing/GatewayCallback?gateway=stripe`, { method: 'POST', body: '{}' })).status, 400, 'no signature'); expect(lookups, before, 'questions to the provider');
      await fetch(`${base}/Billing/GatewayReturn/${b}?gateway=stripe&order=${s.client_reference_id}&session_id=${paid[1].id}&payment_status=paid`, { redirect: 'manual' }); expect(state(b), '0.00/Unpaid/0');
      await fetch(`${base}/Billing/GatewayReturn/${b}?gateway=payu`, { method: 'POST', redirect: 'manual', body: new URLSearchParams({ status: 'success', txnid: s.client_reference_id, amount: '125.50', mihpayid: 'X', hash: '00' }) }); expect(state(b), '0.00/Unpaid/0');
    });
    await attempt('a huge message to the public address is cut off, a query with SQL in it is refused', async () => { const r = await fetch(`${base}/Billing/GatewayCallback?gateway=stripe`, { method: 'POST', body: '{"a":"' + 'x'.repeat(400000) + '"}', headers: { 'Content-Type': 'application/json' } }); expect(r.status, 413); expect((await fetch(base + "/Account/Login?x=1' OR '1'='1")).status, 400); });
    await attempt("another patient's bill and payment do not exist for this patient", async () => {
      const other = sql(`SELECT TOP 1 Id FROM Patients WHERE Id <> ${patientId}`), b = bill(50, other); const r = await visit(patient, '/PatientPortal/Bills/Pay?id=' + b); expect(r.status(), 404);
      sql(`INSERT INTO PaymentOrders (HospitalId, BillId, Reference, Gateway, Amount, Currency, Status, Channel, ProviderId, ContinueUrl, TransactionId, ReceivedAmount, RefundedAmount, Message, StartedBy, StartedAt, Checks, ReviewedBy) VALUES (${hospital}, ${b}, 'BILL${b}-FOREIGN', 'stripe', 50, 'USD', 'Failed', 'Portal', '', '', '', 0, 0, '', 'test', GETDATE(), 0, '')`);
      expect((await patient.request.get(`${base}/PatientPortal/Bills/Payment/BILL${b}-FOREIGN`)).status(), 404); await visit(patient, '/PatientPortal/Bills/Payments'); if ((await patient.content()).includes(`BILL${b}-FOREIGN`)) throw new Error('listed');
    });

    // ── What does not fit goes to a person ──
    await attempt('another amount or currency is not booked; the office decides', async () => {
      const b = bill(); const s = await start(b); next = { amount_total: 100 }; pay(s); await hook(s); expect(state(b), '0.00/Unpaid/0'); expect(order(b), 'Needs review');
      const c = bill(); const t = await start(c); next = { currency: 'eur' }; pay(t); await hook(t); expect(state(c), '0.00/Unpaid/0'); expect(order(c), 'Needs review');
      await visit(office, '/Billing/OnlinePayments'); const row = office.locator('li', { hasText: t.payment_intent }); await row.locator('[name=reason]').fill('Synthetic refund'); await Promise.all([office.waitForNavigation(), row.getByRole('button', { name: 'I have refunded' }).click()]); has(await message(office), 'refund was noted'); expect(state(c), '0.00/Unpaid/0');
      const first = office.locator('li', { hasText: s.payment_intent }); await first.locator('[name=reason]').fill('Synthetic part payment'); await Promise.all([office.waitForNavigation(), first.getByRole('button', { name: 'Put on the bill' }).click()]); expect(state(b).split('/')[0], '1.00');
    });
    await attempt('paid at the counter meanwhile: no overpayment on the bill', async () => { const b = bill(); const s = await start(b); sql(`UPDATE Bills SET PaidAmount = TotalAmount, PendingAmount = 0, Status = 'Paid' WHERE Id = ${b}`); pay(s); await hook(s); expect(state(b), '125.50/Paid/0'); expect(order(b), 'Needs review'); sql(`UPDATE PaymentOrders SET Status = 'Paid', RefundedAmount = ReceivedAmount WHERE BillId = ${b}`); });

    // ── Office ──
    await attempt('a refund is recorded on the bill, never twice and never too much', async () => {
      const [b, s] = paid; const refund = async f => { await visit(office, '/Billing/OnlinePayments'); const row = office.locator('tr', { hasText: s.client_reference_id }); await row.locator('summary').click(); await row.locator('[name=amount]').evaluate(e => e.removeAttribute('max')); for (const [k, v] of Object.entries(f)) await row.locator(`[name=${k}]`).fill(v); await Promise.all([office.waitForNavigation(), row.getByRole('button', { name: 'Record refund' }).click()]); return message(office); };
      has(await refund({ amount: '500', providerReference: 're_a' + stamp, reason: 'x' }), 'from 0.01'); has(await refund({ amount: '25.50', providerReference: 're_' + stamp, reason: 'Synthetic' }), 'recorded'); has(await refund({ amount: '10', providerReference: 're_' + stamp, reason: 'Synthetic' }), 'already'); expect(state(b).split('/')[0], '100.00');
    });
    await attempt('the statement of the provider is compared', async () => {
      await visit(office, '/Billing/OnlinePayments'); await office.selectOption('#cg', 'stripe'); await office.setInputFiles('#c3', { name: 's.csv', mimeType: 'text/csv', buffer: Buffer.from(`id,amount\n${paid[1].payment_intent},125.50\npi_unknown,9.00\n`) }); await Promise.all([office.waitForNavigation(), office.getByRole('button', { name: 'Compare' }).click()]);
      const t = await office.locator('#compared').innerText(); has(t, 'Matches'); has(t, 'Missing here'); has(t, 'Missing in the statement');
    });
    await attempt('nurses and patients cannot open the office pages', async () => { for (const p of [nurse, patient]) { await visit(p, '/Billing/OnlinePayments'); if (await p.locator('#cg').count()) throw new Error('open'); } });
    await attempt('staff start a payment at the counter and come back to the bill', async () => { const b = bill(); await visit(office, '/Billing/Details/' + b); await office.getByRole('link', { name: 'Pay online' }).click(); await office.getByRole('button', { name: 'Go to secure payment' }).click(); await office.waitForURL(/5699\/pay/); await office.click('#pay'); await office.waitForURL(/Billing\/Details/); has(await message(office), 'Payment received'); expect(state(b), '125.50/Paid/1'); });
    await attempt('a provider with a posted form works in the browser and the name of the patient is safe', async () => {
      set('Payment:PayU:Salt', 'salt'); set('Payment:PayU:MerchantKey', 'key'); set('Payment:ActiveGateway', 'payu'); const b = bill(); let got = null;
      await office.context().route('https://secure.payu.in/**', r => { got = r.request().postData() || got; return r.fulfill({ contentType: 'text/html', body: '<h1>Simulated PayU</h1>' }); });
      // In Firefox the test tool does not hand over what a form posts, so the page itself says what it sends.
      const listen = m => { if (m.text().startsWith('posted ')) got = m.text().slice(7); }; office.on('console', listen);
      await office.addInitScript(() => { const tell = f => { if (/payu/.test(window.form_action ? form_action(f) : f.action)) console.log('posted ' + new URLSearchParams(new FormData(f))); }, send = HTMLFormElement.prototype.submit; HTMLFormElement.prototype.submit = function () { tell(this); send.call(this); }; addEventListener('submit', e => tell(e.target), true); });
      await visit(office, '/Billing/Checkout/' + b); await office.getByRole('button', { name: 'Go to secure payment' }).click(); await office.waitForURL(/secure\.payu\.in/); office.off('console', listen); const f = new URLSearchParams(got);
      const answer = { status: 'success', mihpayid: 'PU' + stamp, amount: f.get('amount'), txnid: f.get('txnid'), email: f.get('email'), firstname: f.get('firstname'), productinfo: f.get('productinfo') };
      answer.hash = crypto.createHash('sha512').update(`salt|success|||||||||||${answer.email}|${answer.firstname}|${answer.productinfo}|${answer.amount}|${answer.txnid}|key`).digest('hex');
      const r = await fetch(f.get('surl'), { method: 'POST', redirect: 'manual', body: new URLSearchParams(answer) }); expect(r.status, 302); expect(state(b), '125.50/Paid/1');
      await visit(patient, '/PatientPortal/Bills/Pay?id=' + bill()); has(await patient.locator('main').innerText(), 'not available');
    });
    await attempt('no card field anywhere, keys are not shown', async () => { await visit(admin, '/Billing/GatewaySettings'); const html = await admin.content(); if (html.includes(secret) || html.includes('synthetic-key')) throw new Error('secret shown'); await visit(patient, '/PatientPortal/Bills/Pay?id=' + bill()); expect(await patient.locator('main input:not([type=hidden])').count(), 0); });
  } finally { for (const p of saved ? saved.split('\x02') : []) { const [k, v] = p.split('\x01'); set(k, v.replace(/'/g, "''")); } if (!saved?.includes('Payment:ActiveGateway')) set('Payment:ActiveGateway', 'none'); }

  const bad = people.flatMap(p => p.problems).filter(p => !/status of 4|payu/.test(p)); await attempt('no script or server errors', async () => { if (bad.length) throw new Error([...new Set(bad)].slice(0, 5).join(' | ')); });
  await browser.close(); provider.close(); finish('payments');
})().catch(e => { console.error(e); process.exit(1); });
