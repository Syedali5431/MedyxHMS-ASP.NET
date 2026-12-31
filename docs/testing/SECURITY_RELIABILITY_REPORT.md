# Security and reliability

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

Automatic tests against known kinds of attack, on a test copy. They do not replace a test by an independent security company: **REQUIRES EXTERNAL VALIDATION**.

**Records of other hospitals.** `foreign-records.js` sends every saving action with the numbers of records of other hospitals, as the roles that may use it, and then compares all records of those hospitals. It found that deleting a test from the catalogue removed results in every hospital (V77). `deletions.js` checks what goes with a deleted record.

**Messages between staff.** `messages.js`: nobody reads, answers or deletes a message of other people (V71).

**Backup and restore.** `backups.js` makes a backup, restores it into a separate, disposable database and compares it. Nothing was restored over an existing database.

**Assistant and network.** Loss of the language model is tested in `assistant-offline.js`, a payment provider that does not answer in `payments.js`, a lost video connection in `telemedicine.js`.

## security.js: 74 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| doctor opens /IPD/Details/{id} of the own hospital | PASSED |
| doctor cannot open /IPD/Details/{id} of another hospital | PASSED |
| doctor opens /OPD/Details/{id} of the own hospital | PASSED |
| doctor cannot open /OPD/Details/{id} of another hospital | PASSED |
| doctor opens /Lab/ResultDetails/{id} of the own hospital | PASSED |
| doctor cannot open /Lab/ResultDetails/{id} of another hospital | PASSED |
| doctor opens /Radiology/ResultDetails/{id} of the own hospital | PASSED |
| doctor cannot open /Radiology/ResultDetails/{id} of another hospital | PASSED |
| doctor opens /Appointment/Details/{id} of the own hospital | PASSED |
| doctor cannot open /Appointment/Details/{id} of another hospital | PASSED |
| accountant opens /Billing/Details/{id} of the own hospital | PASSED |
| accountant cannot open /Billing/Details/{id} of another hospital | PASSED |
| accountant opens /PurchaseBills/Details/{id} of the own hospital | PASSED |
| accountant cannot open /PurchaseBills/Details/{id} of another hospital | PASSED |
| patient opens the own /PatientPortal/Appointments/Details?id={id} | PASSED |
| patient cannot open /PatientPortal/Appointments/Details?id={id} of somebody else | PASSED |
| patient cannot open /PatientPortal/Appointments/Reschedule?id={id} of somebody else | PASSED |
| patient opens the own /PatientPortal/Bills/Details?id={id} | PASSED |
| patient cannot open /PatientPortal/Bills/Details?id={id} of somebody else | PASSED |
| patient opens the own /PatientPortal/Bills/Download?id={id} | PASSED |
| patient cannot open /PatientPortal/Bills/Download?id={id} of somebody else | PASSED |
| patient cannot open /PatientPortal/Documents/Download/{id} of somebody else | PASSED |
| patient: /Patient is closed | PASSED |
| patient: /ClinicalChart is closed | PASSED |
| patient: /Billing is closed | PASSED |
| patient: /Staff is closed | PASSED |
| patient: /Orders is closed | PASSED |
| patient: /Results is closed | PASSED |
| patient: /Emergency is closed | PASSED |
| patient: /Nursing is closed | PASSED |
| patient: /Quality is closed | PASSED |
| patient: /Report is closed | PASSED |
| patient: /Chatbotadmin/Settings is closed | PASSED |
| doctor: /Payroll is closed | PASSED |
| doctor: /Staff/Create is closed | PASSED |
| doctor: /SecuritySettings is closed | PASSED |
| doctor: /UserManagement is closed | PASSED |
| doctor: /ChatbotAdmin/Settings is closed | PASSED |
| doctor: /Audit is closed | PASSED |
| doctor: /Claims/Create is closed | PASSED |
| accountant: /ClinicalChart is closed | PASSED |
| accountant: /Emar is closed | PASSED |
| accountant: /Orders is closed | PASSED |
| accountant: /Results is closed | PASSED |
| accountant: /Nursing is closed | PASSED |
| accountant: /Staff/Create is closed | PASSED |
| accountant: /SecuritySettings is closed | PASSED |
| without signing in every staff page asks for it | PASSED |
| radiology image: the treating side opens it | PASSED |
| radiology image: closed without signing in | PASSED |
| radiology image: closed to another patient | PASSED |
| radiology image: closed to finance | PASSED |
| download files are not served directly | PASSED |
| form without a token is refused: /Patient/Create | PASSED |
| form without a token is refused: /Orders/Create | PASSED |
| form without a token is refused: /Chatbot/AskJson | PASSED |
| form without a token is refused: /Billing/Create | PASSED |
| form without a token is refused: /BedManagement/SetStatus | PASSED |
| form without a token is refused: /Emar/Administer | PASSED |
| sign-in does not forward to another website | PASSED |
| a posted record cannot be signed, dated or placed in another hospital by its sender | PASSED |
| insurance of one patient cannot be moved to another by its number | PASSED |
| security headers are set | PASSED |
| the sign-in cookie is closed to scripts and other sites | PASSED |
| typed HTML is shown as text | PASSED |
| allergies of the chart are on the patient, visit and admission pages | PASSED |
| the dashboard shows money only to people who may see bills | PASSED |
| a reserved bed cannot be changed past the reservation | PASSED |
| five wrong passwords lock the account | PASSED |
| forged payment confirmations are not booked | PASSED |
| no script or server errors for doctor | PASSED |
| no script or server errors for patient | PASSED |
| no script or server errors for admin | PASSED |
| no script or server errors for accountant | PASSED |

