# Application architecture

> Version 2.2, 24 December 2026. Requirements: [PRD](../reference/PRD.md). Code of each requirement: [TRACEABILITY_MATRIX.md](../reference/TRACEABILITY_MATRIX.md).

One web application (ASP.NET Core 8 MVC) with one SQL Server database. No separate services, no message broker.

```mermaid
flowchart LR
  P[Browser] -->|HTTPS| M[Middleware]
  F[Programs of partners] -->|FHIR, read only| M
  H[Mobile app] -->|/api/mobile/v1| M
  M --> C[Controllers and views] --> S[Services: the rules] --> E[EF Core] --> D[(SQL Server)]
  A[Analysers] -->|HL7, ASTM, files| L[Listener] --> S
  J[Background jobs] --> S
  S --> O[Local language model, optional]
  S --> X[Mail, SMS, payment provider, image archive]
```

## A request, step by step

The order is set in `Program.cs`:

1. Real address of the visitor behind a proxy, error pages, HTTPS
2. Security headers, request limits, checks of the interface addresses (`UseEnhancedSecurity`)
3. Files with patient data are closed (`ProtectedFilesMiddleware`), other files are sent
4. Routing, then the check of the sent text (`InputValidationMiddleware`)
5. Session and sign-in
6. Hospital of the person and its currency
7. Two-step sign-in where it is required
8. Licence, then module switches
9. Rights of the page. A page without a mark needs a signed-in person

When a person chose another language, a last filter puts the translations into the finished page (`TranslatePages`). Requests of the app are signed in by their token (`MobileSignInMiddleware`), never by a cookie.

Three filters run for every page: confidential charts, record of opened patient records (`RecordViewAudit`), and record of saved changes (`SaveAudit`).

## Folders

| Folder | Content |
|---|---|
| `Controllers` | Pages. `Clinical`, `Integration`, `PatientPortal` hold the newer parts |
| `Services/Implementations` | Rules of the older modules |
| `Services/Clinical` | Chart, orders, results, alerts, nursing, medicine, operations |
| `Services/Integration` | FHIR, analysers, image archive, video, payments, claim files |
| `Services/Assistant` | Help assistant |
| `Services/Mobile`, `Controllers/Mobile` | Interface of the app |
| `Services/Localization`, `Resources/Languages` | Languages |
| `mobile` | The app itself |
| `Services/Security`, `Services/Privacy` | Passwords, encryption, sign-in checks; reminders |
| `Extensions` | Middleware and filters |

## Background jobs

Clean-up of the audit log, appointment reminders, licence reminder, clean-up of assistant conversations, scheduled reports, scheduled backups, listener for analysers. They run inside the application. When it is stopped, they stop.

## Limits

- Made for **one** application server. Two would need a shared session store, shared `App_Data` and a lock for the jobs.
- Settings and report results are kept in memory for some minutes. The key holds the hospital.
