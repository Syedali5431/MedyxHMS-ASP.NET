// Takes the pictures of docs/screenshots from the running test copy and records the menu of every role (guides/access.json).
// Usage: node screenshots.js [name …]      Without names everything is taken.
const fs = require('fs'), path = require('path');
const { base, open, signIn, visit, sql, root } = require('./common');
const out = path.join(root, 'docs/screenshots'), only = process.argv.slice(2);
const one = q => sql(q).split('\n')[0].trim();
const latest = (table, where = '1=1') => one(`SELECT TOP 1 Id FROM ${table} WHERE HospitalId=1 AND ${where} ORDER BY Id DESC`);
const patient = one("SELECT TOP 1 a.PatientId FROM PatientAllergies a JOIN ClinicalNotes n ON n.PatientId=a.PatientId JOIN VitalSigns v ON v.PatientId=a.PatientId WHERE NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId=a.PatientId AND r.IsActive=1) ORDER BY a.PatientId DESC");
const tab = text => async p => { await p.locator('.nav-link', { hasText: text }).first().click(); await p.waitForTimeout(500); };
const unfold = text => async p => { await p.locator('summary, [data-bs-toggle=collapse]', { hasText: text }).first().click(); await p.waitForTimeout(500); };

// The question of an invented app. It is registered in the test copy for this picture only.
function smartLink() {
  sql("IF NOT EXISTS (SELECT 1 FROM FhirClients WHERE ClientId = 'medyx-picture') BEGIN INSERT INTO FhirClients (Name, ClientId, SecretHash, HospitalId, Resources, Purpose, IsActive, ExpiresAt, CreatedBy, CreatedAt, DisabledBy) VALUES ('Example growth chart app', 'medyx-picture', REPLICATE('0', 64), 1, 'Patient Observation AllergyIntolerance', 'Shows vital signs as curves', 1, DATEADD(year, 1, GETDATE()), 'Test', GETDATE(), ''); INSERT INTO FhirApps (FhirClientId, IsPublic, RedirectUris, LaunchUrl) VALUES (SCOPE_IDENTITY(), 1, 'https://app.example/callback', '') END");
  return '/ConnectedApps/Authorize?' + new URLSearchParams({ response_type: 'code', client_id: 'medyx-picture', redirect_uri: 'https://app.example/callback', scope: 'launch/patient patient/*.rs', state: 'picture', aud: base + '/fhir', code_challenge: 'E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM', code_challenge_method: 'S256', patientId: patient });
}

// The portal account of the tests is made at the first start, after the demo data: it gets its child and its message here, in the test copy only.
function portalPage(address) {
  sql(`DECLARE @u nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'patient.uat@hospital.com'), @p int, @child int = (SELECT Id FROM Patients WHERE PatientId = 'DEMO-D3'), @c int;
SELECT TOP 1 @p = Id FROM Patients WHERE UserId = @u;
IF @p IS NOT NULL AND @child IS NOT NULL AND NOT EXISTS (SELECT 1 FROM PortalAccesses WHERE CarerUserId = @u)
  INSERT PortalAccesses (PatientId, CarerUserId, CarerName, Basis, Evidence, MayAppointments, MayRecords, MayBills, MayMessages, GrantedBy, GrantedAt, EndsAt, EndedBy, EndReason)
  SELECT Id, @u, 'Uat Patient', 'Parent of a child', 'Demo: identity card and birth certificate', 1, 1, 1, 1, 'demo', GETDATE(), DATEADD(year, 14, CAST(DateOfBirth AS date)), '', '' FROM Patients WHERE Id = @child;
IF @p IS NOT NULL AND NOT EXISTS (SELECT 1 FROM PatientConversations WHERE PatientId = @p)
BEGIN
  INSERT PatientConversations (HospitalId, PatientId, Topic, Subject, WithUserId, WithName, WithCarer, Status, StartedAt, LastAt, TakenByUserId, TakenBy) VALUES (1, @p, 'My health', 'Demo: exercises at home', @u, 'Uat Patient', 0, 'Answered', DATEADD(hour, -30, GETDATE()), DATEADD(hour, -27, GETDATE()), '', '');
  SET @c = SCOPE_IDENTITY();
  INSERT PatientMessages (PatientConversationId, PatientId, Kind, Body, SenderUserId, SenderName, SentAt, ReadBy) VALUES (@c, @p, 'Patient', 'Demo: how often should I do the exercises?', @u, 'Uat Patient', DATEADD(hour, -30, GETDATE()), ''), (@c, @p, 'Staff', 'Demo: twice a day. Stop when it hurts, and call us.', @u, 'Sana Malik', DATEADD(hour, -27, GETDATE()), '');
END`);
  return address;
}

