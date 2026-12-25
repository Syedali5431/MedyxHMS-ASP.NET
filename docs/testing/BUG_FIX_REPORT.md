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

No test was removed or made weaker. One test of the page list was extended by 11 addresses that are open on purpose (sign-on, language, app sign-in).
