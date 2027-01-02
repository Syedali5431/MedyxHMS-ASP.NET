# MedyxHMS page directory

> Generated from the code with `node tests/browser/guides/reference.js`. Change the code or the generator, not this file.

376 pages, read from the running application while signed in as each role (`tests/browser/build-help-index.js`). Pages that only act, print or download are listed in [Function_List.md](reference/Function_List.md). Public pages start with `/Site` and the mobile interface with `/api/v1` and `/api/v2` (see [MOBILE-API-COMPATIBILITY.md](design/MOBILE-API-COMPATIBILITY.md)).

## Account

### My Profile

- **Address:** `/Account/Profile`
- **In the menu of:** opened from another page
- **Fields:** Profile image \*, First name \*, Last name \*, Phone, Gender, Date of birth, Address, City, Emergency contact, Emergency contact phone, About me, Enter password for new recovery codes \*, Enter password to disable MFA \*
- **Buttons:** Upload picture, Save changes, New recovery codes, Disable MFA, Enable MFA

## Accounts Approval

### Accounts Approval

- **Address:** `/AccountsApproval`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Pending
- **Buttons:** Password Management, Filter
- **Table columns:** NAME, EMAIL, EMPLOYEE ID, ROLE, STATUS, REQUESTED, APPROVED BY, NOTES, ACTIONS

### Password Management

- **Address:** `/AccountsApproval/Passwords`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Search by name, email, employee ID
- **Buttons:** Accounts Approval, Search, Reset Password
- **Table columns:** NAME, EMAIL, EMPLOYEE ID, ROLES, STATUS, ACTION

### Reset User Password

- **Address:** `/AccountsApproval/ResetPassword`
- **In the menu of:** opened from another page
- **Fields:** New password \*, Confirm password \*
- **Buttons:** Cancel, Update Password

## Ambulance

### Ambulance Management

- **Address:** `/Ambulance`
- **In the menu of:** All staff
- **Buttons:** Dispatches, Add Vehicle, Edit, Dispatch Ambulance

### Add Ambulance Vehicle

- **Address:** `/Ambulance/Create`
- **In the menu of:** opened from another page
- **Fields:** Vehicle Number \*, Model, Status, Driver Name, Driver Contact, Notes
- **Buttons:** Save, Cancel

### Dispatch Ambulance

- **Address:** `/Ambulance/Dispatch`
- **In the menu of:** All staff
- **Fields:** Vehicle \*, Patient (optional), Patient Name (if external), Contact Number \*, Pickup Address \*, Purpose, Charges (optional), Notes
- **Buttons:** Dispatch, Cancel

### Ambulance Dispatches

- **Address:** `/Ambulance/Dispatches`
- **In the menu of:** All staff
- **Fields:** From, To, Vehicle
- **Buttons:** Vehicles, New Dispatch, Filter, Clear, Mark Returned
- **Table columns:** VEHICLE, PATIENT, PICKUP ADDRESS, PURPOSE, DISPATCHED, STATUS, ACTION

### Edit Vehicle

- **Address:** `/Ambulance/Edit`
- **In the menu of:** opened from another page
- **Fields:** Vehicle Number, Model, Status, Driver Name, Driver Contact, Notes
- **Buttons:** Update, Cancel

## Appointment

### Appointment Management

- **Address:** `/Appointment`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Search, Status, Date, Doctor
- **Buttons:** Schedule Appointment, Calendar View, Dashboard, Filter, Export CSV, Export PDF, View Details, Update Status, Edit Appointment, Close, Cancel, Delete Appointment
- **Table columns:** PATIENT, DOCTOR, DATE & TIME, TYPE, STATUS, ACTIONS

### Appointment Calendar

- **Address:** `/Appointment/Calendar`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** View Type, Doctor Filter, Status Filter
- **Buttons:** Schedule Appointment, List View, Dashboard, Today, Previous week, Next week, today, month, week, day, Close

### Schedule Appointment

- **Address:** `/Appointment/Create`
- **In the menu of:** SuperAdmin, Admin, Doctor, Receptionist
- **Fields:** Search Patient, Doctor \*, Appointment Type \*, Appointment Date \*, Appointment Time \*, Symptoms, Notes
- **Buttons:** Back to Appointments, Search, Schedule Appointment, Cancel, View All Appointments, Calendar View, Dashboard

### Appointment Dashboard

- **Address:** `/Appointment/Dashboard`
- **In the menu of:** opened from another page
- **Buttons:** Schedule Appointment, List View, Calendar View
- **Table columns:** DOCTOR, SPECIALIZATION, TOTAL APPOINTMENTS, COMPLETED, COMPLETION RATE, AVERAGE WAIT TIME, NO-SHOW RATE, TIME, ACTION, PATIENT, DETAILS, USER

### Appointment Details

- **Address:** `/Appointment/Details`
- **In the menu of:** opened from another page
- **Buttons:** Update Status, Edit Details, Print Slip, Back to Appointments, View Patient, New Appointment, View Full Profile, Offer This Time to the Waiting List

### Edit Appointment

- **Address:** `/Appointment/Edit`
- **In the menu of:** opened from another page
- **Fields:** Doctor \*, Appointment Type \*, Appointment Date \*, Appointment Time \*, Symptoms, Notes
- **Buttons:** View Details, Back to Appointments, Update Appointment, Cancel, Update Status, New Appointment

### Update Appointment Status

- **Address:** `/Appointment/UpdateStatus`
- **In the menu of:** opened from another page
- **Fields:** Select New Status, Status Update Notes \*
- **Buttons:** View Details, Back to Appointments, Update Status, Cancel, Edit Details, New Appointment

## Attendance

### Staff Attendance

- **Address:** `/Attendance`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Date, Staff, Status, Check-In, Check-Out, Notes
- **Buttons:** Self Check-In, Self Check-Out, Apply, Reset, Save Attendance
- **Table columns:** STAFF, DATE, STATUS, CHECK-IN, CHECK-OUT, NOTES

## Audit

### Audit Logs

- **Address:** `/Audit`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Start Date, End Date, Entity, User Id
- **Buttons:** CSV, Apply, Reset, View
- **Table columns:** TIME, USER, ACTION, ENTITY, ENTITY ID, IP, DETAILS

### Audit Log Details

- **Address:** `/Audit/Details`
- **In the menu of:** opened from another page
- **Buttons:** Back to Audit Logs

### User Action Logs

- **Address:** `/Audit/UserActions`
- **In the menu of:** SuperAdmin
- **Fields:** User Id, Start Date, End Date
- **Buttons:** Back to Audit Logs, Apply, Reset
- **Table columns:** TIME, USER ID, ACTION TYPE, STATUS, IP, DETAILS

## Bed Flow

### Bed Reservations and History

- **Address:** `/BedFlow`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Find a patient, Bed \*, Keep until \*, Reason \*
- **Buttons:** Reserve, Free beds ahead
- **Table columns:** WARD, BEDS, OCCUPIED, FREE, RESERVED, CLEANING, OUT OF USE, OCCUPANCY

### Free Beds Ahead

- **Address:** `/BedFlow/Forecast`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Patient \*, Ward \*, Day \*, Nights \*, Reason \*, Expected day \*, What the discharge waits for
- **Buttons:** 7 days, 14 days, 28 days, Reservations, Plan, Arrived, Cancel, Save
- **Table columns:** WARD, BEDS, NO DAY ENTERED, DAY HAS PASSED, EXPECTED TO GO HOME

## Bed Management

### Bed Management

- **Address:** `/BedManagement`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist
- **Fields:** Block Name, Floor No, Ward Name, Room Number, Select Patient, Target Bed (Available only) \*
- **Buttons:** Refresh, Wards, Add Beds, Clear Filters, Cancel, Mark Occupied, Confirm Release, Transfer
- **Table columns:** BLOCK, FLOOR, WARD, ROOM NO., TOTAL BEDS, AVAILABLE, OCCUPIED, CLEANING, MAINT./BLOCKED

### Add New Bed

- **Address:** `/BedManagement/Create`
- **In the menu of:** SuperAdmin, Admin, Nurse
- **Fields:** Ward \*, Block Name \*, Floor No \*, Room Number \*, Number of Beds to Add \*, Bed Type \*, Daily Charges \*, Active
- **Buttons:** Back to Beds, Create Beds, Cancel

### Add Ward

- **Address:** `/BedManagement/CreateWard`
- **In the menu of:** opened from another page
- **Fields:** Ward name \*, Description, Active
- **Buttons:** Save, Cancel

### Edit Ward

- **Address:** `/BedManagement/EditWard`
- **In the menu of:** opened from another page
- **Fields:** Ward name \*, Description, Active
- **Buttons:** Save, Cancel

### Wards

- **Address:** `/BedManagement/Wards`
- **In the menu of:** opened from another page
- **Buttons:** Beds, Add Ward, Edit
- **Table columns:** WARD, DESCRIPTION, BEDS, OCCUPIED, STATUS

## Billing

### Billing Overview

- **Address:** `/Billing`
- **In the menu of:** SuperAdmin, Admin, Receptionist, Accountant
- **Fields:** Filter Status
- **Buttons:** Create Bill, Export CSV, Export PDF, Apply Filter, View, Thermal receipt, Download Receipt PDF, Pay
- **Table columns:** BILL #, PATIENT, DATE, TOTAL, PAID, STATUS, DUE

### Create Bill

- **Address:** `/Billing/Create`
- **In the menu of:** SuperAdmin, Admin, Receptionist, Accountant
- **Fields:** Patient, Bill date \*, Due date, Appointment ID, Notes
- **Buttons:** Add Item, Create Bill

### Bill Details

- **Address:** `/Billing/Details`
- **In the menu of:** opened from another page
- **Buttons:** Thermal Receipt, Download Invoice, Pay online, Pay Bill
- **Table columns:** DESCRIPTION, QUANTITY, UNIT PRICE, TOTAL

### Online Payments

- **Address:** `/Billing/OnlinePayments`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** From, To, Amount \*, Refund number at the provider \*, Reason for the refund \*, Provider, CSV file \*
- **Buttons:** Show, Ask the provider, Record refund, Compare
- **Table columns:** STARTED, PAYMENT, BILL, PATIENT, AMOUNT, STATUS

### Pay Bill

- **Address:** `/Billing/Pay`
- **In the menu of:** opened from another page
- **Fields:** Bill Number, Patient Name, Bill Amount, Pending Amount, Amount \*, Payment method \*, Notes
- **Buttons:** Pay Now

### Charges for Tests

- **Address:** `/Billing/TestCharges`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** From, To, Price \*, Reason \*, How the money was given back
- **Buttons:** Show, Switch off, Put on the bill, Do not charge, I have given the money back, Take off
- **Table columns:** ORDERED, TEST, PATIENT, PRICE, STATUS, BILL

## Birth Death

### Birth Records

- **Address:** `/BirthDeath`
- **In the menu of:** All staff
- **Buttons:** Death Records, New Birth Record, View
- **Table columns:** CERT #, BABY NAME, GENDER, DATE OF BIRTH, WEIGHT (KG), MOTHER, DELIVERY TYPE, DOCTOR, CERT ISSUED

### Birth Record

- **Address:** `/BirthDeath/BirthDetails`
- **In the menu of:** opened from another page
- **Buttons:** Birth Records, Print

### New Birth Record

- **Address:** `/BirthDeath/CreateBirth`
- **In the menu of:** All staff
- **Fields:** Baby Name \*, Gender \*, Weight (kg) \*, Date of Birth \*, Time of Birth, Mother's Name \*, Father's Name, Guardian Contact, Delivery Type, Attending Doctor, Yes, issue certificate, Notes
- **Buttons:** Save Birth Record, Cancel

### New Death Record

- **Address:** `/BirthDeath/CreateDeath`
- **In the menu of:** All staff
- **Fields:** Patient Name \*, Gender, Date of Death \*, Time of Death, Cause of Death \*, Attending Doctor, Next of Kin Name, Next of Kin Contact, Yes, issue death certificate, Notes
- **Buttons:** Save Death Record, Cancel

### Death Record

- **Address:** `/BirthDeath/DeathDetails`
- **In the menu of:** opened from another page
- **Buttons:** Death Records, Print

### Death Records

- **Address:** `/BirthDeath/Deaths`
- **In the menu of:** All staff
- **Buttons:** Birth Records, New Death Record, View
- **Table columns:** CERT #, PATIENT NAME, GENDER, DATE OF DEATH, CAUSE OF DEATH, ATTENDING DOCTOR, NEXT OF KIN, CERT ISSUED

## Blood Bank

### Blood Bank

- **Address:** `/BloodBank`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** All Blood Groups, Units available, Minimum level
- **Buttons:** Bags, Blood groups and cross-match, Transfusions, Issue Blood, Save
- **Table columns:** BLOOD GROUP, UNITS AVAILABLE, RESERVED, MINIMUM LEVEL, LAST UPDATED, UPDATE, DATE, PATIENT, GROUP, UNITS, CROSS MATCH, BILL

### Issue Blood

- **Address:** `/BloodBank/Issue`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** Find a patient
- **Buttons:** Back

### Blood Groups and Cross-match

- **Address:** `/BloodBank/Tests`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** Find a patient, Reason for withdrawing \*
- **Buttons:** Withdraw
- **Table columns:** PATIENT, SAMPLE, GROUP, ANTIBODIES, STATUS, TESTED, BAG, RESULT, VALID UNTIL

### Transfusions

- **Address:** `/BloodBank/Transfusions`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** Severity \*, Signs \*, Action taken \*, Noticed at \*
- **Buttons:** Issue Blood, Report
- **Table columns:** PATIENT, BAG, STATUS, COURSE, NEXT STEP, NOTICED, REACTION

### Blood Bags

- **Address:** `/BloodBank/Units`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** Bag number \*, Blood group \*, Component, Volume (ml), Use by \*, Source, for example the blood service, This unit is in the counted stock already, Status, Reason for discarding bag DEMO-1-1 \*, Reason for discarding bag DEMO-2-1 \*, Reason for discarding bag DEMO-3-1 \*, Reason for discarding bag DEMO-4-1 \*, Reason for discarding bag DEMO-5-1 \*, Reason for discarding bag DEMO-6-1 \*, Reason for discarding bag DEMO-7-1 \*, Reason for discarding bag DEMO-8-1 \*, Reason for discarding bag DEMO-1-2 \*, Reason for discarding bag DEMO-2-2 \*, Reason for discarding bag DEMO-3-2 \*, Reason for discarding bag DEMO-4-2 \*, Reason for discarding bag DEMO-5-2 \*, Reason for discarding bag DEMO-6-2 \*, Reason for discarding bag DEMO-7-2 \*, Reason for discarding bag DEMO-8-2 \*, Reason for discarding bag DEMO-1-3 \*, Reason for discarding bag DEMO-2-3 \*, Reason for discarding bag DEMO-3-3 \*, Reason for discarding bag DEMO-4-3 \*, Reason for discarding bag DEMO-5-3 \*, Reason for discarding bag DEMO-6-3 \*, Reason for discarding bag DEMO-7-3 \*, Reason for discarding bag DEMO-8-3 \*, Reason for discarding bag DEMO-1-4 \*, Reason for discarding bag DEMO-2-4 \*, Reason for discarding bag DEMO-3-4 \*, Reason for discarding bag DEMO-4-4 \*, Reason for discarding bag DEMO-5-4 \*, Reason for discarding bag DEMO-6-4 \*, Reason for discarding bag DEMO-7-4 \*, Reason for discarding bag DEMO-8-4 \*
- **Buttons:** Stock, Add bag, Discard
- **Table columns:** BAG, GROUP, COMPONENT, USE BY, STATUS, RECEIVED, ACTIONS

