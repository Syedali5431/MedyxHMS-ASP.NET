// Lets a local model write questions about every help topic, so that the assistant is measured with words its authors did not choose.
//   node tests/assistant/generate-questions.js > tests/assistant/generated.txt
const fs = require('fs'), path = require('path'), root = path.join(__dirname, '..', '..', 'Help', 'topics'), model = process.env.MEDYX_LIVE_MODEL || 'qwen2.5:7b';
const people = ['a nurse in a hurry', 'a receptionist on the first day', 'a doctor who hates computers', 'a hospital administrator', 'somebody whose first language is not English', 'an older employee who writes full sentences'];
(async () => {
  const topics = fs.readdirSync(root).sort().flatMap(f => fs.readFileSync(path.join(root, f), 'utf8').replace(/\r/g, '').split(/^## /m).slice(1).map(b => { const [title, meta, ...body] = b.split('\n'); return { title, meta, body: body.join('\n').slice(0, 700) }; })).filter(t => !/button:/.test(t.meta));
  let n = 0;
  for (const patient of [false, true]) {
    console.log(patient ? '#Patient' : '#Admin');
    for (const t of topics.filter(t => /for: Patient/.test(t.meta) === patient)) {
      const who = patient ? 'a patient who uses the website of the hospital' : people[n % people.length];
      const r = await (await fetch('http://127.0.0.1:11434/api/chat', { method: 'POST', body: JSON.stringify({ model, stream: false, options: { temperature: 0.9, seed: 1000 + n++ }, format: { type: 'object', properties: { questions: { type: 'array', items: { type: 'string' }, minItems: 2, maxItems: 2 } }, required: ['questions'] }, messages: [{ role: 'user', content: `You are ${who}. You use a hospital software and have this situation, which the manual describes so:\n"${t.title}"\n${t.body}\n\nWrite two different short messages (3 to 16 words) that you type into the help chat to find this out. Use your own everyday words. Do not copy the sentence in quotation marks.` }] }) })).json();
      for (const q of JSON.parse(r.message.content).questions) console.log(`${t.title}|generated|${q.replace(/[|\n]/g, ' ').trim()}`);
    }
  }
})();
