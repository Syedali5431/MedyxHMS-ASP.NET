// People of one hospital send every saving action with the numbers of records of the other hospitals. Afterwards no record of those
// hospitals, and nothing that belongs to one (beds of a ward, lines of a bill), may be different. Use a copy made for this test.
//   MEDYX_INVENTORY=... dotnet test --filter PageInventory writes the list of addresses     ONLY=Billing     some addresses
const fs = require('fs'), path = require('path');
const { base, resultsDir, open, signIn, check, finish, visit, sql } = require('./common');
const never = /Logout|MFA|RecoveryCodes|ForgotPassword|ForceChange|ChangePassword|ResetPassword|DisableTwoFactor|\/Backup|\/License|ModuleManagement|\/Hospital\/Switch|\/Account\/|DeleteAll|MarkUserInactive|SecuritySettings|\/MyDevices/i;
const ROLES = { admin: 'Admin', doctor: 'Doctor', nurse: 'Nurse', pharmacist: 'Pharmacist', lab: 'LabTechnician', pathologist: 'Pathologist', radiologist: 'Radiologist', accountant: 'Accountant', receptionist: 'Receptionist' };
const list = JSON.parse(fs.readFileSync(path.join(resultsDir, 'inventory.json'), 'utf8')).filter(e => e.Method === 'POST' && !e.Area && !never.test(e.Route) && !/\/api\/|\/fhir|Gateway/i.test(e.Route) && (!process.env.ONLY || e.Route.includes(process.env.ONLY)));
// The second person tries as well when the action is open to several roles: some rules are written for one of them only.
const who = e => { const may = Object.keys(ROLES).filter(r => e.Roles.every(l => l.includes(ROLES[r]))); return may.length > 1 ? [may[0], may[may.length > 2 ? 1 : may.length - 1]] : may; };
const HOME = 1, plain = "TYPE_NAME(c.user_type_id) NOT IN ('xml','text','ntext','image','varbinary','timestamp','geography')";
(async () => {
  const columns = {}; for (const l of sql(`SET NOCOUNT ON; SELECT t.name + '|' + c.name FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id WHERE ${plain} ORDER BY t.name, c.column_id`).split('\n')) { const [t, c] = l.trim().split('|'); if (c) (columns[t] ??= []).push(c); }
  const of_ = t => columns[t].map(c => `x.[${c}]`).join(','), scoped = Object.keys(columns).filter(t => columns[t].includes('HospitalId')), own = scoped.map(t => [t, of_(t)]);
  const below = sql("SET NOCOUNT ON; SELECT CONCAT(OBJECT_NAME(k.parent_object_id), '|', COL_NAME(k.parent_object_id, k.parent_column_id), '|', OBJECT_NAME(k.referenced_object_id)) FROM sys.foreign_key_columns k").split('\n').map(l => l.trim().split('|')).filter(([t, , p]) => p && scoped.includes(p) && !scoped.includes(t)).map(x => [...x, of_(x[0])]);
  // The program itself adds new results of every hospital to the review lists once a minute: only the rows from before the test count there.
  // It also reminds by itself of home medicines that nobody compared within a day; that one kind of new alert is left out, every other counts.
  const begun = sql("SET NOCOUNT ON; SELECT CONVERT(varchar(23), SYSDATETIME(), 126)").trim();
  // Marks of use (who was online when) and the group's own accounts are not records of a hospital.
  const skip = /^(UserHospitalAccesses|MobileSessions|FhirClients|FhirAppSessions)$/;
  const parts = [...own.filter(([t]) => !skip.test(t)).map(([t, c]) => `SELECT '${t}' AS T, COUNT(*) AS N, CHECKSUM_AGG(BINARY_CHECKSUM(${c})) AS S FROM [${t}] x WHERE x.HospitalId <> ${HOME}${t === 'ResultReviews' ? ` AND x.CreatedAt < '${begun}'` : t === 'ClinicalAlerts' ? ` AND NOT (x.RaisedAt >= '${begun}' AND x.AlertType = 'Medicines not compared')` : ''}`),
    ...below.filter(([t, , p]) => !skip.test(t) && !skip.test(p)).map(([t, f, p, c]) => `SELECT '${t} of ${p}', COUNT(*), CHECKSUM_AGG(BINARY_CHECKSUM(${c})) FROM [${t}] x JOIN [${p}] p ON p.Id = x.[${f}] WHERE p.HospitalId <> ${HOME}`)];
  const query = path.join(resultsDir, 'foreign-records.sql'); fs.writeFileSync(query, "SET NOCOUNT ON; SELECT CONCAT(T, '=', N, '/', S) FROM (" + parts.join('\n UNION ALL ') + ') a');
  // From a file: the question is too long for a command line.
  const state = () => Object.fromEntries(require('child_process').execFileSync('sqlcmd', ['-S', process.env.MEDYX_SQL || '.\\SQLEXPRESS', '-E', '-C', '-b', '-h', '-1', '-W', '-d', process.env.MEDYX_DB, '-i', query], { encoding: 'utf8' }).split('\n').map(l => l.trim().split('=')).filter(x => x[1]));
  const ids = new Set(), filled = []; for (const [t] of own) { const x = sql(`SET NOCOUNT ON; SELECT TOP 1 Id FROM [${t}] WHERE HospitalId <> ${HOME} ORDER BY Id DESC`).trim(); if (/^\d+$/.test(x)) { ids.add(x); filled.push(t); } }
  for (const [t, f, p] of below) { if (sql(`SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('${t}') AND name = 'Id' AND TYPE_NAME(user_type_id) = 'int'`).trim() !== '1') continue; const x = sql(`SET NOCOUNT ON; SELECT TOP 1 x.Id FROM [${t}] x JOIN [${p}] p ON p.Id = x.[${f}] WHERE p.HospitalId <> ${HOME} ORDER BY x.Id DESC`).trim(); if (/^\d+$/.test(x)) { ids.add(x); filled.push(t); } }
  const browser = await open(), pages = {}, token = {}; for (const r of Object.keys(ROLES)) { pages[r] = await signIn(browser, r); await visit(pages[r], '/Account/Profile'); token[r] = await pages[r].locator('[name=__RequestVerificationToken]').first().inputValue(); }
  console.log(`${list.length} saving actions, ${ids.size} numbers from ${filled.length} kinds of records, ${parts.length} sums compared`);
  let before = state(), sent = 0, taken = 0; const bad = [], kind = { text: 'Synthetic', number: '1', time: '10:00', bool: 'true' }, today = new Date().toISOString().slice(0, 10);
  for (const e of list) {
    for (const r of who(e)) await Promise.all([0, 1, 2, 3].map(async lane => {
      for (const id of [...ids].filter((_, i) => i % 4 === lane)) {
        const form = { __RequestVerificationToken: token[r] }; for (const f of e.Fields) { const [n, k] = f.split(':'); if (k === 'file') continue; form[n] = k === 'whole' ? (/id$/i.test(n) ? id : '1') : k === 'date' ? today : kind[k] ?? ''; }
        const url = e.Route.replace(/\{(\w+)[^}]*\}/g, id) + (e.Fields.some(f => /^id:whole$/i.test(f)) && !/\{id/.test(e.Route) ? '/' + id : '');
        for (let i = 0; i < 40; i++) { const x = await pages[r].request.post(base + url, { form, maxRedirects: 0, timeout: 60000 }).catch(() => null); if (x?.status() === 429) { await pages[r].waitForTimeout(2000); continue; } sent++; if (x && x.status() < 400) taken++; if (x && x.status() >= 500) bad.push(`${e.Route} (${r}, ${id}): HTTP ${x.status()}`); break; }
      }
    }));
    const now = state(), changed = Object.keys(now).filter(t => now[t] !== before[t]); if (changed.length) bad.push(`${e.Route} (${who(e).join(', ')}) changed ${changed.map(t => `${t} ${before[t]} -> ${now[t]}`).join('; ')}`); before = now;
  }
  // The wrong passwords it sent to the pages that ask for a signature have locked accounts, as they should. The next test needs them.
  sql("UPDATE AspNetUsers SET AccessFailedCount = 0, LockoutEnd = NULL WHERE UserName LIKE '%.uat'");
  await browser.close(); for (const b of bad) console.log('  ' + b); fs.writeFileSync(path.join(resultsDir, 'foreign-records-faults.json'), JSON.stringify(bad, null, 1));
  check(`${list.length} saving actions with numbers of other hospitals (${sent} requests): no record of another hospital is changed`, !bad.length && ids.size > 20 && taken > 0, bad.length + ' findings'); finish('foreign-records');
})().catch(e => { console.error(e); process.exit(2); });
