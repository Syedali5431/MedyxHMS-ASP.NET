# Upgrade: state and continuation checklist (2026-12-20)

Branch `feature/clinical-modules-and-local-ai`. Nothing is pushed. Work runs against the copy `MedyxHMS_Upgrade`, never against `MedyxHMS`.
Backup taken before the upgrade: `MedyxHMS_before_upgrade.bak`.

## Done
- Clinical, operations and specialist modules; local help assistant; licence continuity for patient care; bed, claim, CSRF, confidential chart and file access fixes.
- Unit tests on the current code: BedManagement 110, Chatbot.Security 101, MobileApi 3, all passed.
- Browser suites on the current code: `pages.js` (all 9 staff roles, admin 176 pages) and `clinical.js` (55) passed.
- `operations.js` (46), `assistant.js` (107), `security.js` (56) and `licence-expired.js` (43) also passed on the current code. The last one needs the licence of the test copy set to expired first (see the top of the file); without that it fails. Set the date back afterwards.

## To do
1. (Done: the rerun of all browser suites passed.)
2. `tests/browser/guides/modules.js` is a DRAFT. Its quoted error messages and FAQ answers are not all checked. Known to differ from the program: sign-in, appointment, bed, emergency, stock, laboratory, request, specialist case, payroll and incident messages. Correct them from the code before publishing anything.
3. Write `tests/browser/screenshots.js` (real screens to `docs/screenshots/`, and `access.json` = menu per role) and the guide generator. All patients in the test copy are seeded or synthetic.
4. Build the module and role guides in `docs/user-guides/`, then retire `docs/user guides/` (keep Functions, MedyxHMS-LIC and ProgrammerTrainingGuide elsewhere).
5. Rerun `tests/browser/build-help-index.js`: `Help/pages.json` still lists two removed assistant settings (appointment and billing guidance).
6. Test SuperAdmin pages (modules, security and backups, licence) with a synthetic SuperAdmin in the test copy only. Not tested so far.
7. Test the assistant with the model switched off, and in another language. Not tested in the browser so far.
8. Write `docs/MEDYX_EPIC_GAP_ANALYSIS.md`, `docs/COMPLETE_TEST_REPORT.md`, `docs/FINAL_IMPLEMENTATION_REPORT.md`, `tests/browser/README.md`.
9. Update PRD, Functionality, Function_List, Modules and INDEX in `docs/reference/`; `docs/design/OPENAI-CHATBOT-DESIGN.md` and `docs/COMPLETE-PAGE-DIRECTORY.md` still describe the old chatbot. There is no README.md in the root.
10. Final code review. Consider emptying the placeholder SMTP user and password in `appsettings.json`.

## Needs people or outside services
- Triage categories, specialist forms and alert rules need clinical validation. No medical rules are supplied.
- PACS, video service, payment provider and analyser connections need the hospital's own services.