## Care Decisions

### Care Decisions

- **Address:** `/CareDecisions`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist
- **Fields:** Find a patient, Ward
- **Buttons:** Show
- **Table columns:** BED, PATIENT, RESUSCITATION, TREATMENT, NEXT REVIEW, DOCTOR

### Care Decisions of a Patient

- **Address:** `/CareDecisions/Patient`
- **In the menu of:** opened from another page
- **Fields:** Reason for withdrawing \*, Resuscitation \*, Treatment \*, What is given and what is not, Reason \*, Discussed with \*, Next review, Who was there and what was said, Kind, Signed on, Name of the person, Relationship, Phone, What it says, Where the original is kept
- **Buttons:** Chart, Ward list, Withdraw, Save decision, Save, Add to the plan

## Certificate

### Certificates and ID Cards

- **Address:** `/Certificate`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist
- **Fields:** Staff
- **Buttons:** Generate Certificate, Generate ID Card, Apply, Reset
- **Table columns:** STAFF, TYPE, TITLE, ISSUE DATE, CARD NUMBER, STATUS

### Birth Certificate Management

- **Address:** `/Certificate/Birth`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist
- **Fields:** Baby Name \*, Gender \*, Weight (kg) \*, Date of Birth \*, Time of Birth, Mother's Name \*, Father's Name, Guardian Contact, Delivery Type, Attending Doctor, Yes, issue certificate, Notes
- **Buttons:** New Birth Certificate, Close, Save Birth Record, Cancel

### Death Certificate Management

- **Address:** `/Certificate/Death`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Radiologist
- **Fields:** Patient Name \*, Gender, Date of Death \*, Time of Death, Cause of Death \*, Attending Doctor, Next of Kin Name, Next of Kin Contact, Yes, issue death certificate, Notes
- **Buttons:** New Death Certificate, Close, Save Death Record, Cancel

### Generate Certificate

- **Address:** `/Certificate/GenerateCertificate`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Staff \*, Type \*, Issue Date \*, Title \*, Content
- **Buttons:** Back, Generate

### Generate ID Card

- **Address:** `/Certificate/GenerateIdCard`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Staff \*, Card Number, Issue Date \*, Expiry Date, Status, Notes
- **Buttons:** Back, Generate ID Card

## Chatbot Admin

### Chatbot Analytics

- **Address:** `/ChatbotAdmin/Analytics`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Window (days)
- **Buttons:** Refresh
- **Table columns:** CATEGORY, COUNT

### Chatbot Escalations

- **Address:** `/ChatbotAdmin/Escalations`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Status
- **Buttons:** Filter

### Help Assistant Settings

- **Address:** `/ChatbotAdmin/Settings`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Assistant is on, Offer "Ask a person", Answer in other languages (needs the model), Enabled For Patients, Enabled For Staff, Enabled For Admins, Model, Temperature \*, Max Tokens \*, Certainty needed (0 to 1) \*, Hourly Usage Limit \*, Languages (codes, with commas), Default Language, Transcript Retention (days) \*, Event Log Retention (days) \*, Remove numbers, emails and phone numbers, Redaction Level, Delete Data When Consent Is Revoked
- **Buttons:** Read help again, Save Settings

## Claims

### Insurance Claims

- **Address:** `/Claims`
- **In the menu of:** SuperAdmin, Admin, Receptionist, Accountant
- **Buttons:** New claim
- **Table columns:** CLAIM, PATIENT, INSURER, DATE, CLAIMED, APPROVED, SETTLED, STATUS

### Claim C707529D

- **Address:** `/Claims/Details`
- **In the menu of:** opened from another page
- **Buttons:** All claims, Put the settlement on the bill

### Files for Insurers

- **Address:** `/Claims/Exchange`
- **In the menu of:** SuperAdmin, Admin, Receptionist, Accountant
- **Fields:** Insurer, Note
- **Buttons:** Show, Download, I have sent it, Withdraw, Put on the bill
- **Table columns:** CLAIM, INSURER, PATIENT, APPROVED, SETTLED, QUESTION

## Clinical Chart

### Patient Charts

- **Address:** `/ClinicalChart`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist
- **Fields:** Find a patient
- **Table columns:** PATIENT, WARD AND BED, DOCTOR, ADMITTED, DIAGNOSIS

### Emergency Access Review

- **Address:** `/ClinicalChart/AccessReview`
- **In the menu of:** SuperAdmin, Admin
- **Table columns:** WHEN, WHO, PATIENT, REASON, REVIEW

### Chart

- **Address:** `/ClinicalChart/Chart`
- **In the menu of:** opened from another page
- **Fields:** Substance \*, Type, Reaction, Responsible clinician, Severity, Category, Description \*, When, Vaccine \*, Dose, Given on \*, Batch, Next dose due, Time taken \*, Temperature (°C), Pulse (/min), Respirations (/min), Systolic BP, Diastolic BP, Oxygen saturation (%), On oxygen, Consciousness, Pain (0-10), Glucose (mmol/L), Weight (kg), Height (cm), Notes, Note type, Title \*, Note \*, Consent for, Decision, Given by, if not the patient, Details, Valid until
- **Buttons:** Chart, Medication chart, Documents, Open to all clinical staff, Overview, History, Medicines, Vital signs, Notes and forms, Orders, Results, Visits and referrals, Consent, New order, Add to the list, Add, Add history, Save observations, Save note, Record consent, Growth, Prepare a draft, Care decisions, Dose check
- **Table columns:** Vaccine, Dose, Given, Batch, Next due, Medicine, How often, From, Prescriber, Status, Instructions, Date, Bill, Time, Observations, Notes, Recorded by, Order, What, Priority, Ordered, Test, Result, Normal range, Comment

### Nursing admission assessment

- **Address:** `/ClinicalChart/Form?key=nursing-admission`
- **In the menu of:** opened from another page
- **Fields:** Reason for admission in the patient's words \*, Mobility \*, Washing and dressing \*, Eating and drinking \*, Continence \*, Communication, Skin condition on arrival \*, Falls risk: tool used and score, Pressure injury risk: tool used and score, Valuables and belongings, Expected needs at discharge
- **Buttons:** Chart, Save form, Cancel

### Daily nursing assessment

- **Address:** `/ClinicalChart/Form?key=nursing-daily`
- **In the menu of:** opened from another page
- **Fields:** General condition \*, Breathing, Circulation, Skin and pressure areas, Nutrition and fluids, Elimination, Pain and comfort, Lines, drains and devices, Concerns to pass on
- **Buttons:** Chart, Save form, Cancel

### Anaesthesia record

- **Address:** `/ClinicalChart/Form?key=ot-anaesthesia`
- **In the menu of:** opened from another page
- **Fields:** Type of anaesthesia \*, Anaesthetist \*, Started \*, Ended, Medicines given, with doses and times \*, Airway management, Monitoring and readings, Fluids and blood products, Events and problems
- **Buttons:** Chart, Save form, Cancel

### Surgical safety checklist

- **Address:** `/ClinicalChart/Form?key=ot-checklist`
- **In the menu of:** opened from another page
- **Fields:** SIGN IN – identity, site, procedure and consent confirmed \*, SIGN IN – site marked or not applicable \*, SIGN IN – anaesthesia equipment and medicines checked \*, SIGN IN – allergies known to the team \*, SIGN IN – airway risk considered \*, SIGN IN – blood loss risk considered \*, TIME OUT – team members introduced by name and role \*, TIME OUT – patient, site and procedure confirmed \*, TIME OUT – antibiotic prophylaxis considered \*, TIME OUT – critical steps and concerns discussed \*, TIME OUT – essential imaging displayed or not applicable \*, SIGN OUT – procedure recorded \*, SIGN OUT – instrument, sponge and needle counts correct \*, SIGN OUT – specimens labelled or none \*, SIGN OUT – recovery concerns discussed \*, Any item answered No: what was done
- **Buttons:** Chart, Save form, Cancel

### Pre-operative assessment

- **Address:** `/ClinicalChart/Form?key=ot-preop`
- **In the menu of:** opened from another page
- **Fields:** Relevant history \*, Current medicines (including blood thinners) \*, Allergies confirmed with the patient \*, Examination findings, Investigations reviewed, ASA grade given by the anaesthetist, Fasting since, Signed consent in the record \*, Operation site marked \*, Outcome \*, Plan and notes
- **Buttons:** Chart, Save form, Cancel

### Surgical procedure record

- **Address:** `/ClinicalChart/Form?key=ot-procedure`
- **In the menu of:** opened from another page
- **Fields:** Procedure performed \*, Surgeon \*, Incision, Closure, Findings \*, What was done \*, Estimated blood loss (ml), Implants (type, size, lot number), Specimens sent, Complications, Instructions after the operation \*
- **Buttons:** Chart, Save form, Cancel

### Recovery room record

- **Address:** `/ClinicalChart/Form?key=ot-recovery`
- **In the menu of:** opened from another page
- **Fields:** Arrived in recovery \*, Consciousness on arrival \*, Airway and oxygen \*, Pain (0-10), Nausea or vomiting, Wound and drains, Treatment given in recovery, Left recovery, Handed over to, Notes
- **Buttons:** Chart, Save form, Cancel

### Wound care record

- **Address:** `/ClinicalChart/Form?key=wound-care`
- **In the menu of:** opened from another page
- **Fields:** Where on the body \*, Type of wound \*, Length (cm), Width (cm), Depth (cm), Appearance of wound bed and edges \*, Exudate \*, Signs of infection seen \*, Dressing used \*, Next dressing change, Notes
- **Buttons:** Chart, Save form, Cancel

### Completed form

- **Address:** `/ClinicalChart/FormEntry`
- **In the menu of:** opened from another page
- **Buttons:** Chart, Print, Change

### Clinical Note

- **Address:** `/ClinicalChart/Note`
- **In the menu of:** opened from another page
- **Fields:** Title \*
- **Buttons:** Chart, Save new version

## Cms

### CMS Pages

- **Address:** `/Cms`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** All Statuses, Search title or slug
- **Buttons:** Export CSV, Export PDF, + New Page, Filter, Clear, Edit, View, Delete, Manage Notices, Manage Menu, Appointment Requests
- **Table columns:** TITLE, SLUG, STATUS, IN MENU, ORDER, CREATED, ACTIONS

### Public Appointment Requests

- **Address:** `/Cms/AppointmentRequests`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** All Statuses, Patient, phone, or doctor, Duplicates only
- **Buttons:** Filter, Clear, Export CSV, Export PDF, Manage Pages, Manage Notices
- **Table columns:** #, PATIENT, PATIENT ID, PHONE, DOCTOR, PREF. DATE, PREF. TIME, STATUS, SUBMITTED, DUPLICATES, ACTION

### Add Menu Item

- **Address:** `/Cms/CreateMenuItem`
- **In the menu of:** opened from another page
- **Fields:** Label \*, Link to CMS Page, URL (override or custom external link), Sort order \*, Active, New Tab
- **Buttons:** Add Item, Cancel

### Create Notice

- **Address:** `/Cms/CreateNotice`
- **In the menu of:** opened from another page
- **Fields:** Title \*, Slug (URL identifier) \*, Type \*, Published At, Summary (shown in listing cards), Content (HTML), Active (visible on public site)
- **Buttons:** Create Notice, Cancel

### Create Page

- **Address:** `/Cms/CreatePage`
- **In the menu of:** opened from another page
- **Fields:** Page Title \*, Slug (URL identifier, e.g. about-us) \*, Meta Description, Upload Featured Image, Font Family, Font Size (px), Content (HTML), Status \*, Sort order \*, Show in Public Menu
- **Buttons:** Create Page, Cancel

### Notification Delivery Logs

- **Address:** `/Cms/DeliveryLogs`
- **In the menu of:** opened from another page
- **Fields:** All Channels, All Statuses, All Types, Recipient, Date from, Date to
- **Buttons:** Filter, Clear, Export CSV, Export PDF
- **Table columns:** WHEN, CHANNEL, PROVIDER, RECIPIENT, STATUS, TYPE, SUBJECT, RESPONSE

### Edit Notice

- **Address:** `/Cms/EditNotice`
- **In the menu of:** opened from another page
- **Fields:** Title \*, Slug (URL identifier) \*, Type \*, Published At, Summary (shown in listing cards), Content (HTML), Active (visible on public site)
- **Buttons:** Save Changes, Cancel

### Edit Page

- **Address:** `/Cms/EditPage`
- **In the menu of:** opened from another page
- **Fields:** Page Title \*, Slug (URL identifier, e.g. about-us) \*, Meta Description, Upload Featured Image, Font Family, Font Size (px), Content (HTML), Status \*, Sort order \*, Show in Public Menu
- **Buttons:** Save Changes, Cancel

### Public Navigation Menu

- **Address:** `/Cms/Menu`
- **In the menu of:** SuperAdmin, Admin
- **Buttons:** Export CSV, Export PDF, + Add Menu Item, Remove, Manage Pages, Manage Notices
- **Table columns:** ORDER, LABEL, URL, LINKED PAGE, NEW TAB, ACTIVE, ACTIONS

### CMS Notices

- **Address:** `/Cms/Notices`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** All Types, Search title
- **Buttons:** Export CSV, Export PDF, + New Notice, Filter, Clear, Edit, View, Delete, Manage Pages, Manage Menu, Appointment Requests
- **Table columns:** TITLE, SLUG, TYPE, ACTIVE, PUBLISHED, ACTIONS

### Notification Settings

- **Address:** `/Cms/NotificationSettings`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Enable Email Notifications, Enable SMS Notifications, SMS Provider, Twilio Account SID, Twilio From Phone, Twilio Auth Token, Enable Twilio Live Send, Africa's Talking Username, Africa's Talking Sender ID, Africa's Talking API Key, Enable Africa's Talking Live Send, Email Opt-Out List, SMS Opt-Out List, Appointment Email Subject Template, Appointment Email Body Template, Appointment SMS Body Template, Test SMS Phone, Test Email Address, Send SMS about appointments to patients who agreed, Country code for numbers that begin with 0, SMS on the day before an appointment, SMS that offers a free time
- **Buttons:** Back to Requests, Clear Test History, Run SMTP Health Check, Reset, Save Settings, Send Test SMS, Send Test Email

### Review Duplicate Requests

- **Address:** `/Cms/ReviewDuplicates`
- **In the menu of:** opened from another page
- **Fields:** Add review note (optional)
- **Buttons:** Export CSV, Export PDF, Back to Duplicates, Confirm, Cancel
- **Table columns:** #, PATIENT, PATIENT ID, DOCTOR, STATUS, SUBMITTED, NOTES, ACTION

## Connected Apps

### Connected Apps

- **Address:** `/ConnectedApps`
- **In the menu of:** opened from another page
- **Buttons:** End access
- **Table columns:** APP, PATIENT, UNTIL

## Controlled Medicines

### Controlled Medicines

