// The patient portal: every page and link, booking, moving and cancelling an appointment, profile, documents.
const { base, open, signIn, attempt, check, finish, visit, sql, root } = require('./common');
const pages = require('../../Help/pages.json').map(p => p.url).filter(u => /^\/PatientPortal/.test(u) && !/\/(Details|Conversation|Pay|Payment|Reschedule)$/.test(u));
(async () => {
  const browser = await open(), page = await signIn(browser, 'patient'), tag = 'Synthetic ' + Date.now();
  page.on('response', r => { if (r.status() === 404) console.log('      404 ' + r.url()); });
  const patient = sql("SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id=p.UserId WHERE u.Email='patient.uat@hospital.com'");
  for (const url of pages) await attempt('opens ' + url, async () => { const r = await visit(page, url); if (r.status() !== 200 || /AccessDenied|Login/.test(page.url())) throw new Error(r.status() + ' ' + page.url()); });
  await attempt('every link of the portal works', async () => {
    const seen = new Set(), bad = [];
    for (const url of pages) { await visit(page, url); for (const h of await page.evaluate(() => [...document.querySelectorAll('a[href^="/"]')].map(a => a.getAttribute('href').split('#')[0]))) if (!/Logout/i.test(h)) seen.add(h); }
    for (const h of seen) { const r = await page.request.get(base + h); if (r.status() >= 400) bad.push(r.status() + ' ' + h); }
    console.log(`      ${seen.size} links`); if (bad.length) throw new Error(bad.join(', '));
  });
  const last = () => sql(`SELECT TOP 1 CONCAT(Id,'|',Status,'|',CONVERT(char(10),AppointmentDate,120)) FROM Appointments WHERE PatientId=${patient} AND Symptoms LIKE '${tag}%' ORDER BY Id DESC`).split('|');
  await attempt('books an appointment', async () => {
    await visit(page, '/PatientPortal/Appointments/Book');
    if (!(await page.locator('#HospitalId').inputValue())) await page.locator('#HospitalId').selectOption({ index: 1 });
    await page.waitForTimeout(1500);
    await page.locator('[name="Appointment.DoctorId"]:visible').first().check();
    const d = new Date(Date.now() + (20 + Math.floor(Math.random() * 200)) * 864e5); while (d.getDay() === 0) d.setDate(d.getDate() + 1);
    await page.fill('#SelectedDate', d.toISOString().slice(0, 10)); await page.waitForTimeout(1500);
    await page.locator('#SelectedTime').selectOption({ index: 3 });
    await page.fill('#Symptoms', tag); await page.check('#agreeTerms');
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Book Appointment' }).click()]);
    if (!last()[0]) throw new Error(page.url() + ' ' + (await page.locator('.alert, .validation-summary-errors').allInnerTexts()).join(' '));
  });
  const [id] = last();
  await attempt('moves it to another day', async () => {
    const before = last()[2]; await visit(page, '/PatientPortal/Appointments/Details?id=' + id);
    await Promise.all([page.waitForNavigation(), page.getByRole('link', { name: 'Reschedule' }).first().click()]);
    const d = new Date(new Date(before).getTime() + 8 * 864e5); if (d.getDay() === 0) d.setDate(d.getDate() + 1);
    await page.fill('#newDateTime', d.toISOString().slice(0, 10) + 'T11:00');
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Reschedule' }).click()]);
    if (last()[2] === before) throw new Error('date unchanged: ' + (await page.locator('.alert').allInnerTexts()).join(' '));
  });
  await attempt('a day in the past is refused', async () => {
    await visit(page, '/PatientPortal/Appointments/Reschedule?id=' + id); await page.locator('#newDateTime').evaluate(e => { e.removeAttribute('min'); e.value = '2020-01-06T10:00'; });
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Reschedule' }).click()]); if (last()[2].startsWith('2020')) throw new Error('moved to the past');
  });
  await attempt('cancels it', async () => {
    const button = page.locator(`[data-bs-target="#cancelModal"][data-args="${id}"]`); // may be on a later page of the list
    for (let n = 1; n < 20; n++) { await visit(page, '/PatientPortal/Appointments?page=' + n); if (await button.count()) break; }
    await button.first().click(); await page.waitForTimeout(700);
    await Promise.all([page.waitForNavigation(), page.locator('#cancelModal button[type=submit]').click()]); if (last()[1] !== 'Cancelled') throw new Error(last()[1]);
  });
  await attempt('changes the profile', async () => {
    await visit(page, '/PatientPortal/Dashboard/Profile'); const job = 'Tester ' + Date.now() % 1000; await page.fill('#Occupation', job);
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Save changes' }).click()]);
    await visit(page, '/PatientPortal/Dashboard/Profile'); if (await page.locator('#Occupation').inputValue() !== job) throw new Error('not stored: ' + (await page.locator('.alert, .validation-summary-errors').allInnerTexts()).join(' '));
  });
  await attempt('sends a document; staff see it; the patient removes it', async () => {
    const name = 'synthetic.pdf', pdf = Buffer.from('%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF');
    await visit(page, '/PatientPortal/Documents'); await page.fill('#docTitle', tag); await page.setInputFiles('#docFile', { name, mimeType: 'application/pdf', buffer: pdf });
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Upload' }).click()]);
    if (!(await page.getByText(tag).count())) throw new Error((await page.locator('.alert').allInnerTexts()).join(' '));
    const desk = await signIn(browser, 'doctor'); await visit(desk, '/PatientRecords/Index/' + patient); if (!(await desk.getByText(tag).count())) throw new Error('staff do not see it ' + desk.url()); await desk.context().close();
    page.once('dialog', d => d.accept()); await Promise.all([page.waitForNavigation(), page.locator('tr, .card, li', { hasText: tag }).last().getByRole('button', { name: 'Remove' }).click()]);
    if (await page.locator('table').getByText(tag).count()) throw new Error('still listed');
  });
  await attempt('a program renamed to PDF is refused', async () => {
    await visit(page, '/PatientPortal/Documents'); await page.fill('#docTitle', tag + ' bad'); await page.setInputFiles('#docFile', { name: 'bad.pdf', mimeType: 'application/pdf', buffer: Buffer.from('MZ\x90\x00 program') });
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Upload' }).click()]); if (+sql(`SELECT COUNT(*) FROM PatientDocuments WHERE Title='${tag} bad'`)) throw new Error('accepted');
  });
  check('no script or server errors', !page.problems.length, [...new Set(page.problems)].join('; '));
  await browser.close(); finish('portal');
})().catch(e => { console.error(e); process.exit(2); });
