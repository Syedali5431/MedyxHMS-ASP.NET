# Scripts — Run Sequence

This folder contains the database scripts and the test / automation scripts for MedyxHMS.

The database scripts create the complete database of version 2.2: 240 tables, 318 foreign keys, the report
procedures and the reporting indexes. An older database gets what is missing, from these scripts or from the
program at its first start; both lead to the same structure. All of them are **safe to run more than once** and print a
`Note:` line (instead of stopping) for anything an existing database prevents.

The `.sql` files are saved as UTF-8 with a byte-order mark, so `sqlcmd` and SSMS read names with
dashes or accents correctly – no `-f 65001` switch is needed. Keep that encoding when you edit them.

---

## 🚀 New installation

With a recent `sqlcmd` (ODBC driver 18) add `-C` when the server has no trusted certificate.

Run these **in order** (SQL Server 2017 or later; `-b` stops at the first error):

| # | Script | Command | What it does |
|---|--------|---------|--------------|
| 1 | `New-Database.sql` | `sqlcmd -S <server> -E -b -i New-Database.sql` | Creates the database `MedyxHMS` and the full schema, then the **baseline data** the application needs: 12 roles with their permissions, 30 modules (the application adds 7 more), 120 settings, the default hospital *Main Hospital*, the public website pages/menu and the SuperAdmin account. |
| 1 (alt.) | `New-Database-Empty.sql` | `sqlcmd -S <server> -E -b -i New-Database-Empty.sql` | Same schema, **no data**. The application inserts the baseline data itself the first time it starts. |
| 2 | `StoredProcedures_Reports.sql` | `sqlcmd -S <server> -E -b -d MedyxHMS -i StoredProcedures_Reports.sql` | Report stored procedures. Optional: the application runs this file at every start-up. |
| 3 | `CreateIndexes.sql` | `sqlcmd -S <server> -E -b -d MedyxHMS -i CreateIndexes.sql` | Extra indexes for dashboards and reports (dates, business keys). Optional, recommended. |
| 4 | `SeedDemoData.sql` | `sqlcmd -S <server> -E -b -d MedyxHMS -i SeedDemoData.sql` | Demo data (departments, doctors, patients, appointments, OPD/IPD, bills, pharmacy, lab, radiology, blood bank, front office, HR, OT, referrals), **three hospitals** (Main Hospital – Lahore, City General Hospital – Islamabad, Karachi Care Hospital – Karachi) with their own accounts, wards, beds and recent activity, **inventory** (vendors, stock items per hospital, stock movements, purchase bills), the currency **PKR** and the test account `tester` (every role except SuperAdmin, all three hospitals, no two-step login). Optional — demo / test databases only. |
| 5 | `SeedDemoData-Clinical.sql` | `sqlcmd -S <server> -E -I -b -d MedyxHMS -i SeedDemoData-Clinical.sql` | Demo data for the newer modules, for the patients of step 4: chart (allergies, problems, vital signs, notes, forms, consents), emergency, orders and results, medication chart, nursing, theatre records, imaging, infection control, specialist services, laboratory quality, documents and audits, purchasing, roster, leave, insurance policies, messages. Runs once, in one transaction, and refuses a database without the demo patients. |
| 6 | `SeedDemoData-Reports.sql` | `sqlcmd -S <server> -E -I -b -d MedyxHMS -i SeedDemoData-Reports.sql` | Fills the reports: in every hospital where a report has no records it adds a few invented ones (operations, blood issues, insurance claims, ambulance, births, deaths, referrals, discharge reports, open pharmacy bills, log of messages). Run it last. Safe to run again; what has records is left alone, no message is sent, and it refuses a database with other than the demo patients. `Create-Database.ps1 -DemoData` runs it. |

**SuperAdmin sign-in** (database from `New-Database.sql`): `superadmin` with the initial default password
(`Services/Implementations/DatabaseInitializer.cs`).
Change the password after the first sign-in (My Profile); administrators must set up two-step login
(authenticator app) at the first sign-in. With `New-Database-Empty.sql` the application creates the
SuperAdmin with the password in `Seeding:SuperAdminInitialPassword` (appsettings), or generates one and
writes it to the log once.

**Test accounts (development only):** when the application runs with `Seeding:UatAccounts = true`
(appsettings.Development.json) it creates one account per role, all with the test password written in
`Services/Implementations/DatabaseInitializer.cs`.
Staff sign in at `/Account/Login`, the patient at `/PatientPortal/Account/Login`.

