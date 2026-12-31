# End-to-end workflows

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

| Workflow | Suites |
|---|---|
| Patient: registration, appointment, consultation, bill, payment | `workflows.js`, `portal.js` |
| In-patient: emergency, admission, bed, orders, medicine round, handover, discharge | `clinical.js`, `operations.js`, `actions.js` |
| Laboratory: order, sample, label, result, sign-off, release to the patient | `operations.js`, `diagnostics.js` |
| Imaging: order, plan, images, report, authorisation, correction | `operations.js`, `actions.js` |
| Pharmacy: prescription, dispensing, stock, bill, payment | `workflows.js`, `concurrency.js` |
| Surgery: theatre, team, checklist, report | `operations.js`, `workflows.js` |
| Staff: application, approval, shifts, leave, training, salary | `trial.js`, `staff.js` |
| Insurance: claim, batch, answer, payment | `claims.js`, `operations.js` |

Every step is checked in the database or on the page of the next person, not by the click alone.

## clinical.js: 55 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| reception registers a patient | PASSED |
| reception registers the emergency arrival | PASSED |
| a second open emergency visit is refused | PASSED |
| reception does not see clinical notes or triage controls | PASSED |
| nurse triages the patient | PASSED |
| nurse records observations | PASSED |
| an impossible observation is refused | PASSED |
| the live board shows the patient | PASSED |
| doctor starts treatment | PASSED |
| doctor admits the patient to a ward bed | PASSED |
| nurse records an allergy | PASSED |
| the allergy is in the patient banner | PASSED |
| ordering the medicine the patient is allergic to is stopped | PASSED |
| doctor orders another medicine | PASSED |
| the same medicine cannot be ordered twice unnoticed | PASSED |
| a nurse order waits for a doctor | PASSED |
| doctor authorises it and the laboratory receives it | PASSED |
| pharmacist checks the medicine order | PASSED |
| a dose without any check is refused | PASSED |
| a dose scanned for the wrong patient is refused | PASSED |
| the right scan records the dose | PASSED |
| the same dose cannot be recorded twice | PASSED |
| a pharmacist cannot record doses | PASSED |
| nurse adds a task | PASSED |
| nurse completes the task | PASSED |
| fluid balance adds up | PASSED |
| care plan | PASSED |
| handover is written | PASSED |
| the writer cannot accept their own handover | PASSED |
| the next nurse accepts it | PASSED |
| nursing assessment form | PASSED |
| note with a later version keeps the first text | PASSED |
| another doctor cannot amend the note | PASSED |
| doctor makes the chart confidential | PASSED |
| an untreating doctor is stopped at /ClinicalChart/Chart/ | PASSED |
| an untreating doctor is stopped at /PatientRecords/Index/ | PASSED |
| an untreating doctor is stopped at /Patient/Details/ | PASSED |
| an untreating doctor is stopped at /Emar/Chart/ | PASSED |
| emergency access opens the chart and is on the review list | PASSED |
| the chart is opened again | PASSED |
| a rule works only after tests and the approval of a second doctor | PASSED |
| the rule raises an alert that must be answered | PASSED |
| the test rule is switched off again | PASSED |
| reception cannot open a chart | PASSED |
| reception cannot open the medication chart | PASSED |
| the laboratory cannot open ward nursing | PASSED |
| a nurse cannot review emergency access | PASSED |
| a doctor cannot plan purchase orders | PASSED |
| no script or server errors for reception | PASSED |
| no script or server errors for nurse | PASSED |
| no script or server errors for doctor | PASSED |
| no script or server errors for doctor2 | PASSED |
| no script or server errors for pharmacist | PASSED |
| no script or server errors for lab | PASSED |
| no script or server errors for admin | PASSED |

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

