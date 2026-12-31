# Button test matrix

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

"PASSED" means that the named outcome was seen: a dialog, another page, a question to the server, a change on the page or, for forms, an entry in the audit log. A click without any outcome is a failure.

**Double clicks and slow networks.** A form that was sent stays blocked until the answer comes, and the server recognises the same form for ten seconds (V46, V54). **Dangerous actions** (delete, deactivate, cancel) ask for a confirmation; the crawler leaves them out because it would destroy its own test data. `actions.js` and the suites of each module carry them out one by one.

**The one button without an effect** in the table ("Add Field" of an own report) lies on a tab the crawler had not opened. `remaining.js` presses it and checks the saved columns.

| What | Number |
|---|---|
| Buttons found on all opened pages, all roles | 3388 |
| Links | 10916 |
| Forms | 2536 |
| Fields | 6625 |
| Different buttons that do not send a form, pressed one by one | 85 |
| Different forms sent with their button | 202 |
| Without any effect, or could not be pressed | 1 |

## Buttons that do not send a form

| Page | Button | Actual outcome | Roles | State |
|---|---|---|---|---|
| /account/login? | Show/hide password | changes the page | superadmin, admin, patient | PASSED |
| /account/login? | Sign In | changes the page | superadmin, admin, patient | PASSED |
| /appointment? | Delete Appointment | opens a dialog | superadmin | PASSED |
| /appointment?page | Delete Appointment | opens a dialog | superadmin | PASSED |
| /appointment/calendar? | Month View Week View Day View | changes the page | superadmin, admin, doctor, nurse, receptionist | PASSED |
| /appointment/calendar? | All Doctors Dr. Anita Singh Dr. Arif Shaikh Dr. Deepak Nair | changes the page | superadmin, admin, doctor, nurse, receptionist | PASSED |
| /appointment/calendar? | All Statuses All Scheduled Confirmed Completed Cancelled No- | changes the page | superadmin, admin, doctor, nurse, receptionist | PASSED |
| /appointment/create? | Search | changes the page | superadmin, admin, doctor, receptionist | PASSED |
| /appointment/create?patientId | Search | changes the page | doctor, receptionist | PASSED |
| /bedmanagement? | Refresh | asks the server: GET /BedManagement; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.c | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /bedmanagement? | Clear Filters | changes the page | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /bedmanagement/index? | Refresh | asks the server: GET /BedManagement/Index; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all | nurse | PASSED |
| /bedmanagement/index? | Clear Filters | changes the page | nurse | PASSED |
| /billing/checkout/#? | Close | changes the page | receptionist, accountant | PASSED |
| /billing/create? | Add Item | changes the page | superadmin, admin, receptionist, accountant | PASSED |
| /birthdeath/birthdetails/#? | Print | prints | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | PASSED |
| /birthdeath/deathdetails/#? | Print | prints | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | PASSED |
| /bloodbank? | All Blood Groups A+ A- B+ B- AB+ AB- O+ O- | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /certificate/birth? | New Birth Certificate | opens a dialog | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /certificate/death? | New Death Certificate | opens a dialog | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /clinicalchart/chart/#? | History | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Medicines | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Vital signs | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Notes and forms | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Orders | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Results | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Visits and referrals | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/chart/#? | Consent | changes the page | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /clinicalchart/formentry/#? | Print | prints | doctor, nurse, pharmacist, lab, pathologist, radiologist | PASSED |
| /discharge/details/#? | Print | prints | superadmin, doctor, nurse | PASSED |
| /discharge/foradmission?admissionId | Print | prints | superadmin, admin, doctor, nurse | PASSED |
| /emar/labels/#? | Print | prints | doctor, nurse, pharmacist | PASSED |
| /emergency/report? | Print | prints | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Observations | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Fluid balance | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Care plans | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Assessments and wound care | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Notes | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Handover | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /patientportal/account/login? | Show/hide password | changes the page | patient | PASSED |
| /patientportal/account/login? | Sign In | changes the page | patient | PASSED |
| /prescription/details/#? | Print | prints | superadmin, admin, doctor, nurse, pharmacist | PASSED |
| /procurement/orderdetails/#? | Print | prints | superadmin, admin, accountant | PASSED |
| /publicsiteadmin/settings? | Clinical Blue Balanced clinical look | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Warm Care Friendly patient-first tone | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | High Contrast Accessibility-focused impact | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Custom Use your own combination | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Primary Button | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Accent Button | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Book Appointment | changes the page | superadmin, admin | PASSED |
| /publicsiteadmin/settings? | Contact Us | changes the page | superadmin, admin | PASSED |
| /report?reportKey | Print | prints | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report?reportKey | Today | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report?reportKey | 7 days | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report?reportKey | This month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report?reportKey | Last month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report?reportKey | This year | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, doctor, nurse, accountant | PASSED |
| /report/alltransactionreport? | Today | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | admin, accountant | PASSED |
| /report/alltransactionreport? | 7 days | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | admin, accountant | PASSED |
| /report/alltransactionreport? | This month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | admin, accountant | PASSED |
| /report/alltransactionreport? | Last month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | admin, accountant | PASSED |
| /report/alltransactionreport? | This year | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | admin, accountant | PASSED |
| /report/alltransactionreport? | Print | prints | admin, accountant | PASSED |
| /report/dailytransactionreport? | Print | prints | superadmin, admin, accountant | PASSED |
| /report/financialreport? | Today | asks the server: GET /Report/FinancialReport; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/ | superadmin, admin, accountant | PASSED |
| /report/financialreport? | 7 days | asks the server: GET /Report/FinancialReport; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/ | superadmin, admin, accountant | PASSED |
| /report/financialreport? | This month | asks the server: GET /Report/FinancialReport; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/ | superadmin, admin, accountant | PASSED |
| /report/financialreport? | Last month | asks the server: GET /Report/FinancialReport; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/ | superadmin, admin, accountant | PASSED |
| /report/financialreport? | This year | asks the server: GET /Report/FinancialReport; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/ | superadmin, admin, accountant | PASSED |
| /report/financialreport? | Print | prints | superadmin, admin, accountant | PASSED |
| /roster? | Print | prints | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | PASSED |
| /roster?department&week | Print | prints | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | PASSED |
| /site? | Ask a question | asks the server: GET /Chatbot/State | superadmin, admin, patient | PASSED |
| /staff? | 1 | changes the page | superadmin, admin | PASSED |
| /staff?page&pageSize | 1 | changes the page | superadmin, admin | PASSED |
| /staff/changepassword/#? | View | changes the page | superadmin, admin | PASSED |
| /systemmanagement/createreport? | Preview | asks the server: GET /SystemManagement/PreviewReportData | superadmin, admin | PASSED |
| /systemmanagement/createreport? | Add Field | NOT PRESSED: locator.click: Timeout 2500ms exceeded. | superadmin, admin | NOT TESTED, see text |
| /systemmanagement/createreport? | ▲ | changes the page | superadmin, admin | PASSED |
| /systemmanagement/createreport? | ▼ | changes the page | superadmin, admin | PASSED |
| /systemmanagement/createreport? | ✕ | changes the page | superadmin, admin | PASSED |
| /systemmanagement/editreport? | Preview | asks the server: GET /SystemManagement/PreviewReportData | superadmin, admin | PASSED |
| /systemmanagement/editreport? | Add Field | changes the page | superadmin, admin | PASSED |
| /systemmanagement/usermanagement? | View Details | asks the server: GET /SystemManagement/UserDetails | superadmin, admin | PASSED |
| /systemmanagement/usermanagement? | Deactivate User | asks: Deactivate user patient.uat@hospital.com? They will not be able to log in. | superadmin, admin | PASSED |

