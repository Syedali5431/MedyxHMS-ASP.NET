# Accessibility: verification of version 2.2

24 December 2026, against WCAG 2.2, levels A and AA, with axe-core. Earlier faults and repairs: [ACCESSIBILITY_REPORT.md](ACCESSIBILITY_REPORT.md).

| Check | Extent | Result |
|---|---|---|
| Staff pages | 226 pages, with the new ones for sign-on, app and languages | No violation |
| Portal and public pages | 27 pages | No violation |
| Pages of single records and of the SuperAdmin | {{axe-records}} | No violation |
| All 22 colour themes | {{axe-themes}} | No violation |
| Narrow screen, 320 px | All pages above | No page scrolls sideways |
| Keyboard | Staff pages, portal, sign-in, dialog | {{keyboard}} |
| Arabic, from right to left | {{axe-arabic}} | No violation |

| Browser or device | State |
|---|---|
| Chrome, Edge on Windows | Tested |
| Firefox, Safari | **Not tested** |
| Phone | Screen size in the browser; app on an emulated Android phone |
| Screen reader (NVDA, JAWS, VoiceOver, TalkBack) | **Not tested** |

**This is not a statement of conformance.** A program finds only a part of all barriers. Before a statement is published, people with disabilities must try the main tasks: signing in, finding a patient, booking, reading a result, paying.