## attack.js: 18 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| none of 361 pages opens without signing in | PASSED |
| a patient opens none of the staff pages | PASSED |
| SQL in a search is refused or treated as text | PASSED |
| a name with an apostrophe can be searched for | PASSED |
| a script typed as a name does not run on any page | PASSED |
| a script in a website page is taken out | PASSED |
| a copied cookie is worthless after signing out | PASSED |
| switching an account off ends its session within about a minute | PASSED |
| pages with patient information are not kept by the browser | PASSED |
| guessing two-step codes locks the account | PASSED |
| an administrator cannot switch off a SuperAdmin or the own account | PASSED |
| a web page named as a picture is refused | PASSED |
| folders of the server cannot be read | PASSED |
| the program does not tell its name, and scripts from elsewhere are checked | PASSED |
| a script or handler that gets into a page does not run | PASSED |
| a patient can ask for and download the own information only | PASSED |
| forged fields do not change somebody else's record | PASSED |
| no server errors | PASSED |

## foreign-records.js: 1 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 341 saving actions with numbers of other hospitals (24156 requests): no record of another hospital is changed | PASSED |

## messages.js: 8 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a nurse writes to a doctor, who sees it as unread and reads it | PASSED |
| somebody else cannot open, answer or delete it | PASSED |
| a forged answer does not show the text of other people | PASSED |
| a message saved with such a number before does not show it either | PASSED |
| only an administrator announces: a forged mark is ignored, the page is closed | PASSED |
| an announcement: each person reads it alone | PASSED |
| an announcement: one person deletes it, the others keep it | PASSED |
| patients are not in the list of colleagues, an empty message is refused with a reason | PASSED |

## odd-values.js: 1 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 770 addresses with 11 kinds of odd values (7170 requests): no server error | PASSED |

## inputs.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 57 forms answer empty, too long, wrong and negative values without an error page | PASSED |
| a double click on a form without a guard of its own sends it once | PASSED |
| an ambulance needs a number of its own, when added and when changed | PASSED |

