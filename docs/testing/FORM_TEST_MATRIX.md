# Form test matrix

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

Every form was sent as a person would with plausible values. Two more kinds of tests belong to it:

- **Wrong values** (`inputs.js`): every form that adds something, sent empty, with 6,000 characters, with letters and impossible dates in number and date fields, and with negative or very late values. No form may answer with an error of the server.
- **Odd values in every address** (`odd-values.js`): eleven kinds of wrong or extreme values in every field of 770 addresses, sent by hand and not through the page. No answer may be a server error. The first run found about 60 such addresses (V70, V74 to V76).
- **The same form twice, at the same moment, or after somebody else changed the record** (`concurrency.js`, `actions.js`).

The crawler sent **202 different forms**. 166 saved something, proven by the audit log. 36 answered with a message, for example why they refused. 0 answered with a page and changed nothing that is logged, for example filters.

| Form | Fields | Roles | Answer | Saved | Message |
|---|---|---|---|---|---|
| /ambulance/create | 6 | superadmin, admin | 200 | yes | Vehicle added. |
| /ambulance/dispatch | 8 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Ambulance dispatched. |
| /ambulance/edit | 6 | superadmin, admin | 200 | yes | Vehicle updated. |
| /ambulance/markreturned | 0 | superadmin, admin, doctor, nurse, pharmacist, lab, pathologist, radiologist | 200 | yes | Ambulance marked as returned. |
| /appointment/create | 6 | superadmin, admin, doctor, receptionist | 200 | yes | Appointment scheduled successfully for Dec 29, 2026 at 09:00 AM |
| /appointment/edit | 6 | superadmin, admin, doctor, receptionist | 200 | yes | Appointment updated successfully. |
| /appointment/updatestatus | 2 | superadmin, admin, doctor, receptionist | 200 | yes | Appointment status updated to Scheduled. |
| /attendance/checkin | 0 | superadmin, admin, doctor, nurse | 200 | yes | Check-in recorded successfully. |
| /attendance/checkout | 0 | superadmin, admin, doctor, nurse | 200 | yes | Check-out recorded successfully. |
| /attendance/markattendance | 6 | superadmin, admin | 200 | yes | Attendance saved successfully. |
| /bedflow/reserve | 3 | superadmin, admin, doctor, nurse | 200 | no | Choose the patient. |
| /bedmanagement/create | 8 | superadmin, admin, nurse | 200 | yes | Bed Synthetic RoomNumber-B02 created successfully. \| Occupied \| Occupied |
| /bedmanagement/createward | 3 | nurse | 200 | yes | Ward "Synthetic Name" created. Add beds to it with Add Beds. |
| /bedmanagement/editward | 3 | nurse | 200 | yes | Ward "General Female Ward" updated. |
| /billing/comparepayments | 4 | superadmin, admin, accountant | 200 | no | Choose the file of the provider. |
| /billing/create | 5 | superadmin, admin, receptionist, accountant | 200 | no | Choose the patient. \| Choose the patient. \| Choose the patient. |
| /billing/pay | 3 | superadmin, admin, receptionist, accountant | 200 | yes |  |
| /birthdeath/createbirth | 12 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Birth record saved. |
| /birthdeath/createdeath | 10 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Death record saved. |
| /bloodbank/issue | 6 | superadmin, admin, doctor, nurse | 200 | yes | Blood issued and billing entry created successfully. \| Blood Group Inventory |
| /bloodbank/updateinventory | 2 | superadmin, admin, doctor, nurse | 200 | yes | Inventory updated for A-. \| Blood Group Inventory |
| /certificate/createbirth | 12 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | yes | Birth certificate generated. |
| /certificate/createdeath | 10 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | yes | Death certificate generated. |
| /certificate/generatecertificate | 5 | superadmin, admin | 200 | yes | Certificate generated successfully. |
| /certificate/generateidcard | 6 | superadmin, admin | 200 | yes | ID card generated successfully. |
| /chatbotadmin/refreshhelp | 0 | superadmin, admin | 200 | no | The help text was read again: 192 topics. |
| /chatbotadmin/settings | 18 | superadmin, admin | 200 | yes | Chatbot settings updated. |
| /claims/move | 1 | superadmin, admin, receptionist, accountant | 200 | yes | Claim updated. |
| /clinicalchart/addallergy | 5 | doctor, nurse | 200 | yes | Allergy recorded. \| entered in error \| entered in error |
| /clinicalchart/addconsent | 5 | doctor, nurse | 200 | yes | Consent recorded. \| entered in error \| entered in error |
| /clinicalchart/addhistory | 3 | doctor, nurse | 200 | yes | History added. \| entered in error \| entered in error |
| /clinicalchart/addimmunization | 5 | doctor, nurse | 200 | yes | Immunisation recorded. \| entered in error \| entered in error |
| /clinicalchart/addnote | 3 | doctor, nurse | 200 | yes | Note saved. \| entered in error \| entered in error |
| /clinicalchart/addproblem | 5 | doctor | 200 | yes | The onset date cannot be in the future. \| entered in error \| entered in error |
| /clinicalchart/addvitals | 14 | doctor, nurse | 200 | yes | Observations saved. \| entered in error \| entered in error |
| /clinicalchart/allergystatus | 2 | doctor, nurse | 200 | yes | Allergy updated. \| entered in error \| entered in error |
| /clinicalchart/inerror | 0 | doctor, nurse | 200 | yes | Marked as entered in error. \| entered in error \| entered in error |
| /clinicalchart/problemstatus | 1 | doctor | 200 | yes | Problem updated. \| entered in error \| entered in error |
| /clinicalchart/restrict | 1 | superadmin, admin, doctor | 200 | yes | The chart is now confidential. |
| /clinicalchart/saveform | 11 | doctor, nurse | 200 | yes | Wound care record saved. |
| /clinicalchart/strikevitals | 1 | doctor, nurse | 200 | yes | Observation struck out. \| entered in error \| entered in error |
| /clinicalchart/updateallergy | 2 | doctor, nurse | 200 | yes | Allergy changed. It needs to be verified again. \| entered in error \| entered in error |
| /clinicalchart/verifyallergy | 2 | doctor, pharmacist | 200 | yes | Verification saved. \| entered in error \| entered in error |
| /cms/clearnotificationtesthistory | 0 | superadmin, admin | 200 | no | Only notification test history was cleared. Actual patient/staff notification records were not removed. |
| /cms/createmenuitem | 6 | superadmin, admin | 200 | yes | Menu item added. |
| /cms/createnotice | 7 | superadmin, admin | 200 | no | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/createpage | 10 | superadmin, admin | 200 | no | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/deletemenuitem | 0 | superadmin, admin | 200 | yes | Menu item deleted. |
| /cms/deletenotice | 0 | superadmin, admin | 200 | yes | Notice deleted. |
| /cms/deletepage | 0 | superadmin, admin | 200 | yes | Page deleted. \| Published pages with Show in Menu enabled are automatically shown in the public main-site navigation. |
| /cms/notificationsettings | 16 | superadmin, admin | 200 | yes | Notification settings saved. |
| /cms/sendtestemail | 1 | superadmin, admin | 200 | yes | Test email request submitted. Check inbox and SMTP logs/provider status. |
| /cms/sendtestsms | 1 | superadmin, admin | 200 | yes | Test SMS request submitted. Check logs/provider dashboard for delivery status. |
| /decisionsupport/addrule | 12 | superadmin, admin, doctor | 200 | yes | Rule saved as a draft. Test it below. It takes effect after another doctor has approved it. |
| /decisionsupport/switchrule | 1 | admin | 200 | yes | Rule switched off. |
| /decisionsupport/testrule | 4 | admin | 200 | yes | Test failed: the rule did not answer as expected. Correct the rule or the scenario. |
| /discharge/edit | 12 | superadmin, admin, doctor, nurse | 200 | yes | Draft saved. |
| /discharge/patient | 12 | superadmin, admin, doctor, nurse | 200 | yes | The patient has been discharged. Discharge report DS-2026-000064 is saved as a draft – complete it when the details are final. |
| /discharge/reopen | 0 | admin | 200 | yes | The report is a draft again and can be corrected. |
| /emar/record | 7 | doctor, nurse | 200 | yes | This dose is due at 08:00. It can be recorded from 07:00. |
| /emar/stop | 1 | doctor | 200 | yes | Medicine stopped. |
| /emergency/admit | 4 | doctor | 200 | yes | Patient admitted to the ward. |
| /emergency/assignbed | 1 | doctor, nurse | 200 | yes | Bed assigned. |
| /emergency/left | 1 | superadmin, admin, nurse, receptionist | 200 | yes | Recorded as left before treatment. |
| /emergency/observe | 0 | doctor, nurse | 200 | yes | Status updated. |
| /emergency/proposescale | 47 | superadmin, admin, doctor | 200 | no | Every level needs a name of its own. \| The triage scale has not been approved by a doctor of this hospital. Names and target times are start |
| /emergency/register | 3 | superadmin, admin, doctor, nurse, receptionist | 200 | no | Choose the patient. Register a new patient first when the person has no record. |
| /emergency/starttreatment | 1 | nurse | 200 | yes | Treatment started. |
| /emergency/triage | 2 | doctor, nurse | 200 | yes | Triage saved. |
| /equipment/reportfault | 1 | doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Fault reported. EQ-26002 is marked out of service until it is repaired. \| next: 11-Mar-2026 (overdue 291 days) |
| /frontoffice/addcomplaint | 4 | superadmin, admin, receptionist | 200 | yes | Complaint added. |
| /frontoffice/adddispatchreceive | 5 | superadmin, admin, receptionist | 200 | yes | Record added. |
| /frontoffice/addvisitor | 5 | superadmin, admin, receptionist | 200 | yes | Visitor log added. |
| /frontoffice/checkoutvisitor | 0 | admin | 200 | yes | Visitor checked out. |
| /frontoffice/updatecomplaintstatus | 2 | superadmin, admin, receptionist | 200 | yes | Complaint status updated. |
| /imaging/authorise | 0 | radiologist | 200 | yes | Report authorised. |
| /imaging/link | 1 | superadmin, radiologist | 200 | no | This is not a valid Study Instance UID (numbers separated by dots). |
| /imaging/move | 1 | superadmin, radiologist | 200 | no | Choose a valid value for "Step". |
| /imaging/schedule | 2 | superadmin, radiologist | 200 | yes | Examination scheduled. |
| /infectioncontrol/report | 6 | doctor, nurse | 200 | yes | Infection reported. |
| /infectioncontrol/update | 4 | doctor, nurse | 200 | yes | Case updated. |
| /integrations/addfhirclient | 25 | superadmin, admin | 200 | no | Choose at least one kind of data. \| Other programs can read data in the FHIR R4 format at http://localhost:5613/fhir. They can never change |
| /inventory/addtransaction | 6 | admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Transaction recorded. |
| /inventory/consume | 7 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | no | Choose an item. |
| /inventory/create | 12 | superadmin, admin | 200 | yes | Item added to inventory. \| 0.02 \| 15.00 |
| /inventory/edit | 12 | admin | 200 | yes | Item updated. \| 15.00 \| 4.00 |
| /ipd/create | 8 | superadmin, admin, doctor, nurse | 200 | yes | IPD admission created successfully. |
| /ipd/edit | 6 | superadmin, admin, doctor | 200 | yes | IPD admission updated successfully. |
| /lab/collectsample | 1 | admin | 200 | yes | Sample L2612270004 collected. |
| /lab/createtest | 9 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test 'Synthetic TestName' created successfully! |
| /lab/deleteresult | 0 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab result deleted successfully! |
| /lab/deletetest | 0 | superadmin, admin, doctor, lab, pathologist | 200 | yes | 'Complete Blood Count' has been ordered for patients, so their results must stay. The test was switched off instead of deleted. |
| /lab/editresult | 5 | admin, doctor, lab | 200 | yes | Lab result updated successfully! |
| /lab/edittest | 9 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test 'Complete Blood Count' updated successfully! |
| /lab/ordertest | 3 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test ordered successfully! Order #: Synthetic OrderNumber |
| /lab/rejectsample | 1 | doctor, lab | 200 | yes | Sample L2612270002 rejected – a new sample must be collected. \| Synthetic reason |
| /labdevices/save | 9 | superadmin, admin | 200 | yes | The analyser was saved. |
| /labquality/addrun | 8 | superadmin, admin, lab, pathologist | 200 | yes | Control run saved: in control. |
| /labquality/import | 1 | superadmin, admin, lab, pathologist | 200 | no | Choose the analyser's CSV file. |
| /languages/approve | 2 | doctor | 200 | no | Confirm that you read the language well and have checked every word. |
| /languages/save | 8 | superadmin, admin, doctor | 200 | yes | The languages were saved. \| The translations were made by a computer and have not been checked by a translator. Let somebody who speaks the |
| /leave/createrequest | 5 | superadmin, admin, doctor, nurse | 200 | yes | Leave request submitted successfully. |
| /leave/createtype | 4 | superadmin, admin | 200 | yes | Leave type created successfully. |
| /leave/updatestatus | 3 | superadmin, admin | 200 | no | Invalid leave request status. |
| /liveconsultation/schedule | 8 | superadmin, admin, doctor, nurse, receptionist | 200 | yes | The video consultation was planned. The patient sees it in the portal. |
| /liveconsultation/updatestatus | 1 | receptionist | 200 | yes | The status was saved. |
| /medicinereference/import | 2 | superadmin, admin, pharmacist | 200 | no | Choose a file. \| MedyxHMS brings no medicine data. The hospital imports an edition it has a licence for. The edition is used for alerts only |
| /medicinereference/link | 2 | pharmacist | 200 | no | No reference in use contains the code Synthetic code (Synthetic codeSystem). |
| /messaging/broadcast | 2 | superadmin, admin | 200 | yes | Broadcast sent to all staff. |
| /messaging/compose | 3 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Message sent. |
| /nationaldata/doctor | 1 | superadmin, admin | 200 | no | This is not a valid HPI-I. It has 16 digits, starts with 800361 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/hospital | 2 | superadmin, admin | 200 | no | This is not a valid HPI-O. It has 16 digits, starts with 800362 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/patient | 11 | receptionist | 200 | no | This is not a valid IHI. It has 16 digits, starts with 800360 and ends with a check digit. \| This is not a valid Medicare number. Enter the |
| /notifications/delete | 0 | superadmin, admin | 200 | no | Notification deleted. |
| /notifications/markallread | 0 | superadmin, admin | 200 | no | All notifications marked as read. |
| /nursing/addfluid | 4 | doctor, nurse | 200 | yes | Fluid record saved. \| Strike out \| Strike out |
| /nursing/addhandover | 5 | doctor, nurse | 200 | yes | Handover written. The nurse taking over must accept it. \| Strike out \| Strike out |
| /nursing/addplan | 4 | doctor, nurse | 200 | yes | Care plan added. \| Strike out \| Strike out |
| /nursing/addtask | 3 | doctor, nurse | 200 | yes | Task added. \| Strike out \| Strike out |
| /nursing/assign | 3 | superadmin, admin, nurse | 200 | yes | Nurse assigned. |
| /nursing/evaluateplan | 3 | doctor, nurse | 200 | yes | Evaluation saved. \| Strike out \| Strike out |
| /nursing/finishtask | 3 | doctor, nurse | 200 | yes | Task cancelled. \| Strike out \| Strike out |
| /nursing/strikefluid | 0 | doctor, nurse | 200 | yes | Entry struck out. \| Strike out \| Strike out |
| /opd/create | 10 | superadmin, admin, doctor | 200 | yes | OPD visit created successfully. |
| /opd/delete | 0 | superadmin, admin, doctor | 200 | yes | OPD visit deleted successfully. |
| /opd/edit | 5 | doctor | 200 | yes | OPD visit updated successfully. |
| /operationtheatre/addblock | 3 | superadmin, admin | 200 | no | These bookings fall in that period – reschedule or cancel them first: 27-Dec 08:00 Synthetic ProcedureName. |
| /operationtheatre/create | 9 | superadmin, admin, doctor, nurse | 200 | yes | OT booked: OT-1 on 27-Dec-2026 08:00; billing entry generated. |
| /operationtheatre/theatrecreate | 9 | superadmin, admin | 200 | yes | Theatre SYNTHETIC CODE added. |
| /operationtheatre/toggletheatre | 0 | superadmin, admin | 200 | no | OT-1 has 1 upcoming or running booking(s) – reschedule or cancel them before deactivating the theatre. |
| /operationtheatre/updatestatus | 0 | superadmin, admin, doctor, nurse | 200 | yes | OT booking set to in progress. |
| /orders/cancel | 1 | doctor, nurse | 200 | yes | Order cancelled. |
| /orders/create | 15 | doctor, nurse | 200 | yes | Order ORD-261227-00024 was placed. |
| /patient/create | 16 | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been created successfully with ID: PTN2026000005 |
| /patient/delete | 0 | superadmin | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been deleted successfully. |
| /patient/edit | 17 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been updated successfully. |
| /patient/insurancecreate | 9 | receptionist | 200 | yes | Insurance details added. |
| /patientportal/appointments/book | 22 | patient | 200 | yes | Appointment booked successfully! |
| /patientportal/dashboard/updateprofile | 14 | patient | 200 | yes | Profile updated successfully! |
| /patientportal/dashboard/uploadphoto | 1 | patient | 200 | no | Choose a JPG or PNG picture first. |
| /patientportal/documents/upload | 5 | patient | 200 | no | The document date cannot be in the future. |
| /patientportal/settings/askprivacy | 2 | patient | 200 | yes | Your request was sent. You will have an answer by 26 Jan 2027. |
| /patientportal/settings/downloadmyinformation | 0 | patient | 200 | yes |  |
| /patientportal/settings/enabletwofactor | 0 | patient | 200 | yes | Scan this QR code with Google Authenticator, Microsoft Authenticator, or Authy. |
| /patientportal/settings/signouteverywhere | 0 | patient | 200 | yes | All other devices are signed out within one minute. |
| /patientportal/settings/update | 5 | patient | 200 | yes | Settings updated successfully! |
| /patientrecords/upload | 6 | doctor, nurse, receptionist, lab, pathologist, radiologist | 200 | yes | The document date cannot be in the future. |
| /payroll/generate | 5 | superadmin, admin | 200 | no | Payroll already exists for this staff and month. |
| /payroll/markpaid | 2 | superadmin, admin | 200 | yes | Payroll marked as paid. |
| /prescription/create | 9 | superadmin, admin, doctor | 200 | yes | Prescription added to pharmacy bill RXBILL-2026-0091. |
| /prescription/createmedicine | 12 | superadmin, admin, pharmacist | 200 | yes | Medicine created successfully. |
| /prescription/delete | 0 | superadmin, admin | 200 | yes | Prescription deleted successfully. |
| /prescription/editmedicine | 12 | superadmin, admin, pharmacist | 200 | yes | Medicine updated successfully. |
| /printsettings | 6 | superadmin, admin | 200 | yes | Printer settings saved. \| The paper width (80 mm or 58 mm) is chosen on the receipt itself when you print; the last choice is remembered on |
| /privacy/answer | 2 | superadmin, admin | 200 | yes | Saved. |
| /privacy/contact | 4 | superadmin, admin | 200 | yes | Saved. |
| /privacy/copyofrecord | 0 | superadmin, admin | 200 | yes |  |
| /procurement/bill | 1 | superadmin, admin, accountant | 200 | yes | A draft purchase bill was created. Check it, then submit it for approval. \| Remove \| Remove |
| /procurement/decide | 3 | superadmin, admin, accountant | 200 | no | Somebody else must decide about your own request. |
| /procurement/order | 23 | superadmin, admin, accountant | 200 | yes | Purchase order created. |
| /procurement/requestitems | 18 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Purchase request sent for approval. |
| /procurement/transfer | 4 | superadmin, admin, accountant | 200 | yes | Stock transferred. |
| /publicsiteadmin/settings | 22 | superadmin, admin | 200 | yes |  |
| /purchasebills/addpayment | 5 | accountant | 200 | yes | Payment of 0.01 recorded – partially paid. \| Approved by admin.main on 25-Dec-2026 00:00: Approved |
| /purchasebills/create | 6 | admin, accountant, pharmacist | 200 | no | Choose an active vendor. |
| /purchasebills/receive | 0 | accountant, pharmacist | 200 | yes | Goods received – 2 stock item(s) updated. \| Approved by admin.main on 25-Dec-2026 00:00: Approved |
| /quality/reportincident | 8 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Incident INC-2026-0015 reported. Thank you – the quality team will review it. |
| /quality/updatecapa | 2 | superadmin, admin | 200 | yes | Action updated. \| Overdue \| Overdue |
| /radiology/createtest | 9 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test 'Synthetic TestName' created successfully! |
| /radiology/deleteresult | 0 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology result deleted successfully! |
| /radiology/deletetest | 0 | superadmin, admin, doctor, radiologist | 200 | yes | 'Chest X-Ray PA' has been ordered for patients, so their results must stay. The test was switched off instead of deleted. |
| /radiology/editresult | 6 | superadmin, radiologist | 200 | yes | Radiology result updated successfully! |
| /radiology/edittest | 9 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test 'Chest X-Ray PA' updated successfully! |
| /radiology/ordertest | 3 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test ordered successfully! Order #: Synthetic OrderNumber |
| /referral/create | 10 | superadmin, admin, doctor | 200 | yes | Referral saved successfully. |
| /referral/updatestatus | 1 | superadmin, admin, doctor | 200 | yes | Referral status updated. |
| /report/clonetemplate | 1 | superadmin, admin | 200 | yes | Template cloned successfully. |
| /report/createtemplate | 3 | superadmin, admin | 200 | yes | Template created successfully. |
| /report/deletetemplate | 0 | superadmin, admin | 200 | yes | Template deleted successfully. |
| /results/acknowledge | 1 | doctor | 200 | yes | Result reviewed. |
| /roster/plan | 5 | superadmin, admin | 200 | yes | 5 shift(s) planned. |
| /roster/remove | 0 | superadmin, admin | 200 | yes | Shift removed. |
| /roster/saveshift | 4 | superadmin, admin | 200 | yes | Shift saved. |
| /site/bookappointment | 12 | superadmin, admin, patient | 200 | no | The Preferred Time field is required. |
| /specialty/charge | 2 | doctor, nurse | 200 | yes | Charge added to the patient's bills. |
| /specialty/open | 3 | doctor, nurse | 200 | no | The patient was not found. \| The forms record what the team found and did. They contain no scoring, dosing or treatment advice. The service' |
| /specialty/update | 1 | doctor, nurse | 200 | yes | Next review saved. |
| /staff/create | 25 | superadmin, admin | 200 | no | User name can contain letters, numbers, dot, underscore, and hyphen only Password must contain at least one uppercase letter, one lowercase |
| /staff/edit | 23 | superadmin, admin | 200 | yes | Staff member updated successfully |
| /systemmanagement/createreport | 12 | superadmin, admin | 200 | no | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/editreport | 12 | superadmin, admin | 200 | no | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/selecttheme | 0 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Theme updated successfully. |
| /systemmanagement/setreportactive | 1 | superadmin | 200 | yes | Report R1 marked Active. |
| /systemmanagement/setreportroles | 12 | superadmin | 200 | yes | Report R1 roles updated. |
| /theatrerecords/addmember | 2 | superadmin, admin, doctor, nurse | 200 | yes | Team member added. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /tpa/create | 9 | superadmin, admin | 200 | yes | TPA provider added. |
| /tpa/createclaim | 6 | superadmin, admin, doctor, receptionist | 200 | yes | TPA claim created. |
| /tpa/edit | 9 | admin | 200 | yes | TPA provider updated. |
| /training/delete | 0 | superadmin, admin | 200 | yes | Training record deleted. |
| /vendors/create | 17 | admin, accountant | 200 | no | Enter a valid e-mail address. |
| /vendors/edit | 17 | accountant | 200 | yes | Vendor updated. |
| /vendors/toggleactive | 0 | admin, accountant | 200 | yes | CleanCare Linen & Hygiene deactivated – it can no longer be chosen for new items or purchases. |

## Empty, wrong, too long and repeated entries

## inputs.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 57 forms answer empty, too long, wrong and negative values without an error page | PASSED |
| a double click on a form without a guard of its own sends it once | PASSED |
| an ambulance needs a number of its own, when added and when changed | PASSED |

## concurrency.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| one bed: four admissions at the same moment, one patient gets it | PASSED |
| one patient: four admissions at the same moment, admitted once | PASSED |
| one time of a doctor: four bookings at the same moment, one is kept | PASSED |
| medicine: six prescriptions at the same moment, the stock is right afterwards | PASSED |
| a pharmacy bill: paid by four people at the same moment, the money is recorded once | PASSED |
| supplies: six uses at the same moment, the stock is right afterwards | PASSED |
| one ambulance: four calls at the same moment, it leaves once | PASSED |
| one theatre and time: four bookings at the same moment, one is kept | PASSED |
| two people open the same patient: the second one cannot wipe out what the first one saved | PASSED |
| one patient is registered once when the button is pressed four times | PASSED |
