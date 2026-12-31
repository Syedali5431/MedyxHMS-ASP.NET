# Complete module test matrix

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

The requirements document names 37 modules. The program is divided more finely: every part below has pages of its own. "Rights checked" counts the addresses of the part that `roles.js` asked for with every role.

The program is built from **93 parts** with pages or actions of their own. "2/3" means that 2 of 3 actions of this kind were carried out, by the crawler or by a suite; the suites named at the end work with this part. "–" means that the part has no such action.

| Module | Opened | Create | Update | Delete | List: search, sort, next page, export | Rights checked | Suites that work with it |
|---|---|---|---|---|---|---|---|
| Account | 3/14 | 4/4 | 3/3 | 1/1 | – | 28/32 | actions, attack, foreign-records, keyboard, languages, odd-values, payments, performance, records, reliability, remaining, security, sessions, smart-app, sso, trial |
| Accounts Approval | 3/3 | – | 1/1 | – | search | 6/6 | actions, records, sso |
| Ambulance | 5/5 | 1/1 | 2/2 | – | – | 9/9 | concurrency, inputs, superadmin |
| App | 0/1 | – | – | – | – | 0/2 | remaining |
| Appointment | 8/10 | 1/1 | 2/2 | 1/1 | search, paging, export | 13/14 | attack, concurrency, licence-expired, performance, permissions, records, security, workflows |
| Attendance | 1/1 | – | 1/1 | – | – | 4/4 | staff |
| Audit | 3/3 | – | – | – | paging, export | 3/3 | performance, records, security |
| Bed Flow | 1/1 | – | – | – | – | 3/3 | actions, clinical, operations, performance |
| Bed Management | 5/7 | 2/2 | 7/7 | – | – | 15/20 | actions, attack, licence-expired, security |
| Billing | 8/13 | 1/1 | – | – | paging, export | 15/21 | attack, licence-expired, payments, performance, records, reliability, remaining, security, sessions, trial, workflows |
| Birth Death | 6/6 | 2/2 | – | – | – | 8/8 | crawler |
| Blood Bank | 2/2 | 1/1 | 1/1 | – | – | 4/4 | crawler |
| Certificate | 5/5 | 4/4 | – | – | – | 9/9 | crawler |
| Chatbot | 0/4 | – | – | – | – | 9/9 | actions, assistant, security |
| Chatbot Admin | 3/3 | – | 1/1 | – | – | 6/6 | actions, assistant, security |
| Claims | 3/4 | 3/3 | 3/3 | – | – | 9/10 | claims, licence-expired, operations, records, security |
| Clinical Chart | 6/7 | 8/8 | 3/3 | 1/1 | – | 25/25 | actions, au-core, clinical, licence-expired, medication-safety, operations, security, smart-app, trial, workflows |
| Cms | 11/18 | 3/3 | 3/3 | 3/3 | search, export | 26/32 | actions, records |
| Connected Apps | 1/3 | – | – | – | – | 5/5 | smart-app |
| Dashboard | 1/5 | – | – | – | – | 5/5 | actions, assistant, attack, inputs, languages, licence-expired, menu, performance, portal, records, remaining, security, sessions, trial |
| Decision Support | 3/3 | 2/2 | 1/1 | – | – | 11/11 | actions, clinical |
| Discharge | 5/6 | – | 1/1 | – | search | 8/9 | actions, licence-expired, operations, records, trial |
| Download Center | 0/3 | 1/1 | – | 1/1 | – | 4/5 | crawler |
| Emar | 3/3 | 1/1 | 1/1 | 1/1 | – | 6/6 | actions, clinical, licence-expired, medication-safety, performance, security, sessions |
| Emergency | 5/6 | 1/1 | 2/2 | – | – | 19/19 | actions, attack, clinical, licence-expired, security, triage-scale, trial |
| Equipment | 2/4 | 2/2 | 1/1 | – | search | 8/8 | records |
| Fhir | 0/5 | – | – | – | – | 0/6 | au-core, australian-data, fhir, smart-app |
| Front Office | 4/4 | 3/3 | 1/1 | – | – | 9/9 | crawler |
| Home | 2/5 | – | – | – | – | 5/5 | performance |
| Hospital | 1/5 | 1/1 | 1/1 | – | – | 10/10 | figures-rows, records |
| IPD | 4/7 | 1/1 | 1/1 | – | paging | 10/10 | actions, attack, concurrency, licence-expired, performance, security, sso |
| Imaging | 2/4 | 1/1 | 1/1 | – | – | 8/8 | actions, diagnostics, operations, records |
| Infection Control | 2/2 | 1/1 | 1/1 | – | – | 4/4 | operations |
| Integrations | 1/6 | 5/5 | 4/4 | – | – | 15/16 | au-core, australian-data, diagnostics, fhir, mobile-api, smart-app, sso, telemedicine |
| Internal Audit | 1/3 | 2/2 | 1/1 | – | – | 7/7 | actions |
| Inventory | 8/8 | 2/2 | 1/1 | – | search | 12/12 | concurrency, licence-expired, performance |
| Lab | 9/14 | 2/2 | 4/4 | 3/3 | search, paging | 27/27 | actions, licence-expired, operations, performance, security |
| Lab Devices | 2/4 | 2/2 | 1/1 | – | – | 10/10 | diagnostics |
| Lab Quality | 1/1 | 1/1 | – | – | – | 3/3 | licence-expired, operations |
| Language | 0/0 | – | – | – | – | 1/1 | crawler |
| Languages | 1/2 | 1/1 | 2/2 | – | – | 5/5 | languages |
| Leave | 4/4 | 2/2 | 1/1 | – | – | 7/7 | staff, trial |
| License | 1/4 | 2/2 | 1/1 | – | – | 8/9 | actions, records, superadmin |
| Live Consultation | 3/5 | 1/1 | 3/3 | – | – | 13/13 | actions, telemedicine |
| Medicine Reference | 2/4 | – | 1/1 | – | search | 10/10 | medication-safety |
| Messaging | 4/6 | – | – | 1/1 | – | 9/9 | messages, performance |
| Mobile | 0/3 | – | 3/3 | – | – | 0/10 | mobile-api |
| Mobile Patient | 0/9 | 1/1 | – | 1/1 | – | 0/11 | crawler |
| Mobile Staff | 0/10 | – | – | – | – | 0/12 | crawler |
| Module Management | 2/3 | – | 2/2 | – | – | 5/5 | records, superadmin |
| My Devices | 1/1 | – | – | 1/1 | – | 2/2 | foreign-records, mobile-api, odd-values |
| National Data | 2/2 | – | – | – | – | 5/5 | australian-data |
| Notifications | 1/2 | – | 2/2 | 1/1 | – | 5/5 | actions, licence-expired, permissions, sessions, sso |
| Nursing | 2/2 | 4/4 | 1/1 | 1/1 | – | 11/11 | actions, assistant-offline, attack, clinical, licence-expired, security, trial |
| OPD | 5/8 | 1/1 | 1/1 | 1/1 | paging | 11/11 | attack, deletions, licence-expired, performance, security, workflows |
| Operation Theatre | 7/9 | 2/2 | 3/3 | 1/1 | – | 17/17 | actions, assistant, concurrency, operations, workflows |
| Orders | 3/3 | 1/1 | 1/1 | 1/1 | – | 8/8 | actions, clinical, licence-expired, medication-safety, operations, security, trial |
| Patient | 7/9 | 1/1 | 1/1 | 1/1 | search, paging, export | 14/15 | actions, assistant, attack, australian-data, clinical, concurrency, fhir, inputs, keyboard, languages, licence-expired, operations, performance, permissions, records, reliability, security, sessions, smart-app, trial, workflows |
| Patient Lookup | 0/1 | – | – | – | – | 1/1 | clinical, performance |
| Patient Records | 1/2 | 1/1 | – | 1/1 | – | 5/5 | actions, clinical, portal, records |
| Patient portal: Account | 2/6 | 1/1 | – | – | – | 10/11 | remaining |
| Patient portal: Appointments | 3/5 | 1/1 | – | 1/1 | – | 8/8 | actions, keyboard, languages, portal, records, security, trial |
| Patient portal: Bills | 4/7 | – | – | – | – | 5/8 | languages, payments, records, security, trial |
| Patient portal: Dashboard | 3/4 | 1/1 | 2/2 | 1/1 | – | 7/8 | actions, assistant, languages, licence-expired, performance, portal, records, remaining, trial |
| Patient portal: Discharge Reports | 1/2 | – | – | – | – | 1/2 | crawler |
| Patient portal: Documents | 1/2 | 1/1 | – | 1/1 | – | 3/4 | portal, security |
| Patient portal: Medical Records | 5/9 | – | – | – | – | 5/9 | languages, mobile-api, records, trial |
| Patient portal: Settings | 3/3 | – | 2/2 | – | – | 9/9 | actions, attack, mobile-api, odd-values |
| Patient portal: Video Visits | 1/4 | – | 1/1 | – | – | 5/10 | telemedicine |
| Payroll | 2/2 | 1/1 | 1/1 | – | – | 4/4 | records, security, sso, staff |
| Prescription | 8/10 | 2/2 | 1/1 | 1/1 | search, paging | 15/15 | attack, concurrency, licence-expired, performance, records, trial |
| Print Settings | 1/3 | – | – | 1/1 | export | 8/8 | actions |
| Printing | 0/0 | – | – | – | – | 1/1 | crawler |
| Privacy | 1/2 | – | – | – | – | 6/6 | actions, attack, mobile-api, records |
| Procurement | 5/5 | 2/2 | – | 1/1 | – | 11/11 | actions, clinical, operations, security |
| Public Site Admin | 1/1 | – | 1/1 | – | – | 2/2 | crawler |
| Purchase Bills | 3/3 | 3/3 | – | 2/2 | – | 11/11 | actions, operations, records, security |
| Quality | 4/5 | 2/2 | 3/3 | – | – | 11/11 | actions, licence-expired, security |
| Quality Documents | 1/4 | 2/2 | 1/1 | – | search | 8/9 | actions |
| Radiology | 7/11 | 3/3 | 3/3 | 2/2 | paging | 19/19 | actions, operations, performance, security |
| Referral | 2/2 | 1/1 | 1/1 | – | – | 4/4 | crawler |
| Report | 7/20 | 4/4 | 2/2 | 4/4 | export | 29/32 | actions, empty, figures-reports, figures-rows, figures, licence-expired, operations, performance, records, reliability, reports, security, staff |
| Results | 1/1 | – | – | – | – | 2/2 | licence-expired, operations, performance, security |
| Roster | 2/2 | 1/1 | 1/1 | 1/1 | – | 5/5 | licence-expired, operations |
| Security Settings | 1/2 | 1/1 | 1/1 | – | – | 5/6 | actions, backups, security, sessions, superadmin |
| Site | 7/11 | 1/1 | – | – | – | 10/12 | assistant, attack, records, reliability |
| Specialty | 2/2 | – | 1/1 | – | – | 5/5 | actions, operations, permissions, security |
| Staff | 6/9 | 1/1 | 2/2 | 2/2 | search, sort, paging, export | 15/16 | actions, attack, licence-expired, records, security, sessions, trial |
| System Management | 5/10 | 1/1 | 6/6 | – | search | 16/19 | actions, attack, records, remaining, security |
| Theatre Records | 2/2 | 1/1 | – | 1/1 | – | 4/4 | operations, workflows |
| Tpa | 5/5 | 2/2 | 2/2 | – | – | 9/9 | actions, claims, operations |
| Training | 1/3 | 1/1 | 1/1 | 1/1 | – | 6/6 | crawler |
| Vendors | 4/4 | 1/1 | 2/2 | – | search | 7/7 | crawler |

