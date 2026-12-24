# Security and privacy check against Australian requirements

Checked on 21 December 2026, on a copy of the live database with synthetic patients. This is a technical check by the developer of the program. It is **not legal advice, not a certificate and not an independent penetration test**.

**No system is free of risk or impossible to hack.** This document says what was tested, what was repaired, and what only the hospital can do.

## 1. Do these first

| What | Why |
|---|---|
| Change every password that came with the program, on every installation | The first passwords are printed in this public repository |
| Switch off test accounts and give every administrator two-step sign-in | One weak administrator account opens everything |
| Install this version | Only then do the repairs below protect an installation |
| Back up `App_Data/keys` together with the database | Without this folder the stored two-step keys and provider passwords cannot be read. Keep it apart from the database copies |

After the new version is installed, a published password is refused from the internet. Sign in once on the server itself or in the hospital network, and choose a new one.

## 2. Faults found and repaired

| Fault | Danger | Now |
|---|---|---|
| A patient name could run as a script on three staff pages (appointments, calendar, staff) | Anyone who can enter a name could act as the staff member who looks at it | Names are shown as text only |
| Website pages could contain scripts | A website editor could attack visitors and administrators | Scripts, event handlers and forms are removed |
| A sign-in cookie kept working after signing out | A copied cookie stayed valid | Signing out ends it at once |
| A switched-off account stayed signed in | Former staff kept access | Ends within about a minute |
| Two-step codes could be guessed by entering the password again and again, and a code could be used twice | Two-step sign-in could be worn down | Five wrong codes lock the account for 15 minutes; a code works once |
| Published passwords worked over the internet | Anyone could read and try them | Refused over the internet; a change is required |
| An administrator could switch off a SuperAdmin | Loss of control over the system | Only a SuperAdmin can; nobody can switch off their own account |
| "Activate account" showed a temporary password that was never set | The person could not sign in | The password works once and must then be changed |
| Keys of payment, SMS and e-mail providers and two-step keys were stored as plain text | A copy of the database gave them away | Encrypted; old values are converted at the first start |
| Outdated packages with known security faults | Known attacks | Updated; the build fails when a new one becomes known |
| Scripts from content networks were loaded without a check | A changed file would run in the program | Each has a checksum |
| Some error messages showed internal details | Help for attackers | Plain messages |
| Opening a visit, admission, result or bill was not logged | Curious looks could not be found | Logged with person and time |
| Recovery codes were made but never shown | Nobody could use them | Shown once; new ones can be made |
| Profile pictures were checked by name only | Other files could be stored | The content is checked |

## 3. Comparison with the requirements

**Met** = the program does it. **Hospital** = needs a person, a contract or a setting.

| Requirement | Program | Hospital |
|---|---|---|
| **APP 1** Privacy policy | Met: `/Home/Privacy`, linked from sign-in, portal and website | Read it, add the contact person under **Set Up → Privacy**, have it checked by a lawyer |
| **APP 1.7–1.9** Say in the policy where a computer program makes or supports important decisions (since 10 December 2026) | Met: described in the policy. The program warns; staff decide | Add other programs the hospital uses |
| **APP 3, 5** Collect what is needed and tell people | Met: notice at booking and registration | Paper forms |
| **APP 6, 7** Use and disclosure, no advertising | Met: each role sees its own area; opening records is logged | Look at the audit log regularly |
| **APP 8** Sending data abroad | The help assistant works locally unless an outside service is switched on | Check where the server, backups and e-mail/SMS providers are |
| **APP 11** Protect information | Met for the program: sections 2 and 4 | Server, network, backups: section 5 |
| **APP 12** Give a copy | Met: the patient downloads a copy; the hospital can make the full one | Answer requests within 30 days |
| **APP 13** Correct | Met: request in the portal, with a deadline | Decide and answer |
| **Notifiable Data Breaches** Assess within 30 days, tell people and the OAIC | Register with the deadline under **Privacy → Breaches** | Follow the plan in section 6 |
| **Keeping health records** (NSW, Victoria, ACT: seven years, children until 25) | Records are not deleted; the policy says so | Check the law of the state |
| **My Health Record** | Not connected, so these rules do not apply yet | Only after registration and conformance testing |
| **Cyber Security Act 2024** Report a ransom payment within 72 hours (turnover above $3 million, or critical infrastructure) | – | In the breach plan |

### Essential Eight (Australian Signals Directorate)