- **Address:** `/ControlledMedicines`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Buttons:** Medicines and places, Count now
- **Table columns:** PLACE, REGISTERS, COUNT, LAST COUNT

### Count of Controlled Medicines

- **Address:** `/ControlledMedicines/Count`
- **In the menu of:** opened from another page
- **Fields:** Counted quantity of each medicine \*, Note, Second person: user name, Second person: password
- **Buttons:** Save the count, Back

### Controlled Medicines and Places

- **Address:** `/ControlledMedicines/Medicines`
- **In the menu of:** opened from another page
- **Fields:** Medicine of the pharmacy \*, Counted in \*, Stock counted now \*, Class in the law, Second person: user name, Second person: password, Reason \*, Ward, Name of another place, Count, Count in Pharmacy, Count in General Female Ward, Use of General Female Ward, Count in ICU, Use of ICU
- **Buttons:** Overview, Mark as controlled, End, Add place, Save
- **Table columns:** MEDICINE, COUNTED IN, CLASS, MARKED, PLACE, STATUS, COUNT

### Place of Controlled Medicines

- **Address:** `/ControlledMedicines/Place`
- **In the menu of:** opened from another page
- **Buttons:** All places, Open register, Count now
- **Table columns:** MEDICINE, CLASS, BALANCE, LAST ENTRY, WHEN, COUNTED BY, RESULT

### Register of a Controlled Medicine

- **Address:** `/ControlledMedicines/Register`
- **In the menu of:** opened from another page
- **Fields:** From, To, Quantity \*, Supplier \*, Delivery note or invoice \*, Second person: user name, Second person: password, Find a patient, Prescribed by \*, Dose \*, How often \*, Days \*, Note, Reason \*, Entry no. \*, Balance changes by \*, What was wrong \*
- **Buttons:** Pharmacy, Print, Show, Save
- **Table columns:** NO., WHEN, WHAT, IN, OUT, DISCARDED, BALANCE, PATIENT, SIGNED BY

## Dashboard

### Dashboard

- **Address:** `/Dashboard`
- **In the menu of:** All staff
- **Buttons:** Add New Patient, Schedule Appointment, Create Bill, OPD Visit
- **Table columns:** PATIENT, DOCTOR, DATE & TIME, STATUS

## Decision Support

### Clinical Alerts

- **Address:** `/DecisionSupport`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Buttons:** Open, Answered, Rules
- **Table columns:** SEVERITY, PATIENT, ALERT, RAISED, ANSWER

### Rule Synthetic Name

- **Address:** `/DecisionSupport/Rule`
- **In the menu of:** opened from another page
- **Fields:** Reason \*, Scenario \*, Ordered medicine \*, Current medicine \*, Expected answer, Reason for the rejection \*
- **Buttons:** All rules, Switch off, Run test, Reject
- **Table columns:** WHEN, WHAT, VERSION, DETAILS, WHO

### Decision Support Rules

- **Address:** `/DecisionSupport/Rules`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Fields:** Type, Name \*, Severity, First medicine \*, Second medicine \*, Medicines of the group, separated by commas \*, Vital sign, Laboratory test \*, Alert below, Alert above, Message shown to the clinician \*, Clinical source (guideline, formulary or policy, with edition) \*
- **Buttons:** Save as draft
- **Table columns:** RULE, CHECKS, SEVERITY, MESSAGE AND SOURCE, STATE

## Diet

### Diets and Kitchen List

- **Address:** `/Diet`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Ward
- **Buttons:** Print, Show
- **Table columns:** BED, PATIENT, DIET, FOOD ALLERGIES, TEXTURE AND DRINKS, NOTES

### Diet Order

- **Address:** `/Diet/Stay`
- **In the menu of:** opened from another page
- **Fields:** Diet \*, From, Diabetic, Low salt, Low fat, Kidney diet, High energy, High protein, Gluten free, Lactose free, Vegetarian, Vegan, Halal, Kosher, Texture of the food, Drinks, Fluid limit (mL a day), Needs help with eating, Note for the kitchen and the ward, Reason for taking it back \*
- **Buttons:** Chart, Nursing, Kitchen list, Order diet, Take back

## Discharge

### Discharge Reports

- **Address:** `/Discharge`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Patient, Search by name, patient ID or phone, Discharged from, to, Status
- **Buttons:** Clear, Show reports, View, Download PDF, Complete, Discharge Patient
- **Table columns:** REPORT NO., PATIENT, ADMITTED, DISCHARGED, CONDITION, FINAL DIAGNOSIS, STATUS, ACTIONS, WARD / BED, DOCTOR, DIAGNOSIS

### Discharge Report

- **Address:** `/Discharge/Details`
- **In the menu of:** opened from another page
- **Buttons:** Download PDF, Print, Admission, Reopen
- **Table columns:** Name, Patient ID, Age / gender, Blood group, Phone, Allergies, Ward / bed, Admission type, Attending doctor, Admitted, Discharged, Item, Details

### Edit Discharge Report

- **Address:** `/Discharge/Edit`
- **In the menu of:** opened from another page
- **Fields:** Discharge date and time \*, Condition at discharge \*, Attending doctor, Reason for admission, Final diagnosis \*, Course in hospital and treatment given, Procedures / operations, Investigations and results, Medicines on discharge, Advice (diet, activity, wound care), Follow-up instructions, Follow-up date
- **Buttons:** Back to report, Cancel, Save draft, Save and complete

### Discharge Patient

- **Address:** `/Discharge/Patient`
- **In the menu of:** opened from another page
- **Fields:** Discharge date and time \*, Condition at discharge \*, Attending doctor, Reason for admission, Final diagnosis \*, Course in hospital and treatment given, Procedures / operations, Investigations and results, Medicines on discharge, Advice (diet, activity, wound care), Follow-up instructions, Follow-up date
- **Buttons:** Back to admission, Cancel, Discharge and save draft, Discharge and complete report, Prepare a draft

## Dose Limits

### Dose Limits

- **Address:** `/DoseLimits`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Fields:** Laboratory test
- **Buttons:** New limit, Save
- **Table columns:** SUBSTANCE, FOR, ONE DOSE, ALERT, STATUS, NEXT REVIEW

### Dose Limit

- **Address:** `/DoseLimits/Limit`
- **In the menu of:** opened from another page
- **Fields:** Dose \*, Strength, Doses a day, Years, and months, Weight (kg), Kidney value, Reason for ending \*
- **Buttons:** All limits, Try, Change this limit, End

### Dose Check

- **Address:** `/DoseLimits/Patient`
- **In the menu of:** opened from another page
- **Fields:** Value (mL/min) \*, Day \*, Method, Reason \*
- **Buttons:** Chart, Medication chart, Dose limits, Add, Save
- **Table columns:** MEDICINE, DOSE, COMPARED WITH THE LIMITS

### New Dose Limit

- **Address:** `/DoseLimits/Propose`
- **In the menu of:** opened from another page
- **Fields:** Substance \*, Route, Unit, From age (months), Under age (months), Kidney value below (mL/min), One dose, In 24 hours, One dose for each kg, 24 hours for each kg, This medicine should not be used at all for these patients, Kind of alert, Advice for the prescriber, Source with edition and page \*
- **Buttons:** Save as draft, Cancel

## Download Center

### Download Center

- **Address:** `/DownloadCenter`
- **In the menu of:** All staff
- **Buttons:** Upload File, All, Form, Policy, SOP, Report, All discharge reports · find a patient, PDF
- **Table columns:** REPORT NO., PATIENT, DISCHARGED, STATUS

### Upload File

- **Address:** `/DownloadCenter/Upload`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Title \*, Description, Category, Visible to all users (not just admins), File \*
- **Buttons:** Upload, Cancel

## Drafts

### Drafts of Notes

- **Address:** `/Drafts`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Doctors may use drafts, Approved by (name, role and date), Keep the working text (days) \*
- **Buttons:** Save
- **Table columns:** ASKED, DOCTOR, PATIENT, FOR, STATUS, LINES OFFERED, LEFT OUT, TAKEN, SAVED AS

## Duplicate Patients

### Double Records

- **Address:** `/DuplicatePatients`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Find a patient
- **Buttons:** Compare
- **Table columns:** FIRST RECORD, SECOND RECORD, WHY

### Compare Two Records

- **Address:** `/DuplicatePatients/Compare`
- **In the menu of:** opened from another page
- **Fields:** Reason: how do you know it is the same person? \*, I have compared both records. They belong to the same person., Reason, for example twins \*
- **Buttons:** Back to the list, Open record, Keep this one instead, Do not show this pair again
- **Table columns:** Stays, Is closed, Kind, Is moved

## Early Warning

### Early Warning

- **Address:** `/EarlyWarning`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Ward
- **Buttons:** Scales, Show
- **Table columns:** PATIENT, PLACE, SCORE, WHAT TO DO, NEXT OBSERVATIONS

### New Early Warning Scale

- **Address:** `/EarlyWarning/Propose`
- **In the menu of:** opened from another page
- **Fields:** Name \*, From age (years) \*, Under age (years), Only when a doctor chooses it for a patient, Respirations (/min), Oxygen saturation (%), Oxygen saturation while on oxygen (%), Systolic BP (mmHg), Pulse (/min), Temperature (°C), Points for being on oxygen, Alert, Confused, Voice, Pain, Unresponsive, From total, Or one measurement, Name of step 1, Severity, Repeat after (min), Answer within (min), What to do, A doctor must answer, Name of step 2, Name of step 3, Name of step 4, Name of step 5, Name of step 6, Name of step 7, Name of step 8, Source (published scale or policy, with its edition) \*, Reason \*
- **Buttons:** Save the draft

### Early Warning Scale

- **Address:** `/EarlyWarning/Scale`
- **In the menu of:** opened from another page
- **Fields:** Respirations, Oxygen %, Systolic BP, Pulse, Temperature, Consciousness, On oxygen, Approving authority \*, Next review \*, Note, Reason for the rejection \*
- **Buttons:** All scales, Use as a template, Calculate, Approve, Reject
- **Table columns:** Respirations (/min), Oxygen saturation (%), Systolic BP (mmHg), Pulse (/min), Temperature (°C), On oxygen, Consciousness, FROM, STEP, REPEAT AFTER, ANSWER WITHIN

### Early Warning Scales

- **Address:** `/EarlyWarning/Scales`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Buttons:** Patients, New scale
- **Table columns:** SCALE, VERSION, FOR, STATUS, ENTERED, NEXT REVIEW

## Emar

### Medicine Round

- **Address:** `/Emar`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Buttons:** Open chart
- **Table columns:** DUE, PATIENT, MEDICINE, DOSE, STATE, DOSE AND SCHEDULE, PRESCRIBER

### Medication Chart

- **Address:** `/Emar/Chart`
- **In the menu of:** opened from another page
- **Buttons:** Chart, Previous day, Today, Next day, Labels, Order medicine
- **Table columns:** TIME, MEDICINE, STATE, RECORD

### Wristband and Dose Labels

- **Address:** `/Emar/Labels`
- **In the menu of:** opened from another page
- **Buttons:** Print

## Emergency

### Emergency Department

- **Address:** `/Emergency`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Buttons:** Register arrival, Visits and report, Triage scale

### Triage Scale

- **Address:** `/Emergency/Categories`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Level, line 1 \*, Name, line 1, Colour, line 1, See within minutes, line 1 \*, Description, line 1, Level, line 2 \*, Name, line 2, Colour, line 2, See within minutes, line 2 \*, Description, line 2, Level, line 3 \*, Name, line 3, Colour, line 3, See within minutes, line 3 \*, Description, line 3, Level, line 4 \*, Name, line 4, Colour, line 4, See within minutes, line 4 \*, Description, line 4, Level, line 5 \*, Name, line 5, Colour, line 5, See within minutes, line 5 \*, Description, line 5, Level, line 6 \*, Name, line 6, Colour, line 6, See within minutes, line 6 \*, Description, line 6, Level, line 7 \*, Name, line 7, Colour, line 7, See within minutes, line 7 \*, Description, line 7, Level, line 8 \*, Name, line 8, Colour, line 8, See within minutes, line 8 \*, Description, line 8, Level, line 9 \*, Name, line 9, Colour, line 9, See within minutes, line 9 \*, Description, line 9, Source (published scale or policy, with its edition) \*, Reason for the change \*
- **Buttons:** Save the draft
- **Table columns:** LEVEL, NAME, SEE WITHIN, DESCRIPTION, Level, Name, See within, Description

### Emergency Visit

- **Address:** `/Emergency/Details`
- **In the menu of:** opened from another page
- **Fields:** Reason for striking out \*, Note type, Title \*, Note \*
- **Buttons:** Chart, Back to the board, Strike out, Save note
- **Table columns:** TIME, OBSERVATIONS, NOTES, RECORDED BY, ORDER, WHAT, PRIORITY, STATUS, ORDERED

### Register Emergency Arrival

- **Address:** `/Emergency/Register`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Find a patient, Arrived by, Accompanied by, What is the problem? \*
- **Buttons:** Register arrival, Cancel

### Emergency Visits Report

- **Address:** `/Emergency/Report`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** From, To
- **Buttons:** Show, Print
- **Table columns:** VISIT, PATIENT, ARRIVED, CATEGORY, PROBLEM, SEEN AFTER, OUTCOME

## Equipment

### Equipment Register

- **Address:** `/Equipment`
- **In the menu of:** All staff
- **Fields:** Search name, asset tag, serial no., location, All categories, All statuses
- **Buttons:** Add Equipment, Search
- **Table columns:** ASSET TAG, EQUIPMENT, LOCATION, RISK, NEXT MAINTENANCE, NEXT CALIBRATION, STATUS

### Add Equipment

- **Address:** `/Equipment/Create`
- **In the menu of:** opened from another page
- **Fields:** Asset tag, Name \*, Category \*, Manufacturer, Model, Serial no., Location / department, Supplier / service vendor, Risk class, Status, Purchase / commissioning date, Warranty until, Preventive maintenance every (days) \*, Last maintenance, Calibration every (days) \*, Last calibration, Notes
- **Buttons:** Save, Cancel

### Equipment details

- **Address:** `/Equipment/Details`
- **In the menu of:** opened from another page
- **Fields:** Report a fault, Service type, Service date, Result, Performed by (engineer / vendor), Certificate / job no., Cost, Notes
- **Buttons:** Edit, Register, Report fault, Save
- **Table columns:** DATE, TYPE, RESULT, BY, CERT. / JOB, COST, NOTES

### Edit Equipment

- **Address:** `/Equipment/Edit`
- **In the menu of:** opened from another page
- **Fields:** Asset tag, Name \*, Category \*, Manufacturer, Model, Serial no., Location / department, Supplier / service vendor, Risk class, Status, Purchase / commissioning date, Warranty until, Preventive maintenance every (days) \*, Last maintenance, Calibration every (days) \*, Last calibration, Notes
- **Buttons:** Save, Cancel

## Front Office

### Front Office

- **Address:** `/FrontOffice`
- **In the menu of:** SuperAdmin, Admin, Receptionist
- **Buttons:** Visitors, Complaints, Dispatch/Receive

### Complaints Management

- **Address:** `/FrontOffice/Complaints`
- **In the menu of:** SuperAdmin, Admin, Receptionist
- **Fields:** Name \*, Phone, Subject \*, Description, Open, Resolution notes
- **Buttons:** Back, Add, Save
- **Table columns:** DATE, NAME, SUBJECT, STATUS, RESOLUTION, ACTION

