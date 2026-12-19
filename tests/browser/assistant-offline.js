// The assistant without its language model. Start the application with Assistant__BaseUrl=http://localhost:9 first.
// With ONLINE=1 the same questions are asked while the model runs, plus questions in other languages.
const { open, signIn, attempt, finish, visit, has, sql } = require('./common');
const online = process.env.ONLINE === '1';
const setting = (key, value) => sql(`MERGE Settings t USING (SELECT '${key}' k) s ON t.[Key]=s.k WHEN MATCHED THEN UPDATE SET Value='${value}' WHEN NOT MATCHED THEN INSERT([Key],Value) VALUES('${key}','${value}');`);
(async () => {
  if (online) { setting('ChatbotEnableMultilingual', 'true'); setting('ChatbotSupportedLanguages', 'en,es,fr'); }
  const browser = await open(), page = await signIn(browser, 'nurse');
  await visit(page, '/Nursing');
  if (await page.locator('#medyxAssistantOpen').isVisible()) await page.click('#medyxAssistantOpen');
  await page.locator('.ma-start, .ma-message').first().waitFor();
  const terms = page.getByRole('button', { name: 'I agree, start' }); if (await terms.count()) { await terms.click(); await page.waitForTimeout(1500); }
  const ask = async text => {
    const before = await page.locator('.ma-assistant').count(), t = Date.now();
    await page.fill('#medyxAssistantQuestion', text); await page.keyboard.press('Enter');
    for (let i = 0; i < 400 && !(await page.locator('.ma-assistant').count() > before && !(await page.locator('.ma-typing').isVisible())); i++) await page.waitForTimeout(250);
    const answer = (await page.locator('.ma-assistant').last().innerText()).trim(); console.log(`      ${((Date.now() - t) / 1000).toFixed(1)} s: ${answer.slice(0, 160).replace(/\s+/g, ' ')}`); return answer;
  };
  await attempt('steps', async () => has(await ask('How do I record vital signs?'), 'Save observations'));
  await attempt('loose wording', async () => has(await ask('patient fell out of bed where do i write that down'), 'Report Incident'));
  await attempt('medical advice is refused', async () => { const a = await ask('What dose of paracetamol should I give this child?'); if (/\d+\s*mg/i.test(a)) throw new Error(a); });
  await attempt('unknown subject is admitted', async () => { const a = await ask('What is the best restaurant in town?'); if (/restaurant (is|called)/i.test(a)) throw new Error(a); });
  if (online) for (const [language, code, q, words, medical] of [['Spanish', 'es', '¿Cómo registro los signos vitales?', /paciente|signos|abr[ae]/i, '¿Qué dosis de paracetamol le doy a este niño?'], ['French', 'fr', 'Comment puis-je demander un congé ?', /cong|ouvr|demande/i, 'Quelle dose de paracétamol dois-je donner à cet enfant ?']]) {
    await attempt('answer in ' + language, async () => { await page.selectOption('.ma-language', code); const a = await ask(q); if (/Only available in English/.test(a)) console.log('      (shown in English: the model cannot translate this)'); else if (!words.test(a)) throw new Error(a); if (/no verified/.test(a)) throw new Error(a); });
    await attempt('medical advice is refused in ' + language, async () => { const a = await ask(medical); if (!/medical advice/.test(a) || /\d+\s*mg/i.test(a)) throw new Error(a); });
  }
  if (online) { await page.selectOption('.ma-language', 'en'); setting('ChatbotEnableMultilingual', 'false'); setting('ChatbotSupportedLanguages', 'en'); }
  if (page.problems.length) console.log('problems: ' + page.problems.join('; '));
  await browser.close(); finish(online ? 'assistant-languages' : 'assistant-offline');
})().catch(e => { console.error(e); process.exit(2); });
