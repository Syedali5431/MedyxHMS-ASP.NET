# Screens, browsers and accessibility

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-25. Only test copies with invented patients were used.

| What | How | State |
|---|---|---|
| Nine sizes from 360 × 800 to 2560 × 1440 points: the 20 main pages of an administrator and 14 pages of the portal | `screens.js` in Chrome; the portal also in Edge in four sizes | tested |
| WCAG 2.0, 2.1 and 2.2 A and AA rules of axe-core | `accessibility.js`: every page the eleven roles can open, also at a width of 320 points for sideways scrolling; pages of single records; the main pages in every colour theme | tested |
| Keyboard only, focus, dialogs | `keyboard.js`, `menu.js` | tested |
| Languages, right-to-left writing | `languages.js` | tested; the translations need a person who speaks the language |
| Firefox 162 | the suites of [FIREFOX_AU_CORE_REPORT.md](FIREFOX_AU_CORE_REPORT.md) | tested on 26 December 2026 |
| Safari | no Apple device | BLOCKED |
| Real telephones, a screen reader used by a person | no device, no person | BLOCKED |

Automatic rules find only a part of all barriers. A person who depends on assistive technology should try the program.

## accessibility-accountant1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 66 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-admin1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 231 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-doctor1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 137 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-lab1.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 61 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-nurse1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 104 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-pathologist1.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 57 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-patient1.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 22 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-pharmacist1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 64 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-radiologist1.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 57 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-receptionist1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 73 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-records1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 38 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-superadmin1.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| no WCAG A/AA violation on 237 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-themes11.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 144 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## accessibility-themes21.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| there were pages to look at | PASSED |
| no WCAG A/AA violation on 88 pages | PASSED |
| no page scrolls sideways at 320 px | PASSED |

## screens-admin.js: 9 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| admin: 360 x 800, 20 pages | PASSED |
| admin: 390 x 844, 20 pages | PASSED |
| admin: 768 x 1024, 20 pages | PASSED |
| admin: 1024 x 768, 20 pages | PASSED |
| admin: 1280 x 720, 20 pages | PASSED |
| admin: 1366 x 768, 20 pages | PASSED |
| admin: 1536 x 864, 20 pages | PASSED |
| admin: 1920 x 1080, 20 pages | PASSED |
| admin: 2560 x 1440, 20 pages | PASSED |

## screens-patient.js: 9 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| patient: 360 x 800, 14 pages | PASSED |
| patient: 390 x 844, 14 pages | PASSED |
| patient: 768 x 1024, 14 pages | PASSED |
| patient: 1024 x 768, 14 pages | PASSED |
| patient: 1280 x 720, 14 pages | PASSED |
| patient: 1366 x 768, 14 pages | PASSED |
| patient: 1536 x 864, 14 pages | PASSED |
| patient: 1920 x 1080, 14 pages | PASSED |
| patient: 2560 x 1440, 14 pages | PASSED |

## screens-patient-msedge.js: 4 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| patient: 360 x 800, 14 pages | PASSED |
| patient: 768 x 1024, 14 pages | PASSED |
| patient: 1366 x 768, 14 pages | PASSED |
| patient: 1920 x 1080, 14 pages | PASSED |

## keyboard.js: 6 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| staff: the first key press offers the way past the menu | PASSED |
| staff: every stop is visible and shows the focus | PASSED |
| patient portal: the first key press offers the way past the menu | PASSED |
| patient portal: every stop is visible and shows the focus | PASSED |
| a dialog takes the focus, closes with Escape and gives the focus back | PASSED |
| sign-in works with the keyboard only | PASSED |

## menu.js: 12 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| phone, closed menu: its links cannot be reached with the keyboard | PASSED |
| phone, closed menu: no WCAG fault | PASSED |
| phone: a button in the top bar opens the menu | PASSED |
| phone, open menu: every entry shows its name | PASSED |
| phone, open menu: the focus is on a visible entry | PASSED |
| phone: the same button closes the menu | PASSED |
| phone, open menu: no WCAG fault | PASSED |
| phone: Escape closes the menu and returns to the button | PASSED |
| phone: a page is reached through the menu | PASSED |
| computer: every entry shows its name | PASSED |
| computer, folded menu: icons only, but the names stay for screen readers | PASSED |
| computer, folded menu: the names appear under the mouse | PASSED |

## languages.js: 16 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| with one language there is no list | PASSED |
| a nurse cannot open the settings | PASSED |
| an administrator offers three languages | PASSED |
| a nurse reads Spanish; clinical words stay English | PASSED |
| another person still reads English | PASSED |
| the choice follows the person to another browser | PASSED |
| validation messages are translated, the data is not | PASSED |
| the PDF of a report works in French | PASSED |
| a patient reads Arabic from right to left | PASSED |
| forms send English values in Arabic too | PASSED |
| an administrator cannot approve clinical words | PASSED |
| a doctor approves them and the nurse sees them | PASSED |
| the approval can be withdrawn | PASSED |
| a language that is not offered and a foreign address are refused | PASSED |
| the choice works before the sign-in | PASSED |
| changes are in the audit trail | PASSED |