## Buttons that send a form

The outcome is proven by the entry that the program writes into its audit log when it saves, or by the message on the next page.

| Form | Sent from | Roles | Saved (audit log) | Message |
|---|---|---|---|---|
| /ambulance/create | /Ambulance/Create | superadmin, admin | CREATE AmbulanceVehicle | Vehicle added. |
| /ambulance/dispatch | /Ambulance/Dispatch | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | DISPATCH AmbulanceDispatch | Ambulance dispatched. |
| /ambulance/edit | /Ambulance/Edit/3 | superadmin, admin | SAVE AmbulanceVehicle [AmbulanceVehicle 3 modified]; SAVE AmbulanceVehicle [AmbulanceVehicle 1 modified] | Vehicle updated. |
| /ambulance/markreturned | /Ambulance/Dispatches | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | SAVE AmbulanceDispatch [AmbulanceDispatch 44 modified, AmbulanceVehicle 1 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 43 modified, AmbulanceVehicle 1 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 41 modified, AmbulanceVehicle 1 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 42 modified, AmbulanceVehicle 1 modified] | Ambulance marked as returned. |
| /appointment/create | /Appointment/Create | superadmin, admin, doctor, receptionist | Create Appointment | Appointment scheduled successfully for Dec 29, 2026 at 09:00 AM |
| /appointment/edit | /Appointment/Edit/245 | superadmin, admin, doctor, receptionist | Update Appointment | Appointment updated successfully. |
| /appointment/updatestatus | /Appointment/UpdateStatus/245 | superadmin, admin, doctor, receptionist | Update Appointment; VIEW Appointment/Details | Appointment status updated to Scheduled. |
| /attendance/checkin | /Attendance | superadmin, admin, doctor, nurse | SAVE StaffAttendance [StaffAttendance 506 added]; SAVE StaffAttendance [StaffAttendance 505 added] | Check-in recorded successfully. |
| /attendance/checkout | /Attendance | superadmin, admin, doctor, nurse | SAVE StaffAttendance [StaffAttendance 506 modified]; SAVE StaffAttendance [StaffAttendance 505 modified] | Check-out recorded successfully. |
| /attendance/markattendance | /Attendance | superadmin, admin | CREATE_OR_UPDATE StaffAttendance | Attendance saved successfully. |
| /bedflow/reserve | /BedFlow | superadmin, admin, doctor, nurse | – | Choose the patient. |
| /bedmanagement/create | /BedManagement/Create | superadmin, admin, nurse | CREATE Bed | Bed Synthetic RoomNumber-B02 created successfully. \| Occupied \| Occupied |
| /bedmanagement/createward | /BedManagement/CreateWard | nurse | CREATE Ward | Ward "Synthetic Name" created. Add beds to it with Add Beds. |
| /bedmanagement/editward | /BedManagement/EditWard/2 | nurse | UPDATE Ward | Ward "General Female Ward" updated. |
| /billing/comparepayments | /Billing/OnlinePayments | superadmin, admin, accountant | – | Choose the file of the provider. |
| /billing/create | /Billing/Create | superadmin, admin, receptionist, accountant | – | Choose the patient. \| Choose the patient. \| Choose the patient. |
| /billing/pay | /Billing/Pay/363 | superadmin, admin, receptionist, accountant | PAYMENT Bill; VIEW Billing/Details |  |
| /birthdeath/createbirth | /BirthDeath/CreateBirth | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE BirthRecord | Birth record saved. |
| /birthdeath/createdeath | /BirthDeath/CreateDeath | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE DeathRecord | Death record saved. |
| /bloodbank/issue | /BloodBank/Issue | superadmin, admin, doctor, nurse | CREATE BloodIssue | Blood issued and billing entry created successfully. \| Blood Group Inventory |
| /bloodbank/updateinventory | /BloodBank | superadmin, admin, doctor, nurse | SAVE BloodInventory [BloodInventory 2 modified] | Inventory updated for A-. \| Blood Group Inventory |
| /certificate/createbirth | /Certificate/Birth | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | CREATE BirthRecord | Birth certificate generated. |
| /certificate/createdeath | /Certificate/Death | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | CREATE DeathRecord | Death certificate generated. |
| /certificate/generatecertificate | /Certificate/GenerateCertificate | superadmin, admin | SAVE CertificateRecord [CertificateRecord 7 added] | Certificate generated successfully. |
| /certificate/generateidcard | /Certificate/GenerateIdCard | superadmin, admin | SAVE IdCardRecord [IdCardRecord 23 added] | ID card generated successfully. |
| /chatbotadmin/refreshhelp | /ChatbotAdmin/Settings | superadmin, admin | – | The help text was read again: 192 topics. |
| /chatbotadmin/settings | /ChatbotAdmin/Settings | superadmin, admin | SAVE Setting [Setting 1 modified, Setting 5 modified, Setting 8 modified, Setting 2 modified, Setting 3 modified, Setting 4 modified, Setting 11 modified, Setting 12 modified] | Chatbot settings updated. |
| /claims/move | /Claims/Details/20 | superadmin, admin, receptionist, accountant | UPDATE TpaClaim | Claim updated. |
| /clinicalchart/addallergy | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientAllergy; VIEW PatientChart | Allergy recorded. \| entered in error \| entered in error |
| /clinicalchart/addconsent | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientConsent; VIEW PatientChart | Consent recorded. \| entered in error \| entered in error |
| /clinicalchart/addhistory | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientHistory; VIEW PatientChart | History added. \| entered in error \| entered in error |
| /clinicalchart/addimmunization | /ClinicalChart/Chart/5 | doctor, nurse | CREATE Immunization; VIEW PatientChart | Immunisation recorded. \| entered in error \| entered in error |
| /clinicalchart/addnote | /ClinicalChart/Chart/5 | doctor, nurse | CREATE ClinicalNote; VIEW PatientChart | Note saved. \| entered in error \| entered in error |
| /clinicalchart/addproblem | /ClinicalChart/Chart/5 | doctor | VIEW PatientChart | The onset date cannot be in the future. \| entered in error \| entered in error |
| /clinicalchart/addvitals | /ClinicalChart/Chart/5 | doctor, nurse | CREATE VitalSign; VIEW PatientChart | Observations saved. \| entered in error \| entered in error |
| /clinicalchart/allergystatus | /ClinicalChart/Chart/5 | doctor, nurse | UPDATE PatientAllergy; VIEW PatientChart | Allergy updated. \| entered in error \| entered in error |
| /clinicalchart/inerror | /ClinicalChart/Chart/5 | doctor, nurse | ENTERED_IN_ERROR PatientHistory; VIEW PatientChart | Marked as entered in error. \| entered in error \| entered in error |
| /clinicalchart/problemstatus | /ClinicalChart/Chart/5 | doctor | UPDATE PatientProblem; VIEW PatientChart | Problem updated. \| entered in error \| entered in error |
| /clinicalchart/restrict | /ClinicalChart/Chart/101 | superadmin, admin, doctor | RESTRICT Patient; VIEW PatientChart | The chart is now confidential. |
| /clinicalchart/saveform | /ClinicalChart/Form?key=wound-care&patientId=5&encounterType=IPD&encounterId=1&scheduleId=&returnUrl=%2FNursing%2FPatient%2F1 | doctor, nurse | CREATE ClinicalForm; VIEW Nursing/Patient | Wound care record saved. |
| /clinicalchart/strikevitals | /ClinicalChart/Chart/5 | doctor, nurse | STRIKE_OUT VitalSign; VIEW PatientChart | Observation struck out. \| entered in error \| entered in error |
| /clinicalchart/updateallergy | /ClinicalChart/Chart/5 | doctor, nurse | UPDATE PatientAllergy; VIEW PatientChart | Allergy changed. It needs to be verified again. \| entered in error \| entered in error |
| /clinicalchart/verifyallergy | /ClinicalChart/Chart/5 | doctor, pharmacist | VERIFY PatientAllergy; VIEW PatientChart | Verification saved. \| entered in error \| entered in error |
| /cms/clearnotificationtesthistory | /Cms/NotificationSettings | superadmin, admin | – | Only notification test history was cleared. Actual patient/staff notification records were not removed. |
| /cms/createmenuitem | /Cms/CreateMenuItem | superadmin, admin | SAVE CmsMenuItem [CmsMenuItem 8 added] | Menu item added. |
| /cms/createnotice | /Cms/CreateNotice | superadmin, admin | – | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/createpage | /Cms/CreatePage | superadmin, admin | – | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/deletemenuitem | /Cms/Menu | superadmin, admin | SAVE CmsMenuItem [CmsMenuItem 1 deleted] | Menu item deleted. |
| /cms/deletenotice | /Cms/Notices | superadmin, admin | SAVE CmsNotice [CmsNotice 1 deleted] | Notice deleted. |
| /cms/deletepage | /Cms | superadmin, admin | SAVE CmsMenuItem [CmsMenuItem 2 deleted, CmsPage 1 deleted] | Page deleted. \| Published pages with Show in Menu enabled are automatically shown in the public main-site navigation. |
| /cms/notificationsettings | /Cms/NotificationSettings | superadmin, admin | SAVE Setting [Setting 165 added, Setting 166 added, Setting 49 modified, Setting 167 added, Setting 168 added, Setting 50 modified, Setting 51 modified, Setting 53 modified, ] | Notification settings saved. |
| /cms/sendtestemail | /Cms/NotificationSettings | superadmin, admin | SAVE NotificationDeliveryLog [NotificationDeliveryLog 2 added, Setting 174 added, Setting 175 added, Setting 176 added, Setting 177 added] | Test email request submitted. Check inbox and SMTP logs/provider status. |
| /cms/sendtestsms | /Cms/NotificationSettings | superadmin, admin | SAVE NotificationDeliveryLog [NotificationDeliveryLog 1 added, Setting 170 added, Setting 171 added, Setting 172 added, Setting 173 added] | Test SMS request submitted. Check logs/provider dashboard for delivery status. |
| /decisionsupport/addrule | /DecisionSupport/Rules | superadmin, admin, doctor | CREATE ClinicalRule | Rule saved as a draft. Test it below. It takes effect after another doctor has approved it. |
| /decisionsupport/switchrule | /DecisionSupport/Rule/1 | admin | SWITCH_OFF ClinicalRule | Rule switched off. |
| /decisionsupport/testrule | /DecisionSupport/Rule/1 | admin | TEST ClinicalRule | Test failed: the rule did not answer as expected. Correct the rule or the scenario. |
| /discharge/edit | /Discharge/Edit/62 | superadmin, admin, doctor, nurse | UPDATE DischargeSummary | Draft saved. |
| /discharge/patient | /Discharge/Patient?admissionId=168 | superadmin, admin, doctor, nurse | DISCHARGE IPDAdmission | The patient has been discharged. Discharge report DS-2026-000064 is saved as a draft – complete it when the details are final. |
| /discharge/reopen | /Discharge/Details/56 | admin | REOPEN DischargeSummary | The report is a draft again and can be corrected. |
| /emar/record | /Emar/Chart/5 | doctor, nurse | VIEW Emar/Chart | This dose is due at 08:00. It can be recorded from 07:00. |
| /emar/stop | /Emar/Chart/5 | doctor | STOP MedicationOrder; VIEW Emar/Chart | Medicine stopped. |
| /emergency/admit | /Emergency/Details/6 | doctor | ADMIT EmergencyVisit; VIEW Nursing/Patient | Patient admitted to the ward. |
| /emergency/assignbed | /Emergency/Details/6 | doctor, nurse | ASSIGN_BED EmergencyVisit | Bed assigned. |
| /emergency/left | /Emergency/Details/10 | superadmin, admin, nurse, receptionist | DISPOSITION EmergencyVisit | Recorded as left before treatment. |
| /emergency/observe | /Emergency/Details/6 | doctor, nurse | UPDATE EmergencyVisit | Status updated. |
| /emergency/proposescale | /Emergency/Categories | superadmin, admin, doctor | – | Every level needs a name of its own. \| The triage scale has not been approved by a doctor of this hospital. Names and target times are start |
| /emergency/register | /Emergency/Register | superadmin, admin, doctor, nurse, receptionist | – | Choose the patient. Register a new patient first when the person has no record. |
| /emergency/starttreatment | /Emergency/Details/10 | nurse | TREAT EmergencyVisit | Treatment started. |
| /emergency/triage | /Emergency/Details/6 | doctor, nurse | TRIAGE EmergencyVisit | Triage saved. |
| /equipment/reportfault | /Equipment/Details/2 | doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | FAULT Equipment | Fault reported. EQ-26002 is marked out of service until it is repaired. \| next: 11-Mar-2026 (overdue 291 days) |
| /frontoffice/addcomplaint | /FrontOffice/Complaints | superadmin, admin, receptionist | SAVE ComplaintRecord [ComplaintRecord 21 added]; SAVE ComplaintRecord [ComplaintRecord 22 added] | Complaint added. |
| /frontoffice/adddispatchreceive | /FrontOffice/DispatchReceive | superadmin, admin, receptionist | SAVE DispatchReceiveRecord [DispatchReceiveRecord 31 added]; SAVE DispatchReceiveRecord [DispatchReceiveRecord 32 added] | Record added. |
| /frontoffice/addvisitor | /FrontOffice/Visitors | superadmin, admin, receptionist | CREATE VisitorLog | Visitor log added. |
| /frontoffice/checkoutvisitor | /FrontOffice/Visitors | admin | SAVE VisitorLog [VisitorLog 89 modified] | Visitor checked out. |
| /frontoffice/updatecomplaintstatus | /FrontOffice/Complaints | superadmin, admin, receptionist | SAVE ComplaintRecord [ComplaintRecord 21 modified]; SAVE ComplaintRecord [ComplaintRecord 22 modified] | Complaint status updated. |
| /imaging/authorise | /Imaging/Study/70 | radiologist | AUTHORISE ImagingStudy | Report authorised. |
| /imaging/link | /Imaging/Study/9 | superadmin, radiologist | – | This is not a valid Study Instance UID (numbers separated by dots). |
| /imaging/move | /Imaging/Study/9 | superadmin, radiologist | – | Choose a valid value for "Step". |
| /imaging/schedule | /Imaging/Study/9 | superadmin, radiologist | SCHEDULE ImagingStudy | Examination scheduled. |
| /infectioncontrol/report | /InfectionControl | doctor, nurse | CREATE InfectionCase | Infection reported. |
| /infectioncontrol/update | /InfectionControl | doctor, nurse | UPDATE InfectionCase | Case updated. |
| /integrations/addfhirclient | /Integrations/Fhir | superadmin, admin | – | Choose at least one kind of data. \| Other programs can read data in the FHIR R4 format at http://localhost:5613/fhir. They can never change |
| /inventory/addtransaction | /Inventory/AddTransaction?itemId=110 | admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | SAVE InventoryTransaction [InventoryTransaction 227 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 224 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 226 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 219 added, InventoryItem 110 modified] | Transaction recorded. |
| /inventory/consume | /Inventory/Consume | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | – | Choose an item. |
| /inventory/create | /Inventory/Create | superadmin, admin | CREATE InventoryItem | Item added to inventory. \| 0.02 \| 15.00 |
| /inventory/edit | /Inventory/Edit/110 | admin | SAVE InventoryItem [InventoryItem 110 modified] | Item updated. \| 15.00 \| 4.00 |
| /ipd/create | /IPD/Create | superadmin, admin, doctor, nurse | CREATE IPDAdmission | IPD admission created successfully. |
| /ipd/edit | /IPD/Edit/168 | superadmin, admin, doctor | UPDATE IPDAdmission; VIEW IPD/Details | IPD admission updated successfully. |
| /lab/collectsample | /Lab/Samples | admin | COLLECT LabResult | Sample L2612270004 collected. |
| /lab/createtest | /Lab/CreateTest | superadmin, admin, doctor, lab, pathologist | Create LabTest | Lab test 'Synthetic TestName' created successfully! |
| /lab/deleteresult | /Lab/Results | superadmin, admin, doctor, lab, pathologist | Delete LabResult | Lab result deleted successfully! |
| /lab/deletetest | /Lab | superadmin, admin, doctor, lab, pathologist | Deactivate LabTest | 'Complete Blood Count' has been ordered for patients, so their results must stay. The test was switched off instead of deleted. |
| /lab/editresult | /Lab/EditResult/142 | admin, doctor, lab | Update LabResult; VIEW Lab/ResultDetails | Lab result updated successfully! |
| /lab/edittest | /Lab/EditTest/1 | superadmin, admin, doctor, lab, pathologist | Update LabTest | Lab test 'Complete Blood Count' updated successfully! |
| /lab/ordertest | /Lab/OrderTest | superadmin, admin, doctor, lab, pathologist | Create LabResult | Lab test ordered successfully! Order #: Synthetic OrderNumber |
| /lab/rejectsample | /Lab/ResultDetails/16 | doctor, lab | REJECT LabResult; VIEW Lab/ResultDetails | Sample L2612270002 rejected – a new sample must be collected. \| Synthetic reason |
| /labdevices/save | /LabDevices | superadmin, admin | CREATE LabDevice | The analyser was saved. |
| /labquality/addrun | /LabQuality | superadmin, admin, lab, pathologist | CREATE LabQcRun | Control run saved: in control. |
| /labquality/import | /LabQuality | superadmin, admin, lab, pathologist | – | Choose the analyser's CSV file. |
| /languages/approve | /Languages/Words/es | doctor | – | Confirm that you read the language well and have checked every word. |
| /languages/save | /Languages | superadmin, admin, doctor | Languages Setting | The languages were saved. \| The translations were made by a computer and have not been checked by a translator. Let somebody who speaks the |
| /leave/createrequest | /Leave/CreateRequest | superadmin, admin, doctor, nurse | CREATE LeaveRequest | Leave request submitted successfully. |
| /leave/createtype | /Leave/Types | superadmin, admin | SAVE LeaveType [LeaveType 4 added] | Leave type created successfully. |
| /leave/updatestatus | /Leave | superadmin, admin | – | Invalid leave request status. |
| /liveconsultation/schedule | /LiveConsultation/Schedule | superadmin, admin, doctor, nurse, receptionist | CREATE LiveConsultation | The video consultation was planned. The patient sees it in the portal. |
| /liveconsultation/updatestatus | /LiveConsultation/Details/2 | receptionist | STATUS LiveConsultation | The status was saved. |
| /medicinereference/import | /MedicineReference | superadmin, admin, pharmacist | – | Choose a file. \| MedyxHMS brings no medicine data. The hospital imports an edition it has a licence for. The edition is used for alerts only |
| /medicinereference/link | /MedicineReference/Links | pharmacist | – | No reference in use contains the code Synthetic code (Synthetic codeSystem). |
| /messaging/broadcast | /Messaging/Broadcast | superadmin, admin | SAVE InternalMessage [InternalMessage 15 added] | Broadcast sent to all staff. |
| /messaging/compose | /Messaging/Compose | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | SAVE InternalMessage [InternalMessage 14 added]; SAVE InternalMessage [InternalMessage 13 added]; SAVE InternalMessage [InternalMessage 10 added]; SAVE InternalMessage [InternalMessage 11 added] | Message sent. |
| /nationaldata/doctor | /NationalData | superadmin, admin | – | This is not a valid HPI-I. It has 16 digits, starts with 800361 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/hospital | /NationalData | superadmin, admin | – | This is not a valid HPI-O. It has 16 digits, starts with 800362 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/patient | /NationalData/Patient/111 | receptionist | – | This is not a valid IHI. It has 16 digits, starts with 800360 and ends with a check digit. \| This is not a valid Medicare number. Enter the |
| /notifications/delete | /Notifications | superadmin, admin | – | Notification deleted. |
| /notifications/markallread | /Notifications | superadmin, admin | – | All notifications marked as read. |
| /nursing/addfluid | /Nursing/Patient/1 | doctor, nurse | CREATE FluidRecord; VIEW Nursing/Patient | Fluid record saved. \| Strike out \| Strike out |
| /nursing/addhandover | /Nursing/Patient/1 | doctor, nurse | CREATE ShiftHandover; VIEW Nursing/Patient | Handover written. The nurse taking over must accept it. \| Strike out \| Strike out |
| /nursing/addplan | /Nursing/Patient/1 | doctor, nurse | CREATE NursingCarePlan; VIEW Nursing/Patient | Care plan added. \| Strike out \| Strike out |
| /nursing/addtask | /Nursing/Patient/1 | doctor, nurse | CREATE CareTask; VIEW Nursing/Patient | Task added. \| Strike out \| Strike out |
| /nursing/assign | /Nursing | superadmin, admin, nurse | ASSIGN_NURSE IPDAdmission | Nurse assigned. |
| /nursing/evaluateplan | /Nursing/Patient/1 | doctor, nurse | EVALUATE NursingCarePlan; VIEW Nursing/Patient | Evaluation saved. \| Strike out \| Strike out |
| /nursing/finishtask | /Nursing/Patient/1 | doctor, nurse | CANCEL CareTask; VIEW Nursing/Patient | Task cancelled. \| Strike out \| Strike out |
| /nursing/strikefluid | /Nursing/Patient/1 | doctor, nurse | STRIKE_OUT FluidRecord; VIEW Nursing/Patient | Entry struck out. \| Strike out \| Strike out |
| /opd/create | /OPD/Create | superadmin, admin, doctor | SAVE OPDVisit [OPDVisit 239 added, MedicalRecord 222 added]; SAVE OPDVisit [OPDVisit 240 added, MedicalRecord 224 added]; SAVE OPDVisit [OPDVisit 239 added, MedicalRecord 221 added] | OPD visit created successfully. |
| /opd/delete | /OPD | superadmin, admin, doctor | DELETE OPDVisit | OPD visit deleted successfully. |
| /opd/edit | /OPD/Edit/104 | doctor | SAVE VisitNoteHistory [VisitNoteHistory 1 added, OPDVisit 104 modified, MedicalRecord 102 modified] | OPD visit updated successfully. |
| /operationtheatre/addblock | /OperationTheatre/TheatreDetails/1 | superadmin, admin | – | These bookings fall in that period – reschedule or cancel them first: 27-Dec 08:00 Synthetic ProcedureName. |
| /operationtheatre/create | /OperationTheatre/Create | superadmin, admin, doctor, nurse | CREATE OTSchedule | OT booked: OT-1 on 27-Dec-2026 08:00; billing entry generated. |
| /operationtheatre/theatrecreate | /OperationTheatre/TheatreCreate | superadmin, admin | CREATE OperationTheatre | Theatre SYNTHETIC CODE added. |
| /operationtheatre/toggletheatre | /OperationTheatre/TheatreDetails/1 | superadmin, admin | – | OT-1 has 1 upcoming or running booking(s) – reschedule or cancel them before deactivating the theatre. |
| /operationtheatre/updatestatus | /OperationTheatre | superadmin, admin, doctor, nurse | STATUS OTSchedule | OT booking set to in progress. |
| /orders/cancel | /Orders/Details/12 | doctor, nurse | CANCELLED ClinicalOrder | Order cancelled. |
| /orders/create | /Orders/Create | doctor, nurse | CREATE ClinicalOrder | Order ORD-261227-00024 was placed. |
| /patient/create | /Patient/Create | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | Create Patient | Patient Synthetic FirstName Synthetic LastName has been created successfully with ID: PTN2026000005 |
| /patient/delete | /Patient/Delete/115 | superadmin | Delete Patient | Patient Synthetic FirstName Synthetic LastName has been deleted successfully. |
| /patient/edit | /Patient/Edit/115 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | Update Patient | Patient Synthetic FirstName Synthetic LastName has been updated successfully. |
| /patient/insurancecreate | /Patient/InsuranceCreate?patientId=111 | receptionist | SAVE PatientInsurance [PatientInsurance 7 added] | Insurance details added. |
| /patientportal/appointments/book | /PatientPortal/Appointments/Book | patient | APPOINTMENT_BOOKED Appointment | Appointment booked successfully! |
| /patientportal/dashboard/updateprofile | /PatientPortal/Dashboard/Profile | patient | PROFILE_UPDATE Patient | Profile updated successfully! |
| /patientportal/dashboard/uploadphoto | /PatientPortal/Dashboard/Profile | patient | – | Choose a JPG or PNG picture first. |
| /patientportal/documents/upload | /PatientPortal/Documents/Index | patient | – | The document date cannot be in the future. |
| /patientportal/settings/askprivacy | /PatientPortal/Settings/Privacy | patient | PRIVACY_REQUEST_CREATED PrivacyRequest | Your request was sent. You will have an answer by 26 Jan 2027. |
| /patientportal/settings/downloadmyinformation | /PatientPortal/Settings/Privacy | patient | PATIENT_DATA_EXPORTED Patient |  |
| /patientportal/settings/enabletwofactor | /PatientPortal/Settings/Security | patient | MFA_SETUP_BEGIN User | Scan this QR code with Google Authenticator, Microsoft Authenticator, or Authy. |
| /patientportal/settings/signouteverywhere | /PatientPortal/Settings/Security | patient | SIGNED_OUT_EVERYWHERE User | All other devices are signed out within one minute. |
| /patientportal/settings/update | /PatientPortal/Settings | patient | SAVE PatientPreference [PatientPreference 1 added] | Settings updated successfully! |
| /patientrecords/upload | /PatientRecords/Index/5 | doctor, nurse, receptionist, lab, pathologist, radiologist | VIEW PatientRecords | The document date cannot be in the future. |
| /payroll/generate | /Payroll/Generate | superadmin, admin | – | Payroll already exists for this staff and month. |
| /payroll/markpaid | /Payroll | superadmin, admin | UPDATE PayrollRecord | Payroll marked as paid. |
| /prescription/create | /Prescription/Create | superadmin, admin, doctor | CREATE Prescription | Prescription added to pharmacy bill RXBILL-2026-0091. |
| /prescription/createmedicine | /Prescription/CreateMedicine | superadmin, admin, pharmacist | CREATE Medicine | Medicine created successfully. |
| /prescription/delete | /Prescription | superadmin, admin | DELETE Prescription | Prescription deleted successfully. |
| /prescription/editmedicine | /Prescription/EditMedicine/3 | superadmin, admin, pharmacist | UPDATE Medicine | Medicine updated successfully. |
| /printsettings | /PrintSettings | superadmin, admin | UPDATE PrinterSettings | Printer settings saved. \| The paper width (80 mm or 58 mm) is chosen on the receipt itself when you print; the last choice is remembered on |
| /privacy/answer | /Privacy | superadmin, admin | PRIVACY_REQUEST_UPDATED PrivacyRequest | Saved. |
| /privacy/contact | /Privacy | superadmin, admin | PRIVACY_POLICY_UPDATED Setting | Saved. |
| /privacy/copyofrecord | /Privacy | superadmin, admin | PATIENT_DATA_EXPORTED Patient |  |
| /procurement/bill | /Procurement/OrderDetails/2 | superadmin, admin, accountant | BILL PurchaseOrder | A draft purchase bill was created. Check it, then submit it for approval. \| Remove \| Remove |
| /procurement/decide | /Procurement | superadmin, admin, accountant | – | Somebody else must decide about your own request. |
| /procurement/order | /Procurement/Order | superadmin, admin, accountant | CREATE PurchaseOrder | Purchase order created. |
| /procurement/requestitems | /Procurement | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE PurchaseRequest | Purchase request sent for approval. |
| /procurement/transfer | /Procurement/Transfers | superadmin, admin, accountant | TRANSFER InventoryItem | Stock transferred. |
| /publicsiteadmin/settings | /PublicSiteAdmin/Settings | superadmin, admin | SAVE Setting [Setting 24 modified, Setting 25 modified, Setting 26 modified] |  |
| /purchasebills/addpayment | /PurchaseBills/Details/102 | accountant | PAYMENT PurchaseBill | Payment of 0.01 recorded – partially paid. \| Approved by admin.main on 25-Dec-2026 00:00: Approved |
| /purchasebills/create | /PurchaseBills/Create | admin, accountant, pharmacist | – | Choose an active vendor. |
| /purchasebills/receive | /PurchaseBills/Details/102 | accountant, pharmacist | RECEIVE PurchaseBill | Goods received – 2 stock item(s) updated. \| Approved by admin.main on 25-Dec-2026 00:00: Approved |
| /quality/reportincident | /Quality/ReportIncident | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE QualityIncident | Incident INC-2026-0015 reported. Thank you – the quality team will review it. |
| /quality/updatecapa | /Quality/Capa | superadmin, admin | UPDATE CapaAction | Action updated. \| Overdue \| Overdue |
| /radiology/createtest | /Radiology/CreateTest | superadmin, admin, doctor, radiologist | Create RadiologyTest | Radiology test 'Synthetic TestName' created successfully! |
| /radiology/deleteresult | /Radiology/Results | superadmin, admin, doctor, radiologist | Delete RadiologyResult | Radiology result deleted successfully! |
| /radiology/deletetest | /Radiology | superadmin, admin, doctor, radiologist | Deactivate RadiologyTest | 'Chest X-Ray PA' has been ordered for patients, so their results must stay. The test was switched off instead of deleted. |
| /radiology/editresult | /Radiology/EditResult/9 | superadmin, radiologist | Update RadiologyResult; VIEW Radiology/ResultDetails | Radiology result updated successfully! |
| /radiology/edittest | /Radiology/EditTest/1 | superadmin, admin, doctor, radiologist | Update RadiologyTest | Radiology test 'Chest X-Ray PA' updated successfully! |
| /radiology/ordertest | /Radiology/OrderTest | superadmin, admin, doctor, radiologist | Create RadiologyResult | Radiology test ordered successfully! Order #: Synthetic OrderNumber |
| /referral/create | /Referral/Create | superadmin, admin, doctor | CREATE Referral | Referral saved successfully. |
| /referral/updatestatus | /Referral | superadmin, admin, doctor | SAVE Referral [Referral 24 modified]; SAVE Referral [Referral 25 modified]; SAVE Referral [Referral 23 modified] | Referral status updated. |
| /report/clonetemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 4 added, ReportDesign 4 added] | Template cloned successfully. |
| /report/createtemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 3 added, ReportDesign 3 added] | Template created successfully. |
| /report/deletetemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 1 deleted] | Template deleted successfully. |
| /results/acknowledge | /Results | doctor | ACKNOWLEDGE ResultReview | Result reviewed. |
| /roster/plan | /Roster | superadmin, admin | PLAN Roster | 5 shift(s) planned. |
| /roster/remove | /Roster | superadmin, admin | REMOVE Roster | Shift removed. |
| /roster/saveshift | /Roster | superadmin, admin | UPDATE RosterShift | Shift saved. |
| /site/bookappointment | /Site/BookAppointment | superadmin, admin, patient | – | The Preferred Time field is required. |
| /specialty/charge | /Specialty/Case/1 | doctor, nurse | CHARGE SpecialtyCase | Charge added to the patient's bills. |
| /specialty/open | /Specialty?service=oncology | doctor, nurse | – | The patient was not found. \| The forms record what the team found and did. They contain no scoring, dosing or treatment advice. The service' |
| /specialty/update | /Specialty/Case/1 | doctor, nurse | UPDATE SpecialtyCase | Next review saved. |
| /staff/create | /Staff/Create | superadmin, admin | – | User name can contain letters, numbers, dot, underscore, and hyphen only Password must contain at least one uppercase letter, one lowercase |
| /staff/edit | /Staff/Edit/D1366AE9-15BC-4937-A513-961CA64C486E | superadmin, admin | STAFF_UPDATED Staff | Staff member updated successfully |
| /systemmanagement/createreport | /SystemManagement/CreateReport | superadmin, admin | – | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/editreport | /SystemManagement/EditReport | superadmin, admin | – | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/selecttheme | /SystemManagement/ThemeManagement | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | THEME_UPDATE UserThemePreference | Theme updated successfully. |
| /systemmanagement/setreportactive | /SystemManagement/ReportManagement | superadmin | SAVE Setting [Setting 179 added] | Report R1 marked Active. |
| /systemmanagement/setreportroles | /SystemManagement/ReportManagement | superadmin | SAVE Setting [Setting 178 added] | Report R1 roles updated. |
| /theatrerecords/addmember | /TheatreRecords/Operation/65 | superadmin, admin, doctor, nurse | UPDATE SurgicalTeam | Team member added. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /tpa/create | /Tpa/Create | superadmin, admin | CREATE TpaProvider | TPA provider added. |
| /tpa/createclaim | /Tpa/CreateClaim | superadmin, admin, doctor, receptionist | CREATE TpaClaim | TPA claim created. |
| /tpa/edit | /Tpa/Edit/3 | admin | SAVE TpaProvider [TpaProvider 3 modified] | TPA provider updated. |
| /training/delete | /Training | superadmin, admin | DELETE TrainingRecord | Training record deleted. |
| /vendors/create | /Vendors/Create | admin, accountant | – | Enter a valid e-mail address. |
| /vendors/edit | /Vendors/Edit/104 | accountant | UPDATE Vendor | Vendor updated. |
| /vendors/toggleactive | /Vendors/Details/104 | admin, accountant | DEACTIVATE Vendor | CleanCare Linen & Hygiene deactivated – it can no longer be chosen for new items or purchases. |

## Buttons that were switched off for a reason

| Page | Button |
|---|---|
| /appointment/calendar? | today |
| /patient/delete/#? | Delete Patient |
| /staff/changepassword/#? | Change Password |
| /systemmanagement/thememanagement? | Currently Applied |
