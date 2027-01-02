# Deployment Runbook

> Last updated: 2026-12-26

## Purpose

This document covers the remaining Step 5.2 deployment-planning tasks:

- database migration execution plan
- cutover strategy
- rollback plan

## Pre-Deployment Checklist

- Confirm production appsettings and secrets are environment-specific.
- Confirm SQL Server target instance, credentials, backup path, and restore rights.
- Confirm the application build is green and automated tests are passing.
- Confirm required storage paths, logging paths, and write permissions exist.
- Confirm email/SMS providers are configured for production-safe use.
- Confirm support contacts and on-call ownership for cutover day.

## Database Migration Execution Plan

1. Take a verified backup/snapshot of the target SQL Server instance.
2. Restore or create the target `MedyxHMS` database on the production SQL Server instance. For a new installation `scripts/New-Database.sql` creates all 229 tables; a test database gets its own name with `scripts/Create-Database.ps1`. Never change the database name with "replace all" in the script: the product name of the licence would change too and the licence would be refused.
3. Execute the migrated schema/data script or restore the approved `.bak` artifact.
4. Run `scripts/Validate-DatabaseDeployment.ps1` to check the schema.
5. Compare record counts with the approved source snapshot (the evidence of April 2026 is in `docs/migration-evidence`).
6. Resolve any integrity or count mismatches before enabling user traffic.
7. Update the ASPNET `DefaultConnection` to the final production database target.
8. Run application startup validation and confirm seeding completes without constraint violations.

## Upgrade of an existing installation (December 2026)

This version adds 39 tables and 7 modules. It changes no existing table content.

1. Take a full backup and test that it can be restored: `BACKUP DATABASE [MedyxHMS] TO DISK = N'...' WITH COPY_ONLY, CHECKSUM`, then restore it under another name.
2. Start the new version once against that copy: `scripts\Start-TestCopy.ps1`. It refuses the name `MedyxHMS`.
3. Sign in to the copy with each role and go through the smoke checklist.
4. Stop the live application, publish the new files, keep `appsettings.json` (or its replacement by environment variables), `MedyxHMS.lic`, `App_Data` and `wwwroot/uploads`.
5. Start it. `Services/Clinical/ClinicalSchema.cs` creates the missing tables. The database account needs the right to create tables for this first start.
6. Check **Module Management**: Emergency, Nursing, Electronic Health Record, Roster, Procurement, Specialist Services and Quality are new. Switch off what the hospital does not use.
7. Clinical set-up before use with patients: triage categories, alert rules and specialist forms must be entered and approved by qualified staff. Nothing medical is supplied.

**Going back:** the old version ignores the new tables. Publish the old files again. Records made in the new modules stay in the database. Since 21 December 2026 two-step keys and provider passwords are encrypted, and older versions cannot read them: after going back, two-step sign-in must be set up again and the provider passwords entered again. Restore the backup only if you accept losing everything entered since.

**Licence:** existing licences stay valid. The new modules are covered by the module they extend (`ModuleEntitlementMiddleware.LicensedThrough`), so the vendor tool MedyxHMS-Lic needs no change.

## Upgrade to version 2.1

The same steps. This version adds tables for medicine reference, rule versions, FHIR, analysers, video, payments and claim files, and nine indexes; 179 tables afterwards. It changes no existing table content. All new links are off until they are set up.

Afterwards:

1. Accounts that came from sign-up requests in an older version may have no staff record. Add it under **Staff**, otherwise single rights do not apply to them.
2. Reference data and rules stay without effect until a qualified person approved them.
3. The analyser listener needs its port open in the laboratory network only.

## Help assistant (optional local model)

1. Install Ollama on the application server or on another server in the hospital network, and run `ollama pull qwen2.5:7b` (about 5 GB; 8 GB of free memory, a graphics card makes it faster).
2. Set `Assistant:BaseUrl` and `Assistant:Model`.
3. Do not open port 11434 to the internet. Ollama has no sign-in.

Without it the assistant answers with the help texts as written, in English.

## E-mail, SMS, payments, imaging

- Mail and SMS are off until real credentials are entered, best as environment variables: `Notification__Smtp__Host`, `Notification__Smtp__Username`, `Notification__Smtp__Password`, `Notification__Sms__Twilio__AuthToken` and so on. Set `Notification__Sms__Twilio__EnableLiveSend=true` last.
- The viewer address of the image archive is the setting `Pacs:ViewerUrlTemplate`.

## Backups

**System Management > Security & Backups** makes a verified copy on the database server. It is not a schedule: plan daily backups with SQL Server Agent or Windows Task Scheduler, keep one copy on another machine, and practise a restore. Back up `App_Data` (patient documents, generated reports, and `keys`, without which stored secrets cannot be read) and `wwwroot/uploads` together with the database.

## Cutover Strategy

### Recommended Approach

Use a controlled short freeze cutover:

1. Announce a change window.
2. Freeze writes in the legacy PHP application.
3. Take the final source export/backup.
4. Import/restore into SQL Server.
5. Run validation queries.
6. Smoke-test the ASPNET application with admin and patient login paths.
7. Enable production traffic only after the smoke checklist passes.

