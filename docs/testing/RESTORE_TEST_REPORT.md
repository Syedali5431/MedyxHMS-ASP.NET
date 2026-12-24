# Restore test

24 December 2026. Source: `MedyxHMS_V22`, a test database with invented patients. **The live database was not touched, and no existing database was overwritten.**

| Step | Result |
|---|---|
| Backup made by the schedule at the planned time | Passed |
| Check sums (`RESTORE VERIFYONLY`) | Passed |
| Restored under a new name | Passed |
| `DBCC CHECKDB` | No damage |
| Tables compared with the source | All there |
| Archive of uploaded files unpacked | Passed |
| Damaged backup file | Recognised and refused |
| Copy removed afterwards | Yes |

183 tables with 35,014 rows restored in 1 second, whole test 3 seconds. This is a small database: a hospital with years of records needs longer.

Suites: `backups.js` 11 passed, 0 failed, `BackupScheduleTests` 7 passed.

Repeat: `scripts\Test-Restore.ps1`, see [BACKUP_AND_RECOVERY.md](../operations/BACKUP_AND_RECOVERY.md).

**Open:** a full recovery on another server with program, licence, certificate and keys, by the people of the hospital, with the time measured.
