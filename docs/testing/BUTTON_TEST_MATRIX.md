# Button test matrix

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-25. Only test copies with invented patients were used.

"PASSED" means that the named outcome was seen: a dialog, another page, a question to the server, a change on the page or, for forms, an entry in the audit log. A click without any outcome is a failure.

**Double clicks and slow networks.** A form that was sent stays blocked until the answer comes, and the server recognises the same form for ten seconds (V46, V54). **Dangerous actions** (delete, deactivate, cancel) ask for a confirmation; the crawler leaves them out because it would destroy its own test data. `actions.js` and the suites of each module carry them out one by one.

**The one button without an effect** in the table ("Add Field" of an own report) lies on a tab the crawler had not opened. `remaining.js` presses it and checks the saved columns.

| What | Number |
|---|---|
| Buttons found on all opened pages, all roles | 4015 |
| Links | 12080 |
| Forms | 3076 |
| Fields | 7974 |
| Different buttons that do not send a form, pressed one by one | 91 |
| Different forms sent with their button | 222 |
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
| /appointment/create?patientId | Search | changes the page | superadmin, admin, doctor, receptionist | PASSED |
| /bedmanagement? | Refresh | asks the server: GET /BedManagement; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.c | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /bedmanagement? | Clear Filters | changes the page | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | PASSED |
| /bedmanagement/index? | Refresh | asks the server: GET /BedManagement/Index; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all | superadmin, admin, nurse | PASSED |
| /bedmanagement/index? | Clear Filters | changes the page | superadmin, admin, nurse | PASSED |
| /billing/checkout/#? | Close | changes the page | superadmin, admin, receptionist, accountant | PASSED |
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
| /clinicalchart/formentry/#? | Print | prints | admin | PASSED |
| /discharge/details/#? | Print | prints | admin, doctor | PASSED |
| /discharge/foradmission?admissionId | Print | prints | superadmin, admin, doctor, nurse | PASSED |
| /emar/labels/#? | Print | prints | superadmin, admin, doctor, nurse, pharmacist | PASSED |
| /emergency/report? | Print | prints | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Observations | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Fluid balance | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Care plans | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Assessments and wound care | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Notes | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /nursing/patient/#? | Handover | changes the page | superadmin, admin, doctor, nurse | PASSED |
| /patientportal/account/login? | Show/hide password | changes the page | superadmin, admin, patient | PASSED |
| /patientportal/account/login? | Sign In | changes the page | superadmin, admin, patient | PASSED |
| /patientportal/appointments/index? | Reschedule | opens a dialog | patient | PASSED |
| /patientportal/appointments/index? | Cancel | opens a dialog | patient | PASSED |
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
| /report/alltransactionreport? | Today | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, accountant | PASSED |
| /report/alltransactionreport? | 7 days | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, accountant | PASSED |
| /report/alltransactionreport? | This month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, accountant | PASSED |
| /report/alltransactionreport? | Last month | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, accountant | PASSED |
| /report/alltransactionreport? | This year | asks the server: GET /Report; asks the server: GET /lib/bootstrap-5.3.3/css/bootstrap.min.css; asks the server: GET /lib/font-awesome-6.5.2/css/all.min.css | superadmin, admin, accountant | PASSED |
| /report/alltransactionreport? | Print | prints | superadmin, admin, accountant | PASSED |
| /report/dailytransactionreport? | Print | prints | superadmin, admin | PASSED |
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
| /systemmanagement/editreport? | ▲ | changes the page | superadmin | PASSED |
| /systemmanagement/editreport? | ▼ | changes the page | superadmin | PASSED |
| /systemmanagement/editreport? | ✕ | changes the page | superadmin | PASSED |
| /systemmanagement/usermanagement? | View Details | asks the server: GET /SystemManagement/UserDetails | superadmin, admin | PASSED |
| /systemmanagement/usermanagement? | Activate User | asks: Activate user new.6841723@example.test? They will need to reset their password b | superadmin, admin | PASSED |
| /systemmanagement/usermanagement? | Deactivate User | asks: Deactivate user synthetic526887@example.com? They will not be able to log in. | superadmin, admin | PASSED |

## Buttons that send a form

The outcome is proven by the entry that the program writes into its audit log when it saves, or by the message on the next page.