## workflows.js: 25 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 1. reception registers the patient | PASSED |
| 2. reception books the appointment; the same time cannot be given twice | PASSED |
| 3. the appointment is in the list and in the search | PASSED |
| 4. the visit starts and ends | PASSED |
| 5. the doctor writes the consultation and the bill is made | PASSED |
| 6. the bill is paid in two parts, and not more than is owed | PASSED |
| 6a. the paid bill shows on the visit; a visit marked as paid books the money | PASSED |
| 6b. two cashiers at the same moment cannot take the money twice | PASSED |
| 7. the invoice can be printed | PASSED |
| 7b. taking money, booking and deleting a visit leave a trace in the audit log | PASSED |
| 8. an operation is booked in a free theatre | PASSED |
| 9. the team is recorded | PASSED |
| 10. preparation form is written | PASSED |
| 10. safety checklist form is written | PASSED |
| 10. anaesthesia form is written | PASSED |
| 10. operation report form is written | PASSED |
| 10. recovery room form is written | PASSED |
| 11. the operation starts and is completed | PASSED |
| 12. the operation is on a bill, and the bill is paid | PASSED |
| 13. everything is in the chart of the patient | PASSED |
| no server errors for reception | PASSED |
| no server errors for doctor | PASSED |
| no server errors for admin | PASSED |
| no server errors for accountant | PASSED |
| no server errors for nurse | PASSED |

## trial.js: 35 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| patient: sign-up is sent for approval | PASSED |
| administrator: approves the sign-up under Accounts Approval | PASSED |
| patient: every portal page shows the own record only | PASSED |
| pharmacist: adds the two trial medicines; a negative stock is refused | PASSED |
| pharmacist: a small stock is marked as low | PASSED |
| pharmacist: a purchase request waits and cannot be approved by the writer | PASSED |
| laboratory: a good control is accepted, a bad one asks what was done | PASSED |
| reception: a missing last name is refused; a visitor is added | PASSED |
| administrator: a used staff user name is refused | PASSED |
| administrator: a kind of leave can be added | PASSED |
| nurse: asks for leave and sees no leave of others | PASSED |
| patient: books, moves and cancels an appointment | PASSED |
| reception: finds the patient and books an appointment | PASSED |
| reception: registers the emergency arrival | PASSED |
| nurse: triage and observations | PASSED |
| nurse: a pulse of 999 is refused | PASSED |
| doctor: allergy, treatment and admission | PASSED |
| doctor: the trial paracetamol is stopped because of the allergy | PASSED |
| doctor: another medicine and a blood count are ordered | PASSED |
| laboratory: collected, received, result entered | PASSED |
| patient: does not see the result before the signature | PASSED |
| pathologist: signs with the password, wrong password refused | PASSED |
| patient: sees the result after the signature | PASSED |
| pharmacist: checks the ward order | PASSED |
| nurse: gives the dose, adds a task and hands over | PASSED |
| doctor: reviews the result and discharges | PASSED |
| billing: bill, part payment, rest | PASSED |
| patient: portal pages of the checklist | PASSED |
| accountant: menu entries stand where the checklist says | PASSED |
| lab: menu entries stand where the checklist says | PASSED |
| nurse: menu entries stand where the checklist says | PASSED |
| doctor: menu entries stand where the checklist says | PASSED |
| receptionist: menu entries stand where the checklist says | PASSED |
| pharmacist: menu entries stand where the checklist says | PASSED |
| admin: menu entries stand where the checklist says | PASSED |

## claims.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| an administrator sets up the layout; a wrong one is refused | PASSED |
| incomplete claims cannot be sent and the reason is shown | PASSED |
| a file is made, downloaded and marked as sent | PASSED |
| the answer moves the claims; lines that do not fit are listed | PASSED |
| the same answer is not read twice | PASSED |
| a rejected claim goes again only with the correction | PASSED |
| a settlement goes on the bill once | PASSED |
| a new claim cannot start as approved | PASSED |
| nurses cannot open the files | PASSED |
| no script or server errors | PASSED |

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