### Dispatch and Receive

- **Address:** `/FrontOffice/DispatchReceive`
- **In the menu of:** opened from another page
- **Fields:** Type, Ref No, Party, Contact, Summary
- **Buttons:** Back, Add
- **Table columns:** DATE, TYPE, REFERENCE, PARTY, CONTACT, SUMMARY

### Visitor Tracking

- **Address:** `/FrontOffice/Visitors`
- **In the menu of:** SuperAdmin, Admin, Receptionist
- **Fields:** Name \*, Phone, Purpose, Meet, Visit Date \*
- **Buttons:** Back, Add, Check Out
- **Table columns:** NAME, PHONE, PURPOSE, MEET, IN, OUT, STATUS, ACTION

## Growth

### Growth Charts

- **Address:** `/Growth`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist
- **Fields:** Find a patient
- **Buttons:** References

### Growth

- **Address:** `/Growth/Patient`
- **In the menu of:** opened from another page
- **Fields:** Day \*, Weight (kg), Length or height (cm), Measured, Head circumference (cm), Note, Weeks at birth \*, Days \*
- **Buttons:** Back to the chart, Print, Save, Save weeks, Strike out
- **Table columns:** DAY, AGE, WEIGHT KG, PERCENTILE, LENGTH OR HEIGHT CM, HEAD CM, BMI, RECORDED

### Growth References

- **Address:** `/Growth/References`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** From (months) \*, Until (months) \*, Name \*, Source \*, Why you may use it \*, File \*, Approving authority or reason \*
- **Buttons:** Growth charts, Load as a draft, Approve, Reject, Take out of use

## Home

### Privacy policy

- **Address:** `/Home/Privacy`
- **In the menu of:** opened from another page

### Terms of use

- **Address:** `/Home/Terms`
- **In the menu of:** opened from another page

## Hospital

### Hospitals / Branches

- **Address:** `/Hospital`
- **In the menu of:** SuperAdmin, Admin
- **Buttons:** Add Hospital, Edit, Staff Access
- **Table columns:** CODE, HOSPITAL, CITY, PHONE, STAFF ASSIGNED, WARDS, APPOINTMENTS, ADMITTED NOW, BILLS, STATUS

### Staff Access

- **Address:** `/Hospital/Access`
- **In the menu of:** opened from another page
- **Buttons:** Hospitals, Save Access, Cancel
- **Table columns:** ACCESS, DEFAULT, NAME, USERNAME, ROLES, OTHER HOSPITALS

### Add Hospital

- **Address:** `/Hospital/Create`
- **In the menu of:** opened from another page
- **Fields:** Hospital name \*, Code \*, Address, City, Phone, Email, Registration / licence no., Active, Default hospital
- **Buttons:** Save, Cancel

### Edit Hospital

- **Address:** `/Hospital/Edit`
- **In the menu of:** opened from another page
- **Fields:** Hospital name \*, Code \*, Address, City, Phone, Email, Registration / licence no., Active, Default hospital
- **Buttons:** Save, Staff Access, Cancel

### Hospitals

- **Address:** `/Hospital/UserAccess`
- **In the menu of:** opened from another page
- **Buttons:** User Management, Hospitals, Save Hospitals, Cancel
- **Table columns:** ACCESS, DEFAULT, CODE, HOSPITAL, CITY, STATUS

## Imaging

### Imaging Worklist

- **Address:** `/Imaging`
- **In the menu of:** SuperAdmin, Admin, Doctor, Radiologist
- **Buttons:** Open, All
- **Table columns:** PATIENT, EXAMINATION, ORDERED, PLANNED, PROGRESS

### Imaging Examination

- **Address:** `/Imaging/Study`
- **In the menu of:** opened from another page
- **Fields:** Date and time \*, Room \*, DICOM study UID
- **Buttons:** Chart, Write or complete the report, Plan, Arrived, In progress, Images acquired, Link images

## Infection Control

### Infection Control

- **Address:** `/InfectionControl`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist
- **Fields:** Find a patient, Type, Organism, if known, Detected on \*, Origin, Notes, Isolation needed, Organism
- **Buttons:** Quality indicators, Report infection, Save, Close
- **Table columns:** DETECTED, PATIENT, INFECTION, ORIGIN, STATUS

### Quality Indicators

- **Address:** `/InfectionControl/Indicators`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** From, To
- **Buttons:** Show

## Integrations

### FHIR Access

- **Address:** `/Integrations/Fhir`
- **In the menu of:** opened from another page
- **Fields:** Name of the program \*, Hospital, Valid until \*, Purpose and responsible person \*, The program itself, without a person, A doctor or nurse, the app keeps a secret, A doctor or nurse, the app keeps no secret, Return addresses of the app, one in each line, Start address of the app, Patient, Practitioner, Organization, Encounter, Appointment, Observation, Condition, AllergyIntolerance, MedicationRequest, MedicationAdministration, DiagnosticReport, ServiceRequest, Procedure, DocumentReference, Also Australian details, Also SNOMED CT codes for vital signs
- **Buttons:** Create access
- **Table columns:** PROGRAM, HOSPITAL, MAY READ, VALID UNTIL, LAST USED

### Mobile App

- **Address:** `/Integrations/Mobile`
- **In the menu of:** opened from another page
- **Fields:** The mobile app may be used
- **Buttons:** Save, Sign out
- **Table columns:** ACCOUNT, DEVICE, SIGNED IN, LAST USED, ACTION

### Image Archive

- **Address:** `/Integrations/Pacs`
- **In the menu of:** opened from another page
- **Fields:** Connected, DICOMweb address, Viewer address, Sign-in, User name, Password or token
- **Buttons:** Save, Test the connection

### Single Sign-On

- **Address:** `/Integrations/SignOn`
- **In the menu of:** opened from another page
- **Fields:** Single sign-on is on, Name on the button, Address of the identity provider (issuer), Client ID, Client secret, Claim with the groups, Groups and roles, People without an account may ask for one
- **Buttons:** Save, Test the connection

### Video Settings

- **Address:** `/Integrations/Telemedicine`
- **In the menu of:** opened from another page
- **Fields:** STUN server, TURN server, Shared secret of the TURN server, Room opens before (minutes) \*, Room closes after (minutes) \*
- **Buttons:** Save

## Internal Audit

### Internal Audits

- **Address:** `/InternalAudit`
- **In the menu of:** SuperAdmin, Admin
- **Buttons:** Quality dashboard, Plan Audit
- **Table columns:** NO., TITLE, AREA, STANDARD, PLANNED, LEAD AUDITOR, FINDINGS, STATUS

### Plan Internal Audit

- **Address:** `/InternalAudit/Create`
- **In the menu of:** opened from another page
- **Fields:** Title \*, Scope \*, Standard / criteria, Planned date \*, Lead auditor
- **Buttons:** Save, Cancel

### Details

- **Address:** `/InternalAudit/Details`
- **In the menu of:** opened from another page
- **Fields:** Corrective action, Owner, Due date, Finding type, Clause, e.g. 7.5.3, Finding (evidence and requirement), Complete audit
- **Buttons:** Audits, Raise, Add, Complete
- **Table columns:** TYPE, CLAUSE, FINDING, STATUS, ACTIONS

## Inventory

### Inventory

- **Address:** `/Inventory`
- **In the menu of:** All staff
- **Fields:** Search by name, code, supplier, All Categories
- **Buttons:** Transactions, Add Item, Filter, Reset, Txns, Stock In/Out, Edit
- **Table columns:** CODE, NAME, CATEGORY, UNIT, STOCK, REORDER AT, UNIT COST, SUPPLIER

### Add Transaction

- **Address:** `/Inventory/AddTransaction`
- **In the menu of:** opened from another page
- **Fields:** Item \*, Transaction Type \*, Quantity \*, Unit Cost \*, Reference #, Remarks
- **Buttons:** Record Transaction, Cancel

### Record Consumption

- **Address:** `/Inventory/Consume`
- **In the menu of:** All staff
- **Fields:** Item \*, Quantity \*, Department / ward \*, Patient (optional), Charge to the patient's bill, Price per unit (if charged), Notes
- **Buttons:** Issue items, Consumption report

### Consumption Report

- **Address:** `/Inventory/Consumption`
- **In the menu of:** All staff
- **Fields:** From, To, All departments
- **Buttons:** Record Consumption, Show
- **Table columns:** DATE, ITEM, QTY, DEPARTMENT, PATIENT, VALUE, CHARGED

### Add Inventory Item

- **Address:** `/Inventory/Create`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Item Code, Name \*, Category, Unit, Current Stock \*, Minimum Stock \*, Reorder Level \*, Unit Cost \*, Vendor, Storage Location, Active
- **Buttons:** Save, Cancel

### Edit Inventory Item

- **Address:** `/Inventory/Edit`
- **In the menu of:** opened from another page
- **Fields:** Item Code, Name \*, Category, Unit, Current Stock \*, Minimum Stock \*, Reorder Level \*, Unit Cost \*, Vendor, Storage Location, Active
- **Buttons:** Update, Cancel

### Low Stock Items

- **Address:** `/Inventory/LowStock`
- **In the menu of:** All staff
- **Buttons:** All Items, Restock
- **Table columns:** CODE, NAME, CATEGORY, CURRENT STOCK, MIN STOCK, REORDER LEVEL, SUPPLIER

### Inventory Transactions

- **Address:** `/Inventory/Transactions`
- **In the menu of:** All staff
- **Buttons:** Add Transaction, Inventory
- **Table columns:** DATE, ITEM, TYPE, QTY, UNIT COST, REFERENCE, REMARKS

## IPD

### IPD

- **Address:** `/IPD`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Status
- **Buttons:** New Admission, Filter, View, Edit, Discharge report, Discharge Patient
- **Table columns:** ADMISSION DATE, PATIENT, DOCTOR, BED/WARD, STATUS, DAYS, ACTIONS

### Create IPD Admission

- **Address:** `/IPD/Create`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Patient \*, Doctor \*, Admission Type \*, Ward \*, Bed \*, Daily Charges \*, Diagnosis \*, Treatment, Notes
- **Buttons:** Cancel, Create Admission

### IPD Admission Details

- **Address:** `/IPD/Details`
- **In the menu of:** opened from another page
- **Fields:** Expected day \*, What the discharge waits for
- **Buttons:** Chart, Back to List, Edit, Discharge report, Save
- **Table columns:** BILL NUMBER, DATE, AMOUNT, STATUS

### Edit IPD Admission

- **Address:** `/IPD/Edit`
- **In the menu of:** opened from another page
- **Fields:** Bed Assignment, Status, Discharge Date, Diagnosis, Treatment Plan, Notes
- **Buttons:** Cancel, Save Changes

## Lab

### Lab Test Catalog

- **Address:** `/Lab`
- **In the menu of:** SuperAdmin, Admin, Doctor, LabTechnician, Pathologist
- **Fields:** Search by name or code, From, To
- **Buttons:** New Test, Order Test, View Results, Search, Clear, Edit, Delete
- **Table columns:** TEST NAME, CODE, CATEGORY, PRICE, PREP TIME, STATUS, ACTIONS

### Create Lab Test

- **Address:** `/Lab/CreateTest`
- **In the menu of:** opened from another page
- **Fields:** Test Name \*, Test Code \*, Category \*, Price (PKR) \*, Unit, Preparation Time (Hours) \*, Normal Range, Description, Active
- **Buttons:** Back to Tests, Create Test, Cancel

### Edit Lab Result

- **Address:** `/Lab/EditResult`
- **In the menu of:** opened from another page
- **Fields:** Result value, Status, Result date, Interpretation, Notes
- **Buttons:** Cancel, Save

### Edit Lab Test

- **Address:** `/Lab/EditTest`
- **In the menu of:** opened from another page
- **Fields:** Test Name \*, Test Code \*, Category \*, Price (PKR) \*, Unit, Preparation Time (Hours) \*, Normal Range, Description, Active
- **Buttons:** Back to Tests, Save Changes, Cancel

### Order Lab Test

- **Address:** `/Lab/OrderTest`
- **In the menu of:** opened from another page
- **Fields:** Patient \*, Lab Test \*, Preparation Time, Normal Range, Order Number (Optional)
- **Buttons:** Back to Results, Place Order, Cancel

### Lab Result Details

- **Address:** `/Lab/ResultDetails`
- **In the menu of:** opened from another page
- **Fields:** I have reviewed this result and authorise its release. My password counts as my signature., Your password
- **Buttons:** Print Label, Edit Result, Back to Results, Sign off result

### Lab Results

- **Address:** `/Lab/Results`
- **In the menu of:** SuperAdmin, Admin, Doctor, LabTechnician, Pathologist
- **Buttons:** Order Test, Test Catalog, Ordered, In Progress, Completed, View, Edit, Delete
- **Table columns:** ORDER #, PATIENT, TEST, ORDER DATE, RESULT DATE, RESULT VALUE, STATUS, ACTIONS

### Specimen Tracking

- **Address:** `/Lab/Samples`
- **In the menu of:** SuperAdmin, Admin, Doctor, LabTechnician, Pathologist
- **Fields:** Scan / type accession no., Sample type
- **Buttons:** Print label, Collected
- **Table columns:** ACCESSION, PATIENT, TEST, SAMPLE, ORDERED, STATUS

## Lab Devices

### Laboratory Analysers

- **Address:** `/LabDevices`
- **In the menu of:** SuperAdmin, Admin, LabTechnician, Pathologist
- **Fields:** Analyser, File in the format of this analyser \*, Name \*, Manufacturer and model, Serial number, Message format, Sample number (HL7), Connection, IP address, Our port, In use
- **Buttons:** Send, Save analyser
- **Table columns:** ANALYSER, CONNECTION, STATE, LAST MESSAGE, OPEN

### Analyser

- **Address:** `/LabDevices/Device`
- **In the menu of:** opened from another page
- **Fields:** Code of the analyser \*, Our test \*, Unit the analyser sends, Name \*, Manufacturer and model, Serial number, Message format, Sample number (HL7), Connection, IP address, Our port, In use
- **Buttons:** All analysers, Messages, Link, Save analyser
- **Table columns:** CODE OF THE ANALYSER, OUR TEST, UNIT, LINKED BY

### Analyser Message

- **Address:** `/LabDevices/Message`
- **In the menu of:** opened from another page
- **Fields:** Reason \*
- **Buttons:** Messages, Try again now, Dismiss
- **Table columns:** SAMPLE, CODE, VALUE, FLAG, MEASURED, STATUS, REASON

### Analyser Messages

- **Address:** `/LabDevices/Messages`
- **In the menu of:** opened from another page
- **Fields:** Analyser, Which messages
- **Buttons:** Analysers, Show, Open
- **Table columns:** RECEIVED, ANALYSER, RESULTS, STATUS, DETAILS

## Lab Quality

### Laboratory Quality Control

- **Address:** `/LabQuality`
- **In the menu of:** SuperAdmin, Admin, LabTechnician, Pathologist
- **Fields:** Test \*, Level \*, Lot \*, Analyser, Target mean \*, Standard deviation \*, Measured \*, Corrective action, CSV file \*
- **Buttons:** Save run, Import
- **Table columns:** TIME, TEST, LEVEL AND LOT, MEASURED, TARGET, DEVIATION, OUTCOME, CORRECTIVE ACTION, BY

