# Security audit report, version 2.1

Checked on 24 December 2026 on a test copy with synthetic patients. The live system was not tested. This is a check by the developer, **not an independent penetration test and not a certificate**. No system is free of risk.

The comparison with Australian privacy law and the Essential Eight is in [SECURITY-AND-PRIVACY-AUSTRALIA.md](../SECURITY-AND-PRIVACY-AUSTRALIA.md).

## Faults found in this round and fixed

| Fault | Danger | Now |
|---|---|---|
| Actions that save a whole record accepted every field of it | A person who may order a test could post an order that looks signed off, or place a record in another hospital | Fields written by the program, the hospital and linked records are never taken from a form, in all 100+ record types (`Extensions/PostedRecordRules.cs`) |
| Insurance records were saved under any posted number | An employee could move or overwrite the insurance of any patient | The record must belong to the posted patient, and the patient to the hospital |
| Changes to vehicles, stock items and insurers did not check the hospital first | Records of another hospital could be overwritten | Checked |
| A new insurance claim could be posted as already approved or settled | False figures | It always starts as pending |
| Size limits did not apply to JSON messages | Very large messages could load the server | Refused before they are read |
| Pages allowed scripts written into the page | A fault elsewhere could become an attack | Only scripts with the one-time mark of the page run |
| Libraries came from content networks | Depends on others; no use without internet | All files come from the hospital's own server |

## What was checked

| Area | How | Result |
|---|---|---|
| Sign-in | Wrong passwords, lock after five, published passwords, forwarding to other websites | Passed |
| Two-step sign-in | Guessed and reused codes, recovery codes | Passed |
| Sessions | Copied cookie after signing out, account switched off while signed in, 30 minutes without use | Passed; a switched-off account loses its session within about a minute |
| Rights | Every staff page as patient and without signing in; each role on the pages of others | Passed |
| Records of others (IDOR) | Forged numbers in insurance, documents, images, bills, videos, own data | Passed |
| Hospitals kept apart | Filter in the database layer for every record with a hospital; unit tests; forged hospital number | Passed |
| Forged requests (CSRF) | Token on every form; exceptions (mobile program, payment providers) prove themselves otherwise | Passed |
| Scripts in text (XSS) | Typed scripts on all pages; an injected script and handler | Passed |
| SQL injection | Typed SQL in searches; review of all SQL text in the code | Passed |
| Uploads | A web page named as a picture; types, sizes and content | Passed |
| Downloads | Files only through pages with a rights check | Passed |
| Interfaces | FHIR, analysers, PACS, payments: keys, limits, forged confirmations | Passed |
| Limits | 100 requests a minute per person and page; FHIR per program | Passed |
| Audit log | Opening, changing, signing in, exports; administrators cannot change it in the program | Passed |
| Stored secrets | Encrypted keys and passwords of providers; none in the code | Passed |
| Packages | `dotnet list package --vulnerable --include-transitive` | None known on the day of the check |

Tests: `attack.js` 18, `security.js` 74, `permissions.js` 3, `superadmin.js` 13, `fhir.js` 24, `payments.js` 21, unit tests of the posting rules 6. All passed.

## What remains

| Risk | Who |
|---|---|
| An independent penetration test before use over the internet | Hospital |
| Two-step sign-in is required for administrators; for all other staff it is a setting | Hospital |
| Encryption of the database files and of the connection inside the hospital depends on the server | Hospital |
| Whoever may change the database can change the audit log | Hospital: restrict access to SQL Server |
| Styles written into pages are still allowed; scripts are not | Accepted |
| Pictures may come from any https address, for the public website | Accepted |
