// Scheduled reports: made by an administrator, produced by the server, kept in an archive only the owner and SuperAdmins see.
const fs = require('fs'), path = require('path');
const { base, open, signIn, attempt, check, finish, visit, sql, root } = require('./common');

(async () => {
  const browser = await open(), admin = await signIn(browser, 'admin'), accountant = await signIn(browser, 'accountant'), name = 'Synthetic schedule ' + Date.now();
  let id, report;
  for (const pattern of ['Daily', 'Weekly', 'Monthly', 'Quarterly', 'Yearly']) await attempt(`schedules a ${pattern.toLowerCase()} report`, async () => {
    await visit(admin, '/Report/ScheduleReport');
    await admin.fill('[name=ReportName]', name + ' ' + pattern); await admin.selectOption('[name=ReportType]', 'Financial'); await admin.selectOption('[name=RecurrencePattern]', pattern);
    await Promise.all([admin.waitForNavigation(), admin.getByRole('button', { name: 'Create Schedule' }).click()]);
    if (!(await admin.locator('table').innerText()).includes(name + ' ' + pattern)) throw new Error((await admin.locator('main').innerText()).slice(0, 200));
  });
  await attempt('the server produces it when it is due', async () => {
    await visit(admin, '/Report/GeneratedReports'); // the list was open shortly before: the new report must appear all the same
    id = sql(`SELECT Id FROM ReportSchedules WHERE ReportName='${name} Monthly'`).trim(); sql(`UPDATE ReportSchedules SET NextRunDate=DATEADD(MINUTE,-1,GETDATE()) WHERE Id=${id}`);
    for (let i = 0; i < 40 && !report; i++) { await admin.waitForTimeout(3000); report = sql(`SELECT Id FROM GeneratedReports WHERE ReportName='${name} Monthly'`).trim(); }
    if (!report) throw new Error('nothing after two minutes'); if (sql(`SELECT CASE WHEN NextRunDate>GETDATE() AND LastRunDate IS NOT NULL THEN 1 ELSE 0 END FROM ReportSchedules WHERE Id=${id}`).trim() !== '1') throw new Error('the next date is not set');
  });
  await attempt('the owner is told and downloads the PDF', async () => {
    await visit(admin, '/Report/GeneratedReports'); const href = await admin.locator('tr', { hasText: name }).getByRole('link', { name: 'Download' }).getAttribute('href');
    const r = await admin.request.get(base + href); if (r.status() !== 200 || (await r.body()).subarray(0, 4).toString() !== '%PDF') throw new Error(r.status() + ' no PDF');
    if (sql(`SELECT COUNT(*) FROM SystemNotifications WHERE RelatedEntityType='GeneratedReport' AND RelatedEntityId='${report}'`).trim() !== '1') throw new Error('no notice');
  });
  await attempt('others cannot download it', async () => {
    const r = await accountant.request.get(`${base}/Report/DownloadReport/${report}`); if ((r.headers()['content-type'] || '').includes('pdf')) throw new Error('downloaded');
    sql(`UPDATE GeneratedReports SET GeneratedBy=(SELECT Id FROM AspNetUsers WHERE Email='doctor.uat@hospital.com') WHERE Id=${report}`);
    const x = await admin.request.get(`${base}/Report/DownloadReport/${report}`); if (x.status() !== 404) throw new Error('an administrator read the report of somebody else');
    sql(`UPDATE GeneratedReports SET GeneratedBy=(SELECT Id FROM AspNetUsers WHERE Email='admin.uat@hospital.com') WHERE Id=${report}`);
  });
  await attempt('a file path that is sent along is ignored', async () => {
    const victim = path.join(root, 'App_Data', 'must-stay.txt'); fs.writeFileSync(victim, 'x');
    try {
      await visit(admin, '/Report/EditReport/' + report);
      await admin.locator('form', { has: admin.locator('[name=ReportName]') }).evaluate((f, p) => { for (const [n, v] of [['FilePath', p], ['GeneratedBy', 'x']]) { const i = document.createElement('input'); i.name = n; i.value = v; i.type = 'hidden'; f.append(i); } }, victim);
      await Promise.all([admin.waitForNavigation(), admin.locator('form:has([name=ReportName]) button[type=submit]').click()]);
      admin.on('dialog', d => d.accept().catch(() => {}));
      await visit(admin, '/Report/GeneratedReports'); await Promise.all([admin.waitForNavigation(), admin.locator('tr', { hasText: name }).getByRole('button', { name: 'Delete' }).click()]);
      if (sql(`SELECT COUNT(*) FROM GeneratedReports WHERE Id=${report}`).trim() !== '0') throw new Error('not deleted'); if (!fs.existsSync(victim)) throw new Error('another file was deleted');
      if (fs.existsSync(path.join(root, 'App_Data', 'GeneratedReports', report + '.pdf'))) throw new Error('the PDF was left behind');
    } finally { fs.rmSync(victim, { force: true }); }
  });
  sql(`DELETE FROM ReportSchedules WHERE ReportName LIKE '${name}%'`);
  check('no script or server errors', !admin.problems.length, [...new Set(admin.problems)].join('; '));
  await browser.close(); finish('reports');
})().catch(e => { console.error(e); process.exit(2); });
