# Performance test report

Measured on 24 December 2026 with `tests/browser/performance.js`.

> **Repeated on 27 December 2026:** 230 pages, none above one second at the second opening (audit log at the first: 1.4 s). 100 people at once without a pause: 75 pages a second, half within 1.0 s, 95 of 100 within 3.3 s, none refused.

## How it was measured

| | |
|---|---|
| Computer | One Windows 11 office computer: application, SQL Server Express 2025 and test browser together |
| Program | Release build, separate copy on its own port |
| Data | Separate database with synthetic records only: 40,077 patients, 150,175 appointments, 100,367 bills (250,617 lines, 80,287 payments), 150,192 laboratory and 40,033 radiology results, 80,148 outpatient visits, 100,173 prescriptions, 608,426 audit rows |
| Pages | 219 pages once each, 12 main pages ten times, then 10, 25 and 50 people without any pause between pages |

These are figures of one computer. A server in a hospital, the network and real use will give others: repeat the test there before going live. The live system was not touched.

## Result

**Before, 23 of 219 pages needed more than a second, the slowest 14 seconds. Now none does.** The first opening after a start of the program can take longer (audit log once: 1.4 s).

| Page | Before | After |
|---|---:|---:|
| Bills | 14.1 s, 950 KB | 0.05 s, 88 KB |
| Appointments | 13.1 s, **195 MB** | 0.15 s, 135 KB |
| Appointment dashboard | 10.5 s | 0.5 s |
| Appointment calendar | 10.2 s | 0.05 s |
| Results to review | 7.5 s | 0.4 s |
| Laboratory results | 5.2 s, 1.8 MB | 0.05 s, 92 KB |
| Audit log | 2.7 s, 19 MB | 0.04 s, 105 KB |
| Patients | 2.5 s, **91 MB** | 0.06 s, 132 KB |
| Outpatients | 2.2 s | below 0.4 s |
| Forms with a patient list (13) | 1.3–1.9 s, 3–7 MB | below 0.4 s |

"Before" is one measurement of each page; "after" is the median of ten for the main pages and one measurement for the others.

Other main pages now (median / 95 of 100 are faster than):

| Page | Median | 95% |
|---|---:|---:|
| Sign-in until the first page is shown | 0.45 s | – |
| Dashboard | 0.20 s | 0.24 s |
| Patient search | 0.24 s | 0.29 s |
| Patient search in a form | 0.20 s | 0.23 s |
| Reports | 0.04 s | 0.05 s |
| Inventory | 0.04 s | 0.04 s |
| Patient portal | 0.24 s | 0.25 s |
| Audit log of a week as a file (about 30,000 rows) | 0.39 s | 0.49 s |

| People at the same time, no pauses | Pages a second | Median | 95% | Refused |
|---:|---:|---:|---:|---:|
| 10 | 67 | 0.08 s | 0.41 s | 0 |
| 25 | 81 | 0.20 s | 0.84 s | 0 |
| 50 | 86 | 0.41 s | 1.51 s | 0 |

## What was wrong

1. Lists read the whole table and were cut into pages afterwards. The database now does the filtering, sorting and paging (`Extensions/Paging.cs`).
2. The patient, appointment and audit pages sent every row to the browser. They now have pages of 25 or 50 rows.
3. The pager printed a link for each page, up to 15,000 links. One pager for all lists shows the pages around the current one (`Views/Shared/_Pager.cshtml`).
4. Forms carried a list of all patients. They now offer the newest 100 and a search box for all others. Hospitals with fewer than 100 patients see no change.
5. Dashboards read all records to count them. The database counts.
6. Nine indexes were missing. They are added at the start of the program if they are not there (`Services/Implementations/ListIndexes.cs`).

**Found on the way:** the inpatient list and the prescription list showed ten rows and had no way to the next page. Both have the pager now.

## Limits

- Exports of patients, appointments and bills still read everything that matches the filter. This is intended, but a PDF of tens of thousands of rows is slow. Use the filter or CSV.
- The bed plan and the inpatient dashboard read all beds and all admissions. They were fast here, with 97 admissions; many years of admissions were not tested.
- A search inside a name reads the whole patient table (0.2 s with 40,000 patients).
- The numbers of one computer say nothing about slow networks.

## Repeat the test

Make a copy of a test database, fill it with synthetic records, start the program on it on another port, then:

```
MEDYX_URL=http://localhost:5601 MEDYX_DB=<copy> node tests/browser/performance.js scan
MEDYX_URL=http://localhost:5601 MEDYX_DB=<copy> node tests/browser/performance.js
```

The program must have a valid licence and its key folder. The script stops when it is refused, because a refusal looks like a very fast page.
