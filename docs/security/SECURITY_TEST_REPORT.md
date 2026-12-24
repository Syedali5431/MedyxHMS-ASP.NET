# Security test, version 2.2

24 December 2026, test copy with invented patients. **A check by the developer. Not an independent penetration test and not a certificate. No system is free of risk.** Earlier round: [SECURITY_AUDIT_REPORT.md](SECURITY_AUDIT_REPORT.md).

| Suite | Result |
|---|---|
| `security.js` | 74 passed, 0 failed |
| `attack.js` | 18 passed, 0 failed |
| `permissions.js` | 4 passed, 0 failed |
| `roles.js` (every page and saving action as eleven roles and a visitor) | 2 passed, 0 failed |
| `sso.js` | 40 passed, 0 failed |
| `mobile-api.js` | 34 passed, 0 failed |
| `sign-in-together.js` | 4 passed, 0 failed |
| Unit tests | 397 passed, 0 failed |
| Packages with a known weakness | None on this day |

| Subject | What was tried | Result |
|---|---|---|
| Sign-in | Wrong passwords, lock, guessed and reused codes, unknown person and wrong password get the same answer | Passed |
| Records of others (IDOR) | Foreign numbers for patients, bills, results, images, documents, appointments, notices, messages, devices | Passed |
| Hospitals kept apart | Forged hospital, record of another hospital, mobile and FHIR too | Passed |
| Higher rights | Forged fields, role from the identity provider, administrator by request | Passed |
| Forged requests (CSRF) | Form without token. The app uses a token in the header instead, and a cookie does not open its addresses | Passed |
| Scripts (XSS) | In names, website, notes, injected script | Passed |
| SQL injection | In searches; review of the SQL texts in the code | Passed |
| Uploads and downloads | False type, foreign folder, direct address | Passed |
| Limits | Many requests, many sign-ins, very large messages | Passed |
| Changed rights | Account switched off, password changed, role taken away: works at once or within a minute; in the app at once | Passed |
| Single sign-on | Unsigned, expired, foreign and repeated answers; same e-mail; foreign return address | Passed |
| App | Copied refresh key ends the session; keys stored as fingerprints only | Passed |
| Backups | Folder inside the program refused; keys not in the archive | Passed |
| Languages | Only offered languages; return address inside the program; translations cannot bring in HTML | Passed |

## Found and fixed

| Fault | Danger | Repair |
|---|---|---|
| Unsigned answer of an identity provider accepted by the library | Forged sign-in, if the connection to the provider was also under attack | Refused |
| Unsigned results visible to patients | Privacy and safety | Hidden until signed |
| Triage scale changeable by one person | Safety | Second doctor, history |

## What remains

| Risk | Who |
|---|---|
| Independent penetration test before use over the internet | Hospital |
| Backups are not encrypted by the program | Hospital: encrypted disk, protected folder |
| Whoever may change the database can change the audit log | Hospital: restrict SQL Server |
| Two-step sign-in is compulsory for administrators; for others it is a setting | Hospital: switch it on |
| Accounts of people who leave must be switched off in MedyxHMS, also with single sign-on | Hospital |
| Phones: loss, old Android versions, manipulated devices | Hospital: device rules. The app does not detect a manipulated phone |

Settings for safe use: [DEPLOYMENT-RUNBOOK.md](../reference/DEPLOYMENT-RUNBOOK.md), Australian rules: [SECURITY-AND-PRIVACY-AUSTRALIA.md](../SECURITY-AND-PRIVACY-AUSTRALIA.md).