## Languages

### Languages

- **Address:** `/Languages`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Offer English, Offer Spanish, Offer French, Offer Arabic
- **Buttons:** Read the words, Save
- **Table columns:** LANGUAGE, OFFERED, STANDARD, CLINICAL WORDS

### Clinical Words

- **Address:** `/Languages/Words/ar`
- **In the menu of:** opened from another page
- **Fields:** I read this language well and have checked every word above., Notes
- **Buttons:** Back, Approve
- **Table columns:** ENGLISH, ARABIC

### Clinical Words

- **Address:** `/Languages/Words/es`
- **In the menu of:** opened from another page
- **Fields:** I read this language well and have checked every word above., Notes
- **Buttons:** Back, Approve
- **Table columns:** ENGLISH, SPANISH

### Clinical Words

- **Address:** `/Languages/Words/fr`
- **In the menu of:** opened from another page
- **Fields:** I read this language well and have checked every word above., Notes
- **Buttons:** Back, Approve
- **Table columns:** ENGLISH, FRENCH

## Leave

### Leave Management

- **Address:** `/Leave`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Start Date, End Date, Staff, Status, Remarks
- **Buttons:** New Leave Request, Leave Balances, Leave Types, Apply, Reset, Approve, Reject
- **Table columns:** STAFF, TYPE, DATES, DAYS, STATUS, REASON, REMARKS, ACTION

### Leave Balances

- **Address:** `/Leave/Balances`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Year, Staff
- **Buttons:** Back to Leave Requests, Apply, Reset
- **Table columns:** STAFF, LEAVE TYPE, ALLOCATED, USED, REMAINING, YEAR

### Leave Request

- **Address:** `/Leave/CreateRequest`
- **In the menu of:** opened from another page
- **Fields:** Staff \*, Leave Type \*, Start Date \*, End Date \*, Reason \*
- **Buttons:** Back, Submit Request

### Leave Types

- **Address:** `/Leave/Types`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Name \*, Description, Default Days Per Year \*, Active
- **Buttons:** Back to Leave Requests, Create
- **Table columns:** NAME, DESCRIPTION, DAYS/YEAR, STATUS

## Ledger

### Ledger

- **Address:** `/Ledger`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** First day \*, From, Until
- **Buttons:** Open the books, Post bills and payments, Show, Excel, Close until this day, Open the days after it, New posting
- **Table columns:** ACCOUNT, NAME, KIND, BEFORE, DEBIT, CREDIT, BALANCE, DEBIT, BALANCE, CREDIT

### Account

- **Address:** `/Ledger/Account`
- **In the menu of:** opened from another page
- **Fields:** From, Until
- **Buttons:** Show
- **Table columns:** DAY, NUMBER, TEXT, DEBIT, CREDIT, BALANCE

### Ledger Accounts

- **Address:** `/Ledger/Accounts`
- **In the menu of:** opened from another page
- **Fields:** Number \*, Name \*, Kind, in use
- **Buttons:** Change, Save, Add
- **Table columns:** ACCOUNT, KIND, USED BY, STATUS

### New Posting

- **Address:** `/Ledger/Create`
- **In the menu of:** opened from another page
- **Fields:** Day \*, Text \*, Account \*, Debit, Credit
- **Buttons:** Post
- **Table columns:** ACCOUNT, DEBIT, CREDIT

### Ledger Postings

- **Address:** `/Ledger/Entries`
- **In the menu of:** opened from another page
- **Fields:** From, First day, Last day
- **Buttons:** Show
- **Table columns:** NUMBER, DAY, TEXT, FROM, ACCOUNTS

### Posting

- **Address:** `/Ledger/Entry`
- **In the menu of:** opened from another page
- **Fields:** Reason \*
- **Buttons:** Reverse

## License

### License Management

- **Address:** `/License`
- **In the menu of:** SuperAdmin
- **Fields:** Public Key Modulus (Hex), Public Key Exponent (Hex), Verification Key, Signed License File \*, Public Key File (.json) (Optional for key rotation)
- **Buttons:** Save Verification Key, Validate and Activate, Load from MedyxHMS.lic, Send Manual Reminder, Export CSV
- **Table columns:** MODULE, KEY, STATUS, WHEN, ACTION, TERM, DETAILS

## Live Consultation

### Video Consultations

- **Address:** `/LiveConsultation`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Buttons:** Open, All, Plan a consultation
- **Table columns:** TIME, DOCTOR, PATIENT, PLATFORM, STATUS

### Video Consultation

- **Address:** `/LiveConsultation/Details`
- **In the menu of:** opened from another page
- **Fields:** Reason for cancelling \*
- **Buttons:** All consultations, Has started, Patient did not come, Cancel consultation

### Plan a Video Consultation

- **Address:** `/LiveConsultation/Schedule`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Find a patient, Doctor \*, Date and time \*, Duration (minutes) \*, Platform, Meeting link, Meeting number, Meeting password, Notes for staff
- **Buttons:** Plan consultation, Cancel

## Medicine Reconciliation

### Medicine Comparison

- **Address:** `/MedicineReconciliation`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Buttons:** To do, All patients in the hospital, Compare
- **Table columns:** PATIENT, WARD, ADMITTED, HOME MEDICINES, COMPARISON

### Compare Medicines

- **Address:** `/MedicineReconciliation/Compare`
- **In the menu of:** opened from another page
- **Fields:** Decision \*, New dose, New route, How often, Reason, The home list was checked with \*, Notes
- **Buttons:** Chart, Save decisions, Home medicines
- **Table columns:** MEDICINE, AT HOME, IN THE HOSPITAL, DECISION

### Compared Medicines

- **Address:** `/MedicineReconciliation/Details`
- **In the menu of:** opened from another page
- **Buttons:** Chart, Home medicines, Hospital stay, Order now, Medication chart, Discharge patient
- **Table columns:** MEDICINE, AT HOME, IN THE HOSPITAL, DECISION, FROM NOW ON, REASON, HOSPITAL ORDER NOW

### Home Medicines

- **Address:** `/MedicineReconciliation/Patient`
- **In the menu of:** opened from another page
- **Fields:** Dose, Route, How often, Last taken, Reason for the change \*, Why the entry ends \*, What happened, Medicine and strength \*, Taken for, Who or what says so?
- **Buttons:** Chart, Compare now, At admission, After a move, Before going home, Save, Close entry, Add
- **Table columns:** MEDICINE, HOW IT IS TAKEN, FOR, LAST TAKEN, SOURCE

## Medicine Reference

### Medicine Reference

- **Address:** `/MedicineReference`
- **In the menu of:** SuperAdmin, Admin, Doctor, Pharmacist
- **Fields:** Reference file (JSON, at most 30 MB) \*, The hospital holds a licence that allows using this data in its clinical system.
- **Buttons:** Import, Use this edition again
- **Table columns:** REFERENCE, CONTENT, LICENCE, STATE

### Synthetic reference (test only) 221366

- **Address:** `/MedicineReference/Details`
- **In the menu of:** opened from another page
- **Fields:** Search
- **Buttons:** All editions, Search
- **Table columns:** CODE, NAME, INGREDIENTS, CLASSES, DUPLICATE GROUP, TYPE, ABOUT, SEVERITY, MESSAGE, SOURCE

### Link Medicines

- **Address:** `/MedicineReference/Links`
- **In the menu of:** opened from another page
- **Fields:** Only without link, Code system \*, Code \*
- **Buttons:** Medicine reference, Search, Confirm
- **Table columns:** MEDICINE OF THE HOSPITAL, REFERENCE ENTRY

## Messaging

### Inbox

- **Address:** `/Messaging`
- **In the menu of:** All staff
- **Buttons:** Sent, Broadcast, Compose, Reply, Delete
- **Table columns:** SUBJECT, FROM, RECEIVED

### Broadcast Message

- **Address:** `/Messaging/Broadcast`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Subject \*, Message \*
- **Buttons:** Send Broadcast, Cancel

### Compose Message

- **Address:** `/Messaging/Compose`
- **In the menu of:** All staff
- **Fields:** To \*, Subject \*, Message \*
- **Buttons:** Send, Cancel

### Synthetic Subject

- **Address:** `/Messaging/Read`
- **In the menu of:** opened from another page
- **Buttons:** Inbox, Reply

### Sent Messages

- **Address:** `/Messaging/Sent`
- **In the menu of:** All staff
- **Buttons:** Inbox, Delete
- **Table columns:** SUBJECT, TO, SENT, READ

## Microbiology

### Cultures

- **Address:** `/Microbiology`
- **In the menu of:** SuperAdmin, Admin, LabTechnician, Pathologist
- **Buttons:** Open, Read and sign
- **Table columns:** SAMPLE, PATIENT, TEST, RECEIVED, STATE

### Culture

- **Address:** `/Microbiology/Culture`
- **In the menu of:** opened from another page
- **Fields:** Growth, Site of the sample, Microscopy, Comment on the report, Reason for the correction \*
- **Buttons:** Save, Add an organism, Change, Remove, Give out a preliminary report, Give out the final report, Open again, Reports given out, All cultures

### Organism of a Culture

- **Address:** `/Microbiology/Isolate`
- **In the menu of:** opened from another page
- **Fields:** Organism \*, Amount, Meaning, Comment
- **Buttons:** Save the organism, Back
- **Table columns:** ANTIBIOTIC, RESULT, MIC, LABORATORY ONLY

### Organisms and Antibiotics

- **Address:** `/Microbiology/Lists`
- **In the menu of:** SuperAdmin, Admin, Doctor, Pharmacist, LabTechnician, Pathologist
- **Fields:** New organism \*, New antibiotic \*, Group, Standard and edition used for S, I and R \*, Meaning of I, Name of the rule \*, Organism \*, Resistant to, Source \*, Isolation advised, Critical alert to the doctor
- **Buttons:** Add, Save, Link a medicine, Add the rule, Approve, Switch off

### Culture Report

- **Address:** `/Microbiology/Report`
- **In the menu of:** opened from another page
- **Buttons:** Culture, Sample and signature, Chart
- **Table columns:** ANTIBIOTIC, RESULT, MIC

### Resistance

- **Address:** `/Microbiology/Resistance`
- **In the menu of:** SuperAdmin, Admin, Doctor, Pharmacist, LabTechnician, Pathologist
- **Fields:** From, To, Material, Count
- **Buttons:** Show, Download as CSV
- **Table columns:** ANTIBIOTIC, TESTED, S, I, R, SENSITIVE

## Module Management

### System Modules

- **Address:** `/ModuleManagement`
- **In the menu of:** SuperAdmin
- **Fields:** Enabled
- **Buttons:** Per-User Access
- **Table columns:** #, MODULE, DESCRIPTION, GLOBAL STATUS

### Module Access

- **Address:** `/ModuleManagement/UserAccess`
- **In the menu of:** opened from another page
- **Fields:** Allowed
- **Buttons:** Back to Users
- **Table columns:** #, MODULE, DESCRIPTION, GLOBAL, ACCESS FOR THIS USER

### Users

- **Address:** `/ModuleManagement/Users`
- **In the menu of:** SuperAdmin
- **Fields:** Search by name, email, or employee ID
- **Buttons:** Global Modules, Search, Configure
- **Table columns:** NAME, EMAIL, EMPLOYEE ID, ROLES, STATUS, MODULES

## My Devices

### My Devices

- **Address:** `/MyDevices`
- **In the menu of:** opened from another page

## National Data

### National Numbers

- **Address:** `/NationalData`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** HPI-O of a hospital, ABN of a hospital, HPI-I of a doctor
- **Buttons:** Save

### Australian Details

- **Address:** `/NationalData/Patient`
- **In the menu of:** opened from another page
- **Fields:** Individual Healthcare Identifier (IHI), Medicare number, Medicare card valid to, DVA number (veterans), DVA card, Are you of Aboriginal or Torres Strait Islander origin?, Sex recorded at birth, Gender, Own term, for "Uses a different term", Pronouns, Own words, for "Uses different pronouns"
- **Buttons:** Save, Cancel

## Notifications

### Notifications

- **Address:** `/Notifications`
- **In the menu of:** All staff
- **Buttons:** Mark all as read, Mark as read, Delete, Open

## Nursing

### Ward Nursing

- **Address:** `/Nursing`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Ward, Patients, Nurse \*, Date \*, Shift
- **Buttons:** Show, Medicine round, Assign
- **Table columns:** BED, PATIENT, LAST OBSERVATIONS, TASKS, MEDICINES, ALERTS, NURSE THIS SHIFT

### Nursing

- **Address:** `/Nursing/Patient`
- **In the menu of:** opened from another page
- **Fields:** Task \*, Due \*, Priority, Time taken \*, Temperature (°C), Pulse (/min), Respirations (/min), Systolic BP, Diastolic BP, Oxygen saturation (%), On oxygen, Consciousness, Pain (0-10), Glucose (mmol/L), Weight (kg), Height (cm), Notes, Direction, Type \*, Volume in ml \*, Time \*, Problem \*, Goal \*, What will be done \*, Review on, Note type, Title \*, Note \*, For, Situation: what is happening now \*, Background: why the patient is here \*, Assessment: how the patient is doing \*, Recommendation: what must be done next \*
- **Buttons:** Chart, Ward list, Medication chart, Tasks, Observations, Fluid balance, Care plans, Assessments and wound care, Notes, Handover, New order, Add, Save observations, Add plan, Complete form, Save note, Save handover, Diet
- **Table columns:** TASK, DUE, STATUS, Time, Observations, Notes, Recorded by

## OPD

### OPD

- **Address:** `/OPD`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Payment Status, Start Date, End Date
- **Buttons:** New OPD Visit, Filter, Reset, View Details, Edit, Delete
- **Table columns:** VISIT DATE, PATIENT, DOCTOR, DIAGNOSIS, CONSULTATION FEE, PAYMENT STATUS, ACTIONS

### Create OPD Visit

- **Address:** `/OPD/Create`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Patient \*, Doctor \*, Visit Date \*, Consultation Fee \*, Symptoms \*, Diagnosis, Treatment, Prescription, Notes, Payment Status \*
- **Buttons:** Cancel, Create Visit

### OPD Visit Details

- **Address:** `/OPD/Details`
- **In the menu of:** opened from another page
- **Buttons:** Chart, Back to List, Print Slip, Edit

### Edit OPD Visit

- **Address:** `/OPD/Edit`
- **In the menu of:** opened from another page
- **Fields:** Diagnosis, Treatment, Prescription, Notes, Payment Status
- **Buttons:** Cancel, Update Visit

## Operation Theatre

### Operation Theatre

- **Address:** `/OperationTheatre`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** From, To, Theatre, Status
- **Buttons:** Availability, Theatres, Book OT, Filter, Open, Start, Complete
- **Table columns:** DATE, PATIENT, PROCEDURE, SURGEON, THEATRE, DURATION, STATUS, BILL, ACTION

### Theatre Availability

- **Address:** `/OperationTheatre/Availability`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Date, Case length
- **Buttons:** OT schedule, Theatres, Book OT, Show, Today
- **Table columns:** THEATRE

### Book OT

