# Accessibility report

Checked on 24 December 2026 against WCAG 2.2, levels A and AA.

## Result

| Check | Extent | Result |
|---|---|---|
| axe-core rules for WCAG 2.0, 2.1 and 2.2 A/AA | 226 staff pages, 28 portal and public pages, 40 pages that need a record or the super administrator | No violation left |
| All 22 colour themes | 9 to 12 main pages each (208 checks) | No violation left |
| Narrow screen, 320 px (same as 400% zoom) | 254 pages | No page scrolls sideways |
| Keyboard only (`tests/browser/keyboard.js`) | Staff pages, portal, sign-in, dialog | 6 of 6 passed |

The page run was made in Edge; earlier runs of the same pages in Chrome gave the same findings.

**This is not a declaration of conformance.** Automatic rules find only a part of all barriers. Not done: tests with a screen reader (NVDA, JAWS, VoiceOver), tests with people with disabilities, and a manual review of every page. Do these before you publish an accessibility statement.

## Faults found and fixed

| Fault | Pages | Now |
|---|---:|---|
| Fields and lists without a name for screen readers | up to 68 | About 300 labels are linked to their field; about 160 fields have a name of their own |
| Text too pale: light badges, yellow and light blue buttons, status colours | 44 | Colours with at least 4.5 : 1, worked out for each theme |
| Black text on dark red in the low-stock list, pale text on pale steps of the appointment status (dark theme) | 2 | Readable |
| Buttons and links with only a picture | 17 | They have a name and a tooltip |
| Menu of the patient portal had a wrong list structure | 22 | Corrected |
| No way past the menu with the keyboard | all | "Skip to the content" is the first stop |
| Wide tables could not be scrolled with the keyboard | 2 | They can take the focus |
| A failed sign-in was not announced | 1 | Announced |
| Buttons in the report designer too small | 1 | Larger |
| Movement for people who switched animations off | all | No movement |

A hospital can choose the accent colour of its public website. A colour that is too pale is deepened until white text on it can be read.

## Browsers

| Browser | State |
|---|---|
| Chrome (Windows) | All browser suites |
| Edge (Windows) | Accessibility run over all pages |
| Firefox 162 (Windows) | Every page of the eleven roles, keyboard, phone menu ([report](../testing/FIREFOX_AU_CORE_REPORT.md)) |
| Safari | **Not tested**: no Apple device |
| Phones and tablets | Only by screen size, not on real devices |

## Repeat the test

```
ROLES=admin SHARD=1/4 node tests/browser/accessibility.js     # one of four parts
RECORDS=1 node tests/browser/accessibility.js                 # pages that need a record
THEMES=1/4 node tests/browser/accessibility.js                # all colour themes, one of four parts
node tests/browser/keyboard.js
```
