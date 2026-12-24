# Load test

24 December 2026. Compared with version 2.1: [PERFORMANCE_TEST_REPORT.md](PERFORMANCE_TEST_REPORT.md).

## How it was measured

| | |
|---|---|
| Computer | One Windows 11 office computer. Program, SQL Server Express and the test itself share it |
| Data | Separate database with invented records: 40,077 patients, 150,175 appointments, 100,367 bills |
| Load | 10, 25, 50 and 100 people at once for 12 seconds each, **without any pause** between pages. Real people read and type, so 100 such "people" stand for many more |
| Pages | The 12 main pages of staff and portal |

## Result

| People at once | Pages a second | Median | 95% faster than | 99% faster than | Errors | Processor: program | Processor: SQL Server | Memory: program | Memory: SQL Server | Statements a second |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 10 | 61 | 0.10 s | 0.48 s | 0.61 s | 0 of 737 | 13% | 33% | 1.6 GB | 1.0 GB | 2,088 |
| 25 | 77 | 0.21 s | 0.91 s | 1.22 s | 0 of 922 | 16% | 45% | 1.3 GB | 1.0 GB | 2,573 |
| 50 | 81 | 0.43 s | 1.68 s | 2.05 s | 0 of 968 | 16% | 46% | 1.2 GB | 1.0 GB | 2,658 |
| 100 | 74 | 1.06 s | 3.38 s | 3.77 s | 0 of 885 | 15% | 46% | 1.2 GB | 1.1 GB | 2,325 |

Processor: share of the whole computer.

Single pages with the large database: 32 to 299 ms (median of ten). Signing in until the first page: 0.5 s.

Repeated on 25 December 2026 with the computer otherwise idle: 79, 75 and 77 pages a second with 25, 50 and 100 people, median 0.21, 0.48 and 0.91 s, no error. With another copy of the program and the language model in memory, the slowest pages at 100 people took twice as long (95%: 7.6 s instead of 3.8 s).

## What it means

- **Nothing failed, up to 100 at once.** About 80 pages a second is the most this computer delivers; with more people the pages get slower, not wrong.
- **The database is the limit**, not the program. SQL Server Express uses at most four processor cores and about 1.4 GB of memory. A large hospital needs the Standard edition.
- Pages with 10 to 50 people are a little slower than in version 2.1 (95%: 1.68 s instead of 1.51 s at 50). Differences of this size also come from the measurement itself.
- The memory of the program did not grow with the number of people. A test over days was **not** made.

## Not measured

Hospital network, a real server, mobile networks, days of use, many people writing at once, the assistant's model under load (it answers two questions at a time; the others get the help text).

## Repeat

```
MEDYX_URL=http://localhost:5601 MEDYX_DB=<large copy> PEOPLE=10,25,50,100 node tests/browser/performance.js
```
