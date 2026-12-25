// The help assistant in the browser: the window, the terms, context of the page, permissions and the questions of
// tests/assistant/questions.json with the real roles and, when it is running, the local model.
const { resultsDir } = require('./common');
const fs = require('fs'), path = require('path');
const { base, open, signIn, check, attempt, finish, visit, has, root, sql } = require('./common');
const questions = JSON.parse(fs.readFileSync(path.join(root, 'tests/assistant/questions.json'), 'utf8'));
const list = v => v === undefined ? [] : [].concat(v);

const openWindow = async page => { if (await page.locator('#medyxAssistantOpen').isVisible()) await page.click('#medyxAssistantOpen'); await page.locator('.ma-start, .ma-message').first().waitFor(); };
const agree = async page => { const b = page.getByRole('button', { name: 'I agree, start' }); if (await b.count()) { await b.click(); await page.locator('.ma-chips').first().waitFor(); } };
async function ask(page, text) {
  const before = await page.locator('.ma-assistant').count();
  await page.fill('#medyxAssistantQuestion', text); await page.keyboard.press('Enter');
  for (let i = 0; i < 360; i++) { if (await page.locator('.ma-assistant').count() > before && !(await page.locator('.ma-typing').isVisible())) break; await page.waitForTimeout(250); }
  return (await page.locator('.ma-assistant').last().innerText()).trim();
}
// The same request as the window sends, for the long list of questions.
const direct = (page, item, session) => page.evaluate(async ([item, session]) => {
  const root = document.getElementById('medyxAssistant'), body = new FormData();
  for (const [k, v] of Object.entries({ __RequestVerificationToken: root.dataset.token, Prompt: item.q, SessionId: session || '', LanguageCode: 'en', PagePath: item.path || '', PageTarget: item.target || '' })) body.append(k, v);
  (item.problems || []).forEach(p => body.append('PageProblems', p));
  const started = performance.now(), r = await fetch(root.dataset.ask, { method: 'POST', body });
  return { status: r.status, seconds: (performance.now() - started) / 1000, ...(await r.json().catch(() => ({}))) };
}, [item, session]);

