# Disaster recovery plan

A template for the hospital. Fill in the empty fields and practise it before going live and once a year.

## Targets

| | With the daily schedule | To decide by the hospital |
|---|---|---|
| Data that may be lost (RPO) | Up to 24 hours | |
| Time until work goes on (RTO) | Depends on the spare server; the restore itself took seconds with the small test database | |

For less loss use the full recovery model with log backups every 15 minutes. MedyxHMS does not make log backups; SQL Server can.

## People

| Task | Name | Phone |
|---|---|---|
| Decides on the emergency | | |
| Server and database | | |
| Informs the wards | | |
| Privacy (data breach) | | |

## While the system is down

Wards work on paper: medication charts, observation charts, request forms, admission list. Keep printed forms and a daily printed list of patients, beds and allergies. Afterwards one person per ward enters the paper records.

## What to do

| Event | Steps |
|---|---|
| Program does not start | Look at the log in `logs`, restart the service, then go back to the version before |
| Database damaged | Stop the program. Keep the damaged files. Restore the last good backup under a **new** name, check it, then change the connection |
| Server lost | Install the program on the spare server, restore the database, copy files and keys back, install licence and certificate, change the address |
| Extortion software | Disconnect from the network. Use only backups the attacker could not reach. Install the server anew. Check whether a data breach must be reported |
| Record deleted by mistake | Restore a copy under another name and take over the one record |

## Restoring step by step

1. Stop MedyxHMS so that nobody works with old data.
2. Make a last backup of the present database, if it still opens.
3. Test the backup with `scripts\Test-Restore.ps1`.
4. Restore it under a new name, for example `MedyxHMS_New`. **Do not overwrite the old database.**
5. Unpack the archive of files into the program folder. Copy `App_Data/keys` back.
6. Change the connection string and start the program.
7. Check: sign in with two-step sign-in, open a patient, a document and the last bill, look at the audit log.
8. Tell the wards from which time on entries are missing.

## More than one server

MedyxHMS is built for **one** application server. Two servers at the same time are **not supported**, because sessions, files and background tasks (reports, backups, payments, analysers) belong to one server.

| Way | Assessment |
|---|---|
| Spare server, started by hand | Works without a change; recommended first step |
| Virtual machine with automatic restart (failover cluster) | Works without a change |
| SQL Server Always On availability groups | Needs a Standard or Enterprise licence. The program can use the listener address; not tested |
| Two active application servers | Would need shared sessions and files and a lock for background tasks. Not built |

## Practice record

| Date | What was practised | Time needed | By | Result |
|---|---|---|---|---|
| 24 December 2026 | Restore of a test database, by the developer | see [report](../testing/RESTORE_TEST_REPORT.md) | Developer | Passed |
| | Whole server, by the hospital | | | open |
