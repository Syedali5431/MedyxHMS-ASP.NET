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

{{fixes-more}}No test was removed or made weaker. One test of the page list was extended by 11 addresses that are open on purpose (sign-on, language, app sign-in).