## lists.js: 29 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| /AccountsApproval/Passwords: search | PASSED |
| /Appointment: search, paging, export | PASSED |
| /Audit: paging, export | PASSED |
| /Billing: paging, export | PASSED |
| /Cms: search, export | PASSED |
| /Cms/AppointmentRequests: search, export | PASSED |
| /Cms/DeliveryLogs: export | PASSED |
| /Cms/Menu: export | PASSED |
| /Cms/Notices: search, export | PASSED |
| /Discharge: search | PASSED |
| /Equipment: search | PASSED |
| /IPD: paging | PASSED |
| /Inventory: search | PASSED |
| /Lab: search | PASSED |
| /Lab/Results: paging | PASSED |
| /MedicineReference/Links: search | PASSED |
| /OPD: paging | PASSED |
| /Patient: search, paging, export | PASSED |
| /Prescription: search, paging | PASSED |
| /Prescription/Medicines: search | PASSED |
| /PrintSettings: export | PASSED |
| /QualityDocuments: search | PASSED |
| /Radiology/Results: paging | PASSED |
| /Report/FinancialReport: export | PASSED |
| /Staff: search, sort, paging | PASSED |
| /Staff/Dashboard: export | PASSED |
| /SystemManagement/ReportManagement: search | PASSED |
| /SystemManagement/UserManagement: search | PASSED |
| /Vendors: search | PASSED |

