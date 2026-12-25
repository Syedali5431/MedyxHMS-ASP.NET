# Environment of the quality check

> Complete quality check of 25 December 2026. Everything ran on one computer, against test copies with invented patients. The live system and its database were not used for tests.

| Part | Version |
|---|---|
| Computer | Windows 11 Enterprise 10.0.26300, Intel Core i7-10750H, 16 GB memory |
| .NET | SDK 10.0.405, ASP.NET Core runtime 8.0.33 (the program targets .NET 8) |
| Database | SQL Server 2025 Express 17.0.1000.7, 186 tables |
| Browsers | Chrome 159.0.8154.113, Edge 159.0.4402.78 |
| Browser automation | Playwright 1.61.0, Node.js 26.13.0, axe-core for accessibility |
| Rule tests | xUnit, three projects |
| Language model of the assistant | Ollama on the same computer, `qwen2.5:7b` |

## Test copies

- Two new databases were made with `scripts/Create-Database.ps1 -DemoData`: the way a hospital makes its own. Older test copies were used to find and to prove faults.
- Each copy has its own program, port and results folder. No copy can reach the live database: the connection is set when it starts.
- Two, for a short time three groups of tests ran at the same time. The speed was measured while nothing else ran. `sign-in-together.js`, `roles.js` and `reliability.js` ran alone on their copy.
- Every copy wrote a request log. `tests/browser/requests.js` reads from it which addresses were really answered.

## Not available

| What | Why | State |
|---|---|---|
| Firefox | Tested on 26 December 2026 with version 162 of Mozilla ([report](FIREFOX_AU_CORE_REPORT.md)) | TESTED |
| Safari, iPhone, iPad | No Apple device | BLOCKED |
| Real telephones and tablets | Sizes were emulated in Chrome and Edge | BLOCKED |
| Analysers, X-ray devices, image archives | Simulated over the network | REQUIRES EXTERNAL VALIDATION |
| Payment providers, insurers, sign-in providers | Simulated; no test account at a provider | REQUIRES EXTERNAL VALIDATION |
| Mail and text messages | No provider set up; the messages stay in the queue | REQUIRES EXTERNAL VALIDATION |
| Several servers, a hospital network | One computer cannot show it | NOT TESTED |
