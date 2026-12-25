# FHIR interface: architecture

## Decisions

| Question | Decision | Reason |
|---|---|---|
| Version | R4 (4.0.1) | [AU Core](https://hl7.org.au/fhir/core/) 2.0.0, the published Australian guide, uses R4 |
| Guide | Oriented on AU Core, **not** claimed as conformant | The Australian identifiers and background details are recorded ([list](AU_CORE_DATA.md)). A sample passed the HL7 validator, but national codes for tests, medicines and procedures are missing. The capability statement names no profile |
| Direction | Read-only | A clinical entry needs a responsible person. Writing by another program would pass the checks of the chart |
| Sign-in of programs | OAuth 2.0 client credentials | Works without a person, for example at night |
| Sign-in of people | SMART App Launch for doctors and nurses, one patient at a time ([SMART_APP_SIGN_IN.md](SMART_APP_SIGN_IN.md)) | The standard way for apps; the password stays here |
| Library | None in the program | The resources are small. The official .NET model (Hl7.Fhir.R4, BSD-3-Clause) is used in the tests to check them strictly |

## Parts

| Part | File |
|---|---|
| Addresses, errors, limits, audit | `Controllers/Integration/FhirController.cs` |
| Search, reading, visibility, clients and tokens | `Services/Integration/FhirService.cs` |
| Records to resources | `Services/Integration/FhirMapper.cs` |
| Access for programs (table `FhirClients`) | `Models/Integration/FhirClient.cs`, page **Admin > Setup / Settings > Connections** |

The interface reads the existing tables. There is no second copy of the data.

## Security

1. HTTPS only, except on the same computer.
2. Each program has a client id and a 256-bit random secret. The database holds the SHA-256 value only. The secret is shown once.
3. A token lasts 15 minutes. The client is looked up on every request, so switching it off works at once.
4. A client reads one hospital and only the resource types it was given. National numbers and background details need a right of their own. It ends on a date, two years ahead at most.
5. A patient is visible if they have a visit, order, result or bill at that hospital. A **confidential chart is never given out**.
6. "Not found" and "not allowed to see" give the same answer.
7. Clinical data is searched for one patient at a time. An unknown search parameter is refused, because ignoring it would give a wider answer.
8. 300 requests a minute for each client.
9. Reads, searches, tokens and refusals are in the audit log with client and patient.
10. The sign-in of the website alone does not open the interface.

Set `Fhir:Enabled` to `false` in the configuration to close it.

## Limits to know

- Vital signs, problems and allergies belong to the shared chart of the hospital group, as in the program itself. A client of one hospital therefore receives them even when another hospital of the group recorded them.
- Resources have no stored versions (`versioning: no-version`). A read returns an `ETag` made from the content.
- Before connecting a real partner, complete a privacy assessment and an agreement with them.