## medication-safety.js: 24 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a file that is no reference is refused | PASSED |
| pharmacist imports an edition, which has no effect yet | PASSED |
| the same edition is not imported twice | PASSED |
| the importer cannot approve it | PASSED |
| an administrator cannot approve it | PASSED |
| a doctor approves it and puts it in use | PASSED |
| its content can be searched | PASSED |
| a code that is not in the reference is refused | PASSED |
| typing a name offers the entries of the reference | PASSED |
| pharmacist links two medicines | PASSED |
| a doctor cannot link medicines | PASSED |
| the first medicine is ordered | PASSED |
| the interaction of the reference stops the second one | PASSED |
| two nurses record the same dose at once: one is kept | PASSED |
| a late dose of yesterday is on today's chart and can be recorded | PASSED |
| two nurses record the same as-needed dose at once: one is kept | PASSED |
| a doctor and a nurse record the same allergy at once: one is kept | PASSED |
| a new allergy is unverified; a nurse cannot verify it | PASSED |
| a pharmacist verifies it | PASSED |
| a changed reaction must be verified again and the history shows it | PASSED |
| the allergy is closed again | PASSED |
| reception has no access to the reference | PASSED |
| the reference is taken out of use | PASSED |
| no script or server errors | PASSED |

## portal.js: 26 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| opens /PatientPortal/Appointments | PASSED |
| opens /PatientPortal/Appointments/Book | PASSED |
| opens /PatientPortal/Bills | PASSED |
| opens /PatientPortal/Bills/Payments | PASSED |
| opens /PatientPortal/Dashboard | PASSED |
| opens /PatientPortal/Dashboard/ChangePassword | PASSED |
| opens /PatientPortal/Dashboard/Profile | PASSED |
| opens /PatientPortal/DischargeReports | PASSED |
| opens /PatientPortal/Documents | PASSED |
| opens /PatientPortal/MedicalRecords | PASSED |
| opens /PatientPortal/MedicalRecords/LabResults | PASSED |
| opens /PatientPortal/MedicalRecords/Prescriptions | PASSED |
| opens /PatientPortal/MedicalRecords/RadiologyResults | PASSED |
| opens /PatientPortal/Settings | PASSED |
| opens /PatientPortal/Settings/Privacy | PASSED |
| opens /PatientPortal/Settings/Security | PASSED |
| opens /PatientPortal/VideoVisits | PASSED |
| every link of the portal works | PASSED |
| books an appointment | PASSED |
| moves it to another day | PASSED |
| a day in the past is refused | PASSED |
| cancels it | PASSED |
| changes the profile | PASSED |
| sends a document; staff see it; the patient removes it | PASSED |
| a program renamed to PDF is refused | PASSED |
| no script or server errors | PASSED |