| User name | Role | Start page |
|-----------|------|------------|
| `superadmin` | SuperAdmin | Dashboard |
| `admin.uat` | Admin | Dashboard |
| `doctor.uat` | Doctor | OPD |
| `nurse.uat` | Nurse | IPD |
| `accountant.uat` | Accountant | Billing |
| `receptionist.uat` | Receptionist | Front Office |
| `multirole.uat` | Doctor + Nurse | OPD |
| `patient.uat` | Patient (portal) | Patient Portal |
| `tester` (password in the header of `SeedDemoData.sql`) | **every role except SuperAdmin** (Admin, Doctor, Nurse, Staff, Receptionist, Pharmacist, LabTechnician, Pathologist, Radiologist, Accountant) – created by `SeedDemoData.sql`; works in all three hospitals and chooses one on the sign-in page | Dashboard |

**Hospital accounts (demo data, `SeedDemoData.sql`):** one password for all of them, written in that script.
Each account works only in its own hospital; the hospital is chosen on the sign-in page when an account
has more than one.

| Hospital | Accounts |
|----------|----------|
| Main Hospital (Lahore, `MAIN`, default) | `admin.main`, `doctor.main`, `nurse.main`, `reception.main`, `accounts.main`, `pharmacy.main`, `lab.main` |
| City General Hospital (Islamabad, `ISB`) | `admin.isb`, `doctor.isb`, `nurse.isb`, `reception.isb`, `accounts.isb`, `pharmacy.isb`, `lab.isb` |
| Karachi Care Hospital (Karachi, `KHI`) | `admin.khi`, `doctor.khi`, `nurse.khi`, `reception.khi`, `accounts.khi`, `pharmacy.khi`, `lab.khi` |
| Islamabad **and** Karachi | `admin.region` (Admin of two hospitals – switches between them in the top bar) |

`superadmin` sees every hospital and "All hospitals", adds hospitals and assigns hospitals to any account
(User Management → hospital button, or Hospitals / Branches → Staff Access). An Admin manages only the
hospitals assigned to them and cannot change the hospitals of other administrators.

**Hospital groups:** every record is saved to the hospital selected in the top bar and is listed only there
(SuperAdmins also see "All hospitals", with a Hospital column). Per hospital: appointments, OPD visits,
admissions, wards and beds, discharge reports, bills and payments, pharmacy stock (medicines) and pharmacy
bills, laboratory and radiology
orders, blood stock and blood issues, ambulances and trips, front office (visitors, complaints, post),
birth and death records, referrals, TPA claims, live consultations, operation theatres, inventory and
purchase bills, quality incidents and audits, and equipment. Shared by the whole group: patients and their
medical records and documents, doctors, staff and HR (attendance, leave, payroll), catalogues (lab and
radiology tests, departments), vendors and TPA providers, controlled documents, messaging, the
Download Center and the website. SuperAdmins and Admins add hospitals (Hospitals / Branches → Add Hospital);
an Admin who adds one may work there straight away. A new hospital gets its own blood stock (one row per
blood group) and its pharmacy's medicine list (the default hospital's medicines, without stock – record the
stock in Pharmacy → Medicines); its wards, beds, theatres, ambulances, printers and staff are set up from the
hospital's own pages. Dispensing a prescription takes the quantity from the stock of the bill's hospital (it is
refused when there is not enough); deleting a prescription returns it. Existing records from before this change were given the hospital of their bill, ambulance, or the
patient's visit / admission at that time; the rest belong to the default hospital.

Administrators (`superadmin`, `admin.uat`) must set up two-step login with an authenticator app at the
first sign-in. `tester` and the demo hospital admins (`admin.main`, `admin.isb`, `admin.khi`,
`admin.region`) are not asked **when they sign in from the hospital's own network**: they are listed under Security & Backups → **Test accounts without
two-step login** (SuperAdmin accounts can never be listed there). From the internet they must use two-step login like everybody else.

**Passwords printed in these scripts and the documentation** are refused when the sign-in comes from the internet, and must be changed at the first sign-in from the local network. Passwords need 12 characters or more. To use the demo accounts through a tunnel, give them new passwords on the server first.

**Keys:** two-step keys and the passwords of mail, SMS and payment services are stored encrypted with the keys in `App_Data\keys` of the application. Back that folder up with the database, but keep the copies apart. Switch `Seeding:UatAccounts` off, do not run `SeedDemoData.sql`, and remove these accounts (and clear the
test-account list) on a production database.

**First start – licence:** a new database has no licence, so until one is installed only the SuperAdmin
can sign in (other users see *"Valid signed license not found."*). Copy the signed `MedyxHMS.lic` into the
application folder: at start-up the application imports it automatically whenever the active licence is
missing, expired or not signed with a trusted vendor key. A SuperAdmin can also use **License** → **Load from
file** or upload the `.lic` file there. The matching public key is read from `MedyxHMS-Lic\current`.

