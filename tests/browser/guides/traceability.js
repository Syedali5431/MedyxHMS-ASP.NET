// Writes docs/reference/TRACEABILITY_MATRIX.md: requirement -> code -> tables -> tests -> guide -> state.
// Fails when a controller, service, table, test or guide named here does not exist. Usage: node guides/traceability.js
const fs = require('fs'), path = require('path'), root = path.join(__dirname, '../../..');
const V = 'IMPLEMENTED AND VERIFIED', N = 'IMPLEMENTED BUT NOT FULLY TESTED', P = 'PARTIALLY IMPLEMENTED', B = 'BLOCKED BY EXTERNAL DEPENDENCY', C = 'REQUIRES CLINICAL VALIDATION', X = 'NOT IMPLEMENTED';
// id, requirement, controllers, services, tables, tests, guide, state, note
const rows = [
  ['MD1', 'Sign-in and dashboard', 'Account Dashboard', 'ConcurrentSessionService SecurityPolicyService MFAService', 'UserSessions', 'security sign-in-together sessions SecurityRulesTests SignInRuleTests TwoStepSetupTests', 'getting-started', V],
  ['MD2', 'Patient registration, insurance, documents, search, export', 'Patient PatientRecords PatientLookup', 'PatientService', 'Patients PatientInsurances PatientDocuments', 'workflows clinical records PatientRecordsTests', 'patients', V],
  ['MD3', 'Appointments, conflicts, website requests', 'Appointment Cms Site', 'AppointmentService', 'Appointments PublicAppointmentRequests', 'workflows portal', 'appointments', V],
  ['MD4', 'Outpatient visits with fee and bill', 'OPD', 'OPDService', 'OPDVisits', 'workflows deletions', 'outpatients', V],
  ['MD5', 'Admissions, transfers, charges, discharge report', 'IPD Discharge', 'IPDService DischargeService', 'IPDAdmissions DischargeSummaries', 'clinical operations actions', 'inpatients', V],
  ['MD6', 'Bills, payments, receipts', 'Billing', 'BillingService', 'Bills BillItems Payments', 'workflows payments', 'billing', V, 'Never more than is owed, also with two cashiers at once'],
  ['MD7', 'Prescriptions, medicines, stock, expiry', 'Prescription', 'PrescriptionService', 'Prescriptions Medicines PharmacyBills', 'everything records concurrency PharmacyBillPaymentTests', 'pharmacy', V],
  ['MD8', 'Laboratory from order to signature', 'Lab', 'LabService', 'LabTests LabResults LabSampleEvents', 'operations deletions DeletionKeepsRecordsTests', 'laboratory', V],
  ['MD9', 'Radiology from order to report', 'Radiology', 'RadiologyService', 'RadiologyTests RadiologyResults', 'operations actions deletions ResultStateTests DeletionKeepsRecordsTests', 'radiology', V],
  ['MD10', 'Blood stock and issue', 'BloodBank', 'BloodBankService', 'BloodInventories BloodIssues', 'everything pages', 'blood-ambulance', V],
  ['MD72', 'Medicine comparison: home medicines, decision at admission, transfer and discharge, list in the discharge report, reminder', 'MedicineReconciliation Discharge Orders', 'MedicineReconciliationService DischargeService', 'HomeMedicines MedicineReconciliations MedicineDecisions', 'medicine-comparison MedicineReconciliationTests', 'home-medicines', C, 'A clinical pharmacist approves how names are matched, which salts count as one medicine and the time of the reminder'],
  ['MD73', 'Early warning score: approved scales, score with parts and course, alert with time for the answer, reminders, task to repeat', 'EarlyWarning Nursing DecisionSupport', 'EarlyWarningService ChartService', 'EarlyWarningScales EarlyWarningScores EarlyWarningChoices', 'early-warning EarlyWarningTests', 'early-warning', C, 'The hospital enters the scale it has adopted; a doctor and the responsible committee approve it, its steps and its times'],
  ['MD74', 'Register of controlled medicines: signed by two people, running balance per place, doses from the chart, counts, differences settled', 'ControlledMedicines Emar Prescription', 'ControlledMedicineService SecondPersonCheck MedicationAdministrationService', 'ControlledMedicines ControlledPlaces ControlledRegisters ControlledEntries ControlledCounts ControlledCountLines', 'controlled-medicines ControlledMedicineTests', 'controlled-medicines', C, 'The pharmacist in charge decides which medicines are controlled and whether the register may replace the one the law asks for'],
  ['MD75', 'Order sets: written by one doctor and approved by another, versions, every line can be left out and is checked, orders of a nurse authorised together', 'OrderSets Orders', 'OrderSetService OrderService DecisionSupportService', 'OrderSets OrderSetVersions OrderSetLines OrderSetUses OrderSetUseLines', 'order-sets OrderSetTests', 'order-sets', C, 'The hospital writes and approves the content of every set'],
  ['MD76', 'Microbiology: cultures with growth, organisms and table of antibiotics, reports that are never changed, signature, warning about resistant medicines, decision of infection control, overview of resistance', 'Microbiology InfectionControl', 'MicrobiologyService DecisionSupportService', 'MicroOrganisms Antibiotics AntibioticMedicines CultureAlertRules CultureReports CultureIsolates CultureSensitivities CultureReleases', 'microbiology MicrobiologyTests', 'microbiology', C, 'The hospital enters its organisms, antibiotics, standard and alert rules'],
  ['MD77', 'Waiting list with urgency, free times offered to the next patient, answers at the desk and in the portal, reminders by SMS to patients who agreed', 'WaitingList Appointments Settings', 'WaitingListService PatientSmsService AppointmentSlots', 'WaitingListEntries WaitingListOffers WaitingListEvents PatientSmsChoices AppointmentSms', 'waiting-list WaitingListTests', 'waiting-list', C, 'Real SMS were not sent: that needs an account with an SMS provider'],
  ['MD78', 'Messages between patients and the hospital, answered by subject and reported when overdue; access of parents and carers to the portal, given and ended by the hospital, with an age limit', 'PatientMessages PortalAccess Messages People', 'PatientMessageService PortalAccessService', 'PatientConversations PatientMessages PortalAccesses', 'portal-care PortalCareTests', 'patient-messages', C, 'The age limit, the subjects and the time for an answer need the approval of the hospital'],
  ['MD79', 'Growth charts with an approved, published reference; corrected age for children born early', 'Growth', 'GrowthService GrowthTables', 'GrowthMeasurements GestationRecords GrowthReferences', 'growth GrowthTests', 'growth', C, 'Which reference is used at which ages needs the approval of the medical board'],
  ['MD80', 'Free beds of the coming days from expected discharges and planned admissions', 'BedFlow', 'BedForecastService', 'DischargeEstimates PlannedAdmissions', 'bed-forecast BedForecastTests', 'bed-forecast', X, ''],
  ['MD81', 'Ledger of each hospital: accounts, postings from bills, payments, purchases and salaries, balance, closed days', 'Ledger', 'LedgerService', 'LedgerBooks LedgerAccounts LedgerEntries LedgerLines', 'ledger LedgerTests', 'ledger', X, 'The accounts and the way of posting need the agreement of the accountant'],
  ['MD82', 'Drafts of notes by a model on the own computer: every line compared with the record by rules, marked, changed and saved by the doctor', 'Drafts ClinicalChart Discharge', 'DraftService DraftChecker', 'NoteDrafts', 'drafts DraftTests', 'note-drafts', C, 'Switched off until the hospital approves it; the quality on real records needs a trial'],
  ['MD83', 'Ordered laboratory tests and imaging on the bill by themselves: once, off again when cancelled, decision of the office for missing prices and paid tests', 'Billing', 'TestChargeService LabService RadiologyService', 'TestCharges BillItems', 'test-charges TestChargeTests', 'billing', X, 'The hospital checks its price lists before it starts'],
  ['MD71', 'One patient, one record: warning at registration, list of double records, merge and way back', 'DuplicatePatients Patient', 'PatientIdentityService', 'PatientMerges NotSamePatients', 'double-records PatientIdentityTests', 'patients', V],
  ['MD70', 'Blood bank safety: bags, tested groups, cross-match, bedside check, reactions', 'BloodBank', 'BloodSafetyService', 'BloodUnits BloodGroupTests BloodCrossMatches BloodTransfusions TransfusionReactions', 'blood-bank BloodSafetyTests', 'blood-ambulance', C, 'The transfusion lead approves the compatibility rules and the validity of the cross-match'],
  ['MD11', 'Theatre schedule without double booking', 'OperationTheatre', 'OperationTheatreService', 'OTSchedules OperationTheatres OTBlocks', 'workflows operations OperationTheatreServiceTests', 'operation-theatre', V],
  ['MD12', 'Front office, births and deaths, ambulance', 'FrontOffice BirthDeath Ambulance', 'FrontOfficeService', 'VisitorLogs ComplaintRecords BirthRecords DeathRecords AmbulanceDispatches', 'everything pages', 'patients', V],
  ['MD13', 'Attendance', 'Attendance', 'AttendanceService', 'StaffAttendances', 'everything', 'staff-roster', V],
  ['MD14', 'Leave', 'Leave', 'LeaveService', 'LeaveRequests LeaveBalances', 'everything', 'staff-roster', V],
  ['MD15', 'Payroll', 'Payroll', 'PayrollService', 'PayrollRecords', 'everything figures MoneyRulesTests', 'payroll', V, 'Totals compared with the database; tax rules are not part of the program'],
  ['MD16', 'Certificates and identity cards', 'Certificate', 'CertificateService', 'CertificateRecords IdCardRecords', 'everything', 'administration', V],
  ['MD17', 'Referrals', 'Referral', 'ReferralService', 'Referrals', 'everything', 'outpatients', V],
  ['MD18', 'Reports, own templates, schedule', 'Report SystemManagement', 'ReportEngine ReportService ScheduledReportRunner', 'ReportTemplates ReportDesigns ReportSchedules GeneratedReports', 'reports records figures figures-reports figures-rows ReportFiguresTests ScheduledReportTests', 'reports', V, 'All 44 reports are made as PDF; every figure, row and total was worked out a second time from the database and compared with the page and the Excel file. Not checked: charts, text of the PDF files, own templates, a check by accounting'],
  ['MD19', 'Patient portal', 'Appointments Bills MedicalRecords Documents DischargeReports Settings', 'PatientPortalService', 'PatientPreferences', 'portal PatientPortalRouteContractTests', 'patient-portal', V],
  ['MD20', 'Start-up data for mobile apps', 'App', '', '', 'MedyxHMS.MobileApi.Tests', null, V, 'Replaced by MD62'],
  ['MD21', 'Help assistant', 'Chatbot ChatbotAdmin', 'ChatbotService AssistantBrain HelpIndex', 'ChatSessions ChatMessages ChatFeedback', 'assistant assistant-offline MedyxHMS.Chatbot.Security.Tests', 'assistant', V, '95.5% of a frozen set of questions with the local model, 71.9% without'],
  ['MD22', 'Website and its content', 'Site Cms PublicSiteAdmin', '', 'CmsPages CmsNotices CmsMenuItems', 'attack records', 'administration', V],
  ['MD23', 'Signed licence', 'License', 'LicenseService LicenseFileService', 'LicenseRecords LicenseAuditLogs', 'licence-expired LicenseTrustTests', 'administration', V],
  ['MD24', 'Messages, mail and SMS', 'Messaging Notifications', 'SystemNotificationService', 'InternalMessages InternalMessageStates SystemNotifications NotificationDeliveryLogs', 'messages DeliveryLogTests StaffMessageTests', 'reports', B, 'Works inside the program; mail and SMS need the accounts of the hospital'],
  ['MD25', 'Audit log', 'Audit', 'AuditService', 'AuditLogs UserActionLogs', 'workflows security sessions', 'administration', V, 'Since 2.1 every saving action leaves an entry (Extensions/SaveAudit.cs)'],
  ['MD26', 'Staff and accounts with approval', 'Staff AccountsApproval', 'StaffService', 'Staff StaffRoles AccountApprovalRequests', 'records permissions actions sessions', 'staff-roster', V],
  ['MD27', 'Module switches', 'ModuleManagement', 'ModuleService', 'SystemModules UserModuleAccesses', 'superadmin permissions', 'administration', V],
  ['MD28', 'Several hospitals in one installation', 'Hospital', 'HospitalContext', 'Hospitals UserHospitalAccesses', 'HospitalGroupTests security foreign-records', 'administration', V],
  ['MD29', 'Patient chart', 'ClinicalChart', 'ChartService', 'PatientAllergies PatientProblems VitalSigns ClinicalNotes PatientConsents', 'clinical ClinicalSafetyTests', 'patient-chart', V],
  ['MD30', 'Orders with history', 'Orders', 'OrderService', 'ClinicalOrders ClinicalOrderEvents', 'clinical operations', 'orders-results', V],
  ['MD31', 'Result review and escalation', 'Results', 'ResultReviewService', 'ResultReviews', 'operations', 'orders-results', V],
  ['MD32', 'Clinical alerts', 'DecisionSupport', 'DecisionSupportService RuleGovernanceService', 'ClinicalRules ClinicalRuleVersions ClinicalAlerts', 'clinical medication-safety MedicationSafetyTests', 'orders-results', C, 'The program ships no rules. Each rule needs tests and the approval of a second doctor'],
  ['MD33', 'Emergency department', 'Emergency', 'EmergencyService', 'EmergencyVisits TriageCategories TriageScaleVersions', 'clinical triage-scale', 'emergency', C, 'The triage scale must be approved by the hospital'],
  ['MD34', 'Nursing', 'Nursing', 'NursingService', 'NurseAssignments CareTasks NursingCarePlans FluidRecords ShiftHandovers', 'clinical', 'nursing', V],
  ['MD35', 'Medicine rounds', 'Emar', 'MedicationAdministrationService', 'MedicationOrders MedicationAdministrations', 'clinical medication-safety', 'medication-chart', V, 'Real wristband scanners were not available'],
  ['MD36', 'Beds: plan, reservation, cleaning', 'BedManagement BedFlow', 'BedService WardService', 'Beds Wards BedEvents BedReservations', 'clinical operations actions concurrency BedServiceTests', 'inpatients', V],
  ['MD37', 'Theatre team and records', 'TheatreRecords', 'OperationsService', 'SurgicalTeamMembers ClinicalFormEntries', 'workflows operations', 'operation-theatre', C, 'Works; the forms must be approved by the hospital'],
  ['MD38', 'Laboratory quality control and import', 'LabQuality', 'OperationsService', 'LabQcRuns', 'operations', 'laboratory', V],
  ['MD39', 'Imaging worklist and authorisation', 'Imaging', 'OperationsService', 'ImagingStudies', 'operations diagnostics actions', 'radiology', V],
  ['MD40', 'Claims with allowed steps', 'Claims Tpa', 'OperationsService', 'TpaClaims TpaClaimEvents TpaProviders', 'operations claims', 'insurance', V],
  ['MD41', 'Purchasing and transfers', 'Procurement Inventory PurchaseBills Vendors', 'SupplyService', 'PurchaseRequests PurchaseOrders StockTransfers InventoryItems', 'operations', 'inventory-purchasing', V],
  ['MD42', 'Shift roster', 'Roster', 'RosterService', 'RosterEntries RosterShifts', 'operations', 'staff-roster', V],
  ['MD43', 'Quality, incidents, infection control', 'Quality InfectionControl QualityDocuments Training', 'QualityService', 'QualityIncidents CapaActions InfectionCases ControlledDocuments', 'operations everything', 'quality-safety', V],
  ['MD44', 'Specialist programmes', 'Specialty', '', 'SpecialtyCases ClinicalFormEntries', 'operations', 'specialist-services', C, 'The content of the forms needs approval'],
  ['MD45', 'Telemedicine', 'LiveConsultation VideoVisits', 'TelemedicineService', 'LiveConsultationSessions VideoVisits', 'telemedicine VideoRoomTests', 'telemedicine', V, 'Tested with artificial cameras in one network. Calls over the internet need a TURN server of the hospital'],
  ['MD46', 'Care goes on after licence expiry', '', '', '', 'licence-expired', 'administration', V],
  ['MD47', 'Privacy requests, breach register', 'Privacy', '', 'PrivacyRequests DataBreaches', 'portal security', 'administration', N, 'The legal texts need the approval of the hospital'],
  ['MD48', 'Staff dashboard and bulk changes', 'Staff', 'StaffService', 'Staff', 'records everything', 'staff-roster', V],
  ['MD49', 'Account security in the portal', 'Settings', 'MFAService', 'UserSessions', 'portal', 'patient-portal', V],
  ['MD50', 'Medicine reference: import with licence, approval by a second person, link to own medicines', 'MedicineReference', 'MedicineReferenceService', 'MedicineReferenceSets MedicineReferenceItems MedicineReferenceFacts MedicineLinks', 'medication-safety MedicationSafetyTests', 'pharmacy', C, 'No medical content is supplied: a licensed source and approval are needed'],
  ['MD51', 'Versions, tests, approval and way back for alert rules', 'DecisionSupport', 'RuleGovernanceService', 'ClinicalRuleVersions ClinicalRuleTests ClinicalRuleEvents', 'medication-safety clinical', 'orders-results', V],
  ['MD52', 'Verification and history of allergies', 'ClinicalChart', 'ChartService', 'PatientAllergyEvents PatientAllergyReviews', 'medication-safety', 'patient-chart', V],
  ['MD53', 'FHIR R4 interface for reading', 'Fhir Integrations NationalData', 'FhirService FhirMapper', 'FhirClients PatientNationalDetails DoctorNationalNumbers HospitalNationalNumbers', 'fhir australian-data FhirTests AustralianDataTests', 'administration', N, 'R4 checked with the Firely validator, no error. Australian identifiers and background details are recorded and sent; no AU Core claim before the HL7 validator was run, no real partner'],
  ['MD54', 'Analysers over HL7 v2 and ASTM', 'LabDevices', 'LabDeviceService LabDeviceListener', 'LabDevices LabDeviceTests LabDeviceMessages LabDeviceResults', 'diagnostics DiagnosticIntegrationTests', 'laboratory', B, 'Works with simulated analysers; no real device was available'],
  ['MD55', 'Image archive over DICOMweb', 'Imaging Integrations', 'PacsService', 'ImagingStudies', 'diagnostics DiagnosticIntegrationTests', 'radiology', B, 'Works with a simulated archive; no real one was available'],
  ['MD56', 'Online payments with proof, refunds and statement comparison', 'Billing Bills', 'OnlinePaymentService PaymentGatewayService', 'PaymentOrders', 'payments PaymentGatewayTests', 'billing', B, 'Works with a simulated provider; needs the merchant account of the hospital'],
  ['MD57', 'Claim files and answers of insurers', 'Claims', 'ClaimExchangeService', 'ClaimProfiles ClaimBatches ClaimBatchLines ClaimResponses', 'claims ClaimExchangeTests', 'insurance', B, 'Needs the file layout and agreement of each insurer'],
  ['MD58', 'Assistant: topic search with the local model, page help, rating', 'Chatbot', 'AssistantModel', 'ChatFeedback', 'assistant MedyxHMS.Chatbot.Security.Tests', 'assistant', V],
  ['MD59', 'Posted records limited to the fields of the form', '', '', '', 'PostedRecordRulesTests attack odd-values', null, V, 'Extensions/PostedRecordRules.cs'],
  ['MD60', 'Lists paged in the database, patient search in forms', 'PatientLookup', 'ListIndexes', '', 'performance', 'patients', V, 'Measured with 40,000 patients on one computer; 100 simulated people at once, not over a network'],
  ['MD61', 'Accessibility: labels, colours of all themes, keyboard', '', '', '', 'accessibility keyboard ThemePaletteTests', 'getting-started', N, 'No WCAG A or AA fault found by axe-core; not tested by people with a screen reader'],
  ['MD62', 'Mobile interface and Android app for patients and staff', 'Mobile MyDevices', 'MobileAccess', 'MobileSessions', 'mobile-api android MedyxHMS.MobileApi.Tests', 'patient-portal', N, 'Emulated Android phone; no real phone, no iOS, no push messages'],
  ['MD63', 'Single sign-on with OpenID Connect', 'Account Integrations', 'SsoService', '', 'sso SsoTests', 'administration', B, 'Works with a simulated provider; needs the provider of the hospital'],
  ['MD64', 'Backups on a schedule with check, retention, notice and restore test', 'SecuritySettings', 'BackupScheduleService DatabaseBackupService', 'DatabaseBackups', 'backups BackupScheduleTests', 'administration', V, 'A copy on another machine is the task of the hospital'],
  ['MD65', 'Triage scale with versions and approval by a second doctor', 'Emergency', 'TriageScaleService', 'TriageScaleVersions', 'triage-scale TriageScaleTests', 'emergency', C, 'No official scale is supplied'],
  ['MD66', 'Results reach patients only after signature', 'MedicalRecords', 'ReleasedResults', '', 'mobile-api ReleasedResultsTests', 'patient-portal', V, 'Setting for hospitals that do not sign results'],
  ['MD67', 'Interface in Spanish, French and Arabic', 'Languages Language', 'LanguageService InterfaceTexts', 'UserLanguages TranslationApprovals', 'languages LanguageTests', 'administration', P, 'Portal and main pages; translations not reviewed, clinical words closed until a doctor approves them'],
  ['MD68', 'Own leave, attendance and salary only; sensitive reports by role', 'Leave Attendance Payroll Report', 'LeaveService AttendanceService ReportCatalogVisibilityService', 'LeaveRequests LeaveBalances StaffAttendances PayrollRecords', 'staff LeaveRulesTests', 'staff-roster', V],
  ['MD69', 'Doctors and nurses allow another app to read one patient (SMART App Launch)', 'ConnectedApps Fhir Integrations', 'SmartAccess', 'FhirApps FhirAppSessions', 'smart-app SmartAccessTests', 'patient-chart', N, 'Tested with a simulated app; no app of another company, no Inferno test'],
];
const all = dir => fs.readdirSync(path.join(root, dir), { withFileTypes: true }).flatMap(e => e.isDirectory() ? (/^(bin|obj|node_modules|results)$/.test(e.name) ? [] : all(dir + '/' + e.name)) : [dir + '/' + e.name]);
const code = [...all('Controllers'), ...all('Services'), ...all('Extensions')].filter(f => f.endsWith('.cs')).map(f => [f, fs.readFileSync(path.join(root, f), 'utf8')]), tests = all('tests').filter(f => /\.(cs|js|csproj)$/.test(f));
const context = all('Data').filter(f => /DbContext.*\.cs$/.test(f)).map(f => fs.readFileSync(path.join(root, f), 'utf8')).join(''), problems = [], words = s => s.split(' ').filter(Boolean);
const find = (kind, name) => { const c = name + (kind === 'controller' ? 'Controller' : ''), hit = code.filter(([f]) => kind !== 'controller' || f.startsWith('Controllers')).find(([, t]) => new RegExp(`class ${c}\\b`).test(t)); if (!hit) { problems.push(`${kind} ${c}`); return c; } return `[${c}](../../${hit[0]})`; };
const test = n => { const hit = tests.find(f => [n + '.js', n + '.cs', n + '.csproj'].includes(path.basename(f))); if (!hit) { problems.push('test ' + n); return n; } return `[${n.replace('MedyxHMS.', '')}](../../${hit})`; };
const line = ([id, title, c, s, t, k, g, state, note]) => { for (const x of words(t)) if (!new RegExp(`DbSet<[\\w.]+> ${x}\\b`).test(context)) problems.push(`table ${x} (${id})`); if (g && !fs.existsSync(path.join(root, `docs/user-guides/module-${g}.md`))) problems.push('guide ' + g); return `| ${id} | ${title} | ${words(c).map(x => find('controller', x)).join(', ') || '–'} | ${words(s).map(x => find('service', x)).join(', ') || '–'} | ${words(t).map(x => '`' + x + '`').join(', ') || '–'} | ${words(k).map(test).join(', ') || '–'} | ${g ? `[guide](../user-guides/module-${g}.md)` : '–'} | ${state} | ${note || ''} |`; };
const count = {}; for (const r of rows) count[r[7]] = (count[r[7]] || 0) + 1;
fs.writeFileSync(path.join(root, 'docs/reference/TRACEABILITY_MATRIX.md'), `# Traceability matrix

> Written by \`node tests/browser/guides/traceability.js\`. The script checks that every file, table, test and guide named here exists.

Each requirement of the [PRD](PRD.md) with its code, tables, tests, guide and state. "Verified" means: works in the running program and is covered by a test that was run ([REGRESSION_TEST_REPORT.md](../testing/REGRESSION_TEST_REPORT.md)). It does not mean approved for use with patients.

| State | Requirements |
|---|---|
${[V, N, P, C, B, X].map(s => `| ${s} | ${count[s] || 0} |`).join('\n')}

| ID | Requirement | Controllers | Services | Tables | Tests | Guide | State | Note |
|---|---|---|---|---|---|---|---|---|
${rows.map(line).join('\n')}
`);
// The same list with the words of the audit, and what the audit found in version 2.1.
const K = 'IMPLEMENTED BUT BROKEN', word = { [V]: 'VERIFIED COMPLETE', [N]: 'IMPLEMENTED, NOT FULLY TESTED' };
const before = { MD5: [K, 'Bill of a stay left out charges added by hand'], MD6: [K, 'Part-paid bill of a stay shown as unpaid'], MD15: [K, 'Negative salary and second payment possible'], MD18: [N, 'Figures not compared'], MD19: [K, 'Unsigned results visible to patients'], MD20: [P, 'Start-up data only'], MD33: [C, 'Scale changeable by one person'], MD53: [N, 'Checked with the data model only'], MD62: [X, ''], MD63: [X, ''], MD64: [P, 'By hand only'], MD65: [X, ''], MD66: [X, ''], MD67: [X, ''], MD70: [X, ''], MD71: [X, ''], MD72: [X, ''], MD73: [X, ''], MD74: [X, ''], MD75: [X, ''], MD76: [X, ''], MD77: [X, ''], MD78: [X, ''], MD79: [X, ''], MD80: [X, ''], MD81: [X, ''], MD82: [X, ''], MD68: [K, 'Records of all staff open to doctors, nurses and general staff'] };
const say = s => word[s] || s, tally = {}; for (const r of rows) { const b = say((before[r[0]] || [r[7]])[0]); tally[b] = tally[b] || [0, 0]; tally[b][0]++; const a = say(r[7]); tally[a] = tally[a] || [0, 0]; tally[a][1]++; }
fs.writeFileSync(path.join(root, 'docs/audit/FEATURE_VERIFICATION_MATRIX.md'), `# State of every requirement

> Written by \`node tests/browser/guides/traceability.js\`. Code, tables and tests of each line: [TRACEABILITY_MATRIX.md](../reference/TRACEABILITY_MATRIX.md).

"2.1" is the state the audit found, "2.2" the state now. **Verified complete** means: works in the running program and is covered by a test that was run. It does not mean approved for patients. "Implemented, not fully tested" was added to the words of the order, for functions whose tests leave something out.

| State | 2.1 | 2.2 |
|---|---:|---:|
${Object.entries(tally).map(([s, [a, b]]) => `| ${s} | ${a} | ${b} |`).join('\n')}

| ID | Requirement | 2.1 | 2.2 | Remark |
|---|---|---|---|---|
${rows.map(r => `| ${r[0]} | ${r[1]} | ${say((before[r[0]] || [r[7]])[0])}${before[r[0]]?.[1] ? ': ' + before[r[0]][1].toLowerCase() : ''} | ${say(r[7])} | ${r[8] || ''} |`).join('\n')}
`);
console.log(`${rows.length} requirements:`, JSON.stringify(count)); if (problems.length) { console.log([...new Set(problems)].map(x => 'PROBLEM missing ' + x).join('\n')); process.exit(1); }
