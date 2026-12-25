"PASSED" means that the named outcome was seen: a dialog, another page, a question to the server, a change on the page or, for forms, an entry in the audit log. A click without any outcome is a failure.

**Double clicks and slow networks.** A form that was sent stays blocked until the answer comes, and the server recognises the same form for ten seconds (V46, V54). **Dangerous actions** (delete, deactivate, cancel) ask for a confirmation; the crawler leaves them out because it would destroy its own test data. `actions.js` and the suites of each module carry them out one by one.

**The one button without an effect** in the table ("Add Field" of an own report) lies on a tab the crawler had not opened. `remaining.js` presses it and checks the saved columns.