## actions.js: 55 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| problem: added by a doctor, then set to resolved | PASSED |
| history entry: marked as entered in error, stays readable | PASSED |
| medicine order: stopped by a doctor with a reason | PASSED |
| order: rejected with a reason | PASSED |
| emergency: a patient gets a bed and leaves before the treatment, the bed is free; after a doctor has started that is refused | PASSED |
| nursing: care plan evaluated, fluid entry struck out and not counted | PASSED |
| bed: reserved, reservation ended, the bed is free again | PASSED |
| purchase order: cancelled with a reason | PASSED |
| purchase bill: lines, submitted, approved, goods received into stock, paid in two parts, not more than owed | PASSED |
| insurance of a patient: added and deleted | PASSED |
| document of a patient: shared with the portal and hidden again | PASSED |
| quality document: new, submitted, approved by another person, withdrawn | PASSED |
| internal audit: planned, started, finding, corrective action done and checked | PASSED |
| theatre: block of time added and removed | PASSED |
| specialist case: a charge reaches the bills of the patient | PASSED |
| booking from the website: declined by the hospital | PASSED |
| own profile: phone number changed | PASSED |
| own picture: uploaded, a file that is no picture refused, removed | PASSED |
| printer: added and deleted | PASSED |
| scheduled report: added and deleted | PASSED |
| patient: own appointment cancelled in the portal, the time is free again | PASSED |
| booking from the website: a state that does not exist is refused with an error, not shown as a success | PASSED |
| a second click on "Record payment" while the first is on its way does not send the form again (the form has a field called "method") | PASSED |
| beds: a patient gets one bed only, moves to another, not to intensive care without approval, and the bed is free after the release | PASSED |
| beds for other programs (/api/beds): assign, refuse a second bed, transfer, state, release; not for a doctor | PASSED |
| laboratory and imaging: the edit page keeps the state of the order, and only known states are taken | PASSED |
| imaging: a picture is added; an authorised report is locked, and a correction by the radiologist takes the authorisation back | PASSED |
| laboratory: printing a label is in the history of the sample | PASSED |
| insurance claim: moved to the next step from the list, a step backwards is refused | PASSED |
| printers: test page and report reach a network printer, a printer that is switched off is reported | PASSED |
| report template: saved, a field removed; the older reports are taken over only once | PASSED |
| access to a report: an unknown report is refused, a known one is taken from a role and given back | PASSED |
| staff: a person switched off cannot sign in; switched on again they need the new password | PASSED |
| account request: rejected, the person cannot sign in | PASSED |
| log: only entries older than the set time are deleted | PASSED |
| licence: cannot be renewed by hand, a foreign key is refused, the reminder answers, the licence stays valid | PASSED |
| video visit: fifteen minutes longer; a reported problem is noted | PASSED |
| request for help from the assistant: answered by an administrator | PASSED |
| mail settings: the connection check answers without an error | PASSED |
| mobile app: notices read one by one and all, a lost telephone signed out | PASSED |
| staff password set by an administrator: works once, then the person must choose an own one | PASSED |
| Password Mgmt: an administrator sets a password, two different entries are refused | PASSED |
| two-step sign-in of a member of staff: switched off with the password only | PASSED |
| patient: two-step sign-in off with the password only, own password changed, picture removed | PASSED |
| emergency: seen by a doctor, then discharged home; without instructions it is refused | PASSED |
| triage scale: a draft is rejected by a doctor with a reason, the scale in use stays | PASSED |
| safety rule: a changed version is rejected; an earlier approved version is put back in force | PASSED |
| laboratory: a sample is rejected with a reason; a sign-off is taken back with reason and password | PASSED |
| quality document: a new version is uploaded, a file of another kind refused | PASSED |
| notice: read one by one, a notice of another person is not touched | PASSED |
| privacy request of a patient: copy of the record, a refusal needs reasons, the answer reaches the patient | PASSED |
| beds: the menu of a bed sets it to cleaning and back, an unknown state is refused | PASSED |
| stay: the discharge button of the list opens the discharge form | PASSED |
| expired licence: the request to the SuperAdmin is recorded | PASSED |
| assistant: agreement, rating, request for help, own conversations deleted | PASSED |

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

## deletions.js: 6 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| Lab: a test with a result in another hospital is switched off, the result stays | PASSED |
| Lab: a test nobody has used is deleted | PASSED |
| Radiology: a test with a result in another hospital is switched off, the result stays | PASSED |
| Radiology: a test nobody has used is deleted | PASSED |
| a visit with a diagnosis and notes is not deleted by a doctor | PASSED |
| a visit nobody has written in is deleted by a doctor | PASSED |

## remaining.js: 8 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| list of beds for other programs: the beds of the own hospital, none for a visitor | PASSED |
| settings for apps of the old kind: closed when switched off, no secrets when switched on | PASSED |
| payment provider: a message without a valid signature changes nothing | PASSED |
| payment provider settings: saved, the secret is not shown and stays when the field is left empty | PASSED |
| mobile interface: own notices and the appointments of today, nothing without a key | PASSED |
| sign-in page of the portal: wrong password refused, patient in, staff sent away, sign-out ends the session | PASSED |
| forgotten portal password: the same words with and without an account, a wrong link changes nothing | PASSED |
| own report: columns added with the button are saved in the chosen order | PASSED |