- **Address:** `/OperationTheatre/Create`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Fields:** Patient \*, Procedure \*, Surgeon \*, Visiting surgeon (not in the doctors list), Theatre \*, Start \*, Duration (min) \*, Emergency case (may be booked outside opening hours), Notes
- **Buttons:** Availability, Back, Create Booking

### OT Booking

- **Address:** `/OperationTheatre/Details`
- **In the menu of:** opened from another page
- **Fields:** Reason for cancelling
- **Buttons:** Chart, Checklist and theatre records, OT schedule, Reschedule / change theatre, Cancel booking, Theatre availability that day

### Reschedule OT Booking

- **Address:** `/OperationTheatre/Edit`
- **In the menu of:** opened from another page
- **Fields:** Patient \*, Procedure \*, Surgeon \*, Visiting surgeon (not in the doctors list), Theatre \*, Start \*, Duration (min) \*, Emergency case (may be booked outside opening hours), Notes
- **Buttons:** Availability, Back, Save changes

### Add Theatre

- **Address:** `/OperationTheatre/TheatreCreate`
- **In the menu of:** opened from another page
- **Fields:** Code \*, Name \*, Theatre type \*, Location / floor, Turnover time (minutes) \*, Opens at \*, Closes at \*, Open 24 hours (e.g. emergency theatre), Equipment / features
- **Buttons:** Back, Add theatre

### Theatre details

- **Address:** `/OperationTheatre/TheatreDetails`
- **In the menu of:** opened from another page
- **Fields:** From, To, Reason
- **Buttons:** Edit, Deactivate, Theatres, Book this theatre, Block
- **Table columns:** WHEN, PROCEDURE, PATIENT, SURGEON, STATUS

### Edit Theatre

- **Address:** `/OperationTheatre/TheatreEdit`
- **In the menu of:** opened from another page
- **Fields:** Code \*, Name \*, Theatre type \*, Location / floor, Turnover time (minutes) \*, Opens at \*, Closes at \*, Open 24 hours (e.g. emergency theatre), Equipment / features
- **Buttons:** Back, Save changes

### Operation Theatres

- **Address:** `/OperationTheatre/Theatres`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Buttons:** OT schedule, Availability, Add Theatre
- **Table columns:** CODE, NAME, TYPE, LOCATION, HOURS, TURNOVER, UPCOMING CASES, BLOCKS, STATUS

## Order Sets

### Order Sets

- **Address:** `/OrderSets`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Buttons:** Write a set, Use this set
- **Table columns:** SET, STATUS, WRITTEN BY

### Write an Order Set

- **Address:** `/OrderSets/Create`
- **In the menu of:** opened from another page
- **Fields:** Name \*, For which patients, and for which not \*, Clinical source \*
- **Buttons:** Start the draft, Back

### Versions of an Order Set

- **Address:** `/OrderSets/Details`
- **In the menu of:** opened from another page
- **Fields:** Start a new version, because \*, Switch the set off, because \*, What did you check? \*, Next review by \*, Back to a draft, because \*
- **Buttons:** Use this set, All sets, Start, Switch off, Go on writing, Approve, Send back
- **Table columns:** ORDER, TYPE, PRIORITY, WHEN THE SET IS OPENED, LEFT OUT (90 DAYS)

### Draft of an Order Set

- **Address:** `/OrderSets/Edit`
- **In the menu of:** opened from another page
- **Fields:** Name \*, For which patients, and for which not \*, Clinical source \*, Give up this draft, because \*
- **Buttons:** All versions, Add a line, Change, Up, Remove, Save, Send for approval, Withdraw the draft
- **Table columns:** ORDER, PRIORITY, WHEN THE SET IS OPENED

### Line of an Order Set

- **Address:** `/OrderSets/Line`
- **In the menu of:** opened from another page
- **Fields:** What is ordered?, Priority, Laboratory test \*, Examination \*, Procedure or care \*, Medicine \*, Route, Days (empty: until stopped), Dose, How often, At which times, Only as needed, without fixed times, Instructions for the nurse, Advice for the person who orders (optional), Already ticked when the set is opened
- **Buttons:** Save the line, Back

### Place an Order Set

- **Address:** `/OrderSets/Place`
- **In the menu of:** opened from another page
- **Fields:** Dose, How often, Times, Priority, Reason for ordering it in spite of the alert, Reason for the orders \*, Start of the medicines
- **Buttons:** Place the ticked orders, Cancel

### Orders of a Set

- **Address:** `/OrderSets/Placed`
- **In the menu of:** opened from another page
- **Buttons:** Authorise the waiting orders, All orders of the patient
- **Table columns:** ORDER, WHAT, PRIORITY, STATUS, CHANGED FROM THE SET

## Orders

### Clinical Orders

- **Address:** `/Orders`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist, LabTechnician, Pathologist, Radiologist
- **Buttons:** Open, To authorise, Finished, All types, Laboratory, Imaging, Medication, Procedure, New order
- **Table columns:** ORDER, PATIENT, WHAT, PRIORITY, STATUS, ORDERED

### New Order

- **Address:** `/Orders/Create`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, What do you want to order?, Priority, Laboratory test \*, Examination \*, Procedure \*, Medicine \*, Dose \*, Route, How often \*, At which times, Only as needed, without fixed times, Start, End (empty: until stopped), Instructions, Reason for the order \*
- **Buttons:** Place order

### Order

- **Address:** `/Orders/Details`
- **In the menu of:** opened from another page
- **Fields:** Reason for cancelling \*
- **Buttons:** Chart, All orders, Cancel order

## Patient

### Patient Management

- **Address:** `/Patient`
- **In the menu of:** All staff
- **Fields:** Search by name, email, phone, or patient ID
- **Buttons:** Add New Patient, Search, Export CSV, Export PDF, View Details, Edit Patient, Delete Patient
- **Table columns:** PATIENT ID, NAME, AGE/GENDER, CONTACT, BLOOD GROUP, STATUS, CREATED, ACTIONS

### Add New Patient

- **Address:** `/Patient/Create`
- **In the menu of:** SuperAdmin, Admin, Nurse, Receptionist, Accountant, Pharmacist, LabTechnician, Pathologist, Radiologist
- **Fields:** First name \*, Last name \*, Email \*, Phone \*, Date of Birth \*, Gender \*, Address, City, State, Country, Postal Code, Blood Group, Medical History, Allergies, Emergency Contact Name, Emergency Contact Phone
- **Buttons:** Back to Patients, Create Patient, Cancel

### Delete Patient

- **Address:** `/Patient/Delete`
- **In the menu of:** opened from another page
- **Buttons:** View Details, Back to Patients, Delete Patient, Cancel

### Patient Details

- **Address:** `/Patient/Details`
- **In the menu of:** opened from another page
- **Buttons:** Edit Patient, Insurance, Patient chart, Records & Documents, Back to Patients, Delete, Patient agrees, Patient does not want it, Add to the waiting list, Messages of the portal, Parents and carers

### Edit Patient

- **Address:** `/Patient/Edit`
- **In the menu of:** opened from another page
- **Fields:** First name \*, Last name \*, Email \*, Phone \*, Date of Birth \*, Gender \*, Address, City, State, Country, Postal Code, Blood Group, Medical History, Allergies, Emergency Contact Name, Emergency Contact Phone, Active Patient
- **Buttons:** View Details, Back to Patients, Update Patient, Cancel

### Add Insurance

- **Address:** `/Patient/InsuranceCreate`
- **In the menu of:** opened from another page
- **Fields:** Provider name, Policy number, Insurance plan, Holder name, Valid from, Valid to, Contact number, Notes, Active
- **Buttons:** Cancel, Save

### Edit Insurance

- **Address:** `/Patient/InsuranceEdit`
- **In the menu of:** opened from another page
- **Fields:** Provider name, Policy number, Insurance plan, Holder name, Valid from, Valid to, Contact number, Notes, Active
- **Buttons:** Cancel, Save

### Insurance

- **Address:** `/Patient/InsuranceList`
- **In the menu of:** opened from another page
- **Buttons:** Add Insurance, Back to Patient

## Patient Messages

### Patient Messages

- **Address:** `/PatientMessages`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist, Accountant, Pharmacist
- **Fields:** Show, Subject area
- **Buttons:** Show, Write to a patient, Open
- **Table columns:** PATIENT, SUBJECT, WRITTEN BY, STATE, LOOKED AFTER BY

### Conversation

- **Address:** `/PatientMessages/Conversation`
- **In the menu of:** opened from another page
- **Fields:** Answer \*, Note for the staff \*, Pass on to, Reason (optional), Finish (remark optional)
- **Buttons:** Patient messages, Open the chart, Take it, Give back, Send the answer, Save the note, Pass on, Finish, Open again

### Write to a Patient

- **Address:** `/PatientMessages/Create`
- **In the menu of:** opened from another page
- **Fields:** Patient \*, To, Subject area \*, Subject \*, Message \*
- **Buttons:** Send, Back

## Patient portal

### My Appointments

- **Address:** `/PatientPortal/Appointments`
- **In the menu of:** Patient
- **Fields:** Filter By Status, Reason for Cancellation (Optional), New Date & Time \*
- **Buttons:** Book New Appointment, Filter, View Details, Close, Cancel Appointment, Reschedule Appointment, Take this time, I cannot come

### Book Appointment

- **Address:** `/PatientPortal/Appointments/Book`
- **In the menu of:** Patient
- **Fields:** Which hospital would you like to visit? \*, Preferred Date \*, Preferred Time \*, What are your symptoms? \*, Additional Notes (Optional), Appointment Priority, I agree to the appointment terms and conditions
- **Buttons:** Back, Book Appointment

### Appointment Details

- **Address:** `/PatientPortal/Appointments/Details`
- **In the menu of:** Patient
- **Fields:** Reason for cancellation (optional)
- **Buttons:** My Appointments, Reschedule, Cancel appointment

### Reschedule Appointment

- **Address:** `/PatientPortal/Appointments/Reschedule`
- **In the menu of:** Patient
- **Fields:** New date & time \*
- **Buttons:** Reschedule, Back

### Bills & Payments

- **Address:** `/PatientPortal/Bills`
- **In the menu of:** Patient
- **Fields:** Filter By Status
- **Buttons:** Export CSV, Export Excel, Export PDF, Filter, View Details, Pay Bill, Download, Pay Outstanding Balance
- **Table columns:** Bill #, Date, Total Amount, Paid Amount, Due Date, Status

### Bill Details

- **Address:** `/PatientPortal/Bills/Details`
- **In the menu of:** Patient
- **Buttons:** Download invoice (PDF), My Bills, Pay this bill

### Pay Bill

- **Address:** `/PatientPortal/Bills/Pay`
- **In the menu of:** Patient
- **Buttons:** Go to secure payment, View bill, Download PDF, My Bills

### Payment

- **Address:** `/PatientPortal/Bills/Payment`
- **In the menu of:** Patient
- **Buttons:** Check again, View bill, My online payments

### My Online Payments

- **Address:** `/PatientPortal/Bills/Payments`
- **In the menu of:** Patient
- **Buttons:** Open
- **Table columns:** Date, Bill, Amount, Status

### Patient Dashboard

- **Address:** `/PatientPortal/Dashboard`
- **In the menu of:** Patient
- **Buttons:** CSV, Excel, PDF, View, View All Appointments, View All Bills, Book Appointment, View Medical Records, Pay Bills, Edit Profile
- **Table columns:** Date & Time, Doctor, Status, Bill #, Date, Amount

### Change Password

- **Address:** `/PatientPortal/Dashboard/ChangePassword`
- **In the menu of:** Patient
- **Fields:** Current password \*, New password \*, Confirm new password \*
- **Buttons:** Change password, Cancel

### My Profile

- **Address:** `/PatientPortal/Dashboard/Profile`
- **In the menu of:** Patient
- **Fields:** Profile picture (JPG or PNG, at most 2 MB) \*, First name \*, Last name \*, Phone \*, Date of birth \*, Gender \*, Blood group, Marital status, Occupation, Address, Guardian name, Guardian phone, Emergency contact, Emergency phone, Relationship
- **Buttons:** Upload, Save changes, Change password

### Discharge Reports

- **Address:** `/PatientPortal/DischargeReports`
- **In the menu of:** Patient
- **Buttons:** Medical Records, View, Download PDF
- **Table columns:** Report, Admitted, Discharged, Diagnosis, Doctor

### My Documents

- **Address:** `/PatientPortal/Documents`
- **In the menu of:** Patient
- **Fields:** Category, Title \*, Date on the document, File (PDF, JPG, PNG, DOCX; max 10 MB) \*, Description
- **Buttons:** Medical Records, Upload
- **Table columns:** Document, Category, Date, Added

### Medical Records

- **Address:** `/PatientPortal/MedicalRecords`
- **In the menu of:** Patient
- **Fields:** From Date, To Date
- **Buttons:** Download PDF Report, Prescriptions, Pathology, Radiology, Discharge Reports, Filter, Reset, View Details, Download PDF

### Medical Record

- **Address:** `/PatientPortal/MedicalRecords/Details`
- **In the menu of:** Patient
- **Buttons:** Medical Records

### Pathology Results

- **Address:** `/PatientPortal/MedicalRecords/LabResults`
- **In the menu of:** Patient
- **Fields:** From Date, To Date
- **Buttons:** Download Excel, Download PDF, Back to Medical Records, Filter, Reset
- **Table columns:** Date, Test, Result, Range, Status, Notes

### Prescriptions

- **Address:** `/PatientPortal/MedicalRecords/Prescriptions`
- **In the menu of:** Patient
- **Buttons:** Download Excel, Download PDF, Back to Medical Records
- **Table columns:** Date, Medicine, Dosage, Frequency, Duration, Qty, Amount, Bill

### Radiology Results

- **Address:** `/PatientPortal/MedicalRecords/RadiologyResults`
- **In the menu of:** Patient
- **Fields:** From Date, To Date
- **Buttons:** Download Excel, Download PDF, Back to Medical Records, Filter, Reset
- **Table columns:** Date, Test, Findings, Status, Report

### Messages

- **Address:** `/PatientPortal/Messages`
- **In the menu of:** Patient
- **Buttons:** Write to the hospital

### Conversation

- **Address:** `/PatientPortal/Messages/Conversation`
- **In the menu of:** Patient
- **Fields:** Your message \*
- **Buttons:** All messages, Send

### Write to the Hospital

- **Address:** `/PatientPortal/Messages/Create`
- **In the menu of:** Patient
- **Fields:** Hospital, What is it about? \*, Subject \*, Message \*, This is not an emergency, and I can wait for the answer. \*
- **Buttons:** Send, Back

### People

- **Address:** `/PatientPortal/People`
- **In the menu of:** Patient
- **Buttons:** Open the record, Back to my own record, End the access

### Settings

- **Address:** `/PatientPortal/Settings`
- **In the menu of:** Patient
- **Fields:** Email, Phone, Remind me the day before an appointment, Test results, documents and notes, Invoices and payments, Also tell me by e-mail that there is something new (without medical details), Send me SMS about my appointments
- **Buttons:** Save Settings, Security Settings, Privacy

### Privacy

- **Address:** `/PatientPortal/Settings/Privacy`
- **In the menu of:** Patient
- **Fields:** What do you need?, Describe it, for example what is wrong and what is right \*
- **Buttons:** Download, Send request, Back to Settings

### Security Settings

