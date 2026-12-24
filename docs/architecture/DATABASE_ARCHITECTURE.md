# Database architecture

> Version 2.2: 183 tables, SQL Server 2017 or later.

## How the tables come into being

| Part | Made by |
|---|---|
| The whole database for a new installation: 183 tables and starting data | `scripts/New-Database.sql` (or `New-Database-Empty.sql`); under another name: `scripts/Create-Database.ps1` |
| Keeping these scripts equal to the program | `scripts/Update-DatabaseScripts.ps1`; `-Compare` lists differences |
| Tables of the clinical and integration modules | `Services/Clinical/ClinicalSchema.cs` at the start of the program |
| Nine indexes for long lists | `Services/Implementations/ListIndexes.cs` at the start of the program |

There are **no EF Core migrations**. The start adds what is missing. It never changes or deletes a table or a record. An older version of the program ignores the new tables, so going back is possible.

## Rules

- **Hospital:** records of a hospital carry its number (`IHospitalScoped`). A filter in `ApplicationDbContext` limits every query to the hospital of the person. Patients, allergies, problems and vital signs belong to the group.
- **History:** signed notes, forms and alert rules are not overwritten; a change makes a new version. Orders, claims, beds, samples, allergies and rules keep their steps in tables of their own.
- **Two people at once:** a payment locks its bill, so two cashiers cannot take more than is owed. Sign-ins queue for the count of users, and are tried again when the database ends one of two that wait for each other.
- **Two kinds of rights:** Identity roles open pages; `Staff`, `StaffRoles` and `RoleFeatures` allow single actions. An approved account request creates both.
- **Files** are not in the database. Patient documents and reports are in `App_Data`, pictures in `wwwroot/uploads`.

## Backup

The database, `App_Data` and `wwwroot/uploads` belong together. Keep `App_Data/keys` apart from the database copies: together they open the encrypted secrets. See [DEPLOYMENT_ARCHITECTURE.md](DEPLOYMENT_ARCHITECTURE.md).