// name, role, address, caption, [something to do first]
const shots = [
  ['login', null, '/Account/Login', 'The sign-in page'],
  ['dashboard-admin', 'admin', '/Dashboard', 'Dashboard of an administrator'],
  ['dashboard-nurse', 'nurse', '/Dashboard', 'Dashboard of a nurse: the menu shows only what a nurse may open'],
  ['profile', 'doctor', '/Account/Profile', 'My Profile with picture and two-step sign-in'],
  ['notifications', 'doctor', '/Notifications', 'Notifications'],
  ['themes', 'doctor', '/SystemManagement/ThemeManagement', 'Choosing a theme'],
  ['patient-list', 'receptionist', '/Patient', 'Patient list with search'],
  ['patient-registration-form', 'receptionist', '/Patient/Create', 'Registering a patient', null, 'full'],
  ['patient-similar', 'receptionist', '/Patient/Create', 'A similar patient exists already: nothing is saved yet', async p => { for (const [k, v] of Object.entries({ FirstName: 'Sunita', LastName: 'Verma', Email: 'sunita.new@example.com', Phone: '9811001002', DateOfBirth: '1990-08-22' })) await p.fill('#Patient_' + k, v); await p.selectOption('#Patient_Gender', 'Female'); await p.locator('form button[type=submit]', { hasText: 'Create Patient' }).click(); await p.locator('#similarPatients').waitFor(); await p.waitForTimeout(1500); }],
  ['double-records', 'admin', '/DuplicatePatients', 'Possible double records'],
  ['double-records-compare', 'admin', '/DuplicatePatients', 'Comparing two records before a merge', async p => { await p.locator('table a', { hasText: 'Compare' }).first().click(); await p.locator('#mergeReason').waitFor(); }, 'full'],
  ['patient-details', 'doctor', `/Patient/Details/${patient}`, 'Details of a patient'],
  ['australian-details', 'admin', `/NationalData/Patient/${patient}`, 'Australian details of a patient'],
  ['patient-records', 'receptionist', `/PatientRecords/Index/${patient}`, 'Documents of a patient'],
  ['birth-records', 'receptionist', '/BirthDeath', 'Birth records'],
  ['appointments', 'receptionist', '/Appointment', 'List of appointments'],
  ['appointment-creation', 'receptionist', '/Appointment/Create', 'Booking an appointment', null, 'full'],
  ['appointment-calendar', 'receptionist', '/Appointment/Calendar', 'Appointment calendar'],
  ['opd-visits', 'doctor', '/OPD', 'Outpatient visits'],
  ['opd-visit-form', 'doctor', '/OPD/Create', 'Recording an outpatient visit', null, 'full'],
  ['referrals', 'doctor', '/Referral', 'Referrals'],
  ['ipd-admissions', 'doctor', '/IPD', 'Admissions'],
  ['ipd-admission-form', 'doctor', '/IPD/Create', 'Admitting a patient', null, 'full'],
  ['bed-overview', 'nurse', '/BedManagement', 'Bed overview with the status of every bed', p => p.evaluate(() => scrollTo(0, 0))],
  ['bed-reservations', 'nurse', '/BedFlow', 'Bed reservations and history'],
  ['discharge-reports', 'doctor', '/Discharge', 'Discharge reports'],
  ['emergency-board', 'nurse', '/Emergency', 'Live emergency board'],
  ['emergency-registration', 'receptionist', '/Emergency/Register', 'Registering an arrival', null, 'full'],
  ['emergency-visit', 'doctor', `/Emergency/Details/${latest('EmergencyVisits')}`, 'An emergency visit with triage, treatment and decision', null, 'full'],
  ['triage-scale', 'doctor', '/Emergency/Categories', 'The triage scale with its versions and approval', null, 'full'],
  ['emergency-report', 'admin', '/Emergency/Report', 'Emergency visits and waiting times'],
  ['early-warning', 'doctor', '/EarlyWarning', 'Early warning: the most urgent patients first'],
  ['early-warning-patient', 'nurse', `/Nursing/Patient/${one("SELECT TOP 1 Id FROM IPDAdmissions WHERE PatientId = 5 AND Status = 'Admitted'")}`, 'Score of a patient with its points, the alert and the course'],
  ['early-warning-scales', 'doctor', '/EarlyWarning/Scales', 'The scales of the hospital with their versions'],
  ['early-warning-scale', 'doctor', `/EarlyWarning/Scale/${one('SELECT ISNULL(MAX(Id), 0) FROM EarlyWarningScales')}?tried=true&Pulse=134&RespiratoryRate=28`, 'A draft: try it, then a second doctor decides (invented values)', null, 'full'],
  ['early-warning-new', 'doctor', `/EarlyWarning/Propose?from=${one('SELECT ISNULL(MAX(Id), 0) FROM EarlyWarningScales')}`, 'Entering a scale (invented values)'],
  ['nursing-dashboard', 'nurse', '/Nursing', 'Ward nursing: patients with tasks and doses'],
  ['nursing-patient', 'nurse', `/Nursing/Patient/${latest('IPDAdmissions', "Status='Admitted'")}`, 'Nursing page of one patient', tab('Observations')],
  ['medicine-round', 'nurse', '/Emar', 'Medicine round'],
  ['medication-chart', 'nurse', `/Emar/Chart/${one('SELECT TOP 1 PatientId FROM MedicationOrders WHERE HospitalId=1 ORDER BY Id DESC')}`, 'Medication chart of a patient'],
  ['medicine-comparison', 'doctor', '/MedicineReconciliation?show=all', 'Medicine comparison: who still needs one'],
  ['home-medicines', 'nurse', '/MedicineReconciliation/Patient/5', 'Home medicines of a patient', null, 'full'],
  ['medicine-compare', 'doctor', `/MedicineReconciliation/Compare?stage=Discharge&admissionId=${one("SELECT TOP 1 Id FROM IPDAdmissions WHERE PatientId = 5 AND Status = 'Admitted'")}`, 'Deciding about the medicines for home', null, 'full'],
  ['medicine-decisions', 'doctor', `/MedicineReconciliation/Details/${one('SELECT TOP 1 Id FROM MedicineReconciliations WHERE PatientId = 5 ORDER BY Id')}`, 'Decisions at admission and what is ordered'],
  ['discharge-medicines', 'doctor', `/Discharge/Patient?admissionId=${one("SELECT TOP 1 Id FROM IPDAdmissions WHERE PatientId = 5 AND Status = 'Admitted'")}`, 'The discharge page says whether the medicines are decided'],
  ['patient-chart', 'doctor', `/ClinicalChart/Chart/${patient}`, 'Patient chart: the banner always shows the allergies'],
  ['patient-chart-notes', 'doctor', `/ClinicalChart/Chart/${patient}`, 'Notes and forms in the chart', tab('Notes')],
  ['chart-vital-signs', 'doctor', `/ClinicalChart/Chart/${patient}`, 'Vital signs in the chart', tab('Vital')],
  ['clinical-orders', 'doctor', '/Orders', 'Clinical orders'],
  ['clinical-order-form', 'doctor', `/Orders/Create?patientId=${patient}`, 'Writing an order', null, 'full'],
  ['order-details', 'doctor', `/Orders/Details/${latest('ClinicalOrders')}`, 'An order with its history'],
  ['results-review', 'doctor', '/Results', 'Results waiting for review'],
  ['clinical-alerts', 'doctor', '/DecisionSupport', 'Clinical alerts'],
  ['alert-rules', 'doctor', '/DecisionSupport/Rules', 'Alert rules of the hospital'],
  ['pharmacy-medicines', 'pharmacist', '/Prescription/Medicines', 'Medicines with stock and expiry'],
  ['order-sets', 'doctor', '/OrderSets', 'Order sets that can be used, and those that wait for an approval (invented content)', null, 'full'],
  ['order-set-place', 'doctor', `/OrderSets/Place/${one("SELECT ISNULL(MAX(Id), 0) FROM OrderSetVersions WHERE Status = 'Approved'")}?patientId=${one("SELECT TOP 1 PatientId FROM IPDAdmissions WHERE Status = 'Admitted' AND HospitalId = 1 ORDER BY Id DESC")}`, 'Placing a set: every line can be left out, the notes of the checks are at the line', null, 'full'],
  ['order-set-placed', 'doctor', `/OrderSets/Placed/${one('SELECT ISNULL(MAX(Id), 0) FROM OrderSetUses')}`, 'The orders of a set, with what was changed and left out', null, 'full'],
  ['order-set-draft', 'doctor', `/OrderSets/Edit/${one("SELECT ISNULL(MAX(Id), 0) FROM OrderSetVersions WHERE Status = 'Draft'")}`, 'Writing a set', null, 'full'],
  ['order-set-approve', 'doctor', `/OrderSets/Details/${one("SELECT ISNULL(MAX(OrderSetId), 0) FROM OrderSetVersions WHERE Status = 'Awaiting approval'")}`, 'A second doctor approves a set or sends it back', null, 'full'],
  ['controlled-medicines', 'pharmacist', '/ControlledMedicines', 'Controlled medicines: places, counts and open points'],
  ['controlled-register', 'nurse', `/ControlledMedicines/Register/${one('SELECT ISNULL(MAX(Id), 0) FROM ControlledRegisters')}`, 'Register of a ward with the balance after each entry (invented medicine)', null, 'full'],
  ['controlled-count', 'nurse', `/ControlledMedicines/Count/${one('SELECT ISNULL(MAX(ControlledPlaceId), 0) FROM ControlledRegisters')}`, 'Counting with a second person'],
  ['controlled-dose', 'nurse', `/Emar/Chart/${one("SELECT ISNULL(MAX(PatientId), 0) FROM MedicationOrders WHERE MedicineName LIKE 'Demonstrol%'")}`, 'A dose of a controlled medicine on the medication chart (invented medicine)', async p => { const d = p.locator('details:has(.controlled-dose)').first(); await d.locator('summary').click(); await d.scrollIntoViewIfNeeded(); await p.waitForTimeout(400); }],
  ['controlled-setup', 'pharmacist', '/ControlledMedicines/Medicines', 'Which medicines are controlled, and where they are kept', null, 'full'],
  ['pharmacy-prescriptions', 'pharmacist', '/Prescription', 'Prescriptions'],
  ['pharmacy-prescription-form', 'doctor', '/Prescription/Create', 'Creating a prescription', null, 'full'],
  ['pharmacy-bill-payment', 'pharmacist', `/Prescription/Details/${one('SELECT TOP 1 p.Id FROM Prescriptions p JOIN PharmacyBills b ON b.Id = p.PharmacyBillId WHERE b.TotalAmount > b.PaidAmount ORDER BY p.Id')}`, 'A prescription with its bill and a payment', null, 'full'],
  ['pharmacy-medicine-form', 'pharmacist', '/Prescription/CreateMedicine', 'Adding a medicine', null, 'full'],
  ['medicine-reference', 'pharmacist', '/MedicineReference', 'Medicine reference: imported lists with source, version and approval'],
  ['medicine-links', 'pharmacist', '/MedicineReference/Links', 'Linking the medicines of the hospital to the reference'],
  ['laboratory-tests', 'lab', '/Lab', 'Catalogue of laboratory tests'],
  ['laboratory-samples', 'lab', '/Lab/Samples', 'Specimen tracking'],
  ['laboratory-results', 'lab', '/Lab/Results', 'Laboratory results'],
  ['laboratory-result-details', 'pathologist', `/Lab/ResultDetails/${latest('LabResults')}`, 'A laboratory result'],
  ['laboratory-quality-control', 'lab', '/LabQuality', 'Quality control and analyser import'],
  ['laboratory-analysers', 'lab', '/LabDevices', 'Connected analysers'],
  ['laboratory-analyser-messages', 'lab', '/LabDevices/Messages', 'Messages of the analysers'],
  ['imaging-report-authorised', 'radiologist', `/Radiology/EditResult/${one('SELECT TOP 1 s.RadiologyResultId FROM ImagingStudies s JOIN RadiologyResults r ON r.Id=s.RadiologyResultId WHERE s.AuthorisedAt IS NOT NULL AND ISNULL(r.HospitalId,1)=1 ORDER BY s.Id DESC')}`, 'Correcting an authorised report takes the authorisation back', null, 'full'],
  ['radiology-tests', 'radiologist', '/Radiology', 'Catalogue of examinations'],
  ['radiology-results', 'radiologist', '/Radiology/Results', 'Radiology results'],
  ['imaging-worklist', 'radiologist', '/Imaging', 'Imaging worklist'],
  ['imaging-study', 'radiologist', `/Imaging/Study/${one('SELECT TOP 1 RadiologyResultId FROM ImagingStudies WHERE HospitalId=1 ORDER BY Id DESC')}`, 'One examination with its steps'],
  ['operation-theatre-schedule', 'doctor', '/OperationTheatre', 'Operation schedule'],
  ['operation-booking-form', 'doctor', '/OperationTheatre/Create', 'Booking an operation', null, 'full'],
  ['theatre-availability', 'doctor', '/OperationTheatre/Availability', 'Free and booked theatre times'],
  ['theatre-records', 'doctor', '/TheatreRecords', 'Theatre records'],
  ['surgical-safety-checklist', 'doctor', `/ClinicalChart/Form?key=ot-checklist&patientId=${patient}&otScheduleId=${one(`SELECT TOP 1 Id FROM OTSchedules WHERE PatientId=${patient} ORDER BY Id DESC`) || latest('OTSchedules')}`, 'Surgical safety checklist', null, 'full'],
  ['blood-bank', 'nurse', '/BloodBank', 'Blood stock'],
  ['blood-bags', 'lab', '/BloodBank/Units', 'Bags of blood'],
  ['blood-tests', 'lab', '/BloodBank/Tests?patientId=1', 'Blood group and cross-match of a patient', null, 'full'],
  ['blood-issue', 'doctor', '/BloodBank/Issue?patientId=1', 'Issuing blood', null, 'full'],
  ['blood-transfusions', 'nurse', '/BloodBank/Transfusions', 'Transfusions and reactions'],
  ['ambulance-dispatches', 'receptionist', '/Ambulance/Dispatches', 'Ambulance trips'],
  ['billing-list', 'accountant', '/Billing', 'Bills'],
  ['billing-create', 'accountant', '/Billing/Create', 'Creating a bill', null, 'full'],
  ['billing-details', 'accountant', `/Billing/Details/${latest('Bills')}`, 'A bill with items and payments'],
  ['billing-pay', 'accountant', `/Billing/Pay/${latest('Bills', "Status<>'Paid' AND TotalAmount>PaidAmount")}`, 'Taking a payment'],
  ['online-payments', 'accountant', '/Billing/OnlinePayments', 'Payments of patients in the portal'],
  ['test-charges', 'accountant', '/Billing/TestCharges', 'Ordered tests and their bills'],
  ['financial-report', 'accountant', '/Report/FinancialReport', 'Financial report'],
  ['insurance-claims', 'accountant', '/Claims', 'Insurance claims by status'],
  ['insurance-claim-form', 'admin', '/Tpa/CreateClaim', 'Creating a claim', null, 'full'],
  ['insurance-claim-details', 'accountant', `/Claims/Details/${one('SELECT TOP 1 c.Id FROM TpaClaims c JOIN TpaClaimEvents e ON e.TpaClaimId=c.Id WHERE ISNULL(c.HospitalId,1)=1 ORDER BY c.Id DESC')}`, 'A claim with its history'],
  ['insurance-claim-files', 'accountant', '/Claims/Exchange', 'Claim files for insurers and their answers'],
  ['inventory-items', 'admin', '/Inventory', 'Inventory items'],
  ['inventory-low-stock', 'admin', '/Inventory/LowStock', 'Items that must be ordered'],
  ['purchasing', 'admin', '/Procurement', 'Purchase requests and orders'],
  ['purchase-order', 'admin', `/Procurement/OrderDetails/${one('SELECT TOP 1 Id FROM PurchaseOrders ORDER BY Id DESC')}`, 'A purchase order'],
  ['expiry-dates', 'pharmacist', '/Procurement/Expiry?days=365', 'Items and medicines that expire soon'],
  ['stock-transfers', 'admin', '/Procurement/Transfers', 'Moving stock to another hospital'],
  ['vendors', 'admin', '/Vendors', 'Vendors'],
  ['hr-staff-list', 'admin', '/Staff', 'Staff list'],
  ['hr-staff-form', 'admin', '/Staff/Create', 'Adding a staff member', null, 'full'],
  ['staff-password', 'admin', `/Staff/ChangePassword/${one("SELECT Id FROM AspNetUsers WHERE Email='nurse2.uat@hospital.com'")}`, 'Setting the password of a staff member', null, 'full'],
  ['staff-roster', 'admin', '/Roster', 'Staff roster of a week'],
  ['attendance', 'admin', '/Attendance', 'Attendance'],
  ['leave-requests', 'admin', '/Leave', 'Leave requests'],
  ['payroll', 'admin', '/Payroll', 'Payroll records'],
  ['payroll-generate', 'admin', '/Payroll/Generate', 'Generating payroll', null, 'full'],
  ['reports-workspace', 'admin', '/Report', 'Reports workspace'],
  ['report-example', 'admin', '/Report?reportKey=R6', 'A report'],
  ['messaging', 'nurse', '/Messaging', 'Internal messages'],
  ['front-office', 'receptionist', '/FrontOffice', 'Front office'],
  ['certificates', 'admin', '/Certificate', 'Certificates and ID cards'],
  ['quality-dashboard', 'admin', '/Quality', 'Quality dashboard'],
  ['incident-report-form', 'nurse', '/Quality/ReportIncident', 'Reporting an incident', null, 'full'],
  ['patient-messages', 'nurse', '/PatientMessages', 'Messages of patients that wait for an answer'],
  ['patient-conversation', 'nurse', `/PatientMessages/Conversation/${one("SELECT ISNULL(MIN(Id), 0) FROM PatientConversations WHERE WithCarer = 1")}`, 'A conversation with a parent, with a note for the staff', null, 'full'],
  ['patient-message-new', 'nurse', `/PatientMessages/Create?patientId=${one("SELECT ISNULL(MIN(PatientId), 0) FROM PatientConversations WHERE WithCarer = 1")}`, 'Writing to a parent', null, 'full'],
  ['portal-access', 'admin', '/PortalAccess', 'Parents and carers with access to the portal, and the rules', null, 'full'],
  ['portal-access-give', 'admin', '/PortalAccess/Create', 'Giving a parent or carer access', null, 'full'],
  ['growth-chart', 'nurse', `/Growth/Patient/${one("SELECT TOP 1 PatientId FROM GrowthMeasurements GROUP BY PatientId ORDER BY COUNT(*) DESC, PatientId DESC")}`, 'Growth of a child with the percentiles of the approved reference', null, 'full'],
  ['growth-record', 'nurse', `/Growth/Patient/${one("SELECT TOP 1 PatientId FROM GrowthMeasurements GROUP BY PatientId ORDER BY COUNT(*) DESC, PatientId DESC")}`, 'Recording a measurement', async p => { await p.locator('main details > summary').first().click(); }],
  ['growth-references', 'doctor', '/Growth/References', 'Growth references with source and approval', async p => { await p.locator('main details > summary').first().click(); }, 'full'],
  ['care-list', 'nurse', '/CareDecisions', 'Care decisions of the patients in the wards', null, 'full'],
  ['care-patient', 'doctor', `/CareDecisions/Patient/${one("SELECT TOP 1 PatientId FROM AdvanceCareDocuments ORDER BY Id")}`, 'Resuscitation decision and advance care plan of a patient', null, 'full'],
  ['dose-limits', 'pharmacist', '/DoseLimits', 'Dose limits of the hospital', null, 'full'],
  ['dose-limit', 'doctor', `/DoseLimits/Limit/${one("SELECT MIN(Id) FROM DoseLimits")}?dose=2%20tablets&strength=10%20mg&times=3`, 'A dose limit with a trial', null, 'full'],
  ['dose-limit-new', 'pharmacist', '/DoseLimits/Propose', 'Entering a dose limit', null, 'full'],
  ['dose-check', 'nurse', `/DoseLimits/Patient/${one("SELECT TOP 1 PatientId FROM MedicationOrders WHERE GenericName = 'Demonstrol' OR MedicineName LIKE 'Demonstrol%' ORDER BY Id")}`, 'Weight, kidney value and medicines of a patient', null, 'full'],
  ['kitchen-list', 'nurse', '/Diet', 'Diets of the wards, as the kitchen prints them', null, 'full'],
  ['diet-order', 'nurse', `/Diet/Stay/${one("SELECT TOP 1 IPDAdmissionId FROM DietOrders ORDER BY Id")}`, 'Diets of a patient', null, 'full'],
  ['draft-note', 'doctor', `/ClinicalChart/Chart/${one("SELECT TOP 1 PatientId FROM IPDAdmissions WHERE Status = 'Admitted' AND HospitalId = 1 ORDER BY Id")}`, 'A draft of a note beside the entries of the record', async p => { await p.locator('#t-notes').click(); await p.locator('#notes details > summary').first().click(); await p.locator('[data-draft-ask]').first().click(); await p.locator('[data-draft-lines] input').first().waitFor({ timeout: 240000 }); await p.locator('[data-draft-lines] input').first().check(); await p.locator('.draft-panel').first().scrollIntoViewIfNeeded(); }, 'full'],
  ['draft-overview', 'doctor', '/Drafts', 'Drafts of notes and how they were used', null, 'full'],
  ['bed-forecast', 'nurse', '/BedFlow/Forecast', 'Free beds of the coming days', null, 'full'],
  ['ledger', 'accountant', '/Ledger', 'Ledger with income, balance sheet and accounts', null, 'full'],
  ['ledger-postings', 'accountant', '/Ledger/Entries', 'Postings'],
  ['ledger-new-posting', 'accountant', '/Ledger/Create', 'A posting by hand', null, 'full'],
  ['ledger-account', 'accountant', `/Ledger/Account/${one("SELECT ISNULL(MIN(Id), 0) FROM LedgerAccounts WHERE UsedFor = 'Patients' AND HospitalId = 1")}`, 'Statement of an account'],
  ['ledger-accounts', 'accountant', '/Ledger/Accounts', 'Accounts of the ledger'],
  ['waiting-list', 'receptionist', '/WaitingList', 'Patients who wait for an appointment'],
  ['waiting-list-add', 'receptionist', '/WaitingList/Create', 'Adding a patient to the waiting list', null, 'full'],
  ['free-times', 'receptionist', '/WaitingList/Free', 'Free times and open offers', null, 'full'],
  ['waiting-list-offer', 'receptionist', `/WaitingList/Offer?doctorId=${one("SELECT ISNULL(MAX(DoctorId), 0) FROM Appointments WHERE Notes = 'Demo: cancelled by the patient'")}&startsAt=${one("SELECT CONCAT(CONVERT(char(10), MAX(AppointmentDate), 23), 'T16:40') FROM Appointments WHERE Notes = 'Demo: cancelled by the patient'")}`, 'Who is next for this time?', null, 'full'],
  ['waiting-list-entry', 'receptionist', `/WaitingList/Details/${one("SELECT ISNULL(MIN(Id), 0) FROM WaitingListEntries")}`, 'An entry with SMS choice and history', null, 'full'],
  ['sms-settings', 'admin', '/Cms/NotificationSettings', 'SMS about appointments in the notification settings', async p => { await p.locator('#appointment-sms').evaluate(e => e.scrollIntoView({ behavior: 'instant' })); await p.waitForTimeout(400); }],
  ['cultures', 'lab', '/Microbiology', 'Cultures in work'],
  ['culture-entry', 'lab', `/Microbiology/Culture/${one("SELECT ISNULL(MAX(Id), 0) FROM LabResults WHERE AccessionNumber = 'DEMO-C9'")}`, 'Entering a culture', null, 'full'],
  ['culture-isolate', 'lab', `/Microbiology/Isolate/${one("SELECT ISNULL(MAX(Id), 0) FROM LabResults WHERE AccessionNumber = 'DEMO-C9'")}`, 'An organism with its table of antibiotics (invented content)', null, 'full'],
  ['culture-report', 'doctor', `/Microbiology/Report/${one("SELECT ISNULL(MAX(Id), 0) FROM LabResults WHERE AccessionNumber = 'DEMO-C8'")}`, 'The report as the ward reads it (invented content)', null, 'full'],
  ['resistance', 'doctor', '/Microbiology/Resistance', 'Resistance in a period (invented content)', null, 'full'],
  ['microbiology-lists', 'pathologist', '/Microbiology/Lists', 'Organisms, antibiotics, standard and alert rules of the hospital (invented content)', null, 'full'],
  ['infection-control', 'nurse', '/InfectionControl', 'Infection control; a culture that needs a decision stands at the top'],
  ['quality-indicators', 'admin', '/InfectionControl/Indicators', 'Quality indicators'],
  ['equipment-register', 'admin', '/Equipment', 'Equipment register'],
  ['specialist-services', 'doctor', '/Specialty', 'Specialist services'],
  ['specialist-oncology', 'doctor', '/Specialty?service=oncology', 'Oncology cases'],
  ['specialist-maternity', 'doctor', '/Specialty?service=maternity', 'Maternity cases'],
  ['specialist-case', 'doctor', `/Specialty/Case/${latest('SpecialtyCases')}`, 'A specialist case with its forms'],
  ['telemedicine-sessions', 'doctor', '/LiveConsultation?show=all', 'Video consultations'],
  ['telemedicine-schedule', 'doctor', '/LiveConsultation/Schedule', 'Planning an online consultation', null, 'full'],
  ['telemedicine-session', 'admin', `/LiveConsultation/Details/${one("SELECT TOP 1 Id FROM LiveConsultationSessions WHERE ISNULL(HospitalId,1)=1 ORDER BY CASE Status WHEN 'Completed' THEN 0 ELSE 1 END, CASE WHEN EXISTS (SELECT 1 FROM VideoVisits v WHERE v.LiveConsultationSessionId=LiveConsultationSessions.Id) THEN 0 ELSE 1 END, Id DESC")}`, 'A video consultation with consent and history'],
  ['patient-portal-video-visits', 'patient', '/PatientPortal/VideoVisits', 'Video visits in the patient portal'],
  ['administration-user-management', 'admin', '/SystemManagement/UserManagement', 'User management'],
  ['roles-and-permissions', 'admin', `/Staff/Edit/${one("SELECT Id FROM AspNetUsers WHERE Email='nurse2.uat@hospital.com'")}`, 'Roles of a staff member', null, 'full'],
  ['staff-hospital-access', 'admin', '/Hospital/Access/1', 'Hospitals in which a person works'],
  ['module-management', 'superadmin', '/ModuleManagement', 'Switching modules on and off'],
  ['user-module-access', 'superadmin', `/ModuleManagement/UserAccess?userId=${one("SELECT Id FROM AspNetUsers WHERE Email='nurse2.uat@hospital.com'")}`, 'Modules of one person'],
  ['security-and-backups', 'superadmin', '/SecuritySettings', 'Security settings, with two-step sign-in for all staff', null, 'full'],
  ['privacy-requests', 'admin', '/Privacy', 'Privacy requests of patients and the data-breach register'],
  ['data-breach-form', 'admin', '/Privacy/Breach', 'Recording a possible data breach', null, 'full'],
  ['privacy-policy', null, '/Home/Privacy', 'The privacy policy for patients and visitors'],
  ['staff-dashboard', 'admin', '/Staff/Dashboard', 'Staff dashboard with export and bulk changes'],
  ['staff-bulk-changes', 'admin', '/Staff/Bulk', 'Changing several staff members at once'],
  ['database-backups', 'superadmin', '/SecuritySettings/Backups', 'Backups'],
  ['system-configuration', 'admin', '/PrintSettings', 'Printers, currency and receipt footer'],
  ['licence', 'superadmin', '/License', 'Licence status'],
  ['audit-log', 'admin', '/Audit', 'Audit log'],
  ['website-cms', 'admin', '/Cms', 'Pages of the public website'],
  ['connections-fhir', 'admin', '/Integrations/Fhir', 'Programs that may read data with FHIR'],
  ['connected-app-permission', 'nurse', smartLink(), 'A nurse decides whether an app may read a record'],
  ['connections-pacs', 'admin', '/Integrations/Pacs', 'Connection to the image archive'],
  ['connections-single-sign-on', 'superadmin', '/Integrations/SignOn', 'Settings for single sign-on', null, 'full'],
  ['connections-mobile', 'admin', '/Integrations/Mobile', 'Settings for the mobile app and signed-in devices'],
  ['my-devices', 'patient', '/MyDevices', 'Own phones signed in with the app'],
  ['languages', 'admin', '/Languages', 'Which languages the hospital offers', null, 'full'],
  ['language-words', 'doctor', '/Languages/Words/es', 'The words of a language and their approval'],
  ['sign-in-single-sign-on', null, '/Account/Login', 'The sign-in page with the button of the organisation', undefined, undefined, 'sso'],
  ['patient-portal-arabic', 'patient', '/PatientPortal/Dashboard', 'The patient portal in Arabic', p => speak(p, 'ar'), undefined, 'ar'],
  ['dashboard-spanish', 'nurse', '/Dashboard', 'The dashboard of a nurse in Spanish', p => speak(p, 'es'), undefined, 'es'],
  ['connections-video', 'admin', '/Integrations/Telemedicine', 'Settings for video consultations'],
  ['patient-portal-dashboard', 'patient', '/PatientPortal/Dashboard', 'Patient portal: start page'],
  ['patient-portal-booking', 'patient', '/PatientPortal/Appointments/Book', 'Booking in the patient portal', null, 'full'],
  ['portal-offer', 'patient', '/PatientPortal/Appointments', 'A free time offered in the portal', async p => { sql(`DECLARE @p int = (SELECT TOP 1 p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient.uat@hospital.com'); IF NOT EXISTS (SELECT 1 FROM WaitingListEntries WHERE PatientId = @p) BEGIN INSERT WaitingListEntries (HospitalId, PatientId, DepartmentId, Urgency, Reason, Availability, ShortNotice, Status, AddedBy, AddedAt, ChangedAt, CloseReason) SELECT TOP 1 1, @p, DepartmentId, 'Routine', 'Demo: check', '', 1, 'Offered', 'demo', DATEADD(day, -20, GETDATE()), GETDATE(), '' FROM Doctors WHERE IsActive = 1 ORDER BY Id; INSERT WaitingListOffers (WaitingListEntryId, DoctorId, StartsAt, AnswerBy, Status, OfferedBy, OfferedAt, PassedOverReason, ToldBy, AnsweredBy, AnswerNote) SELECT TOP 1 SCOPE_IDENTITY(), Id, DATEADD(minute, 910, CONVERT(datetime, CONVERT(date, DATEADD(day, 9, GETDATE())))), DATEADD(hour, 24, GETDATE()), 'Open', 'demo', GETDATE(), '', '', '', '' FROM Doctors WHERE IsActive = 1 ORDER BY Id; END`); await p.reload(); await p.waitForTimeout(900); }],
  ['portal-messages', 'patient', portalPage('/PatientPortal/Messages'), 'Messages in the patient portal'],
  ['portal-message-write', 'patient', '/PatientPortal/Messages/Create', 'Writing to the hospital', null, 'full'],
  ['portal-people', 'patient', '/PatientPortal/People', 'People you care for'],
  // The pages of the own account are closed while the record of a child is open, so they come before it.
  ['patient-portal-settings', 'patient', '/PatientPortal/Settings', 'Choosing which messages to get'],
  ['patient-portal-security', 'patient', '/PatientPortal/Settings/Security', 'Two-step sign-in, devices and recent sign-ins in the portal'],
  ['patient-portal-privacy', 'patient', '/PatientPortal/Settings/Privacy', 'A copy of one\'s own information and privacy requests', null, 'full'],
  ['portal-acting', 'patient', '/PatientPortal/People', 'The record of a child is open', async p => { await Promise.all([p.waitForNavigation(), p.locator('[data-person] button').first().click()]); await p.waitForTimeout(1200); }],
  ['patient-portal-records', 'patient', '/PatientPortal/MedicalRecords', 'Medical records in the patient portal'],
  ['patient-portal-bills', 'patient', '/PatientPortal/Bills', 'Bills in the patient portal'],
  ['ai-chatbot', 'nurse', '/Nursing', 'The assistant with suggestions for the page', p => chat(p)],
  ['ai-chatbot-conversation', 'receptionist', '/Patient/Create', 'A conversation with a follow-up question', p => chat(p, 'How do I register a patient?', 'And how do I add the insurance?')],
  ['ai-chatbot-page-help', 'receptionist', '/Patient/Create', 'The assistant names the fields that are still empty', async p => { await p.locator('form button[type=submit]', { hasText: 'Create Patient' }).click(); await chat(p, 'Why is this form not saving?'); }],
  ['ai-chatbot-refusal', 'nurse', '/Emar', 'Questions about treatment are not answered', p => chat(p, 'What dose of paracetamol should I give this child?')],
  ['ai-chatbot-settings', 'admin', '/ChatbotAdmin/Settings', 'Settings of the assistant', null, 'full'],
  ['ai-chatbot-analytics', 'admin', '/ChatbotAdmin/Analytics', 'Use of the assistant and questions without an answer'],
];

