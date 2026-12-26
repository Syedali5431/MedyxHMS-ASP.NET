Automatic tests against known kinds of attack, on a test copy. They do not replace a test by an independent security company: **REQUIRES EXTERNAL VALIDATION**.

**Records of other hospitals.** `foreign-records.js` sends every saving action with the numbers of records of other hospitals, as the roles that may use it, and then compares all records of those hospitals. It found that deleting a test from the catalogue removed results in every hospital (V77). `deletions.js` checks what goes with a deleted record.

**Messages between staff.** `messages.js`: nobody reads, answers or deletes a message of other people (V71).

**Backup and restore.** `backups.js` makes a backup, restores it into a separate, disposable database and compares it. Nothing was restored over an existing database.

**Assistant and network.** Loss of the language model is tested in `assistant-offline.js`, a payment provider that does not answer in `payments.js`, a lost video connection in `telemedicine.js`.
