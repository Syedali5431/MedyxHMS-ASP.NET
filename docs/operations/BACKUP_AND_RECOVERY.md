# Backup and recovery

## What must be saved

| Data | Where | Saved by |
|---|---|---|
| Database | SQL Server | Schedule in MedyxHMS, or SQL Server itself |
| Uploaded files | `wwwroot/uploads`, `App_Data/PatientDocuments`, `QualityDocuments`, `GeneratedReports` | Schedule, when a folder is entered |
| **Keys** | `App_Data/keys` | **You, by hand, kept apart from the database backups** |
| Settings of the server | `appsettings.*.json`, licence, certificate | You |

Without the keys the two-step sign-in and the stored passwords of mail, payment and other services cannot be read. The keys are left out of the archive on purpose: whoever has both could open every stored secret.

## Setting up the schedule

1. SuperAdmin: **Setup / Settings > Security & Backups > Schedule**.
2. Choose daily or weekly, the time and how long backups are kept.
3. Enter a folder outside the program folder for the uploaded files, best on another disk.
4. The next day check that the backup is there and verified.

| Rule | |
|---|---|
| Check | Each database backup is written with check sums and checked by SQL Server; each file in the archive is read again |
| Failure | Tried again after 20 minutes, three tries; then every SuperAdmin gets a notice |
| No backup at all | Notice after 2 days (weekly: 8 days) |
| Deleting | Only scheduled backups older than the chosen time. The newest three good ones always stay, and those made by hand are never deleted |

The program must be running at the planned time. If it was stopped, the backup is made after the next start.

**The backups are not encrypted and stay on the computer or disk you chose.** Copy them daily to another place, protect the folder and encrypt the disk. SQL Server Express cannot encrypt backups itself.

## Testing a backup

Do this every month and after each update. The script restores under a **new** name, checks and compares, and then removes the copy. It never touches an existing database.

```powershell
.\scripts\Test-Restore.ps1 -BackupFile "D:\Backups\MedyxHMS_....bak" -CompareWith MedyxHMS -FilesArchive "D:\Backups\Files\MedyxHMS_files_....zip"
```

Result of the test on 24 December 2026: [RESTORE_TEST_REPORT.md](../testing/RESTORE_TEST_REPORT.md).

## Restoring for real

See the steps in the [disaster recovery plan](DISASTER_RECOVERY_PLAN.md).
