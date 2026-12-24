# Audit of the whole system

24 December 2026. Done on version 2.1 before the work on 2.2: code read, program run, tests repeated ([baseline](BASELINE_TEST_RESULTS.md)). State of every requirement: [FEATURE_VERIFICATION_MATRIX.md](FEATURE_VERIFICATION_MATRIX.md).

## What is there

| | Version 2.1 | Version 2.2 |
|---|---:|---:|
| Pages in the page list | 296 | 305 |
| Tables | 179 | 183 |
| Help topics | 173 | 185 |
| Built-in reports | 44 | 44 |
| Colour themes | 22 | 22 |

One ASP.NET Core 8 application with one SQL Server database. There are no EF Core migrations: missing tables are added at the start, existing ones are never changed.

## What was missing or weak

| Finding | Requirement | Stage | Result |
|---|---|---|---|
| No single sign-on | MD63 | 6 | Built with OpenID Connect |
| Only start-up data for a mobile app | MD20, MD62 | 7 | Interface and Android app |
| Backups by hand only, restore never proved | new MD64 | 10 | Schedule, retention, notice, restore test |
| Triage scale could be changed by one person without a trace | MD33 | 3 | Versions and second doctor (MD65) |
| Patients saw results nobody had signed | MD19 | 3 | Release after signature (MD66) |
| FHIR checked only with the data model | MD53 | 4 | Checked with the R4 definitions |
| A third of loosely worded questions not answered at once | MD58 | 8 | 71.9% without, 95.5% with the model on the frozen set |
| Interface in English only | new MD67 | 9 | Portal and main pages in three languages, not reviewed |
| Report figures not compared with the data | MD15, MD18 | 2, 12 | Money reports, bills and salaries compared; four faults found |
| Made-up figures in an old report service | MD18 | 2 | Removed. No page used them |

## What cannot be finished without others

| Item | Needed |
|---|---|
| Medicine data, alert rules, triage scale, forms | Licence and qualified people ([checklist](../clinical/CLINICAL_APPROVAL_CHECKLIST.md)) |
| Analysers, image archive | Device and network of the hospital |
| Payments, insurers, mail, SMS | Accounts and agreements |
| Single sign-on with a real provider | Registration at the provider of the hospital |
| iOS app, app shops | Mac, developer accounts |
| Independent security test | External company |

## Method and limits

- Every page and saving action was asked for as eleven roles and as a visitor; every page was opened, its buttons pressed and its forms sent.
- The audit was made by the developer. It does not replace an independent one.
- The live system was not tested.
