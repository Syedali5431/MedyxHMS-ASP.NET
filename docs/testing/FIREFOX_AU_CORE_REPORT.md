# Firefox and AU Core

26 December 2026. Internal test on copies with invented patients. The live system was not used.

## Firefox

Mozilla Firefox 162.0.2 for Windows, the ordinary version, without a visible window. The same tests as in Chrome, on three new databases.

**Result: 838 checks passed, 0 failed at the end.** No page needed a change for Firefox.

| Area | Suites | Passed |
|---|---|---|
| Every page, button and form of the eleven roles, with the automatic accessibility rules | `everything.js` with `AXE=1` | 11 of 11 roles |
| Pages, menu on a phone, keyboard, nine screen sizes, languages | `pages`, `menu`, `keyboard`, `screens`, `languages`, `accessibility` | 64 |
| Clinical work | `clinical`, `medication-safety`, `operations`, `diagnostics`, `triage-scale`, `trial`, `actions` | 246 |
| Video consultation with camera and sound | `telemedicine` | 27 |
| Office, money, staff, reports | `workflows`, `staff`, `records`, `reports`, `claims`, `payments`, `lists`, `superadmin`, `australian-data`, `fhir` | 239 |
| Patient portal, assistant | `portal`, `assistant` | 149 |
| Security and wrong input | `security`, `attack`, `inputs`, `remaining` | 102 |

**Not repeated in Firefox,** because no browser takes part or the browser makes no difference: the interface of the phone app, figures of reports, speed, backups, loss of the database, the test of all addresses by role. Paper: the call of the print window was noted, nothing was printed. Firefox on a phone was not tested.

### Failures on the way

| What | Cause |
|---|---|
| A dose was missing on the medication chart around midnight | **Fault of the program, V66**, repaired. It has nothing to do with Firefox: the test happened to run at 23:56 |
| A dose for "today 00:01" was refused at 23:56 | Fault of the test: the dose lay before the start of the order. The program was right |
| No frame around the focused element | The test had two windows open; Firefox shows the frame in the front one |
| The run waited for ever at a slip | The print window waits for a person. The tests now note the call |
| The fields of a payment form could not be read | Limit of the test tool. The page itself now says what it sends; amount and signature are checked |
| No picture in the video call | Firefox gives no network address to a page that was loaded from the computer's own address `[::1]`; an empty page shows the same. From a normal network address and from `127.0.0.1` it works. The counter of pictures used by the test stays at 0 in Firefox and was replaced |
| A form of the oncology service took more than eight seconds | Three test runs at the same time. It passed when repeated |
| A page was "interrupted by another navigation" (bookkeeper once, SuperAdmin twice) | The test opened the next page while the button pressed before was still loading its own. The test now asks again, at most three times |

## AU Core

> **Repeated on 27 December 2026** with 305 resources: 0 errors.

| Item | Value |
|---|---|
| Tool | HL7 validator 7.0.10 (`validator_cli.jar`), checksum compared with the one of the publisher |
| Rules | `hl7.fhir.au.core` 2.0.0 with AU Base 6.0.0; codes checked with the terminology server of HL7 |
| Sample | 137 resources of nine invented patients, all 14 types of the interface |
| Repeat it | `tests/browser/au-core.js` |

**Result: 0 errors** when the program has the rights **Also Australian details** and **Also SNOMED CT codes for vital signs**.

The first run had errors in all vital signs: AU Core demands a SNOMED CT code beside the LOINC code. The program now sends the eight codes named in the AU Core package. This is a right of its own, because SNOMED CT needs a licence (free of charge in Australia after registration). Existing connections are unchanged.

Five types have no profile in AU Core 2.0.0 and were checked against FHIR R4 only: Appointment, DiagnosticReport, DocumentReference, MedicationAdministration, ServiceRequest; also oxygen saturation, pain and blood glucose.

**Warnings that stay:**

- No national codes for laboratory tests, procedures and allergies: the hospital has to map its lists. AU Core allows text when no code is known.
- A gender in the person's own words has no code. It is sent as it was said.
- No readable summary (narrative) in the resources. This is a recommendation.

**What this does not mean:** the *content of the tested sample* meets the profiles. It is no certificate, and the *interface as a whole* is not claimed to conform: some searches and the codes above are missing. The sign-in for apps came later the same day ([SMART_APP_SIGN_IN.md](../integrations/SMART_APP_SIGN_IN.md)). No partner system was connected.

## Only names of codes left the computer

The validator asks the terminology server of HL7 (`tx.fhir.org`) whether codes exist. The sample contained invented patients only. **Never run it with records of real patients.**