const speak = async (p, code) => { await Promise.all([p.waitForNavigation(), p.locator('#languageForm select').selectOption(code)]); await p.waitForTimeout(700); };
// Some pictures need a setting for a moment. It is put back at once.
const setting = (key, value) => sql(`UPDATE Settings SET Value = N'${value.replace(/'/g, "''")}' WHERE [Key] = '${key}'`), valueOf = key => one(`SELECT Value FROM Settings WHERE [Key] = '${key}'`);
async function offer(admin, codes) { await visit(admin, '/Languages'); for (const c of ['es', 'fr', 'ar']) await admin.locator(`[name=enabled][value=${c}]`).setChecked(codes.includes(c)); await Promise.all([admin.waitForNavigation(), admin.locator('form[action="/Languages/Save"] button').click()]); }
async function chat(page, ...questions) {
  if (await page.locator('#medyxAssistantOpen').isVisible()) await page.click('#medyxAssistantOpen');
  await page.locator('.ma-start, .ma-message').first().waitFor();
  const terms = page.getByRole('button', { name: 'I agree, start' });
  if (await terms.count()) { await terms.click(); await page.locator('.ma-chips').first().waitFor(); }
  else if (await page.locator('.ma-message').count()) { await page.click('.ma-new'); await page.locator('.ma-start').waitFor(); }
  for (const q of questions) {
    const before = await page.locator('.ma-assistant').count();
    await page.fill('#medyxAssistantQuestion', q); await page.keyboard.press('Enter');
    for (let i = 0; i < 240 && !(await page.locator('.ma-assistant').count() > before && !(await page.locator('.ma-typing').isVisible())); i++) await page.waitForTimeout(250);
  }
  await page.waitForTimeout(600);
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  const browser = await open(), pages = {}, access = {}, failed = [];
  const index = fs.existsSync(path.join(out, 'index.json')) ? JSON.parse(fs.readFileSync(path.join(out, 'index.json'))) : {};
  const staff = ['superadmin', 'admin', 'doctor', 'nurse', 'receptionist', 'accountant', 'pharmacist', 'lab', 'pathologist', 'radiologist'];
  for (const role of staff.concat('patient')) if (!only.length || shots.some(s => (s[1] === role || role === 'admin' && /^(ar|es)$/.test(s[6])) && only.includes(s[0]))) {
    const page = pages[role] = await signIn(browser, role);
    await page.setViewportSize({ width: 1440, height: 900 });
    if (role !== 'patient') access[role] = await page.evaluate(() => [...document.querySelectorAll('.staff-sidebar-sublink, a.staff-sidebar-link[href^="/"]')].map(a => {
      const box = a.closest('.collapse'), head = box && document.querySelector(`[href="#${box.id}"]`);
      return { menu: (head ? head.textContent.trim().replace(/\s+/g, ' ') + ' > ' : '') + a.textContent.trim().replace(/\s+/g, ' '), url: a.getAttribute('href') };
    }));
  }
  if (!only.length) fs.writeFileSync(path.join(__dirname, 'guides/access.json'), JSON.stringify(access, null, 1) + '\n');
  if (process.env.MENUS === '1') { await browser.close(); return; } // only the menus, no pictures
  for (const [name, role, url, caption, before, size, needs] of shots) {
    if (only.length && !only.includes(name)) continue;
    let page = pages[role], own, undo = async () => {};
    if (needs === 'sso') { const keys = { Enabled: 'true', Name: 'Harbour Health account', Authority: 'https://login.example', ClientId: 'medyx' }, old = Object.keys(keys).map(k => [k, valueOf('Sso:' + k)]); for (const k in keys) setting('Sso:' + k, keys[k]); undo = async () => old.forEach(([k, v]) => setting('Sso:' + k, v)); }
    if (/^(ar|es)$/.test(needs)) { const old = valueOf('Languages:Enabled').split(','); await offer(pages.admin, ['es', 'fr', 'ar']); undo = async () => { await speak(page, 'en').catch(() => {}); await offer(pages.admin, old); }; }
    try {
      if (!role) { own = await browser.newContext({ viewport: { width: 1440, height: 900 } }); page = await own.newPage(); page.problems = []; }
      const r = await visit(page, url); await page.waitForTimeout(900);
      if (r.status() !== 200 || /AccessDenied|FeatureLocked|Account\/Login/.test(page.url()) && role) throw new Error(`${r.status()} ${page.url()}`);
      if (before) await before(page);
      // The round help button would cover parts of forms on long pictures.
      if (size === 'full') await page.addStyleTag({ content: '#medyxAssistantOpen{visibility:hidden}' }).catch(() => {});
      await page.screenshot({ path: path.join(out, name + '.png'), fullPage: size === 'full' });
      index[name] = { caption, page: url.replace(/(\/|=)[0-9a-f-]{8,}/gi, '$1{id}').replace(/(\/|Id=)\d+/g, '$1{id}'), role: role || 'visitor' };
      console.log('ok   ' + name);
    } catch (e) { failed.push(name); console.log(`FAIL ${name} (${url}): ${e.message.split('\n')[0]}`); }
    await undo(); if (own) await own.close();
  }
  fs.writeFileSync(path.join(out, 'index.json'), JSON.stringify(index, null, 1) + '\n');
  await browser.close(); console.log(`${failed.length} failed of ${only.length || shots.length}`); process.exitCode = failed.length ? 1 : 0;
})().catch(e => { console.error(e); process.exit(2); });
