// Many people sign in at the same moment, as at the start of a shift. Nobody may get an error page, and every session is counted.
const { open, signIn, attempt, finish, sql } = require('./common');
const roles = ['doctor', 'doctor2', 'nurse', 'nurse2', 'pharmacist', 'lab', 'radiologist', 'pathologist', 'accountant', 'receptionist'];
(async () => {
  const browser = await open();
  for (let round = 1; round <= 3; round++) {
    await attempt(`round ${round}: ${roles.length} people sign in at once`, async () => {
      const since = sql('SELECT CONVERT(varchar(30), SYSUTCDATETIME(), 126)').slice(0, 23);
      const pages = await Promise.all(roles.map(r => signIn(browser, r)));
      const problems = pages.flatMap(p => p.problems); if (problems.length) throw new Error(problems.join(' ; '));
      const counted = sql(`SELECT COUNT(DISTINCT s.UserId) FROM UserSessions s JOIN AspNetUsers u ON u.Id = s.UserId WHERE u.Email IN (${roles.map(r => `'${r}.uat@hospital.com'`).join(',')}) AND s.IsActive = 1 AND s.LoginAtUtc >= '${since}'`);
      if (Number(counted) !== roles.length) throw new Error(`${counted} sessions counted`);
      for (const p of pages) await p.context().close();
    });
  }
  await attempt('one person signs in on four devices at once', async () => {
    const pages = await Promise.all([1, 2, 3, 4].map(() => signIn(browser, 'nurse')));
    const problems = pages.flatMap(p => p.problems); if (problems.length) throw new Error(problems.join(' ; '));
    for (const p of pages) await p.context().close();
  });
  await browser.close(); finish('sign-in-together');
})();
