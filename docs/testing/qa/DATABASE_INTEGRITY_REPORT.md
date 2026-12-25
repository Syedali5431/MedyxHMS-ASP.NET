- **`integrity.js`** only reads: relations between tables, double numbers, beds and patients, sums of bills and payments, stock, dates, hospitals.
- **`concurrency.js`** lets several people save at the same moment. On the program before this check 8 of 9 cases failed: one bed held four patients (V42 to V47).
- **`reliability.js`** takes the database away and gives it back, and ends the program while payments are being saved. Afterwards every bill still equals its payments.
- **Structure:** a new database has 186 tables. The upgrade of a database of the version before was tested for release 2.2.

Existing databases are not corrected. Demo data made before this check can still contain the small mistakes of V53.