### Smoke Checklist

- Staff login works.
- Patient login works.
- Patient list loads.
- Appointment list loads.
- Billing list loads.
- Public booking works.
- PDF/CSV exports work.
- Audit logging and notification logging write successfully.
- Bed Management module accessible to Nurse/Admin roles.
- License module accessible to SuperAdmin only.
- Messaging, Inventory, and Download Center accessible to appropriate roles.

## Rollback Plan

Rollback triggers:

- migration validation count mismatch not understood during the window
- application startup failure against production DB
- critical login, billing, or appointment workflow failure
- widespread runtime errors during smoke testing

Rollback steps:

1. Disable ASPNET production traffic.
2. Restore the pre-cutover SQL backup if the target DB was modified.
3. Re-enable the legacy PHP application if needed.
4. Preserve logs, validation output, and failure timestamps.
5. Record the rollback cause and corrective action list before scheduling a new cutover.

## Post-Go-Live Checks

- Review application logs for startup exceptions and recurring warnings.
- Verify notification delivery logs for production sends.
- Review billing and appointment creation during the first live hour.
- Confirm support desk has escalation contacts and issue templates.

## License Deployment Quick Checklist (MedyxHMS-Lic)

Use this checklist when applying or refreshing the production license file.

1. Sign in as SuperAdmin.
2. Run MedyxHMS-Lic and generate a new RSA key pair.
3. Copy public key modulus, exponent, and verification key from MedyxHMS-Lic.
4. In ASP.NET License page, paste the upload key values and save.
5. In MedyxHMS-Lic, select term and licensed modules, then generate MedyxHMS.lic.
6. Upload MedyxHMS.lic from ASP.NET License page.
7. Verify import success, updated expiry, and entitlement matrix accuracy.
8. Export entitlement matrix CSV for deployment evidence.
9. Confirm upload key fields are cleared after successful upload (one-time key usage behavior).

Reference:

- `docs/reference/LICENCE-TOOL.md`
- `docs/design/LICENCE-GUIDE.md`

## Windows Clone and Checkout Recovery

If clone/check-out fails with `Filename too long` on Windows, apply the following recovery steps:

1. Enable long paths in Git:
	- `git config --global core.longpaths true`
	- `git config core.longpaths true`
2. Delete recursive build output folders that were created before long-path support was enabled:
	- `cmd /c "rmdir /s /q \\?\c:\path\to\repo\bin\Debug\net8.0\temp_build_output"`
3. Rehydrate files from HEAD:
	- `git restore --source=HEAD :/`
4. Prevent recurrence by ensuring build artifacts are ignored:
	- `.gitignore` must include `bin/`, `obj/`, `temp_build_output/`, and `TestResults/`.

## Upgrade to version 2.2

The same steps. This version adds the tables `MobileSessions`, `TriageScaleVersions`, `UserLanguages` and `TranslationApprovals`; 183 tables afterwards. The addition of 25 December 2026 brings `PatientNationalDetails`, `DoctorNationalNumbers` and `HospitalNationalNumbers`; 186 afterwards. It changes no existing table content. Sign-on with an identity provider, the app, other languages and planned backups are off until they are switched on.

Tell the staff before the upgrade:

1. **Patients no longer see laboratory results without a signature.** Results that were only "Completed" disappear from the portal until somebody signs them. The setting `Portal:ShowUnsignedResults` brings the old behaviour back; use it only as a decision of the clinical lead.
2. **Salaries, sign-ins, diagnoses and results in reports are closed** for roles that do not need them, unless roles were chosen under **System Management > Report Management**. Check the list there.
3. **Doctors, nurses and general staff see only their own leave, attendance and salary.** Administrators keep all, accountants keep the salaries.
4. The triage scale is changed by a draft and the approval of a second doctor. The scale in use stays in force.

The additions up to 1 January 2027 bring 54 more tables: 240 tables and 318 foreign keys afterwards. What each one changes: [IMPLEMENTATION_PROGRESS.md](../IMPLEMENTATION_PROGRESS.md). Before the version with **charges for tests** (MD83):

1. Check the prices of laboratory tests and imaging. Ordered tests go on the bill at these prices from the first order.
2. Tell the billing staff to stop adding tests by hand, or patients are charged twice.
3. If the prices are not ready, switch the charges off under **Billing > Charges for Tests** directly after the upgrade.
4. Try the upgrade on a copy of the database first: start the new version twice, count the tables and compare the number of patients, users and bills.

The version with **resuscitation decisions, dose limits and diets** (MD84 to MD86) adds 5 tables and 6 foreign keys: 245 and 324 afterwards. They are created at the first start. Before it:

1. Agree on the words and the reviews for resuscitation decisions, and tell all staff where the line stands. Until a decision is recorded in the program, the paper form counts. Enter the present decisions first.
2. Dose limits are empty. Nothing is checked until two people have entered and approved a limit.
3. Give the kitchen an account with the role Staff, or print the list on the ward.

Then set up planned backups and test a restore: [BACKUP_AND_RECOVERY.md](../operations/BACKUP_AND_RECOVERY.md).
