# Security architecture

> What was tested and found: [SECURITY_TEST_REPORT.md](../security/SECURITY_TEST_REPORT.md). Australian requirements: [SECURITY-AND-PRIVACY-AUSTRALIA.md](../SECURITY-AND-PRIVACY-AUSTRALIA.md).

## Layers

| Layer | What it does | Code |
|---|---|---|
| Transport | HTTPS, HSTS | `Program.cs` |
| Browser | Scripts run only with a one-time mark, no code from other servers, no framing | `SecurityHeadersMiddleware`, `ScriptNonceTagHelper` |
| Limits | Requests per person and address, size of a request | `RateLimitingMiddleware` |
| Sign-in | 12 characters, lock after 5 mistakes, two-step codes, sessions end when the account changes | `Services/Security`, `ConcurrentSessionService` |
| Single sign-on | OpenID Connect; proves who somebody is, never what the person may do | `SsoService` |
| App | Access for 15 minutes, key renewed at each use, devices can be signed out | `MobileAccess` |
| Page | Closed unless marked open; role, module, licence | `Program.cs`, `ModuleEntitlementMiddleware` |
| Action | Single rights | `AuthorizationService` |
| Record | Hospital, own records of a patient, confidential chart | `ApplicationDbContext`, `ConfidentialChartFilter` |
| Field | A form changes only the fields it shows | `PostedRecordRules` |
| Forms | Protected against forged requests | `asp-antiforgery` |
| Files | Type, size, content; patient files outside the web folder | `ProtectedFilesMiddleware` |
| Secrets | Encrypted with keys in `App_Data/keys` | `SecretProtector` |
| Traces | Sign-ins, opened patient records, every saving action | `AuditService`, `RecordViewAudit`, `SaveAudit` |

## Who may do what

[ROLE_PERMISSION_TESTS.md](../testing/ROLE_PERMISSION_TESTS.md) shows every module and role as the running program answered.

## What remains for the hospital

- Two-step sign-in for all administrators, own passwords, no demonstration accounts in real use
- HTTPS certificate, updates of Windows, SQL Server and .NET, encrypted disks and backups
- A penetration test by an independent company before patients' data is entered
