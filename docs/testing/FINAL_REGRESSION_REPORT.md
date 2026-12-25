# Final regression

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-25. Only test copies with invented patients were used.

The last run of every suite. The first complete run on two new databases had no failures; after it, twelve more defects (V54 to V65) were found, most of them in actions no test had carried out. They were repaired and every suite was run again after V62. After the last three repairs (V63 to V65) the rule tests and the suites that touch them were repeated, not all suites. Details: `docs/FINAL_QA_CERTIFICATION_REPORT.md`, "What was run when".

| Suite | Passed | Failed | Finished |
|---|---|---|---|
| MedyxHMS.BedManagement.Tests (rule tests) | 461 | 0 |  |
| MedyxHMS.Chatbot.Security.Tests (rule tests) | 131 | 0 |  |
| MedyxHMS.MobileApi.Tests (rule tests) | 21 | 0 |  |
| accessibility-accountant1 | 2 | 0 | 2026-12-25 08:52 UTC |
| accessibility-admin1 | 2 | 0 | 2026-12-25 08:44 UTC |
| accessibility-doctor1 | 2 | 0 | 2026-12-25 08:44 UTC |
| accessibility-lab1 | 3 | 0 | 2026-12-25 08:59 UTC |
| accessibility-nurse1 | 2 | 0 | 2026-12-25 08:47 UTC |
| accessibility-pathologist1 | 3 | 0 | 2026-12-25 09:02 UTC |
| accessibility-patient1 | 3 | 0 | 2026-12-25 09:05 UTC |
| accessibility-pharmacist1 | 2 | 0 | 2026-12-25 08:56 UTC |
| accessibility-radiologist1 | 3 | 0 | 2026-12-25 09:05 UTC |
| accessibility-receptionist1 | 2 | 0 | 2026-12-25 08:50 UTC |
| accessibility-records1 | 2 | 0 | 2026-12-25 08:53 UTC |
| accessibility-superadmin1 | 2 | 0 | 2026-12-25 08:50 UTC |
| accessibility-themes11 | 3 | 0 | 2026-12-25 08:56 UTC |
| accessibility-themes21 | 3 | 0 | 2026-12-25 08:55 UTC |
| actions | 55 | 0 | 2026-12-25 09:36 UTC |
| assistant | 123 | 0 | 2026-12-25 09:34 UTC |
| assistant-languages | 8 | 0 | 2026-12-25 08:33 UTC |
| assistant-offline | 4 | 0 | 2026-12-25 08:34 UTC |
| attack | 18 | 0 | 2026-12-25 09:33 UTC |
| australian-data | 20 | 0 | 2026-12-25 09:08 UTC |
| backups | 11 | 0 | 2026-12-25 09:32 UTC |
| claims | 10 | 0 | 2026-12-25 09:14 UTC |
| clinical | 55 | 0 | 2026-12-25 09:13 UTC |
| concurrency | 10 | 0 | 2026-12-25 09:15 UTC |
| diagnostics | 22 | 0 | 2026-12-25 09:11 UTC |
| everything-accountant | 1 | 0 | 2026-12-25 08:58 UTC |
| everything-admin | 1 | 0 | 2026-12-25 08:59 UTC |
| everything-doctor | 1 | 0 | 2026-12-25 09:10 UTC |
| everything-lab | 1 | 0 | 2026-12-25 09:01 UTC |
| everything-nurse | 1 | 0 | 2026-12-25 09:12 UTC |
| everything-pathologist | 1 | 0 | 2026-12-25 09:02 UTC |
| everything-patient | 1 | 0 | 2026-12-25 09:03 UTC |
| everything-pharmacist | 1 | 0 | 2026-12-25 09:00 UTC |
| everything-radiologist | 1 | 0 | 2026-12-25 09:03 UTC |
| everything-receptionist | 1 | 0 | 2026-12-25 09:14 UTC |
| everything-superadmin | 1 | 0 | 2026-12-25 09:06 UTC |
| fhir | 24 | 0 | 2026-12-25 09:08 UTC |
| figures | 18 | 0 | 2026-12-25 09:20 UTC |
| figures-reports | 71 | 0 | 2026-12-25 09:21 UTC |
| figures-rows | 299 | 0 | 2026-12-25 09:24 UTC |
| inputs | 3 | 0 | 2026-12-25 09:29 UTC |
| integrity | 75 | 0 | 2026-12-25 09:20 UTC |
| keyboard | 6 | 0 | 2026-12-25 09:13 UTC |
| languages | 16 | 0 | 2026-12-25 09:14 UTC |
| licence-expired | 43 | 0 | 2026-12-25 08:32 UTC |
| lists | 30 | 0 | 2026-12-25 09:18 UTC |
| medication-safety | 23 | 0 | 2026-12-25 09:07 UTC |
| menu | 12 | 0 | 2026-12-25 09:13 UTC |
| mobile-api | 34 | 0 | 2026-12-25 10:05 UTC |
| mobile-app | 23 | 0 | 2026-12-25 10:07 UTC |
| operations | 47 | 0 | 2026-12-25 09:10 UTC |
| pages | 9 | 0 | 2026-12-25 08:35 UTC |
| payments | 21 | 0 | 2026-12-25 09:10 UTC |
| performance | 3 | 0 | 2026-12-25 10:01 UTC |
| permissions | 4 | 0 | 2026-12-25 08:35 UTC |
| portal | 26 | 0 | 2026-12-25 10:06 UTC |
| records | 76 | 0 | 2026-12-25 09:29 UTC |
| reliability | 9 | 0 | 2026-12-25 08:35 UTC |
| remaining | 8 | 0 | 2026-12-25 10:05 UTC |
| reports | 10 | 0 | 2026-12-25 09:19 UTC |
| roles | 2 | 0 | 2026-12-25 09:32 UTC |
| screens-admin | 9 | 0 | 2026-12-25 08:38 UTC |
| screens-patient | 9 | 0 | 2026-12-25 08:36 UTC |
| screens-patient-msedge | 4 | 0 | 2026-12-25 08:36 UTC |
| security | 75 | 0 | 2026-12-25 10:06 UTC |
| sessions | 10 | 0 | 2026-12-25 09:25 UTC |
| sign-in-together | 4 | 0 | 2026-12-25 09:34 UTC |
| sso | 40 | 0 | 2026-12-25 10:07 UTC |
| staff | 14 | 0 | 2026-12-25 09:13 UTC |
| superadmin | 13 | 0 | 2026-12-25 09:31 UTC |
| telemedicine | 27 | 0 | 2026-12-25 09:07 UTC |
| triage-scale | 8 | 0 | 2026-12-25 09:18 UTC |
| trial | 35 | 0 | 2026-12-25 09:09 UTC |
| workflows | 25 | 0 | 2026-12-25 09:12 UTC |

**Together:** rule tests 613 passed, 0 failed; browser checks 1546 passed, 0 failed.