| Measure | State |
|---|---|
| Two-step sign-in | Required for administrators. Can be required for all staff: **Security & Backups → Require two-step login for all staff**. Recommended before use over the internet |
| Limit administrator rights | Roles and modules; SuperAdmin accounts protected |
| Update applications | Program packages are current and checked at every build. **Hospital:** SQL Server, .NET, browsers |
| Update operating systems | **Hospital** |
| Regular backups | Made by the program at the times you set, checked and kept as long as you set. **Hospital:** switch the plan on, a copy elsewhere, a restore test, the keys folder |
| Application control, Office macros, hardening of user applications | **Hospital** (computers and server) |

The maturity level of the hospital cannot be stated: it depends on the server and computers, which were not checked.

## 4. What was tested

| Test | Result |
|---|---|
| Rule tests (xUnit) | 263 passed, 0 failed |
| `attack.js`: every page address without an account and as a patient, SQL, scripts in names and website text, guessed codes, copied cookie, switched-off account, forged fields and pictures, server files | 17 passed, 0 failed |
| `security.js`: other hospitals' and patients' records, roles, files, forms without a token, forged payments, lockout | 72 passed, 0 failed |
| `everything.js`: every page each of the ten test roles reaches, every button, every form once | No faults: 2,718 pages, 310 buttons, 615 forms (counted per role) |
| Other suites: patient journey, operations, portal, SuperAdmin, reports, assistant, all menu pages | 265 passed, 0 failed |
| Assistant in Spanish and French; licence expired | 8 and 43 passed, 0 failed |
| Published password from an internet address / from the hospital network | Refused / must be changed first |
| Packages with known security faults (`dotnet list package --vulnerable`) | None |

After `everything.js`, the licence test and the language test, one more fault was repaired: the list of finished reports came from a cache. Those three were not repeated; all other suites ran on the final program.

`everything.js` shows that nothing crashes, is closed by mistake or stays without effect. It does not prove that every figure is right. Not pressed: sign-out, backups, printing and switching off staff; the last was tested in `attack.js`. File downloads were not all opened.

The attack test is `tests/browser/attack.js`; it refuses to run against the live system.

## 5. What remains with the hospital

1. An **independent penetration test** before real patient data is used over the internet.
2. A real server and domain. The present address goes through a free tunnel service; traffic passes servers outside the hospital.
3. Two-step sign-in for all staff.
4. Full-disk encryption of the server and of backups.
5. A person responsible for privacy, and staff training.
6. Contracts with providers that can see data (hosting, e-mail, SMS, payment).
7. Keeping the audit log at least 12 months; the default is 365 days.
8. Clinical approval of Emergency, Nursing, Clinical Chart and Specialty. They are switched off on the live system.

Known limits in the program: scripts inside pages are still allowed by the content policy (`unsafe-inline`), because older pages need them; the list of signed-out sessions is kept in memory, so after a restart a copied cookie would work until it expires, unless the account was changed; e-mail notices contain no medical details, but e-mail itself is not encrypted.

## 6. Plan for a data breach

1. **Stop it.** Switch off the account (ends its session within a minute) or the server's connection. Do not delete anything.
2. **Write it down** under **Privacy → Breaches**: when, what, how many people. The program shows the last day for the assessment.
3. **Find out** in the audit log who opened what. Save the log.
4. **Assess** within 30 days whether serious harm is likely. Health information usually weighs heavily. Ask a lawyer.
5. **Tell** the OAIC and the people concerned as soon as possible when serious harm is likely.
6. **Report** cyber attacks to the Australian Cyber Security Centre (cyber.gov.au, 1300 292 371). A ransom payment must be reported within 72 hours if the Act applies.
7. **Learn.** Change passwords and keys, repair the cause, note it in the register.

Names and telephone numbers to fill in: privacy officer, IT, management, lawyer, insurer.

## Sources

- [OAIC: APP 1 guidelines](https://www.oaic.gov.au/privacy/australian-privacy-principles/australian-privacy-principles-guidelines/chapter-1-app-1-open-and-transparent-management-of-personal-information) and [fact sheet on APP 1.7–1.9](https://www.oaic.gov.au/__data/assets/pdf_file/0021/269013/APP-1.7-1.9-Transparency-Obligation-Fact-Sheet.PDF)
- [OAIC: Notifiable Data Breaches](https://www.oaic.gov.au/privacy/privacy-guidance-for-organisations-and-government-agencies/preventing-preparing-for-and-responding-to-data-breaches/data-breach-preparation-and-response/part-4-notifiable-data-breach-ndb-scheme)
- [ASD: ransomware payment reporting](https://www.cyber.gov.au/srp/ransomware-payment)