**Licence keys:** the application accepts only licences signed with the vendor keys listed in
`Services/Implementations/LicenseTrust.cs` (public keys in Settings or in `MedyxHMS-Lic\current` that are not
listed there are ignored). The vendor **private** key (`medyxhms-private-key-*.json`) must stay on the vendor's
computer – it is never committed (`.gitignore`) and never copied to a server; `.lic` files are not committed
either. To replace the vendor key: generate a new pair with `MedyxHMS-Lic` (option 1), add its verification
key to `LicenseTrust.cs` (and remove the old one), put the new public key in `MedyxHMS-Lic\current`, sign new
licences (option 2) and place `MedyxHMS.lic` in each installation's folder before starting the new version.

**Another database name:** `.\Create-Database.ps1 -Database MedyxHMS_Test -DemoData` runs scripts 1 to 4 under that name and never
touches an existing database. By hand: change the name only in the two statements `CREATE DATABASE` and `USE` and in the line
`IF DB_ID` at the top. Do **not** replace it in the whole file: the product name of the licence is the same word, and the
licence would be refused. Scripts 2–4 and `MFA-Migration.sql` run in the database given with
`-d` (or selected in SSMS), so they work with any name; they refuse to run in `master`.

---

## ⬆️ Updating an existing database

Run `New-Database.sql` (or `New-Database-Empty.sql`) against the existing database, then scripts 2 and 3.
On an existing database the scripts only **add** what is missing — tables, columns, indexes, foreign keys
(existing rows are not re-checked) — and never drop or change anything. Baseline data is only inserted
into an empty database; the application adds missing baseline rows (new roles, permissions, settings,
modules) itself at start-up.

| Script | What it does |
|--------|--------------|
| `MFA-Migration.sql` | Adds the MFA columns to `AspNetUsers` of a database from before June 2026. Not needed when you run `New-Database.sql` (which adds them too); kept for manual updates. |

The application itself also adds the discharge table and the profile columns to an existing database at
start-up, and removes the old `Printing:ReceiptPaperWidth` setting (the paper width is chosen on the receipt).

Tested on: a new database, a second run on the same database, the live database (nothing to add), a
backup from 4 October 2026 (44 tables/columns added) and a database created by the application itself
(column types `nvarchar(450)`/`nvarchar(max)`: three optional objects are reported as notes).

---

## 🔧 Validation & Testing Scripts

| # | Script | What It Does |
|---|--------|--------------|
| 5 | `Validate-DatabaseDeployment.ps1` | Deploys `New-Database.sql` (`-Full`) or `New-Database-Empty.sql` (`-Empty`) to a temporary database, runs it a second time (must change nothing), optionally runs the other scripts twice (`-AllScripts`), checks tables, foreign keys (all trusted), procedures and the baseline rows, then drops the temporary database. Fails on any SQL error or note. `-SqlServer` (default `.\SQLEXPRESS`), `-Keep` keeps the database. Trusts the server's own certificate (`sqlcmd -C`), so it also works with ODBC driver 18. |
| – | `Update-DatabaseScripts.ps1` | For developers: adds new tables of the program to `New-Database.sql` and `New-Database-Empty.sql`; with `-Compare` lists the differences between two databases. Steps are at the top of the file |
| – | `Start-TestCopy.ps1` | Starts the program on another database than the live one, on port 5600. `-Database` names it |
| – | `Start-Demo.ps1` | Starts a demo with its own fresh database, a new password and one browser window for each person of the story, on port 5050. `-Keep` goes on with it, `-Stop` ends it. The steps: [DEMO_SCRIPT](../docs/demo/DEMO_SCRIPT.html) |
| – | `New-DemoAdmin.ps1` | Makes the account `demo.admin` with the role Admin (never SuperAdmin) in all hospitals of a database, for people who try out the program. `-Database` and `-Card` are required: the random password is written only into the file of `-Card`, which must be outside the repository. `-Reset` gives a new password and lets two-step sign-in be set up again. Accounts it has not made are refused. Two-step sign-in is asked at the first sign-in. Switch the account off when the tests are over |
| – | `DemoKit.sql` | Used by `Start-Demo.ps1` only: a named pathologist and the password of the demo. Refuses other databases |
| 6 | `Run-RoleModuleSmoke.ps1` | Signs in as each test account (UAT accounts, `tester` and the demo hospital accounts) and opens every staff page of the sidebar (including Discharge Reports), My Profile and the AI Assistant, or the patient-portal pages (including My Profile and Discharge Reports). Hospital accounts also check the hospital choice at sign-in (number of hospitals offered, the chosen hospital shown afterwards). Accounts that must use two-step login are reported as such. A page passes when it opens or is refused because the role may not open it; being sent back to the sign-in page, or an error, is a fault. Exit code 1 on any fault. Default URL `http://localhost:5000` (`-BaseUrl`): run it only against a test copy with the UAT accounts, never against a live system. Writes a JSON report to `temp_build_output\uat-role-run-current.json`. |
| 7 | `Invoke-UatSmoke.ps1` | Orchestrates UAT smoke testing — builds the web app and licence tool, runs every test project under `tests\`, generates a licence, checks the main URLs. Driven by `UAT-Smoke.config.template.json` |
| 8 | `UAT-Smoke.config.template.json` | Configuration template for `Invoke-UatSmoke.ps1` — base URL, license settings, tenant, modules |

```powershell
.\Validate-DatabaseDeployment.ps1 -Full -AllScripts
.\Validate-DatabaseDeployment.ps1 -Empty -AllScripts -SqlServer "(localdb)\MSSQLLocalDB"
```

---

## 🔑 License Tool Automation

| # | Script | What It Does |
|---|--------|--------------|
| 9 | `Invoke-LicenseToolAutomation.ps1` | Automates the `MedyxHMS-Lic` CLI — generates private keys and `.lic` license files with modules, expiry, and tenant configuration |

---

## Full deployment walkthrough

```powershell
# 1. Database with baseline data
sqlcmd -S .\SQLEXPRESS -E -b -i New-Database.sql