- **Address:** `/PatientPortal/Settings/Security`
- **In the menu of:** Patient
- **Buttons:** Switch on, Change Password, Sign out other devices, Back to Settings, Privacy

### Video Visits

- **Address:** `/PatientPortal/VideoVisits`
- **In the menu of:** Patient
- **Buttons:** Open
- **Table columns:** Time, Doctor, Status, Summary

### Video Visit

- **Address:** `/PatientPortal/VideoVisits/Details`
- **In the menu of:** Patient
- **Buttons:** All video visits

## Patient Records

### Records

- **Address:** `/PatientRecords`
- **In the menu of:** opened from another page
- **Fields:** Category, Title \*, Document date, File (.pdf, .jpg, .jpeg, .png, .docx; max 10 MB) \*, Description, Show to the patient in the portal
- **Buttons:** Patient details, All, OPD, IPD, Upload
- **Table columns:** DATE, TYPE, SUMMARY, DIAGNOSIS, TREATMENT, DOCTOR, DOCUMENT, CATEGORY, ADDED, SIZE, PATIENT SEES IT

## Payroll

### Payroll

- **Address:** `/Payroll`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** Month, Staff, Payment date, Notes
- **Buttons:** Generate Payroll, Apply, Reset, Mark Paid
- **Table columns:** STAFF, MONTH, BASIC, ALLOWANCES, DEDUCTIONS, NET, STATUS, PAYMENT DATE, ACTION

### Generate Payroll

- **Address:** `/Payroll/Generate`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Staff \*, Payroll Month \*, Allowances \*, Deductions \*, Notes
- **Buttons:** Back, Generate Payroll

## Portal Access

### Parents and Carers

- **Address:** `/PortalAccess`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Reason \*, Access of parents ends at the age of \*, Longest access of other carers (months) \*, Report messages without an answer after (hours) \*, Emergency number shown to patients \*
- **Buttons:** Also the ended ones, Only the present ones, Give access, End the access, Save
- **Table columns:** PATIENT, PARENT OR CARER, BASIS, CAN OPEN, STATE

### Give Access to the Portal

- **Address:** `/PortalAccess/Create`
- **In the menu of:** opened from another page
- **Fields:** Patient whose record is opened \*, Parent or carer \*, Basis \*, Last day, Appointments and video visits, Medical records, results, documents and discharge reports, Bills, Messages with the hospital, What was checked? \*, I checked the identity of this person and the right to see this record. I know of no court order or danger against it. \*
- **Buttons:** Give access, Back

## Prescription

### Prescriptions

- **Address:** `/Prescription`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Fields:** Search medicine or patient, From, To
- **Buttons:** New Prescription, Manage Medicines, Search, Clear, View, Delete
- **Table columns:** MEDICINE, DOSAGE, FREQUENCY, DURATION (DAYS), QUANTITY, TOTAL PRICE, DATE, ACTIONS

### Create Prescription

- **Address:** `/Prescription/Create`
- **In the menu of:** opened from another page
- **Fields:** Pharmacy Bill \*, Patient \*, Medicine \*, Dosage \*, Frequency \*, Duration (days) \*, Quantity \*, Unit Price \*, Instructions
- **Buttons:** Cancel, Create Prescription

### Add Medicine

- **Address:** `/Prescription/CreateMedicine`
- **In the menu of:** opened from another page
- **Fields:** Name \*, Generic Name, Category, Dosage Form \*, Strength, Manufacturer, Unit Price \*, Stock Quantity \*, Minimum Stock Level \*, Expiry Date \*, Batch Number, Active
- **Buttons:** Back to Medicines, Add Medicine, Cancel

### Prescription

- **Address:** `/Prescription/Details`
- **In the menu of:** opened from another page
- **Fields:** Amount paid \*, Paid by \*
- **Buttons:** Prescriptions, Print, Pharmacy Bill Receipt, Record payment

### Edit Medicine

- **Address:** `/Prescription/EditMedicine`
- **In the menu of:** opened from another page
- **Fields:** Name, Generic Name, Category, Dosage Form, Strength, Manufacturer, Unit Price, Stock Quantity, Minimum Stock Level, Expiry Date, Batch Number, Active
- **Buttons:** Back to Medicines, Save Changes, Cancel

### Medicine

- **Address:** `/Prescription/MedicineDetails`
- **In the menu of:** opened from another page
- **Buttons:** Medicines, Edit

### Medicines

- **Address:** `/Prescription/Medicines`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Pharmacist
- **Fields:** Search medicines
- **Buttons:** Add Medicine, Search, Reset, View, Edit
- **Table columns:** MEDICINE NAME, GENERIC NAME, DOSAGE FORM, UNIT PRICE, STOCK, MIN LEVEL, STATUS, EXPIRY, ACTIONS

## Print Settings

### Printers

- **Address:** `/PrintSettings`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Currency symbol, Footer text, Print the hospital address, phone and registration no.
- **Buttons:** Open test receipt, Add printer, Test connection, Test print, Edit, Delete, Save settings
- **Table columns:** NAME, TYPE, CONNECTION, PAPER / LANGUAGE, HOSPITAL, STATUS, LAST TEST, ACTIONS

### Test Receipt

- **Address:** `/PrintSettings/TestReceipt`
- **In the menu of:** opened from another page
- **Buttons:** Print, Close

## Privacy

### Privacy

- **Address:** `/Privacy`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Answer for the patient, Status, Who answers privacy questions, E-mail, Phone, The hospital's own additions (shown first)
- **Buttons:** Save, Copy of the whole record, Record a breach
- **Table columns:** FOUND, TITLE, PEOPLE, ASSESSMENT, STATE

### Record a data breach

- **Address:** `/Privacy/Breach`
- **In the menu of:** opened from another page
- **Fields:** Short title \*, Found on \*, What happened \*, Which information is concerned, Number of people concerned (0 = not known) \*, What was done to stop it and to limit the harm, Assessment \*, Reasons for the assessment, Regulator told on, People concerned told on, What will prevent it from happening again
- **Buttons:** Save, Back

## Procurement

### Purchase Requests

- **Address:** `/Procurement`
- **In the menu of:** All staff
- **Fields:** Department \*, Needed by \*, Why \*, Stock item 1, Description 1, Quantity 1, Stock item 2, Description 2, Quantity 2, Stock item 3, Description 3, Quantity 3, Stock item 4, Description 4, Quantity 4, Stock item 5, Description 5, Quantity 5, Note
- **Buttons:** Expiry dates, Stock transfers, New purchase order, Send for approval, Approve, Reject
- **Table columns:** Stock item, Or description, Quantity, REQUEST, DEPARTMENT, ITEMS, NEEDED BY, STATUS, ORDER, VENDOR, EXPECTED, TOTAL

### Expiry Dates

- **Address:** `/Procurement/Expiry`
- **In the menu of:** All staff
- **Fields:** Expiring within (days)
- **Buttons:** Show
- **Table columns:** MEDICINE, BATCH, IN STOCK, EXPIRES, ITEM, RECEIVED ON BILL, QUANTITY

### New Purchase Order

- **Address:** `/Procurement/Order`
- **In the menu of:** opened from another page
- **Fields:** Vendor \*, Expected on \*, Notes for the vendor, Stock item 1, Description 1, Quantity 1, Unit cost 1, Stock item 2, Description 2, Quantity 2, Unit cost 2, Stock item 3, Description 3, Quantity 3, Unit cost 3, Stock item 4, Description 4, Quantity 4, Unit cost 4, Stock item 5, Description 5, Quantity 5, Unit cost 5
- **Buttons:** Create purchase order, Cancel
- **Table columns:** STOCK ITEM, OR DESCRIPTION, QUANTITY, UNIT COST

### Purchase Order

- **Address:** `/Procurement/OrderDetails`
- **In the menu of:** opened from another page
- **Buttons:** Print, All orders
- **Table columns:** ITEM, QUANTITY, UNIT COST, TOTAL, Total before tax

### Stock Transfers

- **Address:** `/Procurement/Transfers`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** Item \*, To hospital \*, Quantity \*, Reason \*
- **Buttons:** Move
- **Table columns:** TRANSFER, ITEM, QUANTITY, FROM, TO, REASON, BY

## Public Site Admin

### Public Site Settings

- **Address:** `/PublicSiteAdmin/Settings`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Public Phone, Public Email, Public Address, Google Map Embed URL (optional), Careers Page Content, Home Title, Home Tagline, Home Font Family, Home Hero Image, Home Description, Contact Font Family, Contact Hero Image, Contact Description, Location Font Family, Location Hero Image, Location Description, Theme Preset, Primary Color, Accent Color, Surface Color, Heading Style, Button Style
- **Buttons:** Clinical Blue Balanced clinical look, Warm Care Friendly patient-first tone, High Contrast Accessibility-focused impact, Custom Use your own combination, Primary Button, Accent Button, Book Appointment, Contact Us, Save

## Purchase Bills

### Purchase Bills

- **Address:** `/PurchaseBills`
- **In the menu of:** SuperAdmin, Admin, Accountant, Pharmacist
- **Fields:** All vendors, All statuses, Any payment status
- **Buttons:** New Purchase Bill, Filter
- **Table columns:** BILL NO., VENDOR, INVOICE, DUE, TOTAL, PAID, STATUS, PAYMENT

### New Purchase Bill

- **Address:** `/PurchaseBills/Create`
- **In the menu of:** opened from another page
- **Fields:** Vendor \*, Vendor invoice no. \*, Invoice date \*, Payment due \*, Due date from the vendor's payment terms, Notes
- **Buttons:** Create draft, Cancel

### Purchase bill

- **Address:** `/PurchaseBills/Details`
- **In the menu of:** opened from another page
- **Fields:** Stock item, Description, Qty, Unit cost, Tax %, Batch, Expiry, Reason for cancelling
- **Buttons:** Purchase bills, Remove, Add, Submit for approval, Cancel bill
- **Table columns:** ITEM, STOCK ITEM, QTY, UNIT COST, TAX %, LINE TOTAL, BATCH / EXPIRY

## Quality

### Quality Dashboard

- **Address:** `/Quality`
- **In the menu of:** SuperAdmin, Admin
- **Buttons:** Report Incident

### Corrective & Preventive Actions

- **Address:** `/Quality/Capa`
- **In the menu of:** All staff
- **Fields:** What was done?, In progress
- **Buttons:** Quality dashboard, Update
- **Table columns:** TYPE, SOURCE, ACTION, OWNER, DUE, STATUS

### Incident details

- **Address:** `/Quality/Incident`
- **In the menu of:** opened from another page
- **Fields:** Status, Findings of the investigation and root cause (e.g. 5 whys, fishbone), Action type, Action to take, Responsible person, Due date, Close incident (all actions must be verified)
- **Buttons:** Incidents, Save investigation, Add action, Close incident
- **Table columns:** TYPE, ACTION, OWNER, DUE, STATUS

### Incidents

- **Address:** `/Quality/Incidents`
- **In the menu of:** All staff
- **Fields:** All statuses, All severities
- **Buttons:** Quality dashboard, Report Incident, Filter
- **Table columns:** NO., TITLE, CATEGORY, SEVERITY, OCCURRED, REPORTED BY, STATUS

### Report Incident

- **Address:** `/Quality/ReportIncident`
- **In the menu of:** All staff
- **Fields:** What happened? (short title) \*, Category \*, Severity \*, Date and time it happened \*, Location / department, Patient (record no., optional), Description \*, Immediate action taken
- **Buttons:** Submit report, Cancel

## Quality Documents

### Controlled Documents

- **Address:** `/QualityDocuments`
- **In the menu of:** All staff
- **Fields:** Search title or number, All categories
- **Buttons:** New Document, Search
- **Table columns:** NO., TITLE, CATEGORY, DEPARTMENT, EFFECTIVE VERSION, NEXT REVIEW, STATUS

### New Controlled Document

- **Address:** `/QualityDocuments/Create`
- **In the menu of:** opened from another page
- **Fields:** Document no. \*, Title \*, Category \*, Owner department, Review every (months) \*, Document file (version 1) \*, Change summary
- **Buttons:** Create draft, Cancel

### Quality document

- **Address:** `/QualityDocuments/Details`
- **In the menu of:** opened from another page
- **Buttons:** Documents
- **Table columns:** VERSION, CHANGE, FILE, AUTHOR, STATUS, APPROVAL

## Radiology

### Radiology Test Catalog

- **Address:** `/Radiology`
- **In the menu of:** SuperAdmin, Admin, Doctor, Radiologist
- **Buttons:** New Test, Order Test, View Results, Edit, Delete
- **Table columns:** TEST NAME, CODE, CATEGORY, PRICE, CONTRAST REQUIRED, PREP TIME, STATUS, ACTIONS

### Create Radiology Test

- **Address:** `/Radiology/CreateTest`
- **In the menu of:** opened from another page
- **Fields:** Test Name \*, Test Code \*, Category \*, Price (PKR) \*, Preparation Time (Hours) \*, Requires Contrast, Special Instructions, Description, Active
- **Buttons:** Back to Tests, Create Test, Cancel

### Edit Radiology Result

- **Address:** `/Radiology/EditResult`
- **In the menu of:** opened from another page
- **Fields:** Findings, Impression, Status, Result date, Performed by, Notes
- **Buttons:** Cancel, Save

### Edit Radiology Test

- **Address:** `/Radiology/EditTest`
- **In the menu of:** opened from another page
- **Fields:** Test Name \*, Test Code \*, Category \*, Price (PKR) \*, Preparation Time (Hours) \*, Requires Contrast, Special Instructions, Description, Active
- **Buttons:** Back to Tests, Save Changes, Cancel

### Order Radiology Test

- **Address:** `/Radiology/OrderTest`
- **In the menu of:** opened from another page
- **Fields:** Patient \*, Radiology Test \*, Preparation Time, Contrast Required, Special Instructions, Order Number (Optional)
- **Buttons:** Back to Results, Place Order, Cancel

### Radiology Result Details

- **Address:** `/Radiology/ResultDetails`
- **In the menu of:** opened from another page
- **Buttons:** Edit Result, Back to Results

### Radiology Results

- **Address:** `/Radiology/Results`
- **In the menu of:** SuperAdmin, Admin, Doctor, Radiologist
- **Buttons:** Order Test, Test Catalog, Ordered, In Progress, Completed, View, Edit, Delete
- **Table columns:** ORDER #, PATIENT, TEST, ORDER DATE, RESULT DATE, IMAGES, STATUS, ACTIONS

## Referral

### Referrals & TPA

- **Address:** `/Referral`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Status
- **Buttons:** Create Referral, Save
- **Table columns:** DATE, PATIENT, TYPE, REFERRED TO, STATUS, TPA PROVIDER, APPROVED, BILL, ACTION

### Create Referral

- **Address:** `/Referral/Create`
- **In the menu of:** SuperAdmin, Admin, Doctor
- **Fields:** Patient, Referral type, Referred to \*, Referral date \*, TPA provider, TPA policy number, Approved amount, Status, Referral reason, Notes
- **Buttons:** Back, Save Referral

## Report

### Reports Workspace

- **Address:** `/Report`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Accountant

### Report Builder

- **Address:** `/Report/Builder`
- **In the menu of:** opened from another page
- **Fields:** Template name \*, Report type \*, Description, All types, Clone name
- **Buttons:** Back to Reports, Create, Filter, Design, Preview, Clone, Delete
- **Table columns:** NAME, TYPE, STATUS, FIELDS, ACTIONS

