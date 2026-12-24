// Backups on a schedule, their deletion, the message after a failure, and a real restore into a new database.
const fs = require('fs'), path = require('path'); const { execFileSync } = require('child_process');
const { open, signIn, attempt, finish, visit, send, has, sql, base, root } = require('./common');
const expect = (got, wanted, what = '') => { if (String(got) !== String(wanted)) throw new Error(`${what} expected ${wanted}, got ${got}`); };
const db = process.env.MEDYX_DB || 'MedyxHMS_Upgrade';
// The database server writes here too, so the folder lies outside the profile of the user.
const folder = process.env.MEDYX_BACKUP_FOLDER || path.resolve(root, '..', 'MedyxHMS-test-backups'), files = path.join(folder, 'files');
const q = s => s.replace(/'/g, "''"), wait = ms => new Promise(r => setTimeout(r, ms));
(async () => {
  fs.mkdirSync(files, { recursive: true });
  const browser = await open(), admin = await signIn(browser, 'superadmin');
  const saved = sql("SELECT STRING_AGG(CAST([Key] + CHAR(1) + ISNULL([Value], '') AS nvarchar(max)), CHAR(2)) FROM Settings WHERE Category = 'Backup' OR [Key] = 'Security:BackupFolder'");
  const hadFolder = sql("SELECT COUNT(*) FROM Settings WHERE [Key] = 'Security:BackupFolder'") !== '0';
  const first = Number(sql('SELECT ISNULL(MAX(Id), 0) FROM DatabaseBackups'));
  const place = async to => { await visit(admin, '/SecuritySettings'); await send(admin, 'SecuritySettings', { 'Policy.BackupFolder': to }); };
  const plan = more => visit(admin, '/SecuritySettings/Backups').then(() => send(admin, 'SaveSchedule', { repeat: 'Daily', at: '02:00', day: 'Sunday', keepDays: 30, filesFolder: files, ...more }));
  const minuteAgo = () => { const d = new Date(Date.now() - 60000); return d.toTimeString().slice(0, 5); };
  const run = async (count = 1) => { for (let i = 0; i < 100; i++) { const n = Number(sql(`SELECT COUNT(*) FROM DatabaseBackups WHERE Id > ${first} AND CreatedBy = 'Schedule' AND FileName LIKE '%.bak' AND CompletedAt IS NOT NULL AND Status <> 'Deleted' AND FileName NOT LIKE 'synthetic%'`)); if (n >= count) { await wait(3000); return; } await wait(1000); } throw new Error('the scheduled backup did not start'); };
  let bak, zip;
  try {
    await attempt('wrong values are refused', async () => { has(await plan({ filesFolder: 'backups' }), 'full path'); has(await plan({ filesFolder: path.join(root, 'wwwroot') }), 'outside'); });
    await attempt('only a SuperAdmin can open or change it', async () => { const p = await signIn(browser, 'admin'); await visit(p, '/SecuritySettings/Backups'); has(p.url(), 'AccessDenied'); await p.context().close(); });
    await attempt('the schedule is saved and the next time shown', async () => { await place(folder); has(await plan({}), 'saved'); has(await admin.locator('main').innerText(), '02:00'); expect(sql("SELECT [Value] FROM Settings WHERE [Key] = 'Backup:Repeat'"), 'Daily'); });
    // What an installation has collected over the weeks: three old scheduled ones and an old one made by hand.
    for (const [i, by] of ['Schedule', 'Schedule', 'Schedule', 'Schedule', 'superadmin'].entries()) { const f = path.join(folder, `synthetic${i}.bak`); fs.writeFileSync(f, 'synthetic'); sql(`INSERT INTO DatabaseBackups (DatabaseName, FileName, FilePath, StartedAt, CompletedAt, Status, Verified, Message, CreatedBy) VALUES ('${db}', 'synthetic${i}.bak', '${q(f)}', DATEADD(day, -${60 + i}, GETDATE()), GETDATE(), 'Succeeded', 1, 'Synthetic', '${by}')`); }
    await attempt('at the planned time database and files are saved and checked', async () => {
      sql(`UPDATE Settings SET [Value] = '${minuteAgo()}' WHERE [Key] = 'Backup:At'`); await run();
      bak = sql(`SELECT TOP 1 FilePath FROM DatabaseBackups WHERE Id > ${first} AND CreatedBy = 'Schedule' AND FileName LIKE '%.bak' AND FileName NOT LIKE 'synthetic%' AND Verified = 1 AND Status = 'Succeeded' ORDER BY Id DESC`);
      zip = sql(`SELECT TOP 1 FilePath FROM DatabaseBackups WHERE Id > ${first} AND CreatedBy = 'Schedule' AND FileName LIKE '%.zip' AND Verified = 1 AND Status = 'Succeeded' ORDER BY Id DESC`);
      if (!bak || !zip || !fs.existsSync(bak) || !fs.existsSync(zip)) throw new Error(`${bak} | ${zip}`);
    });
    await attempt('old scheduled backups are deleted, the newest three and those made by hand stay', async () => { expect([0, 1, 2, 3, 4].map(i => fs.existsSync(path.join(folder, `synthetic${i}.bak`)) ? 1 : 0).join(''), '11001'); });
    await attempt('the archive holds no key files', async () => { if (fs.readFileSync(zip).includes('App_Data/keys')) throw new Error('keys are in the archive'); });
    await attempt('it runs once, not every minute', async () => { await wait(65000); expect(sql(`SELECT COUNT(*) FROM DatabaseBackups WHERE Id > ${first} AND CreatedBy = 'Schedule' AND FileName LIKE '%.bak' AND FileName NOT LIKE 'synthetic%'`), 1); });
    await attempt('the backup is restored into a new database and is complete', async () => { const out = execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(root, 'scripts', 'Test-Restore.ps1'), '-BackupFile', bak, '-CompareWith', db, '-FilesArchive', zip], { encoding: 'utf8' }); console.log(out.trim().replace(/^/gm, '      ')); has(out, 'Restore test passed'); expect(sql("SELECT COUNT(*) FROM sys.databases WHERE name LIKE 'MedyxHMS_RestoreTest%'"), 0); });
    await attempt('a damaged backup file is recognised', async () => { const bad = path.join(folder, 'synthetic-damaged.bak'), b = fs.readFileSync(bak); b.fill(7, b.length >> 1, (b.length >> 1) + 5000); fs.writeFileSync(bad, b); let out = ''; try { out = execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(root, 'scripts', 'Test-Restore.ps1'), '-BackupFile', bad], { encoding: 'utf8' }); } catch (e) { out = e.stdout; } has(out, 'FAIL'); });
    await attempt('a failed backup is shown and every SuperAdmin gets a notice', async () => {
      await place('Q:\\not-there'); const before = sql("SELECT ISNULL(MAX(Id), 0) FROM SystemNotifications");
      sql(`UPDATE DatabaseBackups SET StartedAt = DATEADD(day, -1, StartedAt) WHERE Id > ${first} AND FileName NOT LIKE 'synthetic%'`); await run(2);
      expect(sql(`SELECT TOP 1 Status FROM DatabaseBackups WHERE FileName LIKE '%.bak' ORDER BY Id DESC`), 'Failed');
      if (Number(sql(`SELECT COUNT(*) FROM SystemNotifications WHERE Id > ${before} AND Type = 'Backup'`)) < 1) throw new Error('no notice'); await visit(admin, '/SecuritySettings/Backups'); has(await admin.locator('main').innerText(), 'last backup failed'); });
    await attempt('no script errors on the way', async () => { if (admin.problems.length) throw new Error(admin.problems.join('; ')); });
  } finally {
    for (const row of saved.split('\x02')) { const [k, v] = row.split('\x01'); if (k) sql(`UPDATE Settings SET [Value] = '${q(v || '')}' WHERE [Key] = '${k}'`); }
    if (!hadFolder) sql("UPDATE Settings SET [Value] = '' WHERE [Key] = 'Security:BackupFolder'");
    sql(`DELETE FROM DatabaseBackups WHERE Id > ${first}`);
    // Only what this test has written.
    for (const d of [files, folder]) for (const f of fs.readdirSync(d)) if (/^synthetic.*\.bak$/.test(f) || f.startsWith(db + '_')) try { fs.rmSync(path.join(d, f)); } catch { console.log('INFO  left behind: ' + f); }
    await browser.close();
  }
  finish('backups');
})();
