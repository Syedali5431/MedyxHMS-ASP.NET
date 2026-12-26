# Repairs in version 2.2

Numbers as in the [defect register](DEFECT_REGISTER.md). Each was first reproduced, then repaired, and is guarded by a test that fails without the repair where that was practical.

| No. | Cause | Repair | Data already stored |
|---|---|---|---|
| V1 | The portal read results by status "Completed", not by signature | `ReleasedResults`: laboratory after signature, imaging after the report of the radiologist. In the portal, PDF, data copy and app. Setting `Portal:ShowUnsignedResults` | Unchanged. **Completed results without a signature disappear from the patient's view until they are signed** |
| V2 | The scale was edited directly in its table | `TriageScaleService`: draft with source, approval by another doctor, versions, way back | Earlier visits keep their category |
| V3, V4 | The bill was calculated anew from the stay, without looking at other lines and payments | `IPDService.CreateOrUpdateDischargeBillAsync`: total is the sum of the lines, state follows the payments | Corrected when the bill is made again |
| V5 | The number of the admission was searched for as a part of a text | Exact comparison | – |
| V6 | No checks when salaries are made and paid | `PayrollService`, `PayrollController` | – |
| V7 | Reports did not look at the state of a payment | `ReportEngine.MoneyInAsync` | – |
| V8 | Placeholder code of an early version | Removed | – |
| V9 | Empty number written into the quantity | Sent as text | – |
| V10 | Words of four letters were "corrected" too | Short words are left alone | – |
| V11 | The library trusts the connection to the provider in this procedure | `OnTokenValidated` refuses a token without signature | – |
| V12 | The library asks the provider only when the person is sent there | The program asks first | – |
| V13 | Missing | Text on the sign-in page | – |
| V14 | An empty text counted as "set" and clashed with the rule's own message | Only a real text is set; "maximum length" has a translated message now | – |
| V15, V16 | The pages checked the role, not whose records they are | People without the task see and change their own records only (`StaffRights.ManagesStaff`); accountants keep the salaries | – |
| V17 | A report without chosen roles was open to all but clinicians | `ReportCatalogVisibilityService.SensitiveReports`: closed until an administrator chooses roles. **Hospitals that relied on this must choose the roles under Report Management** | Chosen roles stay in force |
| V18 | No comparison with earlier requests, no lock | Overlap is refused; one change at a time per person; a decision is final | Existing requests unchanged |
| V19 | The page ignored that the date could not be read | Refused with a message | – |
| V20 | Only some pages caught what the database refuses | `RefusedInput`: a message and a way back to the form, for every form | – |
| V21 | The guard worked on clinical pages only | Moved to the script of every page | – |
| V22 | Text of the project template | A plain text with the number of the error | – |
| V23 | The model could overrule a phrase that the topic itself lists | Such a phrase of three words or more decides, the model is not asked | – |
| V24 | The number was compared with others only when there was one, and not when changing | `AmbulanceController.CheckNumberAsync` for both | Entries without a number: add it on the page |
| V25 | The links did not ask whether the page is open | They do now | – |
| V26 | One rule made the boxes wider than the space for them | `mobile-friendly.css` | – |
| V27 | One lookup compared the account with three numbers: record, patient number and account. All are counters | `GetPatientByUserIdAsync` compares with the account only; all portal pages use it | Accounts without a record see nothing |
| V28 | The field has no seconds, the admission has | The minute counts | – |
| V29 | The page asked for administrators, the program also allows pharmacists | Both ask the same now | – |
| V30 | The roles were loaded only on one of the ways back to the form | They are loaded before the checks, when adding and when changing | – |
| V31 | The average counted stays, not beds | It counts each open bed once a day | – |
| V32 | The buttons beside the title could not move to a second line | They wrap, here and on the other portal pages with this row | – |
| V33 | Only the general bills were added up | Pharmacy bills are added too | – |
| V34 | The only menu button was part of the menu, which is moved outside the screen below 992 px | A button in the top bar opens it; the open menu shows the names; the closed menu is hidden for keyboard and screen readers; folded on a computer the names stay readable for screen readers | Earlier tests opened pages by address, so they did not notice it |
| V35 | The figures were made from the 5,000 rows of the table | All records are counted in the database; a note says when only the latest 5,000 are listed | Test databases had fewer records |
| V36 | The report knew only the first kinds of events | Every kind has a name; wrong codes and mobile sign-outs are listed, refusals count as failed | The second calculation used the same list |
| V37 | Closed departments were left out of the table only | A closed department with work in the period is listed as "(closed)" | No closed department in the test data |
| V38 | One of two spellings was not counted | Both count | The program itself writes only the other spelling |
| V39 | The admission knows the present bed only | The bed history says where the patient lay; without history the bed of the admission is used | The second calculation used the same bed |
| V40 | The form wrote the amount into the bill instead of booking a payment | A new bill never has paid money; "Paid" books a payment on it | Tests recorded visits as "Pending" only |
| V41 | Visit and bill did not know of each other's state | A payment updates the visit; with a bill the status cannot be set by hand | Only the bill was checked after a payment |
| V42 | The bed was checked and then taken in two steps | Actions with the same beds wait for each other in the database (`OneAtATime`) | Earlier tests sent one form at a time |
| V43 | As V42 | As V42, for appointments (staff, portal, app) and theatre | As V42 |
| V44 | Each use calculated from the stock it had read before | As V42, for pharmacy, supplies, purchase; then the stock is read again | As V42 |
| V45 | The whole form was written without a look at the present record | The form carries a fingerprint of what was opened; a changed record is not overwritten and the person gets a message (20 kinds of records) | No test had two people on one record |
| V46 | Only the button in the browser was blocked (V21) | The server recognises the same form for 10 seconds and leads to the first result | The server side was not tested |
| V47 | The state of the vehicle was not checked | Only an available vehicle leaves, one call at a time | Not tested |
| V48 | The error page itself needs the database for menu and licence | A plain page that needs nothing says what to do | Never tested with settings of an installation |
| V49 | It checked only that the program runs | It checks the database too and answers 503 | It was documented as a limit |
| V50 | The function was missing | "Record payment" at the prescription, at most what is owed, with an audit entry | Not in the workflows |
| V51 | Four boxes in a row too narrow for them; the top bar could not wrap | Two boxes in a row; the bar and the side menu adapt | Only 320 px and wide screens were tested |
| V52 | The page did not look at the role | The forms are shown to those who may use them | The refusal was correct, so no test failed |
| V53 | Mistakes in the script | Corrected for new databases; existing data is not changed | Nobody compared the demo data |
| V54 | In a form with a field called "method" the script read that field instead of the form's own method | The script asks for the attribute of the form | The double-click test used other forms |
| V55 | Wrong kind of message | Shown as an error | Nobody sent a wrong state |
| V56 | The two edit pages used other words than the rest of the program | One list of states for all (`ResultStates`); the old words are translated, others are refused | The tests saved results as "Completed" only |
| V57 | Only the laboratory had a lock after the sign-off | The report is locked. A radiologist can correct it; that takes the authorisation back until the report is authorised again, with an audit entry | The tests stopped at the authorisation |
| V58 | The check looked at the bed, not at the patient; the transfer had fewer checks than the assignment | One patient, one bed; the same approval for a transfer; the emergency visit moves with the patient | A transfer was tested with a normal bed only |
| V59 | Every answer of the server renewed the sign-in, also the answer to a question the page asks by itself | The page tells the server whether the person did something; without that the question for notices does not prolong the sign-in. When the time is over, the page leaves for the sign-in | No test waited; the texts promised a test that did not exist |
| V60 | The server asked for the current password, a field the page does not have, and the page did not show the reason | The field is gone, reasons are shown, the button opens the page, and the person must choose an own password at the next sign-in | The page was opened by the tests, but never sent |
| V61 | The entry was written with the number of the changed record | The entry names the person who is signed in | Tests counted entries and did not look at the name |
| V62 | The library for Excel files reads an apostrophe at the start as a sign and leaves it out | A second one is written in front | No test record began with an apostrophe |
| V63 | Text written without the function behind it | The text names the rules that are in force | A test cannot compare a sentence with a function that is missing |
| V64 | No limit for names; the heading of a table cannot run on to the next page of a PDF file | `ReportTemplate.LongestTitle`, `ExportService.Short` | `PdfFileTests`, `records.js` |
| V65 | The message of the sign-in library was shown as it is | `PatientPortal/AccountController.ResetPassword` | `remaining.js` |
| V66 | The chart was cut exactly at midnight, the ward list looks at the last 24 hours | `MedicationAdministrationService.DaySlots` | No test had run around midnight |
| V67 | The page made its key anew at every request | The key stays until the set-up is finished or the person signs in again (`MFAService.BeginSetupAsync`) | Tests opened the page once |
| V68 | A missing text was used without a check | Checked; spaces are left out | Nobody sent it empty |
| V69 | The link has no hospital of its own, so the general filter did not know it | A filter for the link; a rule test looks for every record below a record of a hospital | Foreign numbers were tried with records of patients, not with reference data |
| V70 | A missing e-mail address was used without a check | Checked | The form was sent empty in the browser only, which stops it |
| V71 | The answer stored the number without asking whether the person may read that message, and the page showed the message it answers | `StaffMessages.For` decides at every place: list, reading, answering, deleting, mobile interface | Only the direct address of a message was tried |
| V72 | One mark for the whole announcement | New table `InternalMessageStates`: one line for each person | One person tested alone |
| V73 | The list took all accounts | `StaffMessages.Colleagues`; subject and text are checked with a message | Nobody looked at the names in the list |
| V74 | The framework took any date and any word; the calculation or the database failed later | `Extensions/PlainInputBinders.cs`: years 1800 to 2199, and only yes or no for tick boxes | The test with wrong values knew the forms, not the addresses |
| V75 | The number of a new record was taken from the form | Number set to zero; other cases are refused with a message (`RefusedInput`) | The browser never sends this number |
| V76 | Multiplied without a limit | Limits | Only values a person would type |
| V77 | The database is set to delete results together with their test, and the program did not ask | `LabService` and `RadiologyService` ask whether the test has a result or an order in any hospital; then it is only switched off | The test deleted a test it had just made, which had no results |
| V78 | No rule existed | Rule in `OPDController.Delete` | Only the entry in the audit log was checked, not what was lost |
| V79 | The next number was the highest one plus one, and there was none | Starts with version 1 (`QualityDocumentsController.UploadVersion`) | A document made on the page always has a first version |

No test was removed or made weaker. One test of the page list was extended by 11 addresses that are open on purpose (sign-on, language, app sign-in).