# 2. Report procedures and reporting indexes
sqlcmd -S .\SQLEXPRESS -E -b -d MedyxHMS -i StoredProcedures_Reports.sql
sqlcmd -S .\SQLEXPRESS -E -b -d MedyxHMS -i CreateIndexes.sql

# 3. Demo data (optional)
sqlcmd -S .\SQLEXPRESS -E -b -d MedyxHMS -i SeedDemoData.sql
sqlcmd -S .\SQLEXPRESS -E -I -b -d MedyxHMS -i SeedDemoData-Reports.sql

# 4. Validate the scripts (temporary database)
.\Validate-DatabaseDeployment.ps1 -Full -AllScripts

# 5. Smoke test
.\Invoke-UatSmoke.ps1 -ConfigPath UAT-Smoke.config.template.json
```

Set `ConnectionStrings:DefaultConnection` (appsettings / environment) to the database, then start the
application. For a production database switch off `Seeding:DemoData` and `Seeding:UatAccounts`.

## Notes

- `SeedDemoData.sql` inserts rows with fixed ids and skips ids that already exist; demo patients have no
  portal login. The hospital demo data (ids 101 and up) uses dates relative to the day the script runs, so
  the reports show figures for the current month. For LocalDB development the application can also seed its own smaller demo set at
  start-up (`Seeding:DemoData`, `Services/Implementations/DemoDataSeeder.cs`).
- **A complete demo:** 1. `Create-Database.ps1 -Database <name> -DemoData`. 2. Start the application once with
  `Seeding__Year2026SampleData=true` (next point). 3. Run `SeedDemoData-Clinical.sql` in that database. The switch
  `-ClinicalDemo` of `Create-Database.ps1` does step 3 without step 2; insurance claims then have no history lines.
  Times in the clinical demo data count back from the moment the
  script runs: a waiting patient of today is a waiting patient of last week if the demo is a week later. Some tables stay
  empty on purpose: medicine warnings and reference data (need a licensed source and a clinician), national numbers of
  people, access keys, payments of a provider, laboratory machines and stored files.
- **2026 sample data:** the application adds sample records for January–October 2026 to every module (all
  hospitals: appointments, OPD visits with bills and payments, admissions with discharge reports and bills,
  laboratory, radiology, pharmacy, operations with their bills, referrals, insurance claims, blood bank,
  ambulance, births and deaths, front office, leave, payroll, training, quality, equipment, live consultations
  and website requests) once at start-up when `Seeding:Year2026SampleData` or `Seeding:DemoData` is `true`
  (`Services/Implementations/Year2026SampleDataSeeder.cs`). It runs only once per database (settings
  `SampleData:Year2026…`) and continues the system's own numbering. Example for an existing test database:
  start the application once with the environment variable `Seeding__Year2026SampleData=true`. Do not use it on
  a production database.
- **AI Assistant:** answers with built-in guidance until `OpenAI:Enabled = true` and `OpenAI:ApiKey` are set
  (environment variables `OpenAI__Enabled` and `OpenAI__ApiKey`; never commit a key to appsettings).
- `CreateIndexes.sql` adds date-range indexes (AppointmentDate, BillDate, AdmissionDate, …) and two
  computed-column unique indexes for `Patients.PatientId` and `Bills.BillNumber`.
- Older databases may still have the columns `Appointments.AppointmentId` and `SavedReports.ExportFormats /
  Status / ExpiresAt / IsPublic / ScheduleId`; the application no longer uses them and new databases are
  created without them.
