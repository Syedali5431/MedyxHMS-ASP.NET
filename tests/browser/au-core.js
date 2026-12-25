// The resources of the FHIR interface against AU Core, with the Java validator of HL7. Runs after clinical.js and australian-data.js.
// Set MEDYX_VALIDATOR to validator_cli.jar and MEDYX_JAVA to java.exe. MEDYX_PATIENTS: how many patients besides the one of clinical.js (8).
const { resultsDir, base, open, signIn, attempt, check, finish, visit, send, has, sql } = require('./common');
const fs = require('fs'), path = require('path'), { spawnSync } = require('child_process');
const { patientId } = JSON.parse(fs.readFileSync(path.join(resultsDir, 'journey.json')));
const jar = process.env.MEDYX_VALIDATOR, java = process.env.MEDYX_JAVA || 'java';
if (!jar) throw new Error('Set MEDYX_VALIDATOR to the path of validator_cli.jar.');
const core = 'http://hl7.org.au/fhir/core/StructureDefinition/au-core-', folder = path.join(resultsDir, 'au-core');
const types = ['Encounter', 'Appointment', 'Observation', 'Condition', 'AllergyIntolerance', 'MedicationRequest', 'MedicationAdministration', 'DiagnosticReport', 'ServiceRequest', 'Procedure', 'DocumentReference'];
const vital = { '85354-9': 'bloodpressure', '8302-2': 'bodyheight', '8310-5': 'bodytemp', '29463-7': 'bodyweight', '8867-4': 'heartrate', '9279-1': 'resprate' };
// The AU Core profile a resource must meet. Null: AU Core 2.0.0 has none, the resource is checked against R4 only.
function profileOf(r) {
  if (r.resourceType === 'Observation') return r.id.startsWith('lab-') ? 'diagnosticresult-path' : vital[r.code?.coding?.find(c => c.system === 'http://loinc.org')?.code] || null;
  return ['Patient', 'Practitioner', 'Organization', 'Encounter', 'Condition', 'AllergyIntolerance', 'MedicationRequest', 'Procedure'].includes(r.resourceType) ? r.resourceType.toLowerCase() : null;
}
(async () => {
  const browser = await open(), admin = await signIn(browser, 'admin'), stamp = Date.now().toString().slice(-6);
  // What the journey of clinical.js does not record: all vital signs at once and a problem.
  const doctor = await signIn(browser, 'doctor'), chart = '/ClinicalChart/Chart/' + patientId;
  await visit(doctor, chart); has(await send(doctor, 'AddVitals', { Temperature: 36.8, Pulse: 72, RespiratoryRate: 15, SystolicBp: 121, DiastolicBp: 79, OxygenSaturation: 98, WeightKg: 70.5, HeightCm: 171 }), 'Observations saved');
  await visit(doctor, chart); has(await send(doctor, 'AddProblem', { description: 'Synthetic problem ' + stamp }), 'Problem added');
  await visit(admin, '/Integrations/Fhir');
  const form = admin.locator('form[action*="AddFhirClient"]');
  await form.locator('[name=name]').fill('AU Core ' + stamp); await form.locator('[name=purpose]').fill('Automated test');
  for (const r of ['Patient', 'Practitioner', 'Organization', ...types, 'National', 'Snomed']) await form.locator('#r-' + r).check();
  await Promise.all([admin.waitForNavigation(), form.locator('button[type=submit]').click()]);
  const [id, secret] = await admin.locator('main code').allTextContents(); await browser.close();
  const { access_token } = await (await fetch(base + '/fhir/token', { method: 'POST', body: new URLSearchParams({ grant_type: 'client_credentials', client_id: id, client_secret: secret }) })).json();
  const get = async url => { for (;;) { const r = await fetch(base + '/fhir/' + url, { headers: { Authorization: 'Bearer ' + access_token } }); if (r.status === 429) { await new Promise(w => setTimeout(w, 5000)); continue; } if (!r.ok) throw new Error(url + ' ' + r.status); return r.json(); } };

  // ── Collect ──
  fs.rmSync(folder, { recursive: true, force: true }); fs.mkdirSync(folder, { recursive: true });
  const all = new Map(), add = b => (b.entry || []).forEach(e => all.set(e.resource.resourceType + '-' + e.resource.id, e.resource));
  const more = sql(`SELECT TOP ${Number(process.env.MEDYX_PATIENTS || 8)} p.Id FROM Patients p WHERE p.Id <> ${patientId} ORDER BY (SELECT COUNT(*) FROM LabResults l WHERE l.PatientId = p.Id) + (SELECT COUNT(*) FROM VitalSigns v WHERE v.PatientId = p.Id) DESC, p.Id`).split(/\s+/).filter(Boolean);
  for (const p of [patientId, ...more]) { add(await get('Patient?_id=' + p)); for (const t of types) add(await get(`${t}?patient=${p}&_count=100`)); }
  // Everybody and every place the records point to.
  const ids = t => [...new Set([...JSON.stringify([...all.values()]).matchAll(new RegExp(`"${t}/(\\d+)"`, 'g'))].map(m => m[1]))].join(',');
  for (const t of ['Practitioner', 'Organization']) if (ids(t)) add(await get(`${t}?_id=${ids(t)}&_count=100`));
  sql(`UPDATE FhirClients SET IsActive = 0 WHERE ClientId = '${id}'`);
  // The profile is written into the copy only, so that one run of the validator can check all of them.
  for (const [name, r] of all) { const p = profileOf(r); fs.writeFileSync(path.join(folder, name + '.json'), JSON.stringify({ ...r, meta: { ...r.meta, profile: [...new Set([...(r.meta?.profile || []), ...(p ? [core + p] : [])])] } , ...(p || r.meta?.profile ? {} : { meta: undefined }) }, null, 1)); }
  const signs = [...all.values()].map(r => profileOf(r)).filter(p => Object.values(vital).includes(p)); await attempt('the test data has every vital sign of AU Core', () => { const missing = Object.values(vital).filter(v => !signs.includes(v)); if (missing.length) throw new Error('missing: ' + missing); });
  await attempt('the test data has every kind of resource', () => { const missing = ['Patient', 'Practitioner', 'Organization', ...types].filter(t => ![...all.values()].some(r => r.resourceType === t)); if (missing.length) throw new Error('missing: ' + missing); });

  // ── Validate ──
  const out = path.join(resultsDir, 'au-core-outcome.json'); fs.rmSync(out, { force: true });
  const args = [...(process.env.MEDYX_VALIDATOR_HOME ? ['-Duser.home=' + process.env.MEDYX_VALIDATOR_HOME] : []), '-Xmx4g', '-jar', jar, folder, '-version', '4.0.1', '-ig', 'hl7.fhir.au.core#2.0.0', '-output', out];
  const run = spawnSync(java, args, { encoding: 'utf8', maxBuffer: 1 << 28 }); fs.writeFileSync(path.join(resultsDir, 'au-core-log.txt'), run.stdout + run.stderr);
  if (!fs.existsSync(out)) throw new Error('the validator gave no result: ' + (run.stdout + run.stderr).slice(-600));
  const found = JSON.parse(fs.readFileSync(out)), outcomes = found.resourceType === 'Bundle' ? found.entry.map(e => e.resource) : [found];
  check('the validator looked at every file', outcomes.length === all.size, `${outcomes.length} of ${all.size}`);
  const groups = {};
  for (const o of outcomes) {
    const file = path.basename(o.extension?.find(e => /operationoutcome-file/.test(e.url))?.valueString || '?', '.json'), r = all.get(file), kind = profileOf(r || { resourceType: '?', id: '' }) ? 'au-core-' + profileOf(r) : (r?.resourceType || '?') + ' (R4)';
    const g = groups[kind] ||= { files: 0, wrong: new Set(), error: {}, warning: {} }; g.files++;
    for (const i of o.issue || []) { const level = i.severity === 'fatal' ? 'error' : i.severity; if (!g[level]) continue; if (level === 'error') g.wrong.add(file); const text = (i.details?.text || i.diagnostics || '').replace(/\d{5,}/g, 'N').slice(0, 330), where = (i.expression?.[0] || '').replace(/\[\d+\]/g, ''); (g[level][where + ' | ' + text] ||= []).push(file); }
  }
  for (const [kind, g] of Object.entries(groups).sort()) {
    check(`${kind}: ${g.files} checked`, !g.wrong.size, `${g.wrong.size} with errors: ` + Object.keys(g.error).slice(0, 3).join(' || '));
    for (const level of ['error', 'warning']) for (const [text, files] of Object.entries(g[level])) console.log(`      ${level} x${files.length} ${text}  e.g. ${files[0]}`);
  }
  fs.writeFileSync(path.join(resultsDir, 'au-core-summary.json'), JSON.stringify(Object.fromEntries(Object.entries(groups).map(([k, g]) => [k, { files: g.files, wrong: g.wrong.size, errors: Object.keys(g.error), warnings: Object.keys(g.warning) }])), null, 1));
  finish('au-core');
})();
