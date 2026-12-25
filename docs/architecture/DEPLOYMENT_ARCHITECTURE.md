# Deployment architecture

> Step by step: [DEPLOYMENT-RUNBOOK.md](../reference/DEPLOYMENT-RUNBOOK.md).

```mermaid
flowchart LR
  U[Staff and patients] -->|443| R[IIS or another proxy with certificate] --> W[MedyxHMS, .NET 8]
  W --> D[(SQL Server)]
  W --> F[App_Data, uploads]
  W -.->|11434, local only| O[Ollama]
  G[Analysers] -.->|own port, laboratory network only| W
  T[TURN server] -.- U
```

| Part | Need |
|---|---|
| Application | One server with the .NET 8 runtime. It may write to `App_Data`, `wwwroot/uploads` and the log folder |
| Database | SQL Server 2017 or later. Express is limited to 10 GB per database |
| Rights in the database | Create tables and indexes at the first start of a new version, then read and write |
| Language model | Optional, about 5 GB, 8 GB free memory. Never open its port to the internet |
| TURN server | Only for video calls over the internet |

## Settings

Order of strength: environment variables, then `appsettings.{Environment}.json`, then `appsettings.json`. Secrets do not belong in the files of the repository. A setting such as `Assistant:BaseUrl` is written `Assistant__BaseUrl` as a variable.

## New version

1. Verified backup of the database, `App_Data` and `wwwroot/uploads`.
2. Try the new version on a restored copy (`scripts/Start-TestCopy.ps1`).
3. Stop, replace the program files, keep the settings, licence and data folders, start.
4. Check `/health` and sign in.

**Way back:** put the old files back. New tables stay and are ignored.

## Backup and emergency

Schedule and restore test: [BACKUP_AND_RECOVERY.md](../operations/BACKUP_AND_RECOVERY.md). Plan for a failure, and why only one application server is supported: [DISASTER_RECOVERY_PLAN.md](../operations/DISASTER_RECOVERY_PLAN.md).

## Watching

`/health` answers 200 when the program runs and reaches its database, and 503 when the database is away. Logs are files per day. Failed messages of analysers, payments to review and undelivered mails have their own lists in the program.
