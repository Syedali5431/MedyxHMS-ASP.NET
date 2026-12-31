| What | How | State |
|---|---|---|
| Nine sizes from 360 × 800 to 2560 × 1440 points: the 20 main pages of an administrator and 14 pages of the portal | `screens.js` in Chrome; the portal also in Edge in four sizes | tested |
| WCAG 2.0, 2.1 and 2.2 A and AA rules of axe-core | `accessibility.js`: every page the eleven roles can open, also at a width of 320 points for sideways scrolling; pages of single records; the main pages in every colour theme | tested |
| Keyboard only, focus, dialogs | `keyboard.js`, `menu.js` | tested |
| Languages, right-to-left writing | `languages.js` | tested; the translations need a person who speaks the language |
| Firefox 162 | workflows, clinical work, portal, messages, deletions, keyboard, menu, sessions; more suites in `docs/testing/FIREFOX_AU_CORE_REPORT.md` | tested on 27 December 2026 |
| Edge | screens, menu, workflows, portal | tested on 27 December 2026 |
| Safari | no Apple device | BLOCKED |
| Real telephones, a screen reader used by a person | no device, no person | BLOCKED |

Automatic rules find only a part of all barriers. A person who depends on assistive technology should try the program.