### Design Template

- **Address:** `/Report/Design`
- **In the menu of:** opened from another page
- **Fields:** Name, Report Type, Description, Active, Default template, Field name \*, DB column, Display format (optional), string, Sort, left
- **Buttons:** Back to Builder, Save Template, Add Field, Preview Report
- **Table columns:** FIELD, COLUMN, TYPE, SORT

### Financial Report

- **Address:** `/Report/FinancialReport`
- **In the menu of:** SuperAdmin, Admin, Accountant
- **Fields:** FROM, TO
- **Buttons:** All reports, Today, 7 days, This month, Last month, This year, Generate, PDF, Excel, Print
- **Table columns:** #, Item, Amount, % of billed, Month, Billed, Collected, Expenses, Net

### Report Preview

- **Address:** `/Report/Preview`
- **In the menu of:** opened from another page
- **Buttons:** Back to Builder

## Results

### Results to Review

- **Address:** `/Results`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, LabTechnician, Pathologist, Radiologist
- **Fields:** Action
- **Buttons:** To review, Critical, Reviewed

## Roster

### Staff Roster

- **Address:** `/Roster`
- **In the menu of:** All staff
- **Fields:** Department, Staff member \*, Shift, From \*, To \*, Name \*, Start \*, End \*, In use
- **Buttons:** Previous week, Next week, My shifts, Print, Show, Plan, Save, Add
- **Table columns:** SHIFT

### My Shifts

- **Address:** `/Roster/Mine`
- **In the menu of:** All staff
- **Table columns:** DAY, SHIFT, DEPARTMENT

## Security Settings

### Security & Backups

- **Address:** `/SecuritySettings`
- **In the menu of:** SuperAdmin
- **Fields:** Require two-step login for Admin and SuperAdmin, Require two-step login for all staff, Test accounts without two-step login, Sign-in timeout (minutes of inactivity) \*, Keep audit logs for (days) \*, Backup folder (on the database server)
- **Buttons:** Database Backups, Save, Apply retention now
- **Table columns:** USER, ROLES, TWO-STEP LOGIN

### Database Backups

- **Address:** `/SecuritySettings/Backups`
- **In the menu of:** opened from another page
- **Fields:** How often, Time \*, Day (weekly), Keep for days \*, Folder for uploaded files
- **Buttons:** Security settings, Back up now, Save schedule
- **Table columns:** STARTED, FILE, SIZE, STATUS, VERIFIED, BY, MESSAGE

## Specialty

### Specialist Services

- **Address:** `/Specialty`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse

### Specialist Services: cardiology

- **Address:** `/Specialty?service=cardiology`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: chronic disease

- **Address:** `/Specialty?service=chronic-disease`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: dialysis

- **Address:** `/Specialty?service=dialysis`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: maternity

- **Address:** `/Specialty?service=maternity`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: mental health

- **Address:** `/Specialty?service=mental-health`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: oncology

- **Address:** `/Specialty?service=oncology`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: physiotherapy

- **Address:** `/Specialty?service=physiotherapy`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: rehabilitation

- **Address:** `/Specialty?service=rehabilitation`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Specialist Services: specialist opd

- **Address:** `/Specialty?service=specialist-opd`
- **In the menu of:** opened from another page
- **Fields:** Find a patient, Doctor, Reason \*, Next review
- **Buttons:** Open case
- **Table columns:** CASE, PATIENT, REASON, DOCTOR, NEXT REVIEW, STATUS

### Oncology

- **Address:** `/Specialty/Case`
- **In the menu of:** opened from another page
- **Buttons:** Chart, All cases
- **Table columns:** ORDER, WHAT, PRIORITY, STATUS, ORDERED

## Staff

### Staff Management

- **Address:** `/Staff`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Search, Department, Role, Status, Show 10 25 50 100 entries
- **Buttons:** Add Staff Member, Dashboard, Filter, View Details, Edit Staff, Change Password, Deactivate Staff, Delete Staff, Close, Cancel, Delete Staff Member
- **Table columns:** EMPLOYEE, DEPARTMENT, ROLE, STATUS, LAST LOGIN, ACTIONS

### Change several people

- **Address:** `/Staff/Bulk`
- **In the menu of:** opened from another page
- **Fields:** What should change?, New department \*, Select everybody
- **Buttons:** Back to staff, Change 0 selected
- **Table columns:** NAME, EMPLOYEE ID, DEPARTMENT, DESIGNATION, STATUS

### Change Password

- **Address:** `/Staff/ChangePassword`
- **In the menu of:** opened from another page
- **Fields:** New Password \*, Confirm New Password \*
- **Buttons:** View Details, Back to Staff List, View, Change Password, Cancel

### Add Staff Member

- **Address:** `/Staff/Create`
- **In the menu of:** opened from another page
- **Fields:** User Name \*, Employee ID \*, Email Address \*, First Name \*, Last Name \*, Phone Number, Department \*, Designation \*, Date of Joining \*, Salary, Initial Password \*, Confirm Password \*, Address, SuperAdmin SuperAdmin role, Admin Admin role, Doctor Doctor role, Nurse Nurse role, Staff Staff role, Accountant Accountant role, Receptionist Receptionist role, Pharmacist Pharmacist role, LabTechnician LabTechnician role, Radiologist Radiologist role, Pathologist Pathologist role, Patient Patient role
- **Buttons:** Back to Staff List, Create Staff Member, Cancel

### Staff Dashboard

- **Address:** `/Staff/Dashboard`
- **In the menu of:** opened from another page
- **Buttons:** Manage Staff, Add Staff, View, View All Staff, Add New Staff, Export Report, Bulk Actions

### Staff Details

- **Address:** `/Staff/Details`
- **In the menu of:** opened from another page
- **Buttons:** Edit Staff, Change Password, Back to Staff List, Deactivate Staff, Delete Staff Member, Close, Cancel

### Edit Staff Member

- **Address:** `/Staff/Edit`
- **In the menu of:** opened from another page
- **Fields:** Employee ID \*, Email Address \*, First Name \*, Last Name \*, Phone Number, Department \*, Designation \*, Date of Joining \*, Salary, Status, Address, SuperAdmin SuperAdmin role, Admin Admin role, Doctor Doctor role, Nurse Nurse role, Staff Staff role, Accountant Accountant role, Receptionist Receptionist role Currently assigned, Pharmacist Pharmacist role, LabTechnician LabTechnician role, Radiologist Radiologist role, Pathologist Pathologist role, Patient Patient role
- **Buttons:** View Details, Back to Staff List, Update Staff Member, Cancel, Change Password

## System Management

### Create Report

- **Address:** `/SystemManagement/CreateReport`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Report Name \*, Display Title, Report Type \*, Description, Color Scheme, Page Orientation, Header Font, Body Font, Show grid lines, Alternating row colors, Show totals row, Include timestamp in report, Display Name, db_column or key, Data type, Alignment, Can be sorted, Visible, Order
- **Buttons:** Back to Report List, Editor, Preview, Add Field, Save Report, Cancel, Back to Editor
- **Table columns:** #, FIELD NAME *, COLUMN / KEY, DATA TYPE, ALIGNMENT, SORTABLE, VISIBLE, ORDER

### Edit Report

- **Address:** `/SystemManagement/EditReport`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Select Report to Edit, Report Name \*, Display Title, Report Type \*, Description, Color Scheme, Page Orientation, Header Font, Body Font, Show grid lines, Alternating row colors, Show totals row, Include timestamp in report
- **Buttons:** Back to Report List, Editor, Preview, Add Field, Save Changes, Back
- **Table columns:** #, FIELD NAME *, COLUMN / KEY, DATA TYPE, ALIGNMENT, SORTABLE, VISIBLE, ORDER

### System Management

- **Address:** `/SystemManagement/ReportManagement`
- **In the menu of:** All staff
- **Fields:** Search report by key, name, or purpose, Accountant, Admin, Doctor, LabTechnician, Nurse, Pathologist, Patient, Pharmacist, Radiologist, Receptionist, Staff, SuperAdmin, Is active
- **Buttons:** Create Report, Edit Report, User Management, Download Report, Theme Management, Search, Reset, Save Roles, Save Status
- **Table columns:** SR#, REPORT NAME, PURPOSE, ROLES, STATUS

### Theme Management

- **Address:** `/SystemManagement/ThemeManagement`
- **In the menu of:** All staff
- **Buttons:** Currently Applied, Apply This Theme

### User Management

- **Address:** `/SystemManagement/UserManagement`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Search by Email, Name, or ID, Status Filter, Role Filter
- **Buttons:** Filter, View Details, Hospitals, Activate User, Deactivate User, Close, Copy
- **Table columns:** SR#, EMAIL, NAME, ROLES, HOSPITALS, STATUS, LAST LOGIN, ACTIONS

## Theatre Records

### Theatre Records

- **Address:** `/TheatreRecords`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse
- **Table columns:** OPERATION, PATIENT, STATUS, PRE-OPERATIVE ASSESSMENT, SURGICAL SAFETY CHECKLIST, ANAESTHESIA RECORD, SURGICAL PROCEDURE RECORD, RECOVERY ROOM RECORD

### Operation Record

- **Address:** `/TheatreRecords/Operation`
- **In the menu of:** opened from another page
- **Fields:** Role, Name \*
- **Buttons:** Chart, Add to the team

## Tpa

### TPA Management

- **Address:** `/Tpa`
- **In the menu of:** SuperAdmin, Admin, Doctor, Receptionist
- **Buttons:** Claims, Add TPA Provider, Edit
- **Table columns:** CODE, TPA PROVIDER, NETWORK / INSURER, CONTACT PERSON, EMAIL, PHONE, STATUS

### TPA Claims

- **Address:** `/Tpa/Claims`
- **In the menu of:** SuperAdmin, Admin, Doctor, Receptionist
- **Buttons:** Providers, New Claim, Open
- **Table columns:** CLAIM #, TPA PROVIDER, PATIENT, CLAIM DATE, CLAIMED, APPROVED, SETTLED, STATUS, ACTION

### Add TPA Provider

- **Address:** `/Tpa/Create`
- **In the menu of:** SuperAdmin, Admin
- **Fields:** Provider Name \*, Code, Insurance Network / Insurer, Contact Person, Contact Phone, Contact Email, Address, Active, Notes
- **Buttons:** Save, Cancel

### New TPA Claim

- **Address:** `/Tpa/CreateClaim`
- **In the menu of:** SuperAdmin, Admin, Doctor, Receptionist
- **Fields:** TPA Provider \*, Patient \*, Claim Date \*, Claimed Amount \*, Bill, Remarks
- **Buttons:** Submit Claim, Cancel

### Edit TPA Provider

- **Address:** `/Tpa/Edit`
- **In the menu of:** opened from another page
- **Fields:** Provider Name \*, Code, Insurance Network / Insurer, Contact Person, Contact Phone, Contact Email, Address, Active, Notes
- **Buttons:** Update, Cancel

## Training

### Training Records

- **Address:** `/Training`
- **In the menu of:** All staff
- **Fields:** All staff, All records
- **Buttons:** Add Training, Filter, Edit, Delete
- **Table columns:** STAFF, COURSE / CERTIFICATE, CATEGORY, PROVIDER, COMPLETED, VALID UNTIL, RESULT

### Add Training Record

- **Address:** `/Training/Create`
- **In the menu of:** opened from another page
- **Fields:** Staff member \*, Category \*, Course / certificate \*, Trainer / provider, Completed on \*, Valid until, Certificate no., Result / score, Notes
- **Buttons:** Save, Cancel

### Edit Training Record

- **Address:** `/Training/Edit`
- **In the menu of:** opened from another page
- **Fields:** Staff member \*, Category \*, Course / certificate \*, Trainer / provider, Completed on \*, Valid until, Certificate no., Result / score, Notes
- **Buttons:** Save, Cancel

## Vendors

### Vendors

- **Address:** `/Vendors`
- **In the menu of:** SuperAdmin, Admin, Accountant, Pharmacist
- **Fields:** Search name, code, contact, phone, tax no., All categories, Active
- **Buttons:** Add Vendor, Search
- **Table columns:** CODE, VENDOR, CATEGORY, CONTACT, PHONE, TERMS, RATING, STATUS

### Add Vendor

- **Address:** `/Vendors/Create`
- **In the menu of:** opened from another page
- **Fields:** Vendor code, Vendor name \*, Category \*, Contact person, Phone, Email, Address, City, Tax no. (GST / ABN / VAT), Drug / trade licence no., Terms (days) \*, Rating \*, Bank name, Account name, Account no., IFSC / BSB / SWIFT, Notes
- **Buttons:** Save, Cancel

### Vendor details

- **Address:** `/Vendors/Details`
- **In the menu of:** opened from another page
- **Buttons:** Edit, Deactivate, Vendors, New purchase bill
- **Table columns:** BILL, INVOICE, TOTAL, STATUS, PAYMENT, CODE, ITEM, STOCK, UNIT COST

### Edit Vendor

- **Address:** `/Vendors/Edit`
- **In the menu of:** opened from another page
- **Fields:** Vendor code, Vendor name \*, Category \*, Contact person, Phone, Email, Address, City, Tax no. (GST / ABN / VAT), Drug / trade licence no., Terms (days) \*, Rating \*, Bank name, Account name, Account no., IFSC / BSB / SWIFT, Notes
- **Buttons:** Save, Cancel

## Waiting List

### Waiting List

- **Address:** `/WaitingList`
- **In the menu of:** SuperAdmin, Admin, Doctor, Nurse, Receptionist
- **Fields:** Department, Doctor, Urgency, Show
- **Buttons:** Show, Free times, Add a patient, Open
- **Table columns:** PLACE, PATIENT, FOR, URGENCY, WAITED, STATE

### Add to the Waiting List

- **Address:** `/WaitingList/Create`
- **In the menu of:** opened from another page
- **Fields:** Patient \*, Department \*, Doctor, Reason for the appointment \*, Urgency, Latest day (optional), Can come at short notice, When can the patient come? (optional)
- **Buttons:** Add to the list, Back

### Waiting List Entry

- **Address:** `/WaitingList/Details`
- **In the menu of:** opened from another page
- **Fields:** Note (optional), Take off the list, because \*, Put back on the list, because \*
- **Buttons:** Change, Accepts: book it, Declines, Withdraw, Patient agrees, Patient does not want it, Take off the list, Put back

### Change a Waiting List Entry

- **Address:** `/WaitingList/Edit`
- **In the menu of:** opened from another page
- **Fields:** Department \*, Doctor, Reason for the appointment \*, Urgency, Latest day (optional), Can come at short notice, When can the patient come? (optional), Reason for the change (needed for the urgency and the latest day)
- **Buttons:** Save, Back

### Free Times

- **Address:** `/WaitingList/Free`
- **In the menu of:** SuperAdmin, Admin, Doctor, Receptionist
- **Fields:** Doctor \*, Date and time \*
- **Buttons:** Offer, Who is next?, Open
- **Table columns:** TIME, DOCTOR, DEPARTMENT, WAITING

### Offer a Free Time

- **Address:** `/WaitingList/Offer`
- **In the menu of:** opened from another page
- **Fields:** Answer until \*, Why not the next patient? \*
- **Buttons:** Offer the time, Open