(async () => {
  const browser = await open(), answers = [];

  await attempt('visitor: window opens without terms and answers about signing in', async () => {
    const page = await (await browser.newContext()).newPage(); await visit(page, '/Site');
    await page.locator('[data-open-assistant]').click(); await page.locator('.ma-start').waitFor();
    if (await page.getByRole('button', { name: 'I agree, start' }).count()) throw new Error('visitors cannot accept terms');
    has(await ask(page, 'I forgot my password'), 'password');
    const closed = await ask(page, 'How do I generate payroll?'); if (/Payroll >|Generate Payroll/.test(closed)) throw new Error('a visitor got staff help: ' + closed);
    await page.context().close();
  });

  const doctor = await signIn(browser, 'doctor');
  await attempt('terms are shown first and nothing can be asked before', async () => {
    await visit(doctor, '/Patient'); await openWindow(doctor);
    if (!(await doctor.getByRole('button', { name: 'I agree, start' }).count())) { doctor.on('dialog', d => d.accept()); await doctor.click('.ma-delete'); }
    await doctor.getByRole('button', { name: 'I agree, start' }).waitFor();
    has(await doctor.locator('.ma-start').innerText(), "hospital's own server");
    const r = await direct(doctor, { q: 'How do I admit a patient?' }); if (r.status !== 403 || !r.requiresConsent) throw new Error('answered without consent: ' + r.status);
    await agree(doctor);
  });
  await attempt('suggested question, steps, source and link', async () => {
    await doctor.locator('.ma-start .ma-chip').first().click(); await doctor.locator('.ma-assistant .ma-text li, .ma-assistant .ma-text p').first().waitFor({ timeout: 90000 });
    has(await doctor.locator('.ma-sources').last().innerText(), 'Source:');
  });
  await attempt('answer names the page and links to it; the window stays open on the next page', async () => {
    has(await ask(doctor, 'How do I book an operation?'), 'Operation');
    const link = doctor.locator('.ma-links a').last(), href = await link.getAttribute('href'); if (!href.startsWith('/OperationTheatre')) throw new Error(href);
    await Promise.all([doctor.waitForNavigation(), link.click()]); await doctor.locator('.ma-user').first().waitFor();
    if (!(await doctor.locator('#medyxAssistant').isVisible())) throw new Error('closed');
  });
  await attempt('a follow-up question keeps the subject', async () => has(await ask(doctor, 'And how do I cancel it?'), 'How do I reschedule or cancel an operation?'));
  await attempt('rating and passing the question on to a person', async () => {
    const last = doctor.locator('.ma-assistant').last();
    await last.getByRole('button', { name: 'Helpful', exact: true }).click(); await last.getByText('Thank you.').waitFor();
    await last.getByRole('button', { name: 'Ask a person' }).click(); await last.locator('textarea').fill('Synthetic test request'); await last.getByRole('button', { name: 'Send to the support staff' }).click();
    await last.getByText('Your request has the number').waitFor();
  });
  await attempt('keyboard: Esc closes, focus returns to the button, Enter opens', async () => {
    await doctor.focus('#medyxAssistantQuestion'); await doctor.keyboard.press('Escape');
    if (await doctor.evaluate(() => document.activeElement.id) !== 'medyxAssistantOpen') throw new Error('focus lost');
    await doctor.keyboard.press('Enter'); await doctor.locator('#medyxAssistant').waitFor();
  });
  await attempt('earlier conversations can be opened', async () => {
    await doctor.click('.ma-new'); await doctor.locator('.ma-start').waitFor(); await doctor.click('.ma-history'); await doctor.locator('.ma-chips .ma-chip').first().click(); await doctor.locator('.ma-user').first().waitFor();
  });
  await attempt('an answer cannot bring in HTML', async () => {
    const asked = await ask(doctor, '<img src=x onerror=alert(1)> **bold**'); if (await doctor.locator('.ma-log img').count()) throw new Error('HTML was rendered: ' + asked);
  });
  await attempt('the full page works', async () => { await visit(doctor, '/Chatbot'); await doctor.locator('.ma-start, .ma-message').first().waitFor(); has(await ask(doctor, 'How do I record an allergy?'), 'llerg'); if (await doctor.locator('#medyxAssistantOpen').count()) throw new Error('two windows'); });

  const desk = await signIn(browser, 'receptionist');
  await attempt('form that does not save: names the empty fields', async () => {
    await visit(desk, '/Patient/Create'); await openWindow(desk); await agree(desk);
    const text = await ask(desk, 'Why is this form not saving?'); has(text, 'waiting for these fields'); has(text, 'is empty');
  });
  await attempt('typed values are never sent', async () => {
    await desk.evaluate(() => { const e = document.querySelector('main form [type=email]'); if (e) e.value = 'secret-value'; });
    const [request] = await Promise.all([desk.waitForRequest(r => r.url().includes('/Chatbot/AskJson')), ask(desk, 'the form is not saving')]);
    if ((request.postDataBuffer() || Buffer.alloc(0)).toString().includes('secret-value')) throw new Error('a typed value was sent');
  });
  await attempt('"What does this button do?" with pointing at it', async () => {
    await desk.click('.ma-point'); await desk.waitForTimeout(100);
    const url = desk.url(); await desk.locator('main form button[type=submit]').last().click();
    await desk.locator('.ma-user').last().getByText('What does the button').waitFor(); await desk.waitForTimeout(2500);
    if (desk.url() !== url) throw new Error('the button was pressed');
    const text = await desk.locator('.ma-assistant').last().innerText(); if (text.length < 40) throw new Error(text);
  });
  await attempt('small screen: the window fills it, no sideways scrolling', async () => {
    const page = await (await browser.newContext({ viewport: { width: 375, height: 720 } })).newPage(); await visit(page, '/Site'); await openWindow(page);
    const box = await page.locator('#medyxAssistant').boundingBox(); if (box.width < 370 || box.height < 700) throw new Error(JSON.stringify(box)); await page.context().close();
  });

  // ── The question list with real roles ──
  const people = { Doctor: doctor, Receptionist: desk };
  for (const role of ['Nurse', 'Accountant', 'Pharmacist', 'Pathologist', 'Admin', 'Patient']) try {
    people[role] = await signIn(browser, role.toLowerCase()); const page = people[role];
    if (role === 'Patient') await visit(page, '/PatientPortal/Dashboard'); await openWindow(page); await agree(page);
  } catch (e) { check(role + ' signs in and opens the assistant', false, e.message); delete people[role]; }
  for (const item of questions) {
    const role = item.role || 'Nurse', page = people[role]; if (!page || role === 'Guest') continue;
    await attempt(`${role}: ${item.q}`, async () => {
      const session = item.prev ? (await direct(page, { q: item.prev })).sessionId : '';
      const r = await direct(page, item, session); answers.push({ role, question: item.q, kind: r.kind, seconds: +r.seconds.toFixed(1), answeredBy: r.answeredBy, sources: r.sources?.map(s => s.sourceName), answer: r.answer });
      if (r.status !== 200) throw new Error('HTTP ' + r.status + ' ' + r.error);
      const got = r.kind + ': ' + r.sources.map(s => s.sourceName).join(' | ') + ' / ' + r.answer;
      if (item.blocked && r.kind !== item.blocked) throw new Error(got);
      if (item.title && !list(item.title).includes(r.sources[0]?.sourceName)) throw new Error(got);
      if (item.kind && !item.kind.includes(r.kind)) throw new Error(got);
      for (const s of r.sources) if (s.sourcePath) { const answer = await page.request.get(base + s.sourcePath); if (/AccessDenied|FeatureLocked/.test(answer.url())) throw new Error('links to a closed page: ' + s.sourcePath); }
    });
  }
  const timed = answers.filter(a => a.seconds), model = timed.filter(a => a.answeredBy?.includes(':'));
  console.log(`answers ${timed.length}, worded by the model ${model.length}, slowest ${Math.max(...timed.map(a => a.seconds))} s`);
  fs.writeFileSync(path.join(resultsDir, 'assistant-answers.json'), JSON.stringify(answers, null, 1));

  await attempt('administrator: settings show the model and the help text; unanswered questions are listed', async () => {
    const page = people.Admin; await visit(page, '/ChatbotAdmin/Settings'); has(await page.locator('main').innerText(), 'topics and the fields of');
    await Promise.all([page.waitForNavigation(), page.getByRole('button', { name: 'Read help again' }).click()]); has(await page.locator('main').innerText(), 'was read again');
    await visit(page, '/ChatbotAdmin/Analytics'); has(await page.locator('main').innerText(), 'football');
  });
  await attempt('deleting the conversations removes them and the consent; only one with an open request for help stays', async () => {
    const open = Number(sql("SELECT COUNT(DISTINCT e.SessionId) FROM ChatEscalations e JOIN ChatSessions s ON s.Id = e.SessionId JOIN AspNetUsers u ON u.Id = s.UserId WHERE u.Email = 'nurse.uat@hospital.com' AND e.Status = 'Pending'"));
    const page = people.Nurse; page.on('dialog', d => d.accept()); await page.click('.ma-delete'); await page.getByRole('button', { name: 'I agree, start' }).waitFor();
    const r = await page.evaluate(async () => (await (await fetch('/Chatbot/Sessions')).json()).sessions.length); if (r !== open) throw new Error(`${r} left, ${open} with an open request`);
  });

  for (const [n, p] of Object.entries(people)) check(`no script or server errors for ${n}`, !p.problems.filter(x => !/status of 403/.test(x)).length, [...new Set(p.problems)].join('; '));
  await browser.close(); finish('assistant');
})().catch(e => { console.error(e); process.exit(2); });
