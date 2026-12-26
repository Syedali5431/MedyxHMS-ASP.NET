# Page load test

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

The times are measured in the browser on the computer that also ran the database, the program and the tests. They show pages that stand out, not the speed in a hospital. The load test with 100 users is in [SECURITY_RELIABILITY_REPORT.md](SECURITY_RELIABILITY_REPORT.md).

| Role | Pages opened | Different addresses | Answers other than 200 | Errors in the browser or on the server |
|---|---|---|---|---|
| superadmin | 500 | 230 | 0 | none |
| admin | 500 | 231 | 0 | none |
| doctor | 379 | 146 | 0 | none |
| nurse | 289 | 111 | 0 | none |
| receptionist | 193 | 81 | 0 | none |
| accountant | 171 | 71 | 0 | none |
| pharmacist | 168 | 70 | 0 | none |
| lab | 162 | 66 | 0 | none |
| pathologist | 156 | 62 | 0 | none |
| radiologist | 152 | 62 | 0 | none |
| patient | 97 | 44 | 0 | none |

Time until a page is completely loaded, with other tests running on the same computer: median 214 ms, 95% within 553 ms, slowest 1744 ms.

| Address | Title | Opened by | Status | Median ms | Slowest ms |
|---|---|---|---|---|---|
| / | Patient Dashboard - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 295 | 768 |
| /account/login | Login | superadmin, admin, patient | 200 | 340 | 436 |
| /account/profile | My Profile | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 193 | 445 |
| /account/register | Sign Up | patient | 200 | 1338 | 1338 |
| /accountsapproval | Accounts Approval | superadmin, admin | 200 | 170 | 172 |
| /accountsapproval/passwords | Password Management | superadmin, admin | 200 | 240 | 285 |
| /accountsapproval/resetpassword | Reset User Password | superadmin, admin | 200 | 153 | 187 |
| /ambulance | Ambulance Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 188 | 510 |
| /ambulance/create | Add Ambulance Vehicle | superadmin, admin | 200 | 211 | 211 |
| /ambulance/dispatch | Dispatch Ambulance | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 209 | 499 |
| /ambulance/dispatches | Ambulance Dispatches | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 202 | 384 |
| /ambulance/edit | Edit Vehicle | superadmin, admin | 200 | 217 | 317 |
| /appointment | Appointment Management | superadmin, admin, doctor, nurse, receptionist | 200 | 381 | 653 |
| /appointment/calendar | Appointment Calendar | superadmin, admin, doctor, nurse, receptionist | 200 | 253 | 389 |
| /appointment/create | Schedule Appointment | superadmin, admin, doctor, receptionist | 200 | 226 | 802 |
| /appointment/dashboard | Appointment Dashboard | superadmin, admin, doctor, nurse, receptionist | 200 | 376 | 589 |
| /appointment/details | Appointment Details | superadmin, admin, doctor, nurse, receptionist | 200 | 279 | 709 |
| /appointment/edit | Edit Appointment | superadmin, admin, doctor, receptionist | 200 | 305 | 820 |
| /appointment/thermalslip | Appointment Slip - Main Hospital | doctor, nurse, receptionist | 200 | 272 | 365 |
| /appointment/updatestatus | Update Appointment Status | superadmin, admin, doctor, receptionist | 200 | 224 | 502 |
| /attendance | Staff Attendance | superadmin, admin, doctor, nurse | 200 | 324 | 481 |
| /audit | Audit Logs | superadmin, admin | 200 | 245 | 263 |
| /audit/details | Audit Log Details | superadmin | 200 | 214 | 214 |
| /audit/useractions | User Action Logs | superadmin | 200 | 195 | 195 |
| /bedflow | Bed Reservations and History | superadmin, admin, doctor, nurse, receptionist | 200 | 271 | 503 |
| /bedmanagement | Bed Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 339 | 553 |
| /bedmanagement/create | Add New Bed | superadmin, admin, nurse | 200 | 344 | 459 |
| /bedmanagement/createward | Add Ward | nurse | 200 | 688 | 688 |
| /bedmanagement/editward | Edit Ward | nurse | 200 | 641 | 641 |
| /bedmanagement/wards | Wards | nurse | 200 | 377 | 377 |
| /billing | Billing Overview | superadmin, admin, receptionist, accountant | 200 | 336 | 719 |
| /billing/checkout | Bill Details | receptionist, accountant | 200 | 615 | 754 |
| /billing/create | Create Bill | superadmin, admin, receptionist, accountant | 200 | 227 | 461 |
| /billing/details | Bill Details | superadmin, admin, receptionist, accountant | 200 | 253 | 339 |
| /billing/onlinepayments | Online Payments | superadmin, admin, accountant | 200 | 202 | 541 |
| /billing/pay | Pay Bill | superadmin, admin, receptionist, accountant | 200 | 240 | 273 |
| /billing/thermalpaymentreceipt | Payment Receipt - Main Hospital | receptionist, accountant | 200 | 146 | 206 |
| /billing/thermalreceipt | Bill Receipt - Main Hospital | superadmin, admin, receptionist, accountant | 200 | 94 | 198 |
| /birthdeath | Birth Records | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 289 | 524 |
| /birthdeath/birthdetails | Birth Record — Synthetic BabyName | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 254 | 820 |
| /birthdeath/createbirth | New Birth Record | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 178 | 508 |
| /birthdeath/createdeath | New Death Record | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 187 | 338 |
| /birthdeath/deathdetails | Death Record — Synthetic PatientName | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 209 | 873 |
| /birthdeath/deaths | Death Records | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 196 | 480 |
| /bloodbank | Blood Bank | superadmin, admin, doctor, nurse | 200 | 287 | 671 |
| /bloodbank/issue | Issue Blood | superadmin, admin, doctor, nurse | 200 | 260 | 361 |
| /certificate | Certificates and ID Cards | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 235 | 574 |
| /certificate/birth | Birth Certificate Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 173 | 335 |
| /certificate/death | Death Certificate Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 248 | 456 |
| /certificate/generatecertificate | Generate Certificate | superadmin, admin | 200 | 184 | 199 |
| /certificate/generateidcard | Generate ID Card | superadmin, admin | 200 | 144 | 218 |
| /chatbotadmin/analytics | Chatbot Analytics | superadmin, admin | 200 | 201 | 307 |
| /chatbotadmin/escalations | Chatbot Escalations | superadmin, admin | 200 | 146 | 182 |
| /chatbotadmin/settings | Help Assistant Settings | superadmin, admin | 200 | 439 | 514 |
| /claims | Insurance Claims | superadmin, admin, receptionist, accountant | 200 | 205 | 513 |
| /claims/details | Claim TPA-2026-0009 | superadmin, admin, receptionist, accountant | 200 | 284 | 388 |
| /claims/exchange | Files for Insurers | superadmin, admin, receptionist, accountant | 200 | 430 | 796 |
| /clinicalchart | Patient Charts | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 233 | 328 |
| /clinicalchart/accessreview | Emergency Access Review | superadmin, admin | 200 | 156 | 176 |
| /clinicalchart/chart | Chart – Balram Singh | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 307 | 835 |
| /clinicalchart/form | Nursing admission assessment | doctor, nurse | 200 | 409 | 1251 |
| /clinicalchart/formentry | Nursing admission assessment | doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 304 | 509 |
| /clinicalchart/note | Clinical Note | doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 172 | 428 |
| /cms | CMS Pages | superadmin, admin | 200 | 180 | 201 |
| /cms/appointmentrequests | Public Appointment Requests | superadmin, admin | 200 | 504 | 649 |
| /cms/createmenuitem | Add Menu Item | superadmin, admin | 200 | 459 | 459 |
| /cms/createnotice | Create Notice | superadmin, admin | 200 | 460 | 460 |
| /cms/createpage | Create Page | superadmin, admin | 200 | 306 | 306 |
| /cms/deliverylogs | Notification Delivery Logs | superadmin, admin | 200 | 142 | 146 |
| /cms/editnotice | Edit Notice | superadmin, admin | 200 | 241 | 326 |
| /cms/editpage | Edit Page | superadmin, admin | 200 | 235 | 342 |
| /cms/menu | Public Navigation Menu | superadmin, admin | 200 | 183 | 679 |
| /cms/notices | CMS Notices | superadmin, admin | 200 | 162 | 222 |
| /cms/notificationsettings | Notification Settings | superadmin, admin | 200 | 188 | 225 |
| /connectedapps | Connected Apps | doctor, nurse | 200 | 514 | 772 |
| /dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 279 | 484 |
| /decisionsupport | Clinical Alerts | superadmin, admin, doctor, nurse, pharmacist | 200 | 172 | 480 |
| /decisionsupport/rule | Rule Synthetic Name | admin | 200 | 116 | 116 |
| /decisionsupport/rules | Decision Support Rules | superadmin, admin, doctor, nurse, pharmacist | 200 | 199 | 866 |
| /discharge | Discharge Reports | superadmin, admin, doctor, nurse | 200 | 240 | 596 |
| /discharge/details | Discharge Report DS-2026-000056 | superadmin, admin, doctor, nurse | 200 | 287 | 380 |
| /discharge/edit | Edit Discharge Report | superadmin, admin, doctor, nurse | 200 | 311 | 756 |
| /discharge/foradmission | Discharge Report DS-2026-000056 | superadmin, admin, doctor, nurse | 200 | 448 | 940 |
| /discharge/patient | Discharge Patient | superadmin, admin, doctor, nurse | 200 | 338 | 508 |
| /emar | Medicine Round | superadmin, admin, doctor, nurse, pharmacist | 200 | 198 | 858 |
| /emar/chart | Medication Chart | superadmin, admin, doctor, nurse, pharmacist | 200 | 175 | 750 |
| /emar/labels | Wristband and Dose Labels | doctor, nurse, pharmacist | 200 | 317 | 408 |
| /emergency | Emergency Department | superadmin, admin, doctor, nurse, receptionist | 200 | 275 | 890 |
| /emergency/categories | Triage Scale | superadmin, admin, doctor | 200 | 236 | 293 |
| /emergency/details | Emergency Visit ED-DEMO-006 | superadmin, admin, doctor, nurse, receptionist | 200 | 280 | 743 |
| /emergency/register | Register Emergency Arrival | superadmin, admin, doctor, nurse, receptionist | 200 | 186 | 851 |
| /emergency/report | Emergency Visits Report | superadmin, admin, doctor, nurse | 200 | 225 | 1744 |
| /equipment | Equipment Register | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 214 | 592 |
| /equipment/details | EQ-26003 – Infusion pump | doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 257 | 528 |
| /frontoffice | Front Office | superadmin, admin, receptionist | 200 | 285 | 540 |
| /frontoffice/complaints | Complaints Management | superadmin, admin, receptionist | 200 | 183 | 229 |
| /frontoffice/dispatchreceive | Dispatch and Receive | superadmin, admin, receptionist | 200 | 384 | 471 |
| /frontoffice/visitors | Visitor Tracking | superadmin, admin, receptionist | 200 | 231 | 266 |
| /home/privacy | Privacy policy | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 181 | 1361 |
| /home/terms | Terms of use | patient | 200 | 258 | 258 |
| /hospital | Hospitals / Branches | superadmin, admin | 200 | 235 | 311 |
| /imaging | Imaging Worklist | superadmin, admin, doctor, radiologist | 200 | 172 | 489 |
| /imaging/study | Imaging Examination | superadmin, admin, doctor, radiologist | 200 | 236 | 322 |
| /infectioncontrol | Infection Control | superadmin, admin, doctor, nurse, lab, pathologist | 200 | 201 | 284 |
| /infectioncontrol/indicators | Quality Indicators | superadmin, admin, doctor | 200 | 227 | 383 |
| /integrations | FHIR Access | superadmin, admin | 200 | 238 | 326 |
| /internalaudit | Internal Audits | superadmin, admin | 200 | 200 | 202 |
| /inventory | Inventory | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 300 | 499 |
| /inventory/addtransaction | Add Transaction | admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 237 | 558 |
| /inventory/consume | Record Consumption | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 195 | 381 |
| /inventory/consumption | Consumption Report | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 209 | 457 |
| /inventory/create | Add Inventory Item | superadmin, admin | 200 | 199 | 215 |
| /inventory/edit | Edit Inventory Item | admin | 200 | 115 | 115 |
| /inventory/lowstock | Low Stock Items | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 183 | 477 |
| /inventory/transactions | Inventory Transactions | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 234 | 1191 |
| /ipd | IPD - Inpatient Department | superadmin, admin, doctor, nurse | 200 | 302 | 530 |
| /ipd/create | Create IPD Admission | superadmin, admin, doctor, nurse | 200 | 294 | 610 |
| /ipd/details | IPD Admission Details | superadmin, admin, doctor, nurse | 200 | 384 | 603 |
| /ipd/edit | Edit IPD Admission | superadmin, admin, doctor | 200 | 257 | 331 |
| /lab | Lab Test Catalog | superadmin, admin, doctor, lab, pathologist | 200 | 193 | 277 |
| /lab/createtest | Create Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 198 | 531 |
| /lab/editresult | Edit Lab Result | superadmin, admin, doctor, lab, pathologist | 200 | 229 | 419 |
| /lab/edittest | Edit Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 184 | 245 |
| /lab/ordertest | Order Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 204 | 316 |
| /lab/printlabel | Label L2612270003 | superadmin, admin, doctor, lab, pathologist | 200 | 104 | 245 |
| /lab/resultdetails | Lab Result Details | superadmin, admin, doctor, lab, pathologist | 200 | 198 | 343 |
| /lab/results | Lab Results | superadmin, admin, doctor, lab, pathologist | 200 | 224 | 605 |
| /lab/samples | Specimen Tracking | superadmin, admin, doctor, lab, pathologist | 200 | 222 | 552 |
| /labdevices | Laboratory Analysers | superadmin, admin, lab, pathologist | 200 | 143 | 278 |
| /labdevices/messages | Analyser Messages | superadmin, admin, lab, pathologist | 200 | 195 | 221 |
| /labquality | Laboratory Quality Control | superadmin, admin, lab, pathologist | 200 | 183 | 409 |
| /languages | Languages | superadmin, admin, doctor | 200 | 164 | 204 |
| /languages/words/ar | Clinical Words | superadmin, admin, doctor | 200 | 242 | 259 |
| /languages/words/es | Clinical Words | superadmin, admin, doctor | 200 | 185 | 270 |
| /languages/words/fr | Clinical Words | superadmin, admin, doctor | 200 | 241 | 245 |
| /leave | Leave Management | superadmin, admin, doctor, nurse | 200 | 245 | 336 |
| /leave/balances | Leave Balances | superadmin, admin, doctor, nurse | 200 | 250 | 397 |
| /leave/createrequest | Leave Request | superadmin, admin, doctor, nurse | 200 | 308 | 340 |
| /leave/types | Leave Types | superadmin, admin | 200 | 136 | 197 |
| /license | License Management | superadmin | 200 | 238 | 238 |
| /liveconsultation | Video Consultations | superadmin, admin, doctor, nurse, receptionist | 200 | 295 | 873 |
| /liveconsultation/details | Video Consultation | nurse, receptionist | 200 | 573 | 616 |
| /liveconsultation/schedule | Plan a Video Consultation | superadmin, admin, doctor, nurse, receptionist | 200 | 208 | 297 |
| /medicinereference | Medicine Reference | superadmin, admin, doctor, pharmacist | 200 | 191 | 242 |
| /medicinereference/links | Link Medicines | superadmin, admin, doctor, pharmacist | 200 | 204 | 247 |
| /messaging | Inbox | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 243 | 1017 |
| /messaging/broadcast | Broadcast Message | superadmin, admin | 200 | 153 | 212 |
| /messaging/compose | Compose Message | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 154 | 334 |
| /messaging/sent | Sent Messages | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 163 | 472 |
| /modulemanagement | System Modules | superadmin | 200 | 345 | 345 |
| /modulemanagement/users | Users – Module Access | superadmin | 200 | 328 | 328 |
| /mydevices | My Devices - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 211 | 481 |
| /nationaldata | National Numbers | superadmin, admin | 200 | 244 | 249 |
| /nationaldata/patient | Australian Details | receptionist | 200 | 436 | 436 |
| /notifications | Notifications - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 150 | 336 |
| /nursing | Ward Nursing | superadmin, admin, doctor, nurse | 200 | 351 | 1543 |
| /nursing/patient | Nursing – Balram Singh | superadmin, admin, doctor, nurse | 200 | 243 | 692 |
| /opd | OPD - Outpatient Department | superadmin, admin, doctor | 200 | 306 | 441 |
| /opd/create | Create OPD Visit | superadmin, admin, doctor | 200 | 209 | 294 |
| /opd/details | OPD Visit Details | superadmin, admin, doctor | 200 | 202 | 325 |
| /opd/edit | Edit OPD Visit | superadmin, admin, doctor | 200 | 228 | 294 |
| /opd/thermalslip | OPD Visit Slip - Main Hospital | doctor | 200 | 262 | 271 |
| /operationtheatre | Operation Theatre | superadmin, admin, doctor, nurse | 200 | 374 | 597 |
| /operationtheatre/availability | Theatre Availability | superadmin, admin, doctor, nurse | 200 | 270 | 999 |
| /operationtheatre/create | Book OT | superadmin, admin, doctor, nurse | 200 | 255 | 962 |
| /operationtheatre/details | OT Booking | superadmin, admin, doctor, nurse | 200 | 265 | 668 |
| /operationtheatre/theatrecreate | Add Theatre | superadmin, admin | 200 | 272 | 272 |
| /operationtheatre/theatredetails | Theatre OT-2 | superadmin, admin, doctor, nurse | 200 | 265 | 334 |
| /operationtheatre/theatres | Operation Theatres | superadmin, admin, doctor, nurse | 200 | 212 | 500 |
| /orders | Clinical Orders | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 180 | 620 |
| /orders/create | New Order | doctor, nurse | 200 | 316 | 584 |
| /orders/details | Order DEMO-LAB-DEMO-003 | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 193 | 328 |
| /patient | Patient Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 363 | 989 |
| /patient/create | Add New Patient | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 164 | 557 |
| /patient/delete | Delete Patient | superadmin | 200 | 289 | 289 |
| /patient/details | Patient Details | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 349 | 805 |
| /patient/edit | Edit Patient | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 274 | 512 |
| /patient/insurancecreate | Add Insurance | receptionist | 200 | 699 | 699 |
| /patient/insurancelist | Insurance — Rubina Yousaf | receptionist | 200 | 408 | 408 |
| /patientportal/account/login | Login - Patient Portal \| Medyx HMS | patient | 200 | 1071 | 1071 |
| /patientportal/account/register | Patient Sign Up - Patient Portal \| Medyx HMS | patient | 200 | 752 | 752 |
| /patientportal/appointments | My Appointments - Patient Portal \| Medyx HMS | patient | 200 | 200 | 200 |
| /patientportal/appointments/book | Book Appointment - Patient Portal \| Medyx HMS | patient | 200 | 209 | 209 |
| /patientportal/appointments/details | Appointment Details - Patient Portal \| Medyx HMS | patient | 200 | 342 | 342 |
| /patientportal/bills | Bills & Payments - Patient Portal \| Medyx HMS | patient | 200 | 158 | 158 |
| /patientportal/bills/details | Bill Details - Patient Portal \| Medyx HMS | patient | 200 | 521 | 521 |
| /patientportal/bills/pay | Pay Bill - Patient Portal \| Medyx HMS | patient | 200 | 190 | 190 |
| /patientportal/bills/payments | My Online Payments - Patient Portal \| Medyx HMS | patient | 200 | 173 | 173 |
| /patientportal/dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | patient | 200 | 166 | 166 |
| /patientportal/dashboard/changepassword | Change Password - Patient Portal \| Medyx HMS | patient | 200 | 397 | 397 |
| /patientportal/dashboard/profile | My Profile - Patient Portal \| Medyx HMS | patient | 200 | 147 | 147 |
| /patientportal/dischargereports | Discharge Reports - Patient Portal \| Medyx HMS | patient | 200 | 221 | 221 |
| /patientportal/documents | My Documents - Patient Portal \| Medyx HMS | patient | 200 | 124 | 124 |
| /patientportal/medicalrecords | Medical Records - Patient Portal \| Medyx HMS | patient | 200 | 267 | 267 |
| /patientportal/medicalrecords/details | Medical Record - Patient Portal \| Medyx HMS | patient | 200 | 134 | 134 |
| /patientportal/medicalrecords/labresults | Pathology Results - Patient Portal \| Medyx HMS | patient | 200 | 241 | 241 |
| /patientportal/medicalrecords/prescriptions | Prescriptions - Patient Portal \| Medyx HMS | patient | 200 | 205 | 205 |
| /patientportal/medicalrecords/radiologyresults | Radiology Results - Patient Portal \| Medyx HMS | patient | 200 | 179 | 179 |
| /patientportal/settings | Settings - Patient Portal \| Medyx HMS | patient | 200 | 89 | 189 |
| /patientportal/settings/privacy | Privacy - Patient Portal \| Medyx HMS | patient | 200 | 319 | 319 |
| /patientportal/settings/security | Security Settings - Patient Portal \| Medyx HMS | patient | 200 | 237 | 237 |
| /patientportal/videovisits | Video Visits - Patient Portal \| Medyx HMS | patient | 200 | 269 | 269 |
| /patientrecords | Records – Vikram Patel | doctor, nurse, receptionist, lab, pathologist, radiologist | 200 | 371 | 822 |
| /payroll | Payroll | superadmin, admin, accountant | 200 | 336 | 563 |
| /payroll/generate | Generate Payroll | superadmin, admin | 200 | 215 | 241 |
| /prescription | Prescriptions | superadmin, admin, doctor, nurse, pharmacist | 200 | 326 | 524 |
| /prescription/create | Create Prescription | superadmin, admin, doctor | 200 | 338 | 486 |
| /prescription/createmedicine | Add Medicine | superadmin, admin, pharmacist | 200 | 149 | 292 |
| /prescription/details | Prescription #106 | superadmin, admin, doctor, nurse, pharmacist | 200 | 198 | 347 |
| /prescription/editmedicine | Edit Medicine | superadmin, admin, pharmacist | 200 | 166 | 270 |
| /prescription/medicinedetails | Medicine — Atenolol 50 | superadmin, admin, doctor, nurse, pharmacist | 200 | 179 | 304 |
| /prescription/medicines | Medicines | superadmin, admin, doctor, nurse, pharmacist | 200 | 205 | 453 |
| /prescription/thermalpharmacybill | Pharmacy Bill - Main Hospital | doctor, nurse, pharmacist | 200 | 158 | 287 |
| /printsettings | Printers | superadmin, admin | 200 | 184 | 259 |
| /privacy | Privacy | superadmin, admin | 200 | 176 | 261 |
| /procurement | Purchase Requests | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 217 | 517 |
| /procurement/expiry | Expiry Dates | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 198 | 578 |
| /procurement/order | New Purchase Order | superadmin, admin, accountant | 200 | 298 | 557 |
| /procurement/orderdetails | Purchase Order PO-DEMO-001 | superadmin, admin, accountant | 200 | 288 | 508 |
| /procurement/transfers | Stock Transfers | superadmin, admin, accountant | 200 | 230 | 557 |
| /publicsiteadmin/settings | Public Site Settings | superadmin, admin | 200 | 233 | 249 |
| /purchasebills | Purchase Bills | superadmin, admin, accountant, pharmacist | 200 | 190 | 542 |
| /purchasebills/create | New Purchase Bill | admin, accountant, pharmacist | 200 | 210 | 533 |
| /purchasebills/details | PB-MAIN-0001 | accountant, pharmacist | 200 | 648 | 751 |
| /quality | Quality Dashboard | superadmin, admin | 200 | 245 | 602 |
| /quality/capa | Corrective & Preventive Actions | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 218 | 799 |
| /quality/incidents | Incidents | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 197 | 300 |
| /quality/reportincident | Report Incident | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 181 | 334 |
| /qualitydocuments | Controlled Documents | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 194 | 323 |
| /radiology | Radiology Test Catalog | superadmin, admin, doctor, radiologist | 200 | 224 | 278 |
| /radiology/createtest | Create Radiology Test | superadmin, admin, doctor, radiologist | 200 | 234 | 274 |
| /radiology/editresult | Edit Radiology Result | superadmin, admin, doctor, radiologist | 200 | 232 | 496 |
| /radiology/edittest | Edit Radiology Test | superadmin, admin, doctor, radiologist | 200 | 219 | 353 |
| /radiology/ordertest | Order Radiology Test | superadmin, admin, doctor, radiologist | 200 | 221 | 510 |
| /radiology/resultdetails | Radiology Result Details | superadmin, admin, doctor, radiologist | 200 | 214 | 323 |
| /radiology/results | Radiology Results | superadmin, admin, doctor, radiologist | 200 | 223 | 465 |
| /referral | Referrals & TPA | superadmin, admin, doctor | 200 | 363 | 381 |
| /referral/create | Create Referral | superadmin, admin, doctor | 200 | 173 | 252 |
| /report | Reports Workspace | superadmin, admin, doctor, nurse, accountant | 200 | 269 | 581 |
| /report/alltransactionreport | Reports Workspace | admin, accountant | 200 | 558 | 984 |
| /report/builder | Report Builder | superadmin, admin | 200 | 184 | 195 |
| /report/dailytransactionreport | Reports Workspace | superadmin, admin, accountant | 200 | 509 | 709 |
| /report/design | Design Template | superadmin, admin | 200 | 169 | 228 |
| /report/financialreport | Financial Report | superadmin, admin, accountant | 200 | 304 | 863 |
| /report/preview | Report Preview | superadmin, admin | 200 | 191 | 210 |
| /results | Results to Review | superadmin, admin, doctor, nurse, lab, pathologist, radiologist | 200 | 206 | 864 |
| /roster | Staff Roster | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 234 | 579 |
| /roster/mine | My Shifts | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 198 | 386 |
| /securitysettings | Security & Backups | superadmin | 200 | 411 | 411 |
| /site | Welcome | superadmin, admin, patient | 200 | 289 | 580 |
| /site/bookappointment | Book an Appointment | superadmin, admin, patient | 200 | 206 | 421 |
| /site/careers | Careers | superadmin, admin, patient | 200 | 86 | 121 |
| /site/contactus | Contact Us | superadmin, admin, patient | 200 | 1023 | 1547 |
| /site/doctors | Our Doctors | superadmin, admin, patient | 200 | 236 | 679 |
| /site/location | Location | superadmin, admin, patient | 200 | 683 | 749 |
| /site/notice/new-radiology-suite-operational | New Radiology Suite Now Operational | superadmin, admin, patient | 200 | 149 | 420 |
| /site/notice/opd-registration-hours-updated | Outpatient Registration Hours Updated | superadmin, admin, patient | 200 | 255 | 698 |
| /site/notices | Notices | superadmin, admin, patient | 200 | 105 | 533 |
| /site/page/about-us | About Us | superadmin, admin, patient | 200 | 364 | 1265 |
| /site/page/contact | Contact | superadmin, admin, patient | 200 | 98 | 114 |
| /site/page/services | Services | superadmin, admin, patient | 200 | 141 | 198 |
| /specialty | Specialist Services | superadmin, admin, doctor, nurse | 200 | 192 | 761 |
| /specialty/case | Oncology – SP-DEMO-003 | doctor, nurse | 200 | 687 | 710 |
| /staff | Staff Management | superadmin, admin | 200 | 473 | 611 |
| /staff/changepassword | Change Password | superadmin, admin | 200 | 197 | 321 |
| /staff/create | Add Staff Member | superadmin, admin | 200 | 392 | 392 |
| /staff/dashboard | Staff Dashboard | superadmin, admin | 200 | 712 | 712 |
| /staff/details | Staff Details | superadmin, admin | 200 | 209 | 567 |
| /staff/edit | Edit Staff Member | superadmin, admin | 200 | 262 | 439 |
| /systemmanagement/createreport | Create Report | superadmin, admin | 200 | 253 | 315 |
| /systemmanagement/editreport | Edit Report | superadmin, admin | 200 | 249 | 356 |
| /systemmanagement/reportmanagement | System Management - Report List | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 205 | 421 |
| /systemmanagement/thememanagement | Theme Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 177 | 314 |
| /systemmanagement/usermanagement | User Management | superadmin, admin | 200 | 302 | 326 |
| /theatrerecords | Theatre Records | superadmin, admin, doctor, nurse | 200 | 276 | 310 |
| /theatrerecords/operation | Operation Record | superadmin, admin, doctor, nurse | 200 | 575 | 811 |
| /tpa | TPA Management | superadmin, admin, doctor, receptionist | 200 | 196 | 406 |
| /tpa/claims | TPA Claims | superadmin, admin, doctor, receptionist | 200 | 192 | 400 |
| /tpa/create | Add TPA Provider | superadmin, admin | 200 | 143 | 151 |
| /tpa/createclaim | New TPA Claim | superadmin, admin, doctor, receptionist | 200 | 206 | 299 |
| /tpa/edit | Edit TPA Provider | admin | 200 | 162 | 162 |
| /training | My Training | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 175 | 332 |
| /vendors | Vendors | superadmin, admin, accountant, pharmacist | 200 | 224 | 310 |
| /vendors/create | Add Vendor | admin, accountant | 200 | 390 | 620 |
| /vendors/details | CleanCare Linen & Hygiene | admin, accountant, pharmacist | 200 | 178 | 379 |
| /vendors/edit | Edit Vendor | accountant | 200 | 666 | 666 |
