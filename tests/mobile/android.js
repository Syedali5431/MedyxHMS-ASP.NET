// Uses the real app on an Android phone or emulator: taps, types and reads the screen through adb.
//   ADB=<path of adb> MEDYX_URL=http://localhost:5602 MEDYX_DB=<test database> node tests/mobile/android.js
// The debug build must be installed. The phone reaches the test server as "localhost" over the cable (adb reverse).
const { execFileSync } = require('child_process'), fs = require('fs'), path = require('path');
const { attempt, finish, sql, password } = require('../browser/common');
const port = new URL(process.env.MEDYX_URL).port, server = 'localhost:' + port, pack = 'com.medyx.hms';
const out = process.env.MEDYX_SHOTS || path.join(__dirname, 'results'); fs.mkdirSync(out, { recursive: true });
const adb = (...a) => execFileSync(process.env.ADB || 'adb', a, { maxBuffer: 5e7 });
const shell = (...a) => adb('shell', ...a).toString(), pause = ms => new Promise(r => setTimeout(r, ms));
const only = process.env.ONLY;

const screen = () => {
  let xml = ''; for (let i = 0; i < 4 && !xml.includes('<node'); i++) try { xml = adb('exec-out', 'uiautomator', 'dump', '/dev/tty').toString(); } catch { }
  return [...xml.matchAll(/<node [^>]*>/g)].map(m => { const g = n => (m[0].match(new RegExp(` ${n}="([^"]*)"`)) || [])[1]?.replace(/&#10;/g, '\n').replace(/&quot;/g, '"').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&') || ''; const b = g('bounds').match(/\d+/g).map(Number); return { text: g('text'), hint: g('hint'), desc: g('content-desc'), type: g('class'), secret: g('password') === 'true', x: (b[0] + b[2]) / 2, y: (b[1] + b[3]) / 2, h: b[3] - b[1] }; }).filter(n => n.h > 0);
};
const words = s => s.map(n => n.text || n.desc).filter(Boolean).join('\n');
const find = (s, what) => s.find(n => n.text === what) || s.find(n => n.desc === what || n.hint === what) || s.find(n => (n.text + '\n' + n.desc).includes(what));
const wait = async (what, seconds = 25) => { let s; for (const end = Date.now() + seconds * 1000; Date.now() < end; await pause(300)) { s = screen(); if (find(s, what)) return s; } throw new Error(`"${what}" did not appear. Screen: ${words(s).slice(0, 400)}`); };
const swipe = down => shell('input', 'swipe', '360', down ? '950' : '400', '360', down ? '400' : '950', '300');
const seek = async what => { for (let i = 0; i < 9; i++) { const s = screen(), n = find(s, what); if (n && n.y > 130 && n.y < 1230) return n; swipe(true); await pause(500); } throw new Error(`"${what}" was not found. Screen: ${words(screen()).slice(0, 400)}`); };
const tap = async what => { const n = await seek(what); shell('input', 'tap', String(n.x), String(n.y)); await pause(700); };
// Android reads a filled field as "label, value".
const named = label => n => n.type.endsWith('EditText') && [n.hint, n.desc, n.text].some(t => t === label || t.startsWith(label + ', '));
const field = label => screen().find(named(label));
const value = (n, label) => n.text.startsWith(label + ', ') ? n.text.slice(label.length + 2) : n.text;
// A busy emulator loses keys, so what arrived is compared and typed again if needed.
const fill = async (label, text) => { for (let i = 0; i < 4; i++) { const now = field(label); if (now && !now.secret && value(now, label) === text) return; await typeInto(label, text); await pause(500 + 500 * i); const n = field(label); if (n && (n.secret ? value(n, label).length === text.length : value(n, label) === text)) return; } const last = field(label); throw new Error(`"${label}" did not take the text: ${last && !last.secret ? last.text : last ? 'length ' + last.text.length : 'no field'}`); };
const typeInto = async (label, text) => { const s = screen(), n = s.find(named(label)); if (!n) throw new Error(`field ${label} not found: ${words(s)}`); shell('input', 'tap', String(n.x), String(n.y)); await pause(400); shell('input', 'keyevent', '123'); shell('input', 'keyevent', ...Array(45).fill('67')); shell('input', 'text', `'${text.replace(/ /g, '%s').replace(/'/g, "'\\''")}'`); shell('input', 'keyevent', '111'); await pause(300); };
const back = async () => { shell('input', 'keyevent', '4'); await pause(800); };
const shot = name => fs.writeFileSync(path.join(out, name + '.png'), adb('exec-out', 'screencap', '-p'));
const start = async fresh => { shell('am', 'force-stop', pack); if (fresh) shell('pm', 'clear', pack); await pause(4000); /* Android first closes the old task; a new start in that moment is killed with it */ shell('monkey', '-p', pack, '-c', 'android.intent.category.LAUNCHER', '1', '>/dev/null', '2>&1'); await wait('Sign in', 60); };
const enter = async (user, pass = password) => { await fill('Address of the hospital', server); await fill('User name or e-mail', user); await fill('Password', pass); await fill('Address of the hospital', server); await fill('User name or e-mail', user); await tapButton('Sign in'); };
// The keyboard would lie over the button.
const hideKeyboard = async () => { for (let i = 0; i < 5 && /mInputShown=true/.test(adb('shell', 'dumpsys', 'input_method').toString()); i++) { shell('input', 'keyevent', '111'); await pause(600); if (i > 1) { shell('input', 'keyevent', '4'); await pause(600); } } };
const tapButton = async what => { await hideKeyboard(); const n = screen().find(n => n.type.endsWith('Button') && n.text === what); if (!n) return tap(what); shell('input', 'tap', String(n.x), String(n.y)); await pause(700); };
const mail = r => r + '.uat@hospital.com';
const lines = s => words(s);
const has = (text, part) => { if (!text.includes(part)) throw new Error(`"${part}" is missing in: ${text.slice(0, 500)}`); };

(async () => {
  const saved = sql("SELECT [Value] FROM Settings WHERE [Key] = 'Mobile:Enabled'"), stamp = Date.now().toString().slice(-6);
  sql("UPDATE Settings SET [Value] = 'true' WHERE [Key] = 'Mobile:Enabled'");
  adb('reverse', 'tcp:' + port, 'tcp:' + port);
  const id = r => sql(`SELECT Id FROM AspNetUsers WHERE Email = '${mail(r)}'`), pid = sql(`SELECT Id FROM Patients WHERE UserId = '${id('patient')}'`);
  try {
    if (only !== 'staff') { if (only !== 'patient-2') {
      await attempt('the app starts with the sign-in page', async () => { await start(true); shot('mobile-01-sign-in'); });
      await attempt('an insecure address is refused', async () => { await fill('Address of the hospital', 'http://medyx.example'); await fill('User name or e-mail', 'x'); await fill('Password', 'x'); await tapButton('Sign in'); await wait('Enter the address of the hospital'); });
      await attempt('a wrong password is explained', async () => { await enter('nobody' + stamp, 'wrong'); await wait('wrong'); shot('mobile-02-wrong-password'); });
      await attempt('a patient signs in', async () => { await enter(mail('patient')); await wait('Test results', 40); shot('mobile-03-patient-home'); });
      for (const [button, table, name] of [['Test results', '', '05-results'], ['Prescriptions', '', '06-prescriptions'], ['Medical records', '', '07-records'], ['Bills', '', '08-bills'], ['Payments', '', '09-payments'], ['My details', 'Patient number', '10-details'], ['My devices', 'This device', '12-devices']])
        await attempt(`the page ${button} opens with data`, async () => { await tap(button); await pause(1500); const s = table ? await wait(table) : screen(); if (/reached|problem|no right/i.test(words(s))) throw new Error(words(s)); shot('mobile-' + name); await back(); await wait('MedyxHMS'); });
      } else await attempt('a patient signs in', async () => { await start(true); await enter(mail('patient')); await wait('Test results', 40); });
      if (only !== 'patient-1') {
      await attempt('a patient asks for an appointment', async () => {
        while (!find(screen(), 'Next appointment') && !find(screen(), 'No appointment')) { swipe(false); await pause(500); }
        await tap('Appointments'); await tap('Ask for an appointment'); await wait('Reason of the visit'); await pause(1000);
        await tapButton('Send the request'); await wait('Choose a hospital and a doctor');
        const pick = async label => { const n = screen().find(n => n.type.endsWith('EditText') && (n.hint === label || n.text === label || n.desc === label)); shell('input', 'tap', String(n.x), String(n.y)); await pause(1000); const first = screen().find(n => n.type.endsWith('TextView') && n.text !== label && n.text); shell('input', 'tap', String(first.x), String(first.y)); await pause(800); };
        if (screen().some(n => n.hint === 'Hospital' || n.text === 'Hospital')) await pick('Hospital'); await pick('Doctor');
        await fill('Reason of the visit', 'Synthetic ' + stamp); shot('mobile-11-booking'); await tapButton('Send the request'); await wait('Request sent'); await tap('OK');
        if (sql(`SELECT COUNT(*) FROM Appointments WHERE PatientId = ${pid} AND Status = 'Pending' AND Symptoms LIKE '%Synthetic ${stamp}%'`) !== '1') throw new Error('not in the database'); shot('mobile-04-appointments'); await seek('Synthetic ' + stamp); await back(); });
      await attempt('only the key and the address are on the phone, encrypted', async () => { const files = shell('run-as', pack, 'find', '/data/data/' + pack, '-type', 'f'); const texts = files.split('\n').map(f => f.trim()).filter(f => /shared_prefs|\/files\/(?!\.__override__)|databases/.test(f) && !/\.(dll|so|dex)$/.test(f)); let all = ''; for (const f of texts) try { all += adb('exec-out', 'run-as', pack, 'cat', f).toString('latin1'); } catch { } for (const secret of [password, mail('patient'), stamp, sql(`SELECT LastName FROM Patients WHERE Id = ${pid}`)]) if (all.includes(secret)) throw new Error('readable on the phone'); });
      await attempt('after a restart the password is needed', async () => { await start(false); if (find(screen(), 'Test results')) throw new Error('open without a password'); });
      await attempt('without a connection the app says so', async () => { adb('reverse', '--remove', 'tcp:' + port); try { await enter(mail('patient')); await wait('cannot be reached'); shot('mobile-13-offline'); } finally { adb('reverse', 'tcp:' + port, 'tcp:' + port); } });
      }
    }
    if (!only || only === 'staff') {
      const stay = sql("SELECT TOP 1 CONCAT(Id, '|', PatientId) FROM IPDAdmissions WHERE Status = 'Admitted' AND HospitalId = 1 ORDER BY Id").split('|');
      const as = sql(`INSERT INTO NurseAssignments (IPDAdmissionId, NurseUserId, NurseName, ShiftDate, ShiftName, AssignedBy, AssignedAt) VALUES (${stay[0]}, '${id('nurse')}', 'nurse', CAST(GETDATE() AS date), 'M${stamp}', 'test', GETDATE()); SELECT SCOPE_IDENTITY()`);
      const task = sql(`INSERT INTO CareTasks (HospitalId, PatientId, EncounterType, EncounterId, Title, DueAt, Priority, Status, CreatedBy, CreatedDate, CompletedBy, Outcome) VALUES (1, ${stay[1]}, 'IPD', ${stay[0]}, 'Synthetic round ${stamp}', DATEADD(day, -400, GETDATE()), 'Routine', 'Pending', 'test', GETDATE(), '', ''); SELECT SCOPE_IDENTITY()`);
      try {
        await attempt('a nurse signs in', async () => { await start(true); await enter(mail('nurse')); await wait('My tasks', 40); shot('mobile-20-staff-home'); });
        await attempt('the nurse opens an assigned patient', async () => { await tap('My patients'); const name = sql(`SELECT LastName FROM Patients WHERE Id = ${stay[1]}`); await wait(name); shot('mobile-21-my-patients'); await tap(name); await wait('Allergies'); shot('mobile-22-patient'); await back(); await back(); });
        await attempt('the nurse finishes a task', async () => { await tap('My tasks'); await tap('Synthetic round ' + stamp); await wait('Not done, with a reason'); shot('mobile-23-task'); await tap('Done'); await wait('Note (may stay empty)'); await tap('OK'); await pause(2000); if (sql(`SELECT Status FROM CareTasks WHERE Id = ${task}`) !== 'Done') throw new Error('not saved'); await back(); });
        await attempt('the nurse finds a patient', async () => { await tap('Find a patient'); const name = sql(`SELECT LastName FROM Patients WHERE Id = ${stay[1]}`); await fill('Name, number or phone', name); await tapButton('Search'); await wait('·'); shot('mobile-24-search'); await back(); });
        await attempt('shifts open', async () => { await tap('Shifts'); await pause(1500); shot('mobile-25-shifts'); await back(); });
        await attempt('the nurse writes to the doctor', async () => { await tap('Messages'); await tap('Write a message'); await fill('Name of the colleague', 'doctor'); await tapButton('Find'); await pause(1500); const b = screen().find(n => n.type.endsWith('Button') && !['Find', 'Send'].includes(n.text) && n.text); if (!b) throw new Error('nobody found'); shell('input', 'tap', String(b.x), String(b.y)); await pause(600); await fill('Subject', 'Synthetic ' + stamp); await fill('Message', 'Hello from the app'); shot('mobile-26-message'); await tapButton('Send'); await wait('Write a message'); if (sql(`SELECT COUNT(*) FROM InternalMessages WHERE Subject = 'Synthetic ${stamp}' AND SenderId = '${id('nurse')}'`) !== '1') throw new Error('not in the database'); await back(); });
        await attempt('a device signed out by the hospital returns to the sign-in page', async () => { sql(`UPDATE MobileSessions SET EndedAt = GETDATE() WHERE UserId = '${id('nurse')}' AND EndedAt IS NULL`); await tap('My tasks'); await wait('Please sign in again'); });
        await attempt('signing out ends the session at the hospital', async () => { await enter(mail('nurse')); await wait('My tasks', 40); await tap('Sign out'); await wait('Address of the hospital'); await pause(1000); if (sql(`SELECT COUNT(*) FROM MobileSessions WHERE UserId = '${id('nurse')}' AND EndedAt IS NULL`) !== '0') throw new Error('still open'); });
      } finally { sql(`DELETE FROM CareTasks WHERE Id = ${task}; DELETE FROM NurseAssignments WHERE Id = ${as}; DELETE FROM InternalMessages WHERE Subject = 'Synthetic ${stamp}'`); }
    }
  } finally { sql(`UPDATE Settings SET [Value] = '${saved}' WHERE [Key] = 'Mobile:Enabled'; DELETE FROM Appointments WHERE PatientId = ${pid} AND Symptoms LIKE '%Synthetic ${stamp}%'`); }
  finish('mobile-app');
})();
