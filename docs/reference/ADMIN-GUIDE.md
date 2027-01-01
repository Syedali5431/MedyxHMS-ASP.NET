# Administrator guide

The step-by-step guide with pictures is [user-guides/role-administrator.md](../user-guides/role-administrator.md). Who sees which page: [Sidebar.md](Sidebar.md).

## Before going live

- The initial password of the SuperAdmin is changed and two-step sign-in is set up for every Admin and SuperAdmin. A published password is refused over the internet; change it on the server or in the hospital network.
- The folder `App_Data/keys` is in the backup, apart from the database. Without it, stored provider passwords and two-step keys must be set up again.
- The contact for the privacy policy is entered under **Set Up → Privacy**. See [Security and privacy in Australia](../SECURITY-AND-PRIVACY-AUSTRALIA.md).
- Test and demo accounts are removed, and `Seeding:DemoData` and `Seeding:UatAccounts` are off.
- Roles, hospitals and module switches are right for each person.
- E-mail, SMS and payment settings are tested with the hospital's own accounts.
- A backup was made **and restored** on another database.
- Triage categories, alert rules and specialist forms are approved by qualified clinical staff.

## An account for testers

`scripts/New-DemoAdmin.ps1 -Database <name> -Card <file outside the repository>` makes `demo.admin`: role Admin in all hospitals, not SuperAdmin. Licence, modules and SuperAdmin accounts stay closed for it.

1. Give the tester the address, the user name and the password from the file, not all in one message.
2. At the first sign-in the program shows a code for an authenticator app. The tester scans it and keeps the recovery codes.
3. For another tester, or after a lost phone, run the script with `-Reset`: new password, two-step sign-in set up again.
4. After the tests switch the account off under **System Management > User Management**.

An Admin sees and changes all records of the hospitals. Use the account only where the records are invented.

## Rules that always apply

- Approving a request opens the account at once. Rejecting needs a reason. Both are in the audit log.
- An Admin can set a new password for everybody except a SuperAdmin.
- Only a SuperAdmin loads a licence ([LICENCE-TOOL.md](LICENCE-TOOL.md)), switches modules and changes the assistant.
- Look at failed messages (**CMS > delivery log**) and at chart openings in an emergency (**Access review**) every week.
- Take a backup before every change of the database.