| Form | Sent from | Roles | Saved (audit log) | Message |
|---|---|---|---|---|
| /ambulance/create | /Ambulance/Create | superadmin, admin | – | This vehicle number is already registered (in this or another hospital of the group). \| This vehicle number is already registered (in this o |
| /ambulance/dispatch | /Ambulance/Dispatch | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | DISPATCH AmbulanceDispatch | Ambulance dispatched. |
| /ambulance/edit | /Ambulance/Edit/7 | superadmin, admin | SAVE AmbulanceVehicle [AmbulanceVehicle 7 modified] | Vehicle updated. |
| /ambulance/markreturned | /Ambulance/Dispatches | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | SAVE AmbulanceDispatch [AmbulanceDispatch 49 modified, AmbulanceVehicle 7 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 48 modified, AmbulanceVehicle 7 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 50 modified, AmbulanceVehicle 7 modified]; SAVE AmbulanceDispatch [AmbulanceDispatch 51 modified, AmbulanceVehicle 7 modified] | Ambulance marked as returned. |
| /appointment/create | /Appointment/Create | superadmin, admin, doctor, receptionist | – | This doctor already has an appointment at the selected time. \| This doctor already has an appointment at the selected time. \| Patient select |
| /appointment/edit | /Appointment/Edit/248 | superadmin, admin, doctor, receptionist | Update Appointment | Appointment updated successfully. |
| /appointment/updatestatus | /Appointment/UpdateStatus/248 | superadmin, admin, doctor, receptionist | Update Appointment; VIEW Appointment/Details | Appointment status updated to Scheduled. |
| /attendance/checkin | /Attendance | superadmin, admin, doctor, nurse | SAVE StaffAttendance [StaffAttendance 510 modified]; SAVE StaffAttendance [StaffAttendance 301 modified]; SAVE StaffAttendance [StaffAttendance 229 modified]; SAVE StaffAttendance [StaffAttendance 181 modified] | Check-in recorded successfully. |
| /attendance/checkout | /Attendance | superadmin, admin, doctor, nurse | SAVE StaffAttendance [StaffAttendance 510 modified]; SAVE StaffAttendance [StaffAttendance 301 modified]; SAVE StaffAttendance [StaffAttendance 229 modified]; SAVE StaffAttendance [StaffAttendance 181 modified] | Check-out recorded successfully. |
| /attendance/markattendance | /Attendance | superadmin, admin | CREATE_OR_UPDATE StaffAttendance | Attendance saved successfully. |
| /bedflow/reserve | /BedFlow | superadmin, admin, doctor, nurse | – | Choose the patient. |
| /bedmanagement/create | /BedManagement/Create | superadmin, admin, nurse | CREATE Bed | Bed Synthetic RoomNumber-B04 created successfully. \| Occupied \| Occupied |
| /bedmanagement/createward | /BedManagement/CreateWard | superadmin, admin, nurse | CREATE Ward | Ward "Synthetic Name" created. Add beds to it with Add Beds. |
| /bedmanagement/editward | /BedManagement/EditWard/108 | superadmin, admin, nurse | UPDATE Ward | Ward "' OR 1=1 --" updated. |
| /billing/checkpayment | /Billing/OnlinePayments | superadmin, admin | – | The provider was asked. The list shows the result. \| refunded 125.50 \| refunded 125.50 |
| /billing/comparepayments | /Billing/OnlinePayments | superadmin, admin, accountant | – | Choose the file of the provider. \| refunded 125.50 \| refunded 125.50 |
| /billing/create | /Billing/Create | superadmin, admin, receptionist, accountant | – | Choose the patient. \| Choose the patient. \| Choose the patient. |
| /billing/pay | /Billing/Pay/410 | superadmin, admin, receptionist, accountant | PAYMENT Bill; VIEW Billing/Details |  |
| /billing/refundpayment | /Billing/OnlinePayments | superadmin, admin | – | This refund is recorded already. \| refunded 125.50 \| refunded 125.50 |
| /birthdeath/createbirth | /BirthDeath/CreateBirth | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE BirthRecord | Birth record saved. |
| /birthdeath/createdeath | /BirthDeath/CreateDeath | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE DeathRecord | Death record saved. |
| /bloodbank/issue | /BloodBank/Issue | superadmin, admin, doctor, nurse | CREATE BloodIssue | Blood issued and billing entry created successfully. \| Blood Group Inventory |
| /bloodbank/updateinventory | /BloodBank | superadmin, admin, doctor, nurse | SAVE BloodInventory [BloodInventory 2 modified] | Inventory updated for A-. \| Blood Group Inventory |
| /certificate/createbirth | /Certificate/Birth | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | CREATE BirthRecord | Birth certificate generated. |
| /certificate/createdeath | /Certificate/Death | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | CREATE DeathRecord | Death certificate generated. |
| /certificate/generatecertificate | /Certificate/GenerateCertificate | superadmin, admin | SAVE CertificateRecord [CertificateRecord 10 added]; SAVE CertificateRecord [CertificateRecord 9 added] | Certificate generated successfully. |
| /certificate/generateidcard | /Certificate/GenerateIdCard | superadmin, admin | – | There is already an entry with this number or name. |
| /chatbotadmin/refreshhelp | /ChatbotAdmin/Settings | superadmin, admin | – | The help text was read again: 190 topics. |
| /chatbotadmin/settings | /ChatbotAdmin/Settings | superadmin, admin | SAVE Setting [Setting 1 modified, Setting 5 modified, Setting 8 modified, Setting 2 modified, Setting 3 modified, Setting 4 modified, Setting 11 modified, Setting 12 modified] | Chatbot settings updated. |
| /claims/createbatch | /Claims/Exchange?providerId=3 | superadmin, admin, receptionist | – | Choose claims from the list. A claim that is already in a file is not listed. \| Member No is missing, Invoice No is missing, Invoice Date is |
| /claims/import | /Claims/Exchange?providerId=3 | superadmin, admin, receptionist | – | Choose the file of the insurer. \| Member No is missing, Invoice No is missing, Invoice Date is missing, no bill is linked \| Member No is mis |
| /claims/move | /Claims/Details/27 | superadmin, admin, receptionist, accountant | UPDATE TpaClaim | Claim updated. |
| /claims/saveprofile | /Claims/Exchange?providerId=3 | superadmin, admin | UPDATE ClaimProfile | The layout was saved. \| Member No is missing, Invoice No is missing, Invoice Date is missing, no bill is linked \| Member No is missing |
| /clinicalchart/addallergy | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientAllergy; VIEW PatientChart | Allergy recorded. |
| /clinicalchart/addconsent | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientConsent; VIEW PatientChart | Consent recorded. \| entered in error \| entered in error |
| /clinicalchart/addhistory | /ClinicalChart/Chart/5 | doctor, nurse | CREATE PatientHistory; VIEW PatientChart | History added. \| entered in error |
| /clinicalchart/addimmunization | /ClinicalChart/Chart/5 | doctor, nurse | CREATE Immunization; VIEW PatientChart | Immunisation recorded. \| entered in error \| entered in error |
| /clinicalchart/addnote | /ClinicalChart/Chart/5 | doctor, nurse | CREATE ClinicalNote; VIEW PatientChart | Note saved. \| entered in error \| entered in error |
| /clinicalchart/addproblem | /ClinicalChart/Chart/5 | doctor | VIEW PatientChart | The onset date cannot be in the future. |
| /clinicalchart/addvitals | /ClinicalChart/Chart/5 | doctor, nurse | CREATE VitalSign; VIEW PatientChart | Observations saved. \| entered in error \| entered in error |
| /clinicalchart/emergencyaccess | /ClinicalChart/EmergencyAccess/119 | doctor, nurse | EMERGENCY_ACCESS Patient; VIEW PatientChart | Emergency access is open for a limited time. The administrators have been informed. \| You opened this confidential chart with emergency acce |
| /clinicalchart/restrict | /ClinicalChart/Chart/101 | superadmin, admin, doctor | UNRESTRICT Patient; VIEW PatientChart; RESTRICT Patient | The chart is open to clinical staff again. |
| /clinicalchart/saveform | /ClinicalChart/Form?key=wound-care&patientId=5&encounterType=IPD&encounterId=1&scheduleId=&returnUrl=%2FNursing%2FPatient%2F1 | doctor, nurse | CREATE ClinicalForm; VIEW Nursing/Patient | Wound care record saved. |
| /clinicalchart/strikevitals | /Emergency/Details/6 | doctor | STRIKE_OUT VitalSign | Observation struck out. |
| /clinicalchart/verifyallergy | /ClinicalChart/Chart/139 | pharmacist | VERIFY PatientAllergy; VIEW PatientChart | Verification saved. |
| /cms/clearnotificationtesthistory | /Cms/NotificationSettings | superadmin, admin | SAVE Setting [Setting 200 deleted, Setting 201 deleted, Setting 202 deleted, Setting 203 deleted, Setting 204 deleted, Setting 205 deleted, Setting 206 deleted, Setting 207 d]; SAVE Setting [Setting 190 deleted, Setting 191 deleted, Setting 192 deleted, Setting 193 deleted, Setting 194 deleted, Setting 195 deleted, Setting 196 deleted, Setting 197 d] | Only notification test history was cleared. Actual patient/staff notification records were not removed. |
| /cms/createmenuitem | /Cms/CreateMenuItem | superadmin, admin | SAVE CmsMenuItem [CmsMenuItem 13 added]; SAVE CmsMenuItem [CmsMenuItem 12 added] | Menu item added. |
| /cms/createnotice | /Cms/CreateNotice | superadmin, admin | – | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/createpage | /Cms/CreatePage | superadmin, admin | – | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/deletemenuitem | /Cms/Menu | superadmin, admin | SAVE CmsMenuItem [CmsMenuItem 12 deleted]; SAVE CmsMenuItem [CmsMenuItem 4 deleted] | Menu item deleted. |
| /cms/deletenotice | /Cms/Notices | superadmin, admin | SAVE CmsNotice [CmsNotice 3 deleted]; SAVE CmsNotice [CmsNotice 4 deleted] | Notice deleted. |
| /cms/deletepage | /Cms | admin | SAVE CmsMenuItem [CmsMenuItem 7 deleted, CmsMenuItem 10 deleted, CmsMenuItem 11 deleted, CmsPage 3 deleted] | Page deleted. \| Published pages with Show in Menu enabled are automatically shown in the public main-site navigation. |
| /cms/notificationsettings | /Cms/NotificationSettings | superadmin, admin | SAVE Setting [Setting 169 modified, Setting 170 modified, Setting 49 modified, Setting 171 modified, Setting 172 modified, Setting 50 modified, Setting 51 modified, Setting 5] | Notification settings saved. |
| /cms/sendtestemail | /Cms/NotificationSettings | superadmin, admin | SAVE NotificationDeliveryLog [NotificationDeliveryLog 8 added, Setting 212 added, Setting 213 added, Setting 214 added, Setting 215 added]; SAVE NotificationDeliveryLog [NotificationDeliveryLog 6 added, Setting 204 added, Setting 205 added, Setting 206 added, Setting 207 added] | Test email request submitted. Check inbox and SMTP logs/provider status. |
| /cms/sendtestsms | /Cms/NotificationSettings | superadmin, admin | SAVE NotificationDeliveryLog [NotificationDeliveryLog 7 added, Setting 208 added, Setting 209 added, Setting 210 added, Setting 211 added]; SAVE NotificationDeliveryLog [NotificationDeliveryLog 5 added, Setting 200 added, Setting 201 added, Setting 202 added, Setting 203 added] | Test SMS request submitted. Check logs/provider dashboard for delivery status. |
| /decisionsupport/addrule | /DecisionSupport/Rules | superadmin, admin, doctor | CREATE ClinicalRule | Rule saved as a draft. Test it below. It takes effect after another doctor has approved it. |
| /decisionsupport/rejectrule | /DecisionSupport/Rule/8 | doctor | REJECT ClinicalRule | Version rejected. |
| /decisionsupport/switchrule | /DecisionSupport/Rule/5 | superadmin, admin, doctor | SWITCH_OFF ClinicalRule | Rule switched off. |
| /decisionsupport/testrule | /DecisionSupport/Rule/5 | superadmin, admin, doctor | TEST ClinicalRule | Test failed: the rule did not answer as expected. Correct the rule or the scenario. |
| /discharge/edit | /Discharge/Edit/65 | superadmin, admin, doctor, nurse | UPDATE DischargeSummary | Draft saved. |
| /discharge/patient | /Discharge/Patient?admissionId=182 | superadmin, admin, doctor, nurse | DISCHARGE IPDAdmission | The patient has been discharged. Discharge report DS-2026-000067 is saved as a draft – complete it when the details are final. |
| /discharge/reopen | /Discharge/Details/65 | admin | REOPEN DischargeSummary | The report is a draft again and can be corrected. |
| /emergency/proposescale | /Emergency/Categories | superadmin, admin, doctor | – | Every level needs a name of its own. \| The triage scale has not been approved by a doctor of this hospital. Names and target times are start |
| /emergency/register | /Emergency/Register | superadmin, admin, doctor, nurse, receptionist | – | Choose the patient. Register a new patient first when the person has no record. |
| /equipment/create | /Equipment/Create | superadmin, admin | – | Cannot be in the future. \| Cannot be in the future. |
| /equipment/edit | /Equipment/Edit/2 | superadmin, admin | UPDATE Equipment | Equipment updated. |
| /equipment/logservice | /Equipment/Details/2 | superadmin, admin | SERVICE Equipment | Preventive maintenance recorded. Status: In service. |
| /equipment/reportfault | /Equipment/Details/2 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | FAULT Equipment | Fault reported. EQ-26002 is marked out of service until it is repaired. |
| /frontoffice/addcomplaint | /FrontOffice/Complaints | superadmin, admin, receptionist | SAVE ComplaintRecord [ComplaintRecord 32 added]; SAVE ComplaintRecord [ComplaintRecord 31 added]; SAVE ComplaintRecord [ComplaintRecord 33 added] | Complaint added. |
| /frontoffice/adddispatchreceive | /FrontOffice/DispatchReceive | superadmin, admin, receptionist | SAVE DispatchReceiveRecord [DispatchReceiveRecord 40 added]; SAVE DispatchReceiveRecord [DispatchReceiveRecord 39 added]; SAVE DispatchReceiveRecord [DispatchReceiveRecord 41 added] | Record added. |
| /frontoffice/addvisitor | /FrontOffice/Visitors | superadmin, admin, receptionist | CREATE VisitorLog | Visitor log added. |
| /frontoffice/checkoutvisitor | /FrontOffice/Visitors | superadmin, admin, receptionist | SAVE VisitorLog [VisitorLog 102 modified]; SAVE VisitorLog [VisitorLog 101 modified]; SAVE VisitorLog [VisitorLog 103 modified] | Visitor checked out. |
| /frontoffice/updatecomplaintstatus | /FrontOffice/Complaints | superadmin, admin, receptionist | SAVE ComplaintRecord [ComplaintRecord 32 modified]; SAVE ComplaintRecord [ComplaintRecord 31 modified]; SAVE ComplaintRecord [ComplaintRecord 33 modified] | Complaint status updated. |
| /hospital/access | /Hospital/Access/1 | superadmin, admin | – | No changes to save. \| Staff with no hospital assigned work in the default hospital (this one). SuperAdmins can always switch to every hospit |
| /hospital/create | /Hospital/Create | superadmin, admin | – | Another hospital already uses this code. |
| /hospital/edit | /Hospital/Edit/1 | superadmin, admin | UPDATE Hospital | Hospital "Main Hospital" updated. \| You are working in All hospitals. Use the hospital selector in the top bar to switch. Staff with no hosp |
| /infectioncontrol/report | /InfectionControl | doctor, nurse | CREATE InfectionCase | Infection reported. |
| /infectioncontrol/update | /InfectionControl | nurse | UPDATE InfectionCase | Case updated. |
| /integrations/addfhirclient | /Integrations/Fhir | superadmin, admin | – | Choose at least one kind of data. \| Other programs can read data in the FHIR R4 format at http://localhost:5615/fhir. They can never change |
| /integrations/savemobile | /Integrations/Mobile | superadmin, admin | UPDATE MobileApp | The mobile app is switched off. Signed-in devices get no more data. \| Patients see their appointments, released results, prescriptions and b |
| /integrations/savepacs | /Integrations/Pacs | superadmin, admin | – | The viewer address must be a web address that contains {StudyUid}. |
| /integrations/savesignon | /Integrations/SignOn | superadmin | – | "Synthetic roleMap" is not a line like "group = role". Possible roles: Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, R |
| /integrations/savetelemedicine | /Integrations/Telemedicine | superadmin, admin | – | The STUN server must look like stun:turn.example:3478. |
| /integrations/testpacs | /Integrations/Pacs | superadmin, admin | – | No PACS is connected. Ask an administrator to connect it. |
| /integrations/testsignon | /Integrations/SignOn | superadmin | – | The identity provider did not answer as expected. Check the address, and that this server can reach it. \| Staff sign in with the account of |
| /internalaudit/addfinding | /InternalAudit/Details/1 | superadmin | CREATE AuditFinding | Non-conformity recorded – raise a corrective action for it. |
| /internalaudit/complete | /InternalAudit/Details/1 | superadmin | COMPLETE InternalAudit | Audit IA-2026-001 completed. Open non-conformities stay tracked through their actions. \| Completed 25-Dec-2026: Synthetic summary |
| /internalaudit/create | /InternalAudit/Create | superadmin, admin | CREATE InternalAudit | Audit IA-2026-004 planned. |
| /internalaudit/start | /InternalAudit/Details/2 | admin | START InternalAudit | Audit started – record the findings below. |
| /inventory/addtransaction | /Inventory/AddTransaction?itemId=110 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | SAVE InventoryTransaction [InventoryTransaction 241 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 238 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 242 added, InventoryItem 110 modified]; SAVE InventoryTransaction [InventoryTransaction 243 added, InventoryItem 110 modified] | Transaction recorded. |
| /inventory/consume | /Inventory/Consume | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | – | Choose an item. |
| /inventory/create | /Inventory/Create | superadmin, admin | CREATE InventoryItem | Item added to inventory. \| 0.04 \| 15.00 |
| /inventory/edit | /Inventory/Edit/110 | superadmin, admin | SAVE InventoryItem [InventoryItem 110 modified] | Item updated. \| 0.04 \| 15.00 |
| /ipd/create | /IPD/Create | superadmin, admin, doctor, nurse | CREATE IPDAdmission | IPD admission created successfully. |
| /ipd/edit | /IPD/Edit/182 | superadmin, admin, doctor | UPDATE IPDAdmission; VIEW IPD/Details | IPD admission updated successfully. |
| /lab/collectsample | /Lab/Samples | superadmin, admin, doctor, lab, pathologist | COLLECT LabResult | Sample L2612250007 collected. |
| /lab/createtest | /Lab/CreateTest | superadmin, admin, doctor, lab, pathologist | Create LabTest | Lab test 'Synthetic TestName' created successfully! |
| /lab/deleteresult | /Lab/Results | superadmin, admin, doctor, lab, pathologist | Delete LabResult | Lab result deleted successfully! |
| /lab/deletetest | /Lab | superadmin, admin, doctor, lab, pathologist | – | Error deleting lab test: This entry is used by other records, so it cannot be deleted. Make it inactive instead. |
| /lab/editresult | /Lab/EditResult/136 | lab | Update LabResult; VIEW Lab/ResultDetails | Lab result updated successfully! |
| /lab/edittest | /Lab/EditTest/1 | superadmin, admin, doctor, lab, pathologist | Update LabTest | Lab test 'Complete Blood Count' updated successfully! |
| /lab/ordertest | /Lab/OrderTest | superadmin, admin, doctor, lab, pathologist | Create LabResult | Lab test ordered successfully! Order #: Synthetic OrderNumber |
| /lab/receivesample | /Lab/Samples?tab=receive | superadmin, admin, doctor, pathologist | RECEIVE LabResult | Sample L2612250006 received in the lab. |
| /labdevices/linktest | /LabDevices/Device/1 | superadmin, admin | LINK LabDevice | The code was linked. |
| /labdevices/save | /LabDevices | superadmin, admin | CREATE LabDevice | The analyser was saved. |
| /labdevices/unlinktest | /LabDevices/Device/1 | superadmin, admin | UNLINK LabDevice | The link was removed. |
| /labdevices/upload | /LabDevices | superadmin, admin | – | Choose a file of the analyser. |
| /labquality/addrun | /LabQuality | superadmin, admin, lab, pathologist | CREATE LabQcRun | Control run saved: in control. |
| /labquality/import | /LabQuality | superadmin, admin, lab, pathologist | – | Choose the analyser's CSV file. |
| /languages/approve | /Languages/Words/es | doctor | – | Confirm that you read the language well and have checked every word. |
| /languages/save | /Languages | superadmin, admin, doctor | Languages Setting | The languages were saved. \| The translations were made by a computer and have not been checked by a translator. Let somebody who speaks the |
| /leave/createrequest | /Leave/CreateRequest | superadmin, admin, doctor, nurse | CREATE LeaveRequest | Leave request submitted successfully. |
| /leave/createtype | /Leave/Types | superadmin, admin | SAVE LeaveType [LeaveType 18 added]; SAVE LeaveType [LeaveType 17 added] | Leave type created successfully. |
| /leave/updatestatus | /Leave | superadmin, admin | – | Invalid leave request status. |
| /liveconsultation/schedule | /LiveConsultation/Schedule | superadmin, admin, doctor, nurse, receptionist | CREATE LiveConsultation | The video consultation was planned. The patient sees it in the portal. |
| /liveconsultation/updatestatus | /LiveConsultation/Details/28 | superadmin, receptionist | STATUS LiveConsultation | The status was saved. |
| /medicinereference/import | /MedicineReference | superadmin, admin, pharmacist | – | Choose a file. \| MedyxHMS brings no medicine data. The hospital imports an edition it has a licence for. The edition is used for alerts only |
| /medicinereference/link | /MedicineReference/Links | pharmacist | – | No reference in use contains the code Synthetic code (Synthetic codeSystem). |
| /messaging/broadcast | /Messaging/Broadcast | superadmin, admin | SAVE InternalMessage [InternalMessage 10 added]; SAVE InternalMessage [InternalMessage 8 added] | Broadcast sent to all staff. |
| /messaging/compose | /Messaging/Compose | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | SAVE InternalMessage [InternalMessage 9 added]; SAVE InternalMessage [InternalMessage 7 added]; SAVE InternalMessage [InternalMessage 11 added]; SAVE InternalMessage [InternalMessage 12 added] | Message sent. |
| /messaging/delete | /Messaging | superadmin, admin, doctor | SAVE InternalMessage [InternalMessage 8 modified]; SAVE InternalMessage [InternalMessage 5 modified]; SAVE InternalMessage [InternalMessage 10 modified] | Message deleted. |
| /nationaldata/doctor | /NationalData | superadmin, admin | – | This is not a valid HPI-I. It has 16 digits, starts with 800361 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/hospital | /NationalData | superadmin, admin | – | This is not a valid HPI-O. It has 16 digits, starts with 800362 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/patient | /NationalData/Patient/121 | admin, receptionist | – | This is not a valid IHI. It has 16 digits, starts with 800360 and ends with a check digit. \| This is not a valid Medicare number. Enter the |
| /notifications/delete | /Notifications | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | – | Notification deleted. |
| /notifications/markallread | /Notifications | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | – | All notifications marked as read. |
| /nursing/addfluid | /Nursing/Patient/1 | doctor, nurse | CREATE FluidRecord; VIEW Nursing/Patient | Fluid record saved. \| Strike out |
| /nursing/addhandover | /Nursing/Patient/1 | doctor, nurse | CREATE ShiftHandover; VIEW Nursing/Patient | Handover written. The nurse taking over must accept it. \| Strike out |
| /nursing/addplan | /Nursing/Patient/1 | doctor, nurse | CREATE NursingCarePlan; VIEW Nursing/Patient | Care plan added. \| Strike out |
| /nursing/addtask | /Nursing/Patient/1 | doctor, nurse | CREATE CareTask; VIEW Nursing/Patient | Task added. |
| /nursing/assign | /Nursing | superadmin, admin, nurse | ASSIGN_NURSE IPDAdmission | Nurse assigned. |
| /opd/create | /OPD/Create | superadmin, admin, doctor | SAVE OPDVisit [OPDVisit 248 added, MedicalRecord 245 added]; SAVE OPDVisit [OPDVisit 247 added, MedicalRecord 243 added]; SAVE OPDVisit [OPDVisit 249 added, MedicalRecord 246 added] | OPD visit created successfully. |
| /opd/delete | /OPD | superadmin, admin, doctor | DELETE OPDVisit | OPD visit deleted successfully. |
| /opd/edit | /OPD/Edit/105 | admin | SAVE VisitNoteHistory [VisitNoteHistory 1 added, OPDVisit 105 modified, MedicalRecord 86 modified] | OPD visit updated successfully. |
| /operationtheatre/addblock | /OperationTheatre/TheatreDetails/1 | superadmin, admin | BLOCK OperationTheatre | OT-1 blocked 25-Dec 21:00–25-Dec 23:00. \| Remove |
| /operationtheatre/create | /OperationTheatre/Create | superadmin, admin, doctor, nurse | CREATE OTSchedule | OT booked: OT-1 on 26-Dec-2026 08:00; billing entry generated. |
| /operationtheatre/edit | /OperationTheatre/Edit/72 | superadmin, doctor, nurse | RESCHEDULE OTSchedule | Booking updated: OT-1 on 26-Dec-2026 08:00. |
| /operationtheatre/removeblock | /OperationTheatre/TheatreDetails/1 | superadmin | UNBLOCK OperationTheatre | Block removed. |
| /operationtheatre/theatrecreate | /OperationTheatre/TheatreCreate | superadmin, admin | – | Another theatre of this hospital already uses this code. |
| /operationtheatre/theatreedit | /OperationTheatre/TheatreEdit/1 | superadmin, admin | UPDATE OperationTheatre | Theatre OT-1 updated. \| Remove |
| /operationtheatre/toggletheatre | /OperationTheatre/TheatreDetails/1 | superadmin, admin | – | OT-1 has 1 upcoming or running booking(s) – reschedule or cancel them before deactivating the theatre. \| Remove |
| /operationtheatre/updatestatus | /OperationTheatre | superadmin, admin, doctor, nurse | STATUS OTSchedule | OT booking set to completed. |
| /orders/create | /Orders/Create | doctor, nurse | CREATE ClinicalOrder | Order ORD-261225-00013 was placed. |
| /patient/create | /Patient/Create | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | Create Patient | Patient Synthetic FirstName Synthetic LastName has been created successfully with ID: PTN2026000009 |
| /patient/delete | /Patient/Delete/122 | superadmin | Delete Patient | Patient Synthetic FirstName Synthetic LastName has been deleted successfully. |
| /patient/edit | /Patient/Edit/122 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | Update Patient | Patient Synthetic FirstName Synthetic LastName has been updated successfully. |
| /patient/insurancecreate | /Patient/InsuranceCreate?patientId=121 | admin, receptionist | SAVE PatientInsurance [PatientInsurance 6 added]; SAVE PatientInsurance [PatientInsurance 7 added] | Insurance details added. |
| /patient/insurancedelete | /Patient/InsuranceList?patientId=121 | superadmin | SAVE PatientInsurance [PatientInsurance 6 deleted] | Insurance record deleted. \| No insurance records on file. |
| /patientportal/appointments/book | /PatientPortal/Appointments/Book | patient | APPOINTMENT_BOOKED Appointment | Appointment booked successfully! |
| /patientportal/appointments/cancel | /PatientPortal/Appointments/Details?id=252 | patient | APPOINTMENT_CANCELLED Appointment | Appointment cancelled successfully! |
| /patientportal/dashboard/updateprofile | /PatientPortal/Dashboard/Profile | patient | PROFILE_UPDATE Patient | Profile updated successfully! |
| /patientportal/dashboard/uploadphoto | /PatientPortal/Dashboard/Profile | patient | – | Choose a JPG or PNG picture first. |
| /patientportal/documents/upload | /PatientPortal/Documents/Index | patient | – | The document date cannot be in the future. |
| /patientportal/settings/askprivacy | /PatientPortal/Settings/Privacy | patient | PRIVACY_REQUEST_CREATED PrivacyRequest | Your request was sent. You will have an answer by 24 Jan 2027. |
| /patientportal/settings/downloadmyinformation | /PatientPortal/Settings/Privacy | patient | PATIENT_DATA_EXPORTED Patient |  |
| /patientportal/settings/enabletwofactor | /PatientPortal/Settings/Security | patient | MFA_SETUP_BEGIN User | Scan this QR code with Google Authenticator, Microsoft Authenticator, or Authy. |
| /patientportal/settings/signouteverywhere | /PatientPortal/Settings/Security | patient | SIGNED_OUT_EVERYWHERE User | All other devices are signed out within one minute. |
| /patientportal/settings/update | /PatientPortal/Settings | patient | SAVE PatientPreference [PatientPreference 1 modified] | Settings updated successfully! |
| /patientrecords/upload | /PatientRecords/Index/101 | superadmin, admin, doctor, nurse, receptionist, lab, pathologist, radiologist | VIEW PatientRecords | The document date cannot be in the future. |
| /payroll/generate | /Payroll/Generate | superadmin, admin | – | Payroll already exists for this staff and month. |
| /payroll/markpaid | /Payroll | superadmin, admin | UPDATE PayrollRecord | Payroll marked as paid. |
| /prescription/create | /Prescription/Create | superadmin, admin, doctor | CREATE Prescription | Prescription added to pharmacy bill RXBILL-2026-0091. |
| /prescription/createmedicine | /Prescription/CreateMedicine | superadmin, admin, pharmacist | CREATE Medicine | Medicine created successfully. |
| /prescription/delete | /Prescription | superadmin, admin | DELETE Prescription | Prescription deleted successfully. |
| /prescription/editmedicine | /Prescription/EditMedicine/3 | superadmin, admin, pharmacist | UPDATE Medicine | Medicine updated successfully. |
| /prescription/paybill | /Prescription/Details/262 | pharmacist | PAYMENT PharmacyBill; VIEW Prescription/Details | Payment recorded on pharmacy bill RXBILL-2026-0098. |
| /printsettings | /PrintSettings | superadmin, admin | UPDATE PrinterSettings | Printer settings saved. \| The paper width (80 mm or 58 mm) is chosen on the receipt itself when you print; the last choice is remembered on |
| /privacy/breach | /Privacy/Breach | superadmin, admin | DATA_BREACH_RECORDED DataBreach | Saved. |
| /privacy/contact | /Privacy | superadmin, admin | PRIVACY_POLICY_UPDATED Setting | Saved. |
| /procurement/bill | /Procurement/OrderDetails/4 | superadmin, admin | BILL PurchaseOrder | A draft purchase bill was created. Check it, then submit it for approval. \| Remove \| Remove |
| /procurement/cancelorder | /Procurement/OrderDetails/5 | superadmin | CANCEL PurchaseOrder | Purchase order cancelled. |
| /procurement/decide | /Procurement | superadmin, admin | – | Somebody else must decide about your own request. |
| /procurement/order | /Procurement/Order | superadmin, admin, accountant | CREATE PurchaseOrder | Purchase order created. |
| /procurement/requestitems | /Procurement | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE PurchaseRequest | Purchase request sent for approval. |
| /procurement/transfer | /Procurement/Transfers | superadmin, admin, accountant | TRANSFER InventoryItem | Stock transferred. |
| /publicsiteadmin/settings | /PublicSiteAdmin/Settings | superadmin, admin | SAVE Setting [Setting 24 modified, Setting 25 modified, Setting 26 modified] |  |
| /purchasebills/addline | /PurchaseBills/Details/108 | superadmin | SAVE PurchaseBillItem [PurchaseBillItem 127 added, PurchaseBill 108 modified] | Item added. \| Remove \| Remove |
| /purchasebills/addpayment | /PurchaseBills/Details/102 | admin | PAYMENT PurchaseBill | Payment of 0.01 recorded – partially paid. \| Approved by admin.main on 23-Dec-2026 00:00: Approved |
| /purchasebills/cancel | /PurchaseBills/Details/108 | superadmin | CANCEL PurchaseBill | PB-261225-00108 cancelled. \| Cancelled: Synthetic reason |
| /purchasebills/create | /PurchaseBills/Create | superadmin, admin, accountant, pharmacist | – | Choose an active vendor. |
| /purchasebills/removeline | /PurchaseBills/Details/108 | superadmin | SAVE PurchaseBill [PurchaseBill 108 modified, PurchaseBillItem 122 deleted] | Item removed. \| Remove \| Remove |
| /purchasebills/submit | /PurchaseBills/Details/108 | superadmin | – | The vendor is inactive. \| Remove \| Remove |
| /quality/addcapa | /Quality/Incident/13 | superadmin, admin | CREATE CapaAction | Corrective action assigned to Arif Shaikh. |
| /quality/closeincident | /Quality/Incident/13 | superadmin, admin | – | 1 action(s) are not verified yet. Verify all corrective/preventive actions before closing. |
| /quality/reportincident | /Quality/ReportIncident | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | CREATE QualityIncident | Incident INC-2026-0014 reported. Thank you – the quality team will review it. |
| /quality/updatecapa | /Quality/Capa | superadmin, admin | UPDATE CapaAction | Action updated. \| Overdue \| Overdue |
| /quality/updateinvestigation | /Quality/Incident/13 | superadmin, admin | UPDATE QualityIncident | Investigation updated. |
| /qualitydocuments/create | /QualityDocuments/Create | superadmin, admin | – | Please choose the document file. |
| /radiology/createtest | /Radiology/CreateTest | superadmin, admin, doctor, radiologist | Create RadiologyTest | Radiology test 'Synthetic TestName' created successfully! |
| /radiology/deleteresult | /Radiology/Results | superadmin, admin, doctor, radiologist | Delete RadiologyResult | Radiology result deleted successfully! |
| /radiology/deletetest | /Radiology | superadmin, admin, doctor, radiologist | Delete RadiologyTest | Radiology test 'Echocardiogram' deleted successfully! |
| /radiology/edittest | /Radiology/EditTest/1 | radiologist | Update RadiologyTest | Radiology test 'Chest X-Ray PA' updated successfully! |
| /radiology/ordertest | /Radiology/OrderTest | superadmin, admin, doctor, radiologist | Create RadiologyResult | Radiology test ordered successfully! Order #: Synthetic OrderNumber |
| /referral/create | /Referral/Create | superadmin, admin, doctor | CREATE Referral | Referral saved successfully. |
| /referral/updatestatus | /Referral | superadmin, admin, doctor | SAVE Referral [Referral 36 modified] | Referral status updated. |
| /report/clonetemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 18 added, ReportDesign 18 added, ReportField 15 added, ReportField 16 added]; SAVE ReportTemplate [ReportTemplate 15 added, ReportDesign 15 added] | Template cloned successfully. |
| /report/createtemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 17 added, ReportDesign 17 added]; SAVE ReportTemplate [ReportTemplate 14 added, ReportDesign 14 added] | Template created successfully. |
| /report/deletetemplate | /Report/Builder | superadmin, admin | SAVE ReportTemplate [ReportTemplate 8 deleted]; SAVE ReportTemplate [ReportTemplate 12 deleted] | Template deleted successfully. |
| /report/removefield | /Report/Design/8 | admin | SAVE ReportField [ReportField 12 deleted] | Field removed. |
| /roster/plan | /Roster | superadmin, admin | PLAN Roster | 1 shift(s) planned. \| Not planned – 22 Dec: already on the Morning shift of 22 Dec; 23 Dec: already on the Morning shift of 23 Dec; 24 Dec: |
| /roster/remove | /Roster | superadmin, admin | REMOVE Roster | Shift removed. |
| /roster/saveshift | /Roster | superadmin, admin | UPDATE RosterShift | Shift saved. |
| /site/bookappointment | /Site/BookAppointment | superadmin, admin, patient | – | The Preferred Time field is required. |
| /specialty/open | /Specialty?service=oncology | doctor, nurse | – | The patient was not found. \| The forms record what the team found and did. They contain no scoring, dosing or treatment advice. The service' |
| /staff/bulk | /Staff/Bulk | superadmin, admin | – | Select at least one person and what should change. |
| /staff/create | /Staff/Create | superadmin, admin | – | User name can contain letters, numbers, dot, underscore, and hyphen only Password must contain at least one uppercase letter, one lowercase |
| /staff/edit | /Staff/Edit/7BFEB52E-3FEF-4E31-9218-446CDFD56CDD | superadmin, admin | STAFF_UPDATED Staff | Staff member updated successfully |
| /systemmanagement/createreport | /SystemManagement/CreateReport | superadmin, admin | – | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/editreport | /SystemManagement/EditReport | superadmin, admin | UPDATE ReportTemplate | Report "Birth Certificate" updated successfully. |
| /systemmanagement/selecttheme | /SystemManagement/ThemeManagement | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | THEME_UPDATE UserThemePreference | Theme updated successfully. |
| /systemmanagement/setreportactive | /SystemManagement/ReportManagement | superadmin | SAVE Setting [Setting 199 modified] | Report R1 marked Active. |
| /systemmanagement/setreportroles | /SystemManagement/ReportManagement | superadmin | SAVE Setting [Setting 198 modified] | Report R1 roles updated. |
| /theatrerecords/addmember | /TheatreRecords/Operation/71 | superadmin, doctor, nurse | – | The operation is closed. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /theatrerecords/removemember | /TheatreRecords/Operation/71 | superadmin, doctor, nurse | – | The operation is closed. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /tpa/create | /Tpa/Create | superadmin, admin | CREATE TpaProvider | TPA provider added. |
| /tpa/createclaim | /Tpa/CreateClaim | superadmin, admin, doctor, receptionist | CREATE TpaClaim | TPA claim created. |
| /tpa/edit | /Tpa/Edit/6 | superadmin, admin | SAVE TpaProvider [TpaProvider 6 modified]; SAVE TpaProvider [TpaProvider 10 modified] | TPA provider updated. |
| /training/create | /Training/Create | superadmin, admin | CREATE TrainingRecord | Training record added for Arif Shaikh. |
| /training/delete | /Training | superadmin, admin | DELETE TrainingRecord | Training record deleted. |
| /vendors/create | /Vendors/Create | superadmin, admin, accountant | – | Enter a valid e-mail address. |
| /vendors/edit | /Vendors/Edit/102 | superadmin, admin, accountant | UPDATE Vendor | Vendor updated. |
| /vendors/toggleactive | /Vendors/Details/102 | superadmin, admin, accountant | DEACTIVATE Vendor | Medi-Surge Supplies deactivated – it can no longer be chosen for new items or purchases. |

## Buttons that were switched off for a reason

| Page | Button |
|---|---|
| /appointment/calendar? | today |
| /claims/exchange?providerId | Make the file |
| /patient/delete/#? | Delete Patient |
| /staff/bulk? | Change 0 selected |
| /staff/changepassword/#? | Change Password |
| /systemmanagement/thememanagement? | Currently Applied |
