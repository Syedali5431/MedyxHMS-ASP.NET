# Form test matrix

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-25. Only test copies with invented patients were used.

Every form was sent as a person would with plausible values. Two more kinds of tests belong to it:

- **Wrong values** (`inputs.js`): every form that adds something, sent empty, with 6,000 characters, with letters and impossible dates in number and date fields, and with negative or very late values. No form may answer with an error of the server.
- **The same form twice, at the same moment, or after somebody else changed the record** (`concurrency.js`, `actions.js`).

The crawler sent **222 different forms**. 167 saved something, proven by the audit log. 55 answered with a message, for example why they refused. 0 answered with a page and changed nothing that is logged, for example filters.

| Form | Fields | Roles | Answer | Saved | Message |
|---|---|---|---|---|---|
| /ambulance/create | 6 | superadmin, admin | 200 | no | This vehicle number is already registered (in this or another hospital of the group). \| This vehicle number is already registered (in this o |
| /ambulance/dispatch | 8 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Ambulance dispatched. |
| /ambulance/edit | 6 | superadmin, admin | 200 | yes | Vehicle updated. |
| /ambulance/markreturned | 0 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Ambulance marked as returned. |
| /appointment/create | 6 | superadmin, admin, doctor, receptionist | 200 | no | This doctor already has an appointment at the selected time. \| This doctor already has an appointment at the selected time. \| Patient select |
| /appointment/edit | 6 | superadmin, admin, doctor, receptionist | 200 | yes | Appointment updated successfully. |
| /appointment/updatestatus | 2 | superadmin, admin, doctor, receptionist | 200 | yes | Appointment status updated to Scheduled. |
| /attendance/checkin | 0 | superadmin, admin, doctor, nurse | 200 | yes | Check-in recorded successfully. |
| /attendance/checkout | 0 | superadmin, admin, doctor, nurse | 200 | yes | Check-out recorded successfully. |
| /attendance/markattendance | 6 | superadmin, admin | 200 | yes | Attendance saved successfully. |
| /bedflow/reserve | 3 | superadmin, admin, doctor, nurse | 200 | no | Choose the patient. |
| /bedmanagement/create | 8 | superadmin, admin, nurse | 200 | yes | Bed Synthetic RoomNumber-B04 created successfully. \| Occupied \| Occupied |
| /bedmanagement/createward | 3 | superadmin, admin, nurse | 200 | yes | Ward "Synthetic Name" created. Add beds to it with Add Beds. |
| /bedmanagement/editward | 3 | superadmin, admin, nurse | 200 | yes | Ward "' OR 1=1 --" updated. |
| /billing/checkpayment | 0 | superadmin, admin | 200 | no | The provider was asked. The list shows the result. \| refunded 125.50 \| refunded 125.50 |
| /billing/comparepayments | 4 | superadmin, admin, accountant | 200 | no | Choose the file of the provider. \| refunded 125.50 \| refunded 125.50 |
| /billing/create | 5 | superadmin, admin, receptionist, accountant | 200 | no | Choose the patient. \| Choose the patient. \| Choose the patient. |
| /billing/pay | 3 | superadmin, admin, receptionist, accountant | 200 | yes |  |
| /billing/refundpayment | 3 | superadmin, admin | 200 | no | This refund is recorded already. \| refunded 125.50 \| refunded 125.50 |
| /birthdeath/createbirth | 12 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Birth record saved. |
| /birthdeath/createdeath | 10 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Death record saved. |
| /bloodbank/issue | 6 | superadmin, admin, doctor, nurse | 200 | yes | Blood issued and billing entry created successfully. \| Blood Group Inventory |
| /bloodbank/updateinventory | 2 | superadmin, admin, doctor, nurse | 200 | yes | Inventory updated for A-. \| Blood Group Inventory |
| /certificate/createbirth | 12 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | yes | Birth certificate generated. |
| /certificate/createdeath | 10 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, radiologist | 200 | yes | Death certificate generated. |
| /certificate/generatecertificate | 5 | superadmin, admin | 200 | yes | Certificate generated successfully. |
| /certificate/generateidcard | 6 | superadmin, admin | 200 | no | There is already an entry with this number or name. |
| /chatbotadmin/refreshhelp | 0 | superadmin, admin | 200 | no | The help text was read again: 190 topics. |
| /chatbotadmin/settings | 18 | superadmin, admin | 200 | yes | Chatbot settings updated. |
| /claims/createbatch | 5 | superadmin, admin, receptionist | 200 | no | Choose claims from the list. A claim that is already in a file is not listed. \| Member No is missing, Invoice No is missing, Invoice Date is |
| /claims/import | 1 | superadmin, admin, receptionist | 200 | no | Choose the file of the insurer. \| Member No is missing, Invoice No is missing, Invoice Date is missing, no bill is linked \| Member No is mis |
| /claims/move | 2 | superadmin, admin, receptionist, accountant | 200 | yes | Claim updated. |
| /claims/saveprofile | 6 | superadmin, admin | 200 | yes | The layout was saved. \| Member No is missing, Invoice No is missing, Invoice Date is missing, no bill is linked \| Member No is missing |
| /clinicalchart/addallergy | 5 | doctor, nurse | 200 | yes | Allergy recorded. |
| /clinicalchart/addconsent | 5 | doctor, nurse | 200 | yes | Consent recorded. \| entered in error \| entered in error |
| /clinicalchart/addhistory | 3 | doctor, nurse | 200 | yes | History added. \| entered in error |
| /clinicalchart/addimmunization | 5 | doctor, nurse | 200 | yes | Immunisation recorded. \| entered in error \| entered in error |
| /clinicalchart/addnote | 3 | doctor, nurse | 200 | yes | Note saved. \| entered in error \| entered in error |
| /clinicalchart/addproblem | 5 | doctor | 200 | yes | The onset date cannot be in the future. |
| /clinicalchart/addvitals | 14 | doctor, nurse | 200 | yes | Observations saved. \| entered in error \| entered in error |
| /clinicalchart/emergencyaccess | 1 | doctor, nurse | 200 | yes | Emergency access is open for a limited time. The administrators have been informed. \| You opened this confidential chart with emergency acce |
| /clinicalchart/restrict | 1 | superadmin, admin, doctor | 200 | yes | The chart is open to clinical staff again. |
| /clinicalchart/saveform | 11 | doctor, nurse | 200 | yes | Wound care record saved. |
| /clinicalchart/strikevitals | 1 | doctor | 200 | yes | Observation struck out. |
| /clinicalchart/verifyallergy | 2 | pharmacist | 200 | yes | Verification saved. |
| /cms/clearnotificationtesthistory | 0 | superadmin, admin | 200 | yes | Only notification test history was cleared. Actual patient/staff notification records were not removed. |
| /cms/createmenuitem | 6 | superadmin, admin | 200 | yes | Menu item added. |
| /cms/createnotice | 7 | superadmin, admin | 200 | no | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/createpage | 10 | superadmin, admin | 200 | no | Slug may only contain lowercase letters, numbers, and hyphens. |
| /cms/deletemenuitem | 0 | superadmin, admin | 200 | yes | Menu item deleted. |
| /cms/deletenotice | 0 | superadmin, admin | 200 | yes | Notice deleted. |
| /cms/deletepage | 0 | admin | 200 | yes | Page deleted. \| Published pages with Show in Menu enabled are automatically shown in the public main-site navigation. |
| /cms/notificationsettings | 16 | superadmin, admin | 200 | yes | Notification settings saved. |
| /cms/sendtestemail | 1 | superadmin, admin | 200 | yes | Test email request submitted. Check inbox and SMTP logs/provider status. |
| /cms/sendtestsms | 1 | superadmin, admin | 200 | yes | Test SMS request submitted. Check logs/provider dashboard for delivery status. |
| /decisionsupport/addrule | 12 | superadmin, admin, doctor | 200 | yes | Rule saved as a draft. Test it below. It takes effect after another doctor has approved it. |
| /decisionsupport/rejectrule | 1 | doctor | 200 | yes | Version rejected. |
| /decisionsupport/switchrule | 1 | superadmin, admin, doctor | 200 | yes | Rule switched off. |
| /decisionsupport/testrule | 4 | superadmin, admin, doctor | 200 | yes | Test failed: the rule did not answer as expected. Correct the rule or the scenario. |
| /discharge/edit | 12 | superadmin, admin, doctor, nurse | 200 | yes | Draft saved. |
| /discharge/patient | 12 | superadmin, admin, doctor, nurse | 200 | yes | The patient has been discharged. Discharge report DS-2026-000067 is saved as a draft – complete it when the details are final. |
| /discharge/reopen | 0 | admin | 200 | yes | The report is a draft again and can be corrected. |
| /emergency/proposescale | 47 | superadmin, admin, doctor | 200 | no | Every level needs a name of its own. \| The triage scale has not been approved by a doctor of this hospital. Names and target times are start |
| /emergency/register | 3 | superadmin, admin, doctor, nurse, receptionist | 200 | no | Choose the patient. Register a new patient first when the person has no record. |
| /equipment/create | 17 | superadmin, admin | 200 | no | Cannot be in the future. \| Cannot be in the future. |
| /equipment/edit | 17 | superadmin, admin | 200 | yes | Equipment updated. |
| /equipment/logservice | 7 | superadmin, admin | 200 | yes | Preventive maintenance recorded. Status: In service. |
| /equipment/reportfault | 1 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Fault reported. EQ-26002 is marked out of service until it is repaired. |
| /frontoffice/addcomplaint | 4 | superadmin, admin, receptionist | 200 | yes | Complaint added. |
| /frontoffice/adddispatchreceive | 5 | superadmin, admin, receptionist | 200 | yes | Record added. |
| /frontoffice/addvisitor | 5 | superadmin, admin, receptionist | 200 | yes | Visitor log added. |
| /frontoffice/checkoutvisitor | 0 | superadmin, admin, receptionist | 200 | yes | Visitor checked out. |
| /frontoffice/updatecomplaintstatus | 2 | superadmin, admin, receptionist | 200 | yes | Complaint status updated. |
| /hospital/access | 74 | superadmin, admin | 200 | no | No changes to save. \| Staff with no hospital assigned work in the default hospital (this one). SuperAdmins can always switch to every hospit |
| /hospital/create | 9 | superadmin, admin | 200 | no | Another hospital already uses this code. |
| /hospital/edit | 9 | superadmin, admin | 200 | yes | Hospital "Main Hospital" updated. \| You are working in All hospitals. Use the hospital selector in the top bar to switch. Staff with no hosp |
| /infectioncontrol/report | 6 | doctor, nurse | 200 | yes | Infection reported. |
| /infectioncontrol/update | 4 | nurse | 200 | yes | Case updated. |
| /integrations/addfhirclient | 19 | superadmin, admin | 200 | no | Choose at least one kind of data. \| Other programs can read data in the FHIR R4 format at http://localhost:5615/fhir. They can never change |
| /integrations/savemobile | 1 | superadmin, admin | 200 | yes | The mobile app is switched off. Signed-in devices get no more data. \| Patients see their appointments, released results, prescriptions and b |
| /integrations/savepacs | 6 | superadmin, admin | 200 | no | The viewer address must be a web address that contains {StudyUid}. |
| /integrations/savesignon | 8 | superadmin | 200 | no | "Synthetic roleMap" is not a line like "group = role". Possible roles: Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, R |
| /integrations/savetelemedicine | 5 | superadmin, admin | 200 | no | The STUN server must look like stun:turn.example:3478. |
| /integrations/testpacs | 0 | superadmin, admin | 200 | no | No PACS is connected. Ask an administrator to connect it. |
| /integrations/testsignon | 0 | superadmin | 200 | no | The identity provider did not answer as expected. Check the address, and that this server can reach it. \| Staff sign in with the account of |
| /internalaudit/addfinding | 3 | superadmin | 200 | yes | Non-conformity recorded – raise a corrective action for it. |
| /internalaudit/complete | 1 | superadmin | 200 | yes | Audit IA-2026-001 completed. Open non-conformities stay tracked through their actions. \| Completed 25-Dec-2026: Synthetic summary |
| /internalaudit/create | 5 | superadmin, admin | 200 | yes | Audit IA-2026-004 planned. |
| /internalaudit/start | 0 | admin | 200 | yes | Audit started – record the findings below. |
| /inventory/addtransaction | 6 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Transaction recorded. |
| /inventory/consume | 7 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | no | Choose an item. |
| /inventory/create | 12 | superadmin, admin | 200 | yes | Item added to inventory. \| 0.04 \| 15.00 |
| /inventory/edit | 12 | superadmin, admin | 200 | yes | Item updated. \| 0.04 \| 15.00 |
| /ipd/create | 8 | superadmin, admin, doctor, nurse | 200 | yes | IPD admission created successfully. |
| /ipd/edit | 6 | superadmin, admin, doctor | 200 | yes | IPD admission updated successfully. |
| /lab/collectsample | 1 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Sample L2612250007 collected. |
| /lab/createtest | 9 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test 'Synthetic TestName' created successfully! |
| /lab/deleteresult | 0 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab result deleted successfully! |
| /lab/deletetest | 0 | superadmin, admin, doctor, lab, pathologist | 200 | no | Error deleting lab test: This entry is used by other records, so it cannot be deleted. Make it inactive instead. |
| /lab/editresult | 5 | lab | 200 | yes | Lab result updated successfully! |
| /lab/edittest | 9 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test 'Complete Blood Count' updated successfully! |
| /lab/ordertest | 3 | superadmin, admin, doctor, lab, pathologist | 200 | yes | Lab test ordered successfully! Order #: Synthetic OrderNumber |
| /lab/receivesample | 0 | superadmin, admin, doctor, pathologist | 200 | yes | Sample L2612250006 received in the lab. |
| /labdevices/linktest | 3 | superadmin, admin | 200 | yes | The code was linked. |
| /labdevices/save | 9 | superadmin, admin | 200 | yes | The analyser was saved. |
| /labdevices/unlinktest | 0 | superadmin, admin | 200 | yes | The link was removed. |
| /labdevices/upload | 2 | superadmin, admin | 200 | no | Choose a file of the analyser. |
| /labquality/addrun | 8 | superadmin, admin, lab, pathologist | 200 | yes | Control run saved: in control. |
| /labquality/import | 1 | superadmin, admin, lab, pathologist | 200 | no | Choose the analyser's CSV file. |
| /languages/approve | 2 | doctor | 200 | no | Confirm that you read the language well and have checked every word. |
| /languages/save | 8 | superadmin, admin, doctor | 200 | yes | The languages were saved. \| The translations were made by a computer and have not been checked by a translator. Let somebody who speaks the |
| /leave/createrequest | 5 | superadmin, admin, doctor, nurse | 200 | yes | Leave request submitted successfully. |
| /leave/createtype | 4 | superadmin, admin | 200 | yes | Leave type created successfully. |
| /leave/updatestatus | 3 | superadmin, admin | 200 | no | Invalid leave request status. |
| /liveconsultation/schedule | 8 | superadmin, admin, doctor, nurse, receptionist | 200 | yes | The video consultation was planned. The patient sees it in the portal. |
| /liveconsultation/updatestatus | 1 | superadmin, receptionist | 200 | yes | The status was saved. |
| /medicinereference/import | 2 | superadmin, admin, pharmacist | 200 | no | Choose a file. \| MedyxHMS brings no medicine data. The hospital imports an edition it has a licence for. The edition is used for alerts only |
| /medicinereference/link | 2 | pharmacist | 200 | no | No reference in use contains the code Synthetic code (Synthetic codeSystem). |
| /messaging/broadcast | 2 | superadmin, admin | 200 | yes | Broadcast sent to all staff. |
| /messaging/compose | 3 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Message sent. |
| /messaging/delete | 0 | superadmin, admin, doctor | 200 | yes | Message deleted. |
| /nationaldata/doctor | 1 | superadmin, admin | 200 | no | This is not a valid HPI-I. It has 16 digits, starts with 800361 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/hospital | 2 | superadmin, admin | 200 | no | This is not a valid HPI-O. It has 16 digits, starts with 800362 and ends with a check digit. \| These Australian numbers identify hospitals a |
| /nationaldata/patient | 11 | admin, receptionist | 200 | no | This is not a valid IHI. It has 16 digits, starts with 800360 and ends with a check digit. \| This is not a valid Medicare number. Enter the |
| /notifications/delete | 0 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | no | Notification deleted. |
| /notifications/markallread | 0 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist, patient | 200 | no | All notifications marked as read. |
| /nursing/addfluid | 4 | doctor, nurse | 200 | yes | Fluid record saved. \| Strike out |
| /nursing/addhandover | 5 | doctor, nurse | 200 | yes | Handover written. The nurse taking over must accept it. \| Strike out |
| /nursing/addplan | 4 | doctor, nurse | 200 | yes | Care plan added. \| Strike out |
| /nursing/addtask | 3 | doctor, nurse | 200 | yes | Task added. |
| /nursing/assign | 3 | superadmin, admin, nurse | 200 | yes | Nurse assigned. |
| /opd/create | 10 | superadmin, admin, doctor | 200 | yes | OPD visit created successfully. |
| /opd/delete | 0 | superadmin, admin, doctor | 200 | yes | OPD visit deleted successfully. |
| /opd/edit | 5 | admin | 200 | yes | OPD visit updated successfully. |
| /operationtheatre/addblock | 3 | superadmin, admin | 200 | yes | OT-1 blocked 25-Dec 21:00–25-Dec 23:00. \| Remove |
| /operationtheatre/create | 9 | superadmin, admin, doctor, nurse | 200 | yes | OT booked: OT-1 on 26-Dec-2026 08:00; billing entry generated. |
| /operationtheatre/edit | 8 | superadmin, doctor, nurse | 200 | yes | Booking updated: OT-1 on 26-Dec-2026 08:00. |
| /operationtheatre/removeblock | 0 | superadmin | 200 | yes | Block removed. |
| /operationtheatre/theatrecreate | 9 | superadmin, admin | 200 | no | Another theatre of this hospital already uses this code. |
| /operationtheatre/theatreedit | 9 | superadmin, admin | 200 | yes | Theatre OT-1 updated. \| Remove |
| /operationtheatre/toggletheatre | 0 | superadmin, admin | 200 | no | OT-1 has 1 upcoming or running booking(s) – reschedule or cancel them before deactivating the theatre. \| Remove |
| /operationtheatre/updatestatus | 0 | superadmin, admin, doctor, nurse | 200 | yes | OT booking set to completed. |
| /orders/create | 15 | doctor, nurse | 200 | yes | Order ORD-261225-00013 was placed. |
| /patient/create | 16 | superadmin, admin, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been created successfully with ID: PTN2026000009 |
| /patient/delete | 0 | superadmin | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been deleted successfully. |
| /patient/edit | 17 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Patient Synthetic FirstName Synthetic LastName has been updated successfully. |
| /patient/insurancecreate | 9 | admin, receptionist | 200 | yes | Insurance details added. |
| /patient/insurancedelete | 0 | superadmin | 200 | yes | Insurance record deleted. \| No insurance records on file. |
| /patientportal/appointments/book | 22 | patient | 200 | yes | Appointment booked successfully! |
| /patientportal/appointments/cancel | 1 | patient | 200 | yes | Appointment cancelled successfully! |
| /patientportal/dashboard/updateprofile | 14 | patient | 200 | yes | Profile updated successfully! |
| /patientportal/dashboard/uploadphoto | 1 | patient | 200 | no | Choose a JPG or PNG picture first. |
| /patientportal/documents/upload | 5 | patient | 200 | no | The document date cannot be in the future. |
| /patientportal/settings/askprivacy | 2 | patient | 200 | yes | Your request was sent. You will have an answer by 24 Jan 2027. |
| /patientportal/settings/downloadmyinformation | 0 | patient | 200 | yes |  |
| /patientportal/settings/enabletwofactor | 0 | patient | 200 | yes | Scan this QR code with Google Authenticator, Microsoft Authenticator, or Authy. |
| /patientportal/settings/signouteverywhere | 0 | patient | 200 | yes | All other devices are signed out within one minute. |
| /patientportal/settings/update | 5 | patient | 200 | yes | Settings updated successfully! |
| /patientrecords/upload | 6 | superadmin, admin, doctor, nurse, receptionist, lab, pathologist, radiologist | 200 | yes | The document date cannot be in the future. |
| /payroll/generate | 5 | superadmin, admin | 200 | no | Payroll already exists for this staff and month. |
| /payroll/markpaid | 2 | superadmin, admin | 200 | yes | Payroll marked as paid. |
| /prescription/create | 9 | superadmin, admin, doctor | 200 | yes | Prescription added to pharmacy bill RXBILL-2026-0091. |
| /prescription/createmedicine | 12 | superadmin, admin, pharmacist | 200 | yes | Medicine created successfully. |
| /prescription/delete | 0 | superadmin, admin | 200 | yes | Prescription deleted successfully. |
| /prescription/editmedicine | 12 | superadmin, admin, pharmacist | 200 | yes | Medicine updated successfully. |
| /prescription/paybill | 2 | pharmacist | 200 | yes | Payment recorded on pharmacy bill RXBILL-2026-0098. |
| /printsettings | 6 | superadmin, admin | 200 | yes | Printer settings saved. \| The paper width (80 mm or 58 mm) is chosen on the receipt itself when you print; the last choice is remembered on |
| /privacy/breach | 12 | superadmin, admin | 200 | yes | Saved. |
| /privacy/contact | 4 | superadmin, admin | 200 | yes | Saved. |
| /procurement/bill | 1 | superadmin, admin | 200 | yes | A draft purchase bill was created. Check it, then submit it for approval. \| Remove \| Remove |
| /procurement/cancelorder | 1 | superadmin | 200 | yes | Purchase order cancelled. |
| /procurement/decide | 3 | superadmin, admin | 200 | no | Somebody else must decide about your own request. |
| /procurement/order | 23 | superadmin, admin, accountant | 200 | yes | Purchase order created. |
| /procurement/requestitems | 18 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Purchase request sent for approval. |
| /procurement/transfer | 4 | superadmin, admin, accountant | 200 | yes | Stock transferred. |
| /publicsiteadmin/settings | 22 | superadmin, admin | 200 | yes |  |
| /purchasebills/addline | 7 | superadmin | 200 | yes | Item added. \| Remove \| Remove |
| /purchasebills/addpayment | 5 | admin | 200 | yes | Payment of 0.01 recorded – partially paid. \| Approved by admin.main on 23-Dec-2026 00:00: Approved |
| /purchasebills/cancel | 1 | superadmin | 200 | yes | PB-261225-00108 cancelled. \| Cancelled: Synthetic reason |
| /purchasebills/create | 6 | superadmin, admin, accountant, pharmacist | 200 | no | Choose an active vendor. |
| /purchasebills/removeline | 0 | superadmin | 200 | yes | Item removed. \| Remove \| Remove |
| /purchasebills/submit | 0 | superadmin | 200 | no | The vendor is inactive. \| Remove \| Remove |
| /quality/addcapa | 4 | superadmin, admin | 200 | yes | Corrective action assigned to Arif Shaikh. |
| /quality/closeincident | 1 | superadmin, admin | 200 | no | 1 action(s) are not verified yet. Verify all corrective/preventive actions before closing. |
| /quality/reportincident | 8 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Incident INC-2026-0014 reported. Thank you – the quality team will review it. |
| /quality/updatecapa | 2 | superadmin, admin | 200 | yes | Action updated. \| Overdue \| Overdue |
| /quality/updateinvestigation | 2 | superadmin, admin | 200 | yes | Investigation updated. |
| /qualitydocuments/create | 7 | superadmin, admin | 200 | no | Please choose the document file. |
| /radiology/createtest | 9 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test 'Synthetic TestName' created successfully! |
| /radiology/deleteresult | 0 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology result deleted successfully! |
| /radiology/deletetest | 0 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test 'Echocardiogram' deleted successfully! |
| /radiology/edittest | 9 | radiologist | 200 | yes | Radiology test 'Chest X-Ray PA' updated successfully! |
| /radiology/ordertest | 3 | superadmin, admin, doctor, radiologist | 200 | yes | Radiology test ordered successfully! Order #: Synthetic OrderNumber |
| /referral/create | 10 | superadmin, admin, doctor | 200 | yes | Referral saved successfully. |
| /referral/updatestatus | 1 | superadmin, admin, doctor | 200 | yes | Referral status updated. |
| /report/clonetemplate | 1 | superadmin, admin | 200 | yes | Template cloned successfully. |
| /report/createtemplate | 3 | superadmin, admin | 200 | yes | Template created successfully. |
| /report/deletetemplate | 0 | superadmin, admin | 200 | yes | Template deleted successfully. |
| /report/removefield | 0 | admin | 200 | yes | Field removed. |
| /roster/plan | 5 | superadmin, admin | 200 | yes | 1 shift(s) planned. \| Not planned – 22 Dec: already on the Morning shift of 22 Dec; 23 Dec: already on the Morning shift of 23 Dec; 24 Dec: |
| /roster/remove | 0 | superadmin, admin | 200 | yes | Shift removed. |
| /roster/saveshift | 4 | superadmin, admin | 200 | yes | Shift saved. |
| /site/bookappointment | 12 | superadmin, admin, patient | 200 | no | The Preferred Time field is required. |
| /specialty/open | 3 | doctor, nurse | 200 | no | The patient was not found. \| The forms record what the team found and did. They contain no scoring, dosing or treatment advice. The service' |
| /staff/bulk | 47 | superadmin, admin | 200 | no | Select at least one person and what should change. |
| /staff/create | 25 | superadmin, admin | 200 | no | User name can contain letters, numbers, dot, underscore, and hyphen only Password must contain at least one uppercase letter, one lowercase |
| /staff/edit | 23 | superadmin, admin | 200 | yes | Staff member updated successfully |
| /systemmanagement/createreport | 12 | superadmin, admin | 200 | no | Add at least one field before saving the report. \| Add at least one field before saving the report. \| Add at least one field before saving t |
| /systemmanagement/editreport | 12 | superadmin, admin | 200 | yes | Report "Birth Certificate" updated successfully. |
| /systemmanagement/selecttheme | 0 | superadmin, admin, doctor, nurse, receptionist, accountant, pharmacist, lab, pathologist, radiologist | 200 | yes | Theme updated successfully. |
| /systemmanagement/setreportactive | 1 | superadmin | 200 | yes | Report R1 marked Active. |
| /systemmanagement/setreportroles | 12 | superadmin | 200 | yes | Report R1 roles updated. |
| /theatrerecords/addmember | 2 | superadmin, doctor, nurse | 200 | no | The operation is closed. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /theatrerecords/removemember | 0 | superadmin, doctor, nurse | 200 | no | The operation is closed. \| No consent for surgery is recorded. Record it on the patient's chart. \| Remove |
| /tpa/create | 9 | superadmin, admin | 200 | yes | TPA provider added. |
| /tpa/createclaim | 6 | superadmin, admin, doctor, receptionist | 200 | yes | TPA claim created. |
| /tpa/edit | 9 | superadmin, admin | 200 | yes | TPA provider updated. |
| /training/create | 9 | superadmin, admin | 200 | yes | Training record added for Arif Shaikh. |
| /training/delete | 0 | superadmin, admin | 200 | yes | Training record deleted. |
| /vendors/create | 17 | superadmin, admin, accountant | 200 | no | Enter a valid e-mail address. |
| /vendors/edit | 17 | superadmin, admin, accountant | 200 | yes | Vendor updated. |
| /vendors/toggleactive | 0 | superadmin, admin, accountant | 200 | yes | Medi-Surge Supplies deactivated – it can no longer be chosen for new items or purchases. |

## Empty, wrong, too long and repeated entries

## inputs.js: 3 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 69 forms answer empty, too long, wrong and negative values without an error page | PASSED |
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