## staff.js: 14 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a nurse checks in and out for today; twice makes no second record | PASSED |
| nobody checks in for another day | PASSED |
| a nurse cannot write the attendance of others | PASSED |
| the administrator corrects a day; the end cannot be before the start | PASSED |
| a nurse asks for leave; the same days are refused | PASSED |
| five clicks at the same moment make one request | PASSED |
| wrong, empty and too long requests are refused with a message | PASSED |
| a request in the name of somebody else counts for the sender only | PASSED |
| a colleague sees neither the request nor the attendance nor the balance | PASSED |
| a nurse cannot approve her or his own leave | PASSED |
| the administrator approves once and the days leave the balance once | PASSED |
| the salary is made once a month and paid once | PASSED |
| salaries and other sensitive reports are closed for the front desk and open for the accounts office | PASSED |
| no errors in the browser | PASSED |

## operations.js: 47 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| doctor orders a laboratory test | PASSED |
| laboratory collects and receives the sample | PASSED |
| a rejected control needs a corrective action | PASSED |
| a rejected control blocks the analyser import | PASSED |
| after a good control the result is imported | PASSED |
| a critical limit is entered by one doctor and approved by another | PASSED |
| laboratory completes the result | PASSED |
| the critical result reaches the doctor and cannot be closed without an action | PASSED |
| a nurse cannot sign off a result | PASSED |
| doctor reviews the result | PASSED |
| the limit is switched off again | PASSED |
| imaging order appears on the worklist | PASSED |
| examination is planned and progresses in order | PASSED |
| an invalid DICOM number is refused | PASSED |
| without a PACS the page says so instead of failing | PASSED |
| report is written and authorised by the radiologist | PASSED |
| a bed can be reserved, and only for that patient | PASSED |
| the reservation can be cancelled and is in the history | PASSED |
| theatre record: team and checklist | PASSED |
| roster: a shift is planned, an overlap is left out | PASSED |
| staff see their own shifts and cannot plan | PASSED |
| request, approval, order, bill | PASSED |
| nurses cannot approve purchases | PASSED |
| transfer of more stock than there is is refused | PASSED |
| expiry list opens | PASSED |
| claim moves only along its steps and never above the claimed amount | PASSED |
| infection is reported and closed | PASSED |
| quality indicators show the counts behind them | PASSED |
| specialist case with a completed form: oncology | PASSED |
| specialist case with a completed form: maternity | PASSED |
| specialist case with a completed form: mental-health | PASSED |
| specialist case with a completed form: chronic-disease | PASSED |
| specialist case with a completed form: cardiology | PASSED |
| specialist case with a completed form: dialysis | PASSED |
| specialist case with a completed form: rehabilitation | PASSED |
| specialist case with a completed form: physiotherapy | PASSED |
| specialist case with a completed form: specialist-opd | PASSED |
| doctor discharges the patient; the report names the allergy and the bed is free again | PASSED |
| no script or server errors for doctor | PASSED |
| no script or server errors for doctor2 | PASSED |
| no script or server errors for nurse | PASSED |
| no script or server errors for lab | PASSED |
| no script or server errors for pathologist | PASSED |
| no script or server errors for radiologist | PASSED |
| no script or server errors for admin | PASSED |
| no script or server errors for accountant | PASSED |
| no script or server errors for receptionist | PASSED |

