Automatic tests against known kinds of attack, on a test copy. They do not replace a test by an independent security company: **REQUIRES EXTERNAL VALIDATION**.

**Backup and restore.** `backups.js` makes a backup, restores it into a separate, disposable database and compares it. Nothing was restored over an existing database.

**Assistant and network.** Loss of the language model is tested in `assistant-offline.js`, a payment provider that does not answer in `payments.js`, a lost video connection in `telemedicine.js`.
