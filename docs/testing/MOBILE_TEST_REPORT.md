# Mobile interface and app: test report

> **Repeated on 27 December 2026** with the server of the second quality check: app 23 of 23, interface 35 of 35 (one new check: the search for a colleague never shows a patient), rule tests 21 of 21.

24 December 2026, test copy with invented people.

| Test | What | Result |
|---|---|---|
| `MedyxHMS.MobileApi.Tests` | Client: tokens, refresh, errors, texts | 21 passed, 0 failed |
| `tests/browser/mobile-api.js` | Interface from outside, compared with the database | 34 passed, 0 failed |
| `tests/mobile/android.js` | The built app, used by tapping and typing | 24 passed, 0 failed (patient 16, staff 8) |

The app ran on an **emulated** Android phone. **A real phone and iOS were not tested.**

## What was tried

- **Patient in the app:** wrong password, sign-in, start page, booking (checked in the database), cancelling, bills, results with and without release, ended session, sign-out.
- **Staff in the app:** start page, patient search, chart summary, finishing a task (checked in the database), messages, shifts.
- **Interface:** other people's appointments, notices, messages and devices; roles; confidential charts; hospitals without access; copied and repeated keys; two refreshes at once; switched-off account; new password; address without https; many sign-ins from one address.

## Faults found and fixed

| Fault | Repair |
|---|---|
| Unsigned laboratory and imaging values were visible to patients, in the portal too | Shown only after signature; setting `Portal:ShowUnsignedResults` for hospitals that do not sign |
| After an ended session the app showed the sign-in page without a reason | It says why |

## Open

- Real phones of several makers and sizes; screen readers of the phones
- iOS: needs a Mac and an Apple account
- Signing and publishing the app