## records.js: 76 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| opens /AccountsApproval/ResetPassword?userId=… | PASSED |
| opens /Hospital/UserAccess?userId=… | PASSED |
| opens /ModuleManagement/UserAccess?userId=… | PASSED |
| opens /SystemManagement/UserDetails?userId=… | PASSED |
| opens /Audit/Details/… | PASSED |
| opens /Audit/UserActions?userId=… | PASSED |
| opens /Patient/Delete/… | PASSED |
| opens /Cms/EditNotice/… | PASSED |
| opens /Cms/EditPage/… | PASSED |
| opens /Discharge/ForAdmission?admissionId=… | PASSED |
| opens /Discharge/Patient?admissionId=… | PASSED |
| opens /Imaging/Study/… | PASSED |
| opens /Patient/InsuranceList?patientId=… | PASSED |
| opens /Patient/InsuranceCreate?patientId=… | PASSED |
| opens /Patient/InsuranceEdit/… | PASSED |
| opens /PatientRecords/Document?documentId=… | PASSED |
| opens /PurchaseBills/Details/… | PASSED |
| opens /Report/Design/… | PASSED |
| opens /Report/Preview/… | PASSED |
| opens /Prescription/EditMedicine/… | PASSED |
| opens /Prescription/MedicineDetails/… | PASSED |
| opens /Equipment/Edit/… | PASSED |
| opens /Staff/ChangePassword/… | PASSED |
| opens /Site/GetAvailableSlots?date=2027-01-05&doctorId=… | PASSED |
| opens /PatientPortal/Appointments/Details… | PASSED |
| opens /PatientPortal/Bills/Details… | PASSED |
| opens /PatientPortal/Bills/Pay… | PASSED |
| opens /PatientPortal/Bills/Download… | PASSED |
| opens /PatientPortal/MedicalRecords/Details… | PASSED |
| a patient cannot guess the number of a record | PASSED |
| file /Appointment/Export pdf | PASSED |
| file /Appointment/Export csv | PASSED |
| file /Billing/Export pdf | PASSED |
| file /Billing/Export csv | PASSED |
| file /Patient/Export pdf | PASSED |
| file /Patient/Export csv | PASSED |
| file /Staff/ExportReport | PASSED |
| file /Cms/IndexExport pdf | PASSED |
| file /Cms/IndexExport csv | PASSED |
| file /Cms/NoticesExport pdf | PASSED |
| file /Cms/NoticesExport csv | PASSED |
| file /Cms/MenuExport pdf | PASSED |
| file /Cms/MenuExport csv | PASSED |
| file /Cms/AppointmentRequestsExport pdf | PASSED |
| file /Cms/AppointmentRequestsExport csv | PASSED |
| file /Cms/DeliveryLogsExport pdf | PASSED |
| file /Cms/DeliveryLogsExport csv | PASSED |
| file /License/ExportEntitlementMatrix | PASSED |
| file /PatientPortal/Bills/Export pdf | PASSED |
| file /PatientPortal/Bills/Export csv | PASSED |
| file /PatientPortal/Dashboard/Export pdf | PASSED |
| file /PatientPortal/Dashboard/Export csv | PASSED |
| file /PatientPortal/MedicalRecords/DownloadReport pdf | PASSED |
| file /PatientPortal/MedicalRecords/DownloadReport csv | PASSED |
| file /PatientPortal/MedicalRecords/DownloadLabResultsReport pdf | PASSED |
| file /PatientPortal/MedicalRecords/DownloadLabResultsReport csv | PASSED |
| file /PatientPortal/MedicalRecords/DownloadPrescriptionsReport pdf | PASSED |
| file /PatientPortal/MedicalRecords/DownloadPrescriptionsReport csv | PASSED |
| file /PatientPortal/MedicalRecords/DownloadRadiologyResultsReport pdf | PASSED |
| file /PatientPortal/MedicalRecords/DownloadRadiologyResultsReport csv | PASSED |
| file /Discharge/Download/… | PASSED |
| file /Billing/DownloadReceipt/… | PASSED |
| file /Cms/ReviewDuplicatesExport/… | PASSED |
| file /Claims/Download/… | PASSED |
| file /Report/Export 44 reports as PDF | PASSED |
| file /Report/ExportLegacyReport as PDF | PASSED |
| file /SystemManagement/DownloadReportFile of a template | PASSED |
| a report column with an endless name is refused | PASSED |
| opens /site/notice/… | PASSED |
| opens /site/page/… | PASSED |
| a guest asks for an account and cannot sign in yet | PASSED |
| the administrator approves it | PASSED |
| the new receptionist signs in and may register patients | PASSED |
| the delete question closes with Cancel and with the cross: /Staff | PASSED |
| the delete question closes with Cancel and with the cross: /Appointment | PASSED |
| the delete question closes with Cancel and with the cross: /Staff/Details | PASSED |
