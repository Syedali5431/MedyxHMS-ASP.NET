# MedyxHMS

Hospital management system for one hospital or a group: patient chart, emergency, wards, nursing, laboratory, imaging, pharmacy, theatre, billing, stock, staff, quality, patient portal, website, and a help assistant that runs on your own server.

Version 2.2 · ASP.NET Core 8 MVC · SQL Server · Bootstrap 5

> **Before use with patients**, qualified clinical staff must approve triage categories, alert rules, the medicine reference and forms. The program contains no medical rules of its own. See [known limitations](docs/reference/PRD.md#30-known-limitations).

## Start on your own computer

You need the .NET 8 SDK and SQL Server (Express is enough).

1. Create the database: `sqlcmd -S .\SQLEXPRESS -E -C -b -i scripts\New-Database.sql`. Under another name, for tests: `scripts\Create-Database.ps1 -Database MedyxHMS_Test -DemoData`
2. Check the connection in `appsettings.json`.
3. `dotnet run --project MedyxHMS.csproj --urls http://localhost:5000`
4. Sign in as described in [scripts/README.md](scripts/README.md). A licence file is needed for everybody except the SuperAdmin.

Optional: install [Ollama](https://ollama.com) and run `ollama pull qwen2.5:7b` for better worded answers of the help assistant.

Work on a **copy** of the database, never on patient data: `scripts\Start-TestCopy.ps1`.

## Tests

```
dotnet test tests/MedyxHMS.BedManagement.Tests
dotnet test tests/MedyxHMS.Chatbot.Security.Tests
dotnet test tests/MedyxHMS.MobileApi.Tests
```

Browser tests: [tests/browser/README.md](tests/browser/README.md).

## Folders

| Folder | Content |
|---|---|
| `Controllers`, `Views`, `ViewModels` | Pages. `Controllers/Clinical` holds the clinical modules |
| `Areas/PatientPortal` | Pages of the patient portal |
| `Services` | Rules. `Services/Clinical`, `Services/Integration` and `Services/Assistant` are the newer parts |
| `Models`, `Data` | Tables and database access |
| `Extensions` | Middleware: security, hospital, licence, modules |
| `Help` | What the help assistant knows |
| `mobile` | Android app and its client ([how it is built](docs/mobile/MOBILE_ARCHITECTURE.md)) |
| `Resources/Languages` | Spanish, French and Arabic texts |
| `MedyxHMS-Lic` | Tool of the vendor for licences |
| `scripts` | Database and test scripts |
| `tests` | Automatic tests |
| `docs` | [All documents](docs/reference/INDEX.md), [architecture](docs/architecture/APPLICATION_ARCHITECTURE.md), [state of each requirement](docs/reference/TRACEABILITY_MATRIX.md) |
