# Page load test

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-25. Only test copies with invented patients were used.

The times are measured in the browser on the computer that also ran the database, the program and the tests. They show pages that stand out, not the speed in a hospital. The load test with 100 users is in [SECURITY_RELIABILITY_REPORT.md](SECURITY_RELIABILITY_REPORT.md).

| Role | Pages opened | Different addresses | Answers other than 200 | Errors in the browser or on the server |
|---|---|---|---|---|
| superadmin | 701 | 280 | 0 | none |
| admin | 689 | 274 | 0 | none |
| doctor | 384 | 145 | 0 | none |
| nurse | 284 | 109 | 0 | none |
| receptionist | 188 | 79 | 0 | none |
| accountant | 166 | 69 | 0 | none |
| pharmacist | 167 | 70 | 0 | none |
| lab | 161 | 65 | 0 | none |
| pathologist | 153 | 61 | 0 | none |
| radiologist | 149 | 61 | 0 | none |
| patient | 101 | 45 | 0 | none |

Time until a page is completely loaded, with other tests running on the same computer: median 202 ms, 95% within 381 ms, slowest 1414 ms.

| Address | Title | Opened by | Status | Median ms | Slowest ms |
|---|---|---|---|---|---|
| / | Patient Dashboard - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 320 | 581 |
| /account/login | Login | superadmin, admin, patient | 200 | 329 | 421 |
| /account/profile | My Profile | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 198 | 583 |
| /account/register | Sign Up | superadmin, admin, patient | 200 | 274 | 409 |
| /accountsapproval | Accounts Approval | superadmin, admin | 200 | 216 | 289 |
| /accountsapproval/passwords | Password Management | superadmin, admin | 200 | 282 | 308 |
| /accountsapproval/resetpassword | Reset User Password | superadmin, admin | 200 | 159 | 205 |
| /ambulance | Ambulance Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 196 | 338 |
| /ambulance/create | Add Ambulance Vehicle | superadmin, admin | 200 | 171 | 175 |
| /ambulance/dispatch | Dispatch Ambulance | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 214 | 354 |
| /ambulance/dispatches | Ambulance Dispatches | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 235 | 396 |
| /ambulance/edit | Edit Vehicle | superadmin, admin | 200 | 204 | 269 |
| /appointment | Appointment Management | superadmin, admin, doctor, nurse, receptionist | 200 | 337 | 486 |
| /appointment/calendar | Appointment Calendar | superadmin, admin, doctor, nurse, receptionist | 200 | 270 | 694 |
| /appointment/create | Schedule Appointment | superadmin, admin, doctor, receptionist | 200 | 215 | 331 |
| /appointment/dashboard | Appointment Dashboard | superadmin, admin, doctor, nurse, receptionist | 200 | 252 | 539 |
| /appointment/details | Appointment Details | superadmin, admin, doctor, nurse, receptionist | 200 | 286 | 449 |
| /appointment/edit | Edit Appointment | superadmin, admin, doctor, receptionist | 200 | 251 | 376 |
| /appointment/thermalslip | Appointment Slip - Main Hospital | superadmin, admin, doctor, nurse, receptionist | 200 | 64 | 161 |
| /appointment/updatestatus | Update Appointment Status | superadmin, admin, doctor, receptionist | 200 | 232 | 375 |
| /attendance | Staff Attendance | superadmin, admin, doctor, nurse | 200 | 300 | 419 |
| /audit | Audit Logs | superadmin, admin | 200 | 288 | 326 |
| /audit/details | Audit Log Details | superadmin | 200 | 256 | 256 |
| /audit/useractions | User Action Logs | superadmin | 200 | 231 | 231 |
| /bedflow | Bed Reservations and History | superadmin, admin, doctor, nurse, receptionist | 200 | 242 | 800 |
| /bedmanagement | Bed Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 285 | 602 |
| /bedmanagement/create | Add New Bed | superadmin, admin, nurse | 200 | 225 | 474 |
| /bedmanagement/createward | Add Ward | superadmin, admin, nurse | 200 | 117 | 208 |
| /bedmanagement/editward | Edit Ward | superadmin, admin, nurse | 200 | 111 | 231 |
| /bedmanagement/wards | Wards | superadmin, admin, nurse | 200 | 136 | 262 |
| /billing | Billing Overview | superadmin, admin, receptionist, accountant | 200 | 334 | 566 |
| /billing/checkout | Bill Details | superadmin, admin, receptionist, accountant | 200 | 246 | 286 |
| /billing/create | Create Bill | superadmin, admin, receptionist, accountant | 200 | 205 | 315 |
| /billing/details | Bill Details | superadmin, admin, receptionist, accountant | 200 | 188 | 298 |
| /billing/onlinepayments | Online Payments | superadmin, admin, accountant | 200 | 246 | 395 |
| /billing/pay | Pay Bill | superadmin, admin, receptionist, accountant | 200 | 173 | 214 |
| /billing/thermalreceipt | Bill Receipt - Main Hospital | superadmin, admin, receptionist, accountant | 200 | 60 | 143 |
| /birthdeath | Birth Records | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 321 | 544 |
| /birthdeath/birthdetails | Birth Record — Synthetic | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 201 | 257 |
| /birthdeath/createbirth | New Birth Record | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 210 | 326 |
| /birthdeath/createdeath | New Death Record | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 206 | 457 |
| /birthdeath/deathdetails | Death Record — Synthetic | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 178 | 717 |
| /birthdeath/deaths | Death Records | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 219 | 281 |
| /bloodbank | Blood Bank | superadmin, admin, doctor, nurse | 200 | 334 | 510 |
| /bloodbank/issue | Issue Blood | superadmin, admin, doctor, nurse | 200 | 196 | 232 |
| /certificate | Certificates and ID Cards | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 204 | 472 |
| /certificate/birth | Birth Certificate Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 203 | 324 |
| /certificate/death | Death Certificate Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | 208 | 292 |
| /certificate/generatecertificate | Generate Certificate | superadmin, admin | 200 | 214 | 223 |
| /certificate/generateidcard | Generate ID Card | superadmin, admin | 200 | 224 | 246 |
| /chatbotadmin/analytics | Chatbot Analytics | superadmin, admin | 200 | 257 | 269 |
| /chatbotadmin/escalations | Chatbot Escalations | superadmin, admin | 200 | 181 | 191 |
| /chatbotadmin/settings | Help Assistant Settings | superadmin, admin | 200 | 585 | 743 |
| /claims | Insurance Claims | superadmin, admin, receptionist, accountant | 200 | 186 | 282 |
| /claims/details | Claim TPA-2026-0020 | superadmin, admin, receptionist, accountant | 200 | 241 | 371 |
| /claims/exchange | Files for Insurers | superadmin, admin, receptionist, accountant | 200 | 201 | 479 |
| /clinicalchart | Patient Charts | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 205 | 303 |
| /clinicalchart/accessreview | Emergency Access Review | superadmin, admin | 200 | 201 | 214 |
| /clinicalchart/chart | Chart – Synthetic Together0021573c | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 232 | 828 |
| /clinicalchart/form | Daily nursing assessment | doctor, nurse | 200 | 215 | 326 |
| /clinicalchart/formentry | Daily nursing assessment | admin | 200 | 212 | 212 |
| /clinicalchart/note | Clinical Note | admin, pharmacist, lab, pathologist, radiologist | 200 | 183 | 199 |
| /cms | CMS Pages | superadmin, admin | 200 | 296 | 324 |
| /cms/appointmentrequests | Public Appointment Requests | superadmin, admin | 200 | 265 | 598 |
| /cms/createmenuitem | Add Menu Item | superadmin, admin | 200 | 349 | 489 |
| /cms/createnotice | Create Notice | superadmin, admin | 200 | 165 | 480 |
| /cms/createpage | Create Page | superadmin, admin | 200 | 210 | 287 |
| /cms/deliverylogs | Notification Delivery Logs | superadmin, admin | 200 | 197 | 236 |
| /cms/editnotice | Edit Notice | superadmin, admin | 200 | 284 | 440 |
| /cms/editpage | Edit Page | admin | 200 | 294 | 294 |
| /cms/menu | Public Navigation Menu | superadmin, admin | 200 | 169 | 225 |
| /cms/notices | CMS Notices | superadmin, admin | 200 | 210 | 271 |
| /cms/notificationsettings | Notification Settings | superadmin, admin | 200 | 294 | 814 |
| /dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 306 | 553 |
| /decisionsupport | Clinical Alerts | superadmin, admin, doctor, nurse, pharmacist | 200 | 155 | 288 |
| /decisionsupport/rule | Rule Lab limit 903216 | superadmin, admin, doctor, nurse, pharmacist | 200 | 163 | 326 |
| /decisionsupport/rules | Decision Support Rules | superadmin, admin, doctor, nurse, pharmacist | 200 | 199 | 339 |
| /discharge | Discharge Reports | superadmin, admin, doctor, nurse | 200 | 300 | 505 |
| /discharge/details | Confidential Chart | superadmin, admin, doctor, nurse | 200 | 213 | 357 |
| /discharge/edit | Edit Discharge Report | superadmin, admin, doctor, nurse | 200 | 229 | 473 |
| /discharge/foradmission | Discharge Report DS-2026-000065 | superadmin, admin, doctor, nurse | 200 | 289 | 722 |
| /discharge/patient | Discharge Patient | superadmin, admin, doctor, nurse | 200 | 217 | 405 |
| /emar | Medicine Round | superadmin, admin, doctor, nurse, pharmacist | 200 | 198 | 305 |
| /emar/chart | Medication Chart | superadmin, admin, doctor, nurse, pharmacist | 200 | 188 | 751 |
| /emar/labels | Wristband and Dose Labels | superadmin, admin, doctor, nurse, pharmacist | 200 | 146 | 248 |
| /emergency | Emergency Department | superadmin, admin, doctor, nurse, receptionist | 200 | 249 | 389 |
| /emergency/categories | Triage Scale | superadmin, admin, doctor | 200 | 218 | 275 |
| /emergency/details | Confidential Chart | superadmin, admin, doctor, nurse | 200 | 253 | 375 |
| /emergency/register | Register Emergency Arrival | superadmin, admin, doctor, nurse, receptionist | 200 | 155 | 228 |
| /emergency/report | Emergency Visits Report | superadmin, admin, doctor, nurse | 200 | 141 | 273 |
| /equipment | Equipment Register | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 206 | 347 |
| /equipment/create | Add Equipment | superadmin, admin | 200 | 173 | 236 |
| /equipment/details | EQ-26003 – Infusion pump | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 171 | 309 |
| /equipment/edit | Edit Equipment | superadmin, admin | 200 | 264 | 305 |
| /frontoffice | Front Office | superadmin, admin, receptionist | 200 | 249 | 410 |
| /frontoffice/complaints | Complaints Management | superadmin, admin, receptionist | 200 | 231 | 255 |
| /frontoffice/dispatchreceive | Dispatch and Receive | superadmin, admin, receptionist | 200 | 224 | 336 |
| /frontoffice/visitors | Visitor Tracking | superadmin, admin, receptionist | 200 | 194 | 243 |
| /home/privacy | Privacy policy | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 180 | 371 |
| /home/terms | Terms of use | superadmin, admin, patient | 200 | 166 | 429 |
| /hospital | Hospitals / Branches | superadmin, admin | 200 | 209 | 283 |
| /hospital/access | Staff Access - Main Hospital | superadmin, admin | 200 | 232 | 341 |
| /hospital/create | Add Hospital | superadmin, admin | 200 | 231 | 345 |
| /hospital/edit | Edit Hospital | superadmin, admin | 200 | 170 | 241 |
| /hospital/useraccess | Hospitals - Synthetic new | superadmin, admin | 200 | 164 | 203 |
| /imaging | Imaging Worklist | superadmin, admin, doctor, radiologist | 200 | 200 | 656 |
| /imaging/study | Imaging Examination | superadmin, admin, doctor, radiologist | 200 | 244 | 378 |
| /infectioncontrol | Infection Control | superadmin, admin, doctor, nurse, lab, pathologist | 200 | 175 | 258 |
| /infectioncontrol/indicators | Quality Indicators | superadmin, admin, doctor | 200 | 230 | 308 |
| /integrations | FHIR Access | superadmin, admin | 200 | 258 | 299 |
| /integrations/fhir | FHIR Access | superadmin, admin | 200 | 132 | 222 |
| /integrations/mobile | Mobile App | superadmin, admin | 200 | 196 | 276 |
| /integrations/pacs | Image Archive | superadmin, admin | 200 | 143 | 185 |
| /integrations/signon | Single Sign-On | superadmin | 200 | 193 | 193 |
| /integrations/telemedicine | Video Settings | superadmin, admin | 200 | 142 | 187 |
| /internalaudit | Internal Audits | superadmin, admin | 200 | 234 | 372 |
| /internalaudit/create | Plan Internal Audit | superadmin, admin | 200 | 123 | 188 |
| /internalaudit/details | IA-2026-002 | superadmin, admin | 200 | 150 | 234 |
| /inventory | Inventory | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 311 | 393 |
| /inventory/addtransaction | Add Transaction | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 176 | 312 |
| /inventory/consume | Record Consumption | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 213 | 318 |
| /inventory/consumption | Consumption Report | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 218 | 310 |
| /inventory/create | Add Inventory Item | superadmin, admin | 200 | 174 | 182 |
| /inventory/edit | Edit Inventory Item | superadmin, admin | 200 | 251 | 283 |
| /inventory/lowstock | Low Stock Items | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 206 | 253 |
| /inventory/transactions | Inventory Transactions | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 210 | 301 |
| /ipd | IPD - Inpatient Department | superadmin, admin, doctor, nurse | 200 | 311 | 856 |
| /ipd/create | Create IPD Admission | superadmin, admin, doctor, nurse | 200 | 249 | 265 |
| /ipd/details | IPD Admission Details | superadmin, admin, doctor, nurse | 200 | 303 | 989 |
| /ipd/edit | Edit IPD Admission | superadmin, admin, doctor | 200 | 222 | 435 |
| /lab | Lab Test Catalog | superadmin, admin, doctor, lab, pathologist | 200 | 191 | 334 |
| /lab/createtest | Create Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 162 | 228 |
| /lab/editresult | Edit Lab Result | superadmin, admin, doctor, lab, pathologist | 200 | 210 | 436 |
| /lab/edittest | Edit Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 230 | 366 |
| /lab/ordertest | Order Lab Test | superadmin, admin, doctor, lab, pathologist | 200 | 206 | 456 |
| /lab/printlabel | Label L2612250006 | superadmin, admin, doctor, lab, pathologist | 200 | 53 | 132 |
| /lab/resultdetails | Lab Result Details | superadmin, admin, doctor, lab, pathologist | 200 | 212 | 326 |
| /lab/results | Lab Results | superadmin, admin, doctor, lab, pathologist | 200 | 209 | 458 |
| /lab/samples | Specimen Tracking | superadmin, admin, doctor, lab, pathologist | 200 | 197 | 311 |
| /labdevices | Laboratory Analysers | superadmin, admin, lab, pathologist | 200 | 220 | 259 |
| /labdevices/device | Analyser | superadmin, admin | 200 | 221 | 231 |
| /labdevices/messages | Analyser Messages | superadmin, admin, lab, pathologist | 200 | 161 | 296 |
| /labquality | Laboratory Quality Control | superadmin, admin, lab, pathologist | 200 | 199 | 329 |
| /languages | Languages | superadmin, admin, doctor | 200 | 182 | 255 |
| /languages/words/ar | Clinical Words | superadmin, admin, doctor | 200 | 200 | 236 |
| /languages/words/es | Clinical Words | superadmin, admin, doctor | 200 | 180 | 298 |
| /languages/words/fr | Clinical Words | superadmin, admin, doctor | 200 | 172 | 237 |
| /leave | Leave Management | superadmin, admin, doctor, nurse | 200 | 287 | 382 |
| /leave/balances | Leave Balances | superadmin, admin, doctor, nurse | 200 | 193 | 366 |
| /leave/createrequest | Leave Request | superadmin, admin, doctor, nurse | 200 | 162 | 310 |
| /leave/types | Leave Types | superadmin, admin | 200 | 209 | 215 |
| /license | License Management | superadmin | 200 | 377 | 377 |
| /liveconsultation | Video Consultations | superadmin, admin, doctor, nurse, receptionist | 200 | 178 | 343 |
| /liveconsultation/details | Video Consultation | superadmin, admin, nurse, receptionist | 200 | 195 | 319 |
| /liveconsultation/schedule | Plan a Video Consultation | superadmin, admin, doctor, nurse, receptionist | 200 | 195 | 341 |
| /medicinereference | Medicine Reference | superadmin, admin, doctor, pharmacist | 200 | 215 | 318 |
| /medicinereference/links | Link Medicines | superadmin, admin, doctor, pharmacist | 200 | 207 | 401 |
| /messaging | Inbox | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 268 | 372 |
| /messaging/broadcast | Broadcast Message | superadmin, admin | 200 | 164 | 208 |
| /messaging/compose | Compose Message | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 185 | 250 |
| /messaging/read | Synthetic Subject | superadmin, admin, doctor | 200 | 171 | 256 |
| /messaging/sent | Sent Messages | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 194 | 226 |
| /modulemanagement | System Modules | superadmin | 200 | 192 | 192 |
| /modulemanagement/useraccess | Module Access – | superadmin | 200 | 181 | 181 |
| /modulemanagement/users | Users – Module Access | superadmin | 200 | 270 | 270 |
| /mydevices | My Devices - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 181 | 316 |
| /nationaldata | National Numbers | superadmin, admin | 200 | 229 | 269 |
| /nationaldata/patient | Australian Details | superadmin, admin, receptionist | 200 | 210 | 292 |
| /notifications | Notifications - Patient Portal \| Medyx HMS | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | 180 | 383 |
| /nursing | Ward Nursing | superadmin, admin, doctor, nurse | 200 | 230 | 699 |
| /nursing/patient | Nursing – Balram Singh | superadmin, admin, doctor, nurse | 200 | 231 | 375 |
| /opd | OPD - Outpatient Department | superadmin, admin, doctor | 200 | 314 | 395 |
| /opd/create | Create OPD Visit | superadmin, admin, doctor | 200 | 178 | 247 |
| /opd/details | OPD Visit Details | superadmin, admin, doctor | 200 | 320 | 676 |
| /opd/edit | Edit OPD Visit | superadmin, admin, doctor | 200 | 234 | 316 |
| /opd/thermalslip | OPD Visit Slip - Main Hospital | superadmin, admin, doctor | 200 | 45 | 76 |
| /operationtheatre | Operation Theatre | superadmin, admin, doctor, nurse | 200 | 239 | 510 |
| /operationtheatre/availability | Theatre Availability | superadmin, admin, doctor, nurse | 200 | 190 | 570 |
| /operationtheatre/create | Book OT | superadmin, admin, doctor, nurse | 200 | 192 | 360 |
| /operationtheatre/details | OT Booking | superadmin, admin, doctor, nurse | 200 | 191 | 420 |
| /operationtheatre/edit | Reschedule OT Booking | superadmin, doctor, nurse | 200 | 209 | 238 |
| /operationtheatre/theatrecreate | Add Theatre | superadmin, admin | 200 | 192 | 199 |
| /operationtheatre/theatredetails | Theatre OT-2 | superadmin, admin, doctor, nurse | 200 | 179 | 231 |
| /operationtheatre/theatreedit | Edit Theatre OT-2 | superadmin, admin | 200 | 244 | 275 |
| /operationtheatre/theatres | Operation Theatres | superadmin, admin, doctor, nurse | 200 | 249 | 304 |
| /orders | Clinical Orders | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 186 | 338 |
| /orders/create | New Order | doctor, nurse | 200 | 185 | 283 |
| /orders/details | Order ORD-261225-00011 | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | 204 | 601 |
| /patient | Patient Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 318 | 416 |
| /patient/create | Add New Patient | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 221 | 323 |
| /patient/delete | Delete Patient | superadmin | 200 | 247 | 247 |
| /patient/details | Patient Details | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 228 | 376 |
| /patient/edit | Edit Patient | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 230 | 351 |
| /patient/insurancecreate | Add Insurance | superadmin, admin, receptionist | 200 | 265 | 320 |
| /patient/insuranceedit | Edit Insurance | superadmin | 200 | 187 | 187 |
| /patient/insurancelist | Insurance — Synthetic FirstName Synthetic LastName | superadmin, admin, receptionist | 200 | 185 | 256 |
| /patientportal/account/login | Login - Patient Portal \| Medyx HMS | superadmin, admin, patient | 200 | 114 | 164 |
| /patientportal/account/register | Patient Sign Up - Patient Portal \| Medyx HMS | superadmin, admin, patient | 200 | 145 | 292 |
| /patientportal/appointments | My Appointments - Patient Portal \| Medyx HMS | patient | 200 | 129 | 156 |
| /patientportal/appointments/book | Book Appointment - Patient Portal \| Medyx HMS | patient | 200 | 198 | 198 |
| /patientportal/appointments/details | Appointment Details - Patient Portal \| Medyx HMS | patient | 200 | 168 | 168 |
| /patientportal/appointments/reschedule | Reschedule Appointment - Patient Portal \| Medyx HMS | patient | 200 | 88 | 88 |
| /patientportal/bills | Bills & Payments - Patient Portal \| Medyx HMS | patient | 200 | 237 | 237 |
| /patientportal/bills/details | Bill Details - Patient Portal \| Medyx HMS | patient | 200 | 191 | 191 |
| /patientportal/bills/pay | Pay Bill - Patient Portal \| Medyx HMS | patient | 200 | 153 | 153 |
| /patientportal/bills/payments | My Online Payments - Patient Portal \| Medyx HMS | patient | 200 | 124 | 124 |
| /patientportal/dashboard | Patient Dashboard - Patient Portal \| Medyx HMS | patient | 200 | 181 | 181 |
| /patientportal/dashboard/changepassword | Change Password - Patient Portal \| Medyx HMS | patient | 200 | 273 | 273 |
| /patientportal/dashboard/profile | My Profile - Patient Portal \| Medyx HMS | patient | 200 | 124 | 124 |
| /patientportal/dischargereports | Discharge Reports - Patient Portal \| Medyx HMS | patient | 200 | 191 | 191 |
| /patientportal/documents | My Documents - Patient Portal \| Medyx HMS | patient | 200 | 151 | 151 |
| /patientportal/medicalrecords | Medical Records - Patient Portal \| Medyx HMS | patient | 200 | 300 | 300 |
| /patientportal/medicalrecords/details | Medical Record - Patient Portal \| Medyx HMS | patient | 200 | 107 | 107 |
| /patientportal/medicalrecords/labresults | Pathology Results - Patient Portal \| Medyx HMS | patient | 200 | 191 | 191 |
| /patientportal/medicalrecords/prescriptions | Prescriptions - Patient Portal \| Medyx HMS | patient | 200 | 177 | 177 |
| /patientportal/medicalrecords/radiologyresults | Radiology Results - Patient Portal \| Medyx HMS | patient | 200 | 132 | 132 |
| /patientportal/settings | Settings - Patient Portal \| Medyx HMS | patient | 200 | 114 | 190 |
| /patientportal/settings/privacy | Privacy - Patient Portal \| Medyx HMS | patient | 200 | 273 | 273 |
| /patientportal/settings/security | Security Settings - Patient Portal \| Medyx HMS | patient | 200 | 214 | 214 |
| /patientportal/videovisits | Video Visits - Patient Portal \| Medyx HMS | patient | 200 | 211 | 211 |
| /patientrecords | Records – Synthetic Together0021573b2 | superadmin, admin, doctor, nurse, receptionist, lab, pathologist, radiologist | 200 | 195 | 509 |
| /payroll | Payroll | superadmin, admin, accountant | 200 | 451 | 520 |
| /payroll/generate | Generate Payroll | superadmin, admin | 200 | 229 | 439 |
| /prescription | Prescriptions | superadmin, admin, doctor, nurse, pharmacist | 200 | 291 | 444 |
| /prescription/create | Create Prescription | superadmin, admin, doctor | 200 | 230 | 394 |
| /prescription/createmedicine | Add Medicine | superadmin, admin, pharmacist | 200 | 197 | 298 |
| /prescription/details | Prescription #261 | superadmin, admin, doctor, nurse, pharmacist | 200 | 188 | 382 |
| /prescription/editmedicine | Edit Medicine | superadmin, admin, pharmacist | 200 | 189 | 340 |
| /prescription/medicinedetails | Medicine — Atenolol 50 | superadmin, admin, doctor, nurse, pharmacist | 200 | 187 | 342 |
| /prescription/medicines | Medicines | superadmin, admin, doctor, nurse, pharmacist | 200 | 198 | 473 |
| /prescription/thermalpharmacybill | Pharmacy Bill - Main Hospital | superadmin, admin, doctor, nurse, pharmacist | 200 | 49 | 197 |
| /printsettings | Printers | superadmin, admin | 200 | 230 | 1414 |
| /printsettings/printer | Add Printer | superadmin, admin | 200 | 136 | 217 |
| /printsettings/testreceipt | Test Receipt - Main Hospital | superadmin, admin | 200 | 41 | 61 |
| /privacy | Privacy | superadmin, admin | 200 | 188 | 324 |
| /privacy/breach | Record a data breach | superadmin, admin | 200 | 169 | 202 |
| /procurement | Purchase Requests | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 216 | 455 |
| /procurement/expiry | Expiry Dates | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 213 | 639 |
| /procurement/order | New Purchase Order | superadmin, admin, accountant | 200 | 191 | 250 |
| /procurement/orderdetails | Purchase Order PO-T2609526 | superadmin, admin, accountant | 200 | 241 | 300 |
| /procurement/transfers | Stock Transfers | superadmin, admin, accountant | 200 | 217 | 306 |
| /publicsiteadmin/settings | Public Site Settings | superadmin, admin | 200 | 287 | 300 |
| /purchasebills | Purchase Bills | superadmin, admin, accountant, pharmacist | 200 | 257 | 351 |
| /purchasebills/create | New Purchase Bill | superadmin, admin, accountant, pharmacist | 200 | 164 | 287 |
| /purchasebills/details | PB-2026-0003 | superadmin, admin, accountant, pharmacist | 200 | 237 | 381 |
| /quality | Quality Dashboard | superadmin, admin | 200 | 382 | 402 |
| /quality/capa | Corrective & Preventive Actions | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 190 | 673 |
| /quality/incident | Incident INC-2026-0011 | superadmin, admin | 200 | 177 | 235 |
| /quality/incidents | Incidents | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 206 | 263 |
| /quality/reportincident | Report Incident | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 203 | 494 |
| /qualitydocuments | Controlled Documents | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 179 | 342 |
| /qualitydocuments/create | New Controlled Document | superadmin, admin | 200 | 142 | 234 |
| /radiology | Radiology Test Catalog | superadmin, admin, doctor, radiologist | 200 | 283 | 470 |
| /radiology/createtest | Create Radiology Test | superadmin, admin, doctor, radiologist | 200 | 216 | 276 |
| /radiology/editresult | Edit Radiology Result | superadmin, admin, doctor, radiologist | 200 | 215 | 289 |
| /radiology/edittest | Edit Radiology Test | superadmin, admin, doctor, radiologist | 200 | 264 | 331 |
| /radiology/ordertest | Order Radiology Test | superadmin, admin, doctor, radiologist | 200 | 237 | 307 |
| /radiology/resultdetails | Radiology Result Details | superadmin, admin, doctor, radiologist | 200 | 196 | 268 |
| /radiology/results | Radiology Results | superadmin, admin, doctor, radiologist | 200 | 192 | 285 |
| /referral | Referrals & TPA | superadmin, admin, doctor | 200 | 309 | 372 |
| /referral/create | Create Referral | superadmin, admin, doctor | 200 | 185 | 291 |
| /report | Reports Workspace | superadmin, admin, doctor, nurse, accountant | 200 | 263 | 422 |
| /report/alltransactionreport | Reports Workspace | superadmin, admin, accountant | 200 | 300 | 437 |
| /report/builder | Report Builder | superadmin, admin | 200 | 210 | 249 |
| /report/dailytransactionreport | Reports Workspace | superadmin, admin | 200 | 253 | 445 |
| /report/design | Design Template | superadmin, admin | 200 | 231 | 285 |
| /report/financialreport | Financial Report | superadmin, admin, accountant | 200 | 413 | 667 |
| /report/preview | Report Preview | superadmin, admin | 200 | 208 | 256 |
| /results | Results to Review | superadmin, admin, doctor, nurse, lab, pathologist, radiologist | 200 | 201 | 650 |
| /roster | Staff Roster | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 189 | 357 |
| /roster/mine | My Shifts | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 190 | 386 |
| /securitysettings | Security & Backups | superadmin | 200 | 252 | 252 |
| /site | Welcome | superadmin, admin, patient | 200 | 383 | 389 |
| /site/bookappointment | Book an Appointment | superadmin, admin, patient | 200 | 114 | 353 |
| /site/careers | Careers | superadmin, admin, patient | 200 | 76 | 107 |
| /site/contactus | Contact Us | superadmin, admin, patient | 200 | 970 | 1280 |
| /site/doctors | Our Doctors | superadmin, admin, patient | 200 | 196 | 340 |
| /site/location | Location | superadmin, admin, patient | 200 | 598 | 684 |
| /site/notice/new-radiology-suite-operational | New Radiology Suite Now Operational | admin, patient | 200 | 113 | 302 |
| /site/notice/opd-registration-hours-updated | Outpatient Registration Hours Updated | superadmin, admin, patient | 200 | 238 | 292 |
| /site/notices | Notices | superadmin, admin, patient | 200 | 123 | 374 |
| /site/page/about-us | About Us | patient | 200 | 1008 | 1008 |
| /site/page/contact | Contact | admin, patient | 200 | 125 | 1091 |
| /site/page/services | Services | patient | 200 | 128 | 128 |
| /specialty | Specialist Services | superadmin, admin, doctor, nurse | 200 | 189 | 303 |
| /staff | Staff Management | superadmin, admin | 200 | 377 | 482 |
| /staff/bulk | Change several people | superadmin, admin | 200 | 210 | 328 |
| /staff/changepassword | Change Password | superadmin, admin | 200 | 196 | 199 |
| /staff/create | Add Staff Member | superadmin, admin | 200 | 249 | 288 |
| /staff/dashboard | Staff Dashboard | superadmin, admin | 200 | 284 | 371 |
| /staff/details | Staff Details | superadmin, admin | 200 | 189 | 363 |
| /staff/edit | Edit Staff Member | superadmin, admin | 200 | 189 | 261 |
| /systemmanagement/createreport | Create Report | superadmin, admin | 200 | 267 | 268 |
| /systemmanagement/editreport | Edit Report | superadmin, admin | 200 | 294 | 392 |
| /systemmanagement/reportmanagement | System Management - Report List | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 242 | 504 |
| /systemmanagement/thememanagement | Theme Management | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 200 | 498 |
| /systemmanagement/usermanagement | User Management | superadmin, admin | 200 | 319 | 345 |
| /theatrerecords | Theatre Records | superadmin, admin, doctor, nurse | 200 | 176 | 262 |
| /theatrerecords/operation | Operation Record | superadmin, admin, doctor, nurse | 200 | 239 | 259 |
| /tpa | TPA Management | superadmin, admin, doctor, receptionist | 200 | 211 | 278 |
| /tpa/claims | TPA Claims | superadmin, admin, doctor, receptionist | 200 | 227 | 262 |
| /tpa/create | Add TPA Provider | superadmin, admin | 200 | 186 | 191 |
| /tpa/createclaim | New TPA Claim | superadmin, admin, doctor, receptionist | 200 | 231 | 276 |
| /tpa/edit | Edit TPA Provider | superadmin, admin | 200 | 161 | 240 |
| /training | My Training | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | 194 | 349 |
| /training/create | Add Training Record | superadmin, admin | 200 | 164 | 234 |
| /training/edit | Edit Training Record | superadmin, admin | 200 | 170 | 217 |
| /vendors | Vendors | superadmin, admin, accountant, pharmacist | 200 | 197 | 320 |
| /vendors/create | Add Vendor | superadmin, admin, accountant | 200 | 163 | 270 |
| /vendors/details | Getz Pharma Distribution | superadmin, admin, accountant, pharmacist | 200 | 170 | 332 |
| /vendors/edit | Edit Vendor | superadmin, admin, accountant | 200 | 275 | 335 |