## sessions.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| before the change the nurse opens the medicine round | PASSED |
| an administrator changes the role, another password is set | PASSED |
| the audit log names the administrator who did it, not the person whose record it is | PASSED |
| the question of an open page for new notices does not prolong the sign-in | PASSED |
| it does when the person was active | PASSED |
| the page notices typing and clicking | PASSED |
| a changed role works in the open session within a minute | PASSED |
| a changed password ends the open session and the old one no longer works | PASSED |
| setting up two-step sign-in: a second look at the page, an empty and a wrong code do not make the scanned key worthless | PASSED |
| a recovery code replaces the telephone once, a second time it is refused; new codes make the old ones worthless | PASSED |

## permissions.js: 4 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the page is open before the change | PASSED |
| an account that is switched off loses its open session within the minute | PASSED |
| the account works again afterwards | PASSED |
| no button leads to a closed page: confidential chart, booking for nurses, deleted appointment | PASSED |

## backups.js: 11 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| wrong values are refused | PASSED |
| only a SuperAdmin can open or change it | PASSED |
| the schedule is saved and the next time shown | PASSED |
| at the planned time database and files are saved and checked | PASSED |
| old scheduled backups are deleted, the newest three and those made by hand stay | PASSED |
| the archive holds no key files | PASSED |
| it runs once, not every minute | PASSED |
| the backup is restored into a new database and is complete | PASSED |
| a damaged backup file is recognised | PASSED |
| a failed backup is shown and every SuperAdmin gets a notice | PASSED |
| no script errors on the way | PASSED |

## reliability.js: 9 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the program starts with the settings of an installation | PASSED |
| the person is signed in | PASSED |
| the database is away: a plain error page, no technical details, the program keeps running | PASSED |
| the database is back: work goes on without a restart, the person is still signed in | PASSED |
| the program is killed while it takes payments: every bill still adds up | PASSED |
| after the restart the person is still signed in and the rest can be paid | PASSED |
| the browser hangs up while it sends: a patient is saved once or not at all | PASSED |
| two copies of a page out of date: a form without a valid token is refused with a message | PASSED |
| nothing technical is shown for an address that does not exist or a number that makes no sense | PASSED |

## licence-expired.js: 41 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| doctor can sign in | PASSED |
| doctor opens /ClinicalChart | PASSED |
| doctor opens /Patient | PASSED |
| doctor opens /Orders | PASSED |
| doctor opens /Results | PASSED |
| doctor opens /Emergency | PASSED |
| doctor opens /IPD | PASSED |
| doctor opens /OPD | PASSED |
| doctor opens /Discharge | PASSED |
| doctor opens /Prescription | PASSED |
| doctor opens /Notifications | PASSED |
| doctor: /Report is closed | PASSED |
| doctor: /Staff is closed | PASSED |
| doctor: /Quality is closed | PASSED |
| no script or server errors for doctor | PASSED |
| nurse can sign in | PASSED |
| nurse opens /Nursing | PASSED |
| nurse opens /Emar | PASSED |
| nurse opens /Emergency | PASSED |
| nurse opens /BedManagement | PASSED |
| nurse: /Roster is closed | PASSED |
| nurse: /Inventory is closed | PASSED |
| no script or server errors for nurse | PASSED |
| pharmacist can sign in | PASSED |
| pharmacist opens /Prescription/Medicines | PASSED |
| pharmacist opens /Emar | PASSED |
| no script or server errors for pharmacist | PASSED |
| lab can sign in | PASSED |
| lab opens /Lab/Samples | PASSED |
| lab opens /LabQuality | PASSED |
| no script or server errors for lab | PASSED |
| receptionist can sign in | PASSED |
| receptionist opens /Patient/Create | PASSED |
| receptionist opens /Appointment/Create | PASSED |
| receptionist opens /Emergency/Register | PASSED |
| receptionist: /Billing is closed | PASSED |
| receptionist: /Claims is closed | PASSED |
| receptionist: /Report is closed | PASSED |
| no script or server errors for receptionist | PASSED |
| accountant has no access | PASSED |
| patient has no access | PASSED |

## performance.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a form finds any of the many patients | PASSED |
| every row can be reached with the pager and the filter is kept | PASSED |
| the main pages answer within 1000 ms | PASSED |
