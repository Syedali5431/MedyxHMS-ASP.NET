-- ============================================================
--  MedyxHMS demo data for the clinical and ward modules
--  Invented records for the demo patients of SeedDemoData.sql: patient chart, emergency, orders, results,
--  medication chart, nursing, theatre records, imaging, infection control, specialist services, laboratory quality,
--  quality documents and audits, purchasing, roster, messages and notifications.
--
--  Usage (after SeedDemoData.sql, runs in the database you connect to, any name):
--    sqlcmd -S .\SQLEXPRESS -E -C -I -b -d MedyxHMS -i SeedDemoData-Clinical.sql
--
--  Runs once per database (setting SampleData:Clinical), in one transaction: either everything is added or nothing.
--  Stops when the demo patients are missing. It never changes or deletes a record that exists.
--  Never use it where real patients are treated.
--
--  Left out on purpose: medicine warnings and reference data (need a licensed source and a clinician's approval),
--  national numbers of people, access keys of other programs, payments of a payment provider and stored files.
-- ============================================================
SET NOCOUNT ON; SET XACT_ABORT ON; SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; SET ANSI_WARNINGS ON; SET ANSI_PADDING ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET NUMERIC_ROUNDABORT OFF;

IF OBJECT_ID(N'dbo.ClinicalOrders') IS NULL OR OBJECT_ID(N'dbo.SpecialtyCases') IS NULL
BEGIN RAISERROR(N'Run New-Database.sql first: the tables are missing.', 16, 1); RETURN; END;
IF EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical')
BEGIN PRINT N'The clinical demo data is in this database already. Nothing changed.'; RETURN; END;
IF NOT EXISTS (SELECT 1 FROM Patients WHERE Id = 101 AND FirstName = N'Ali' AND LastName = N'Raza')
   OR NOT EXISTS (SELECT 1 FROM Patients WHERE Id = 1 AND FirstName = N'Amit' AND LastName = N'Sharma')
   OR NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE UserName = N'doctor.main')
BEGIN RAISERROR(N'The demo patients of SeedDemoData.sql are not in this database. Nothing was added.', 16, 1); RETURN; END;

DECLARE @now datetime2 = DATEADD(second, DATEDIFF(second, CONVERT(date, SYSDATETIME()), SYSDATETIME()), CONVERT(datetime2, CONVERT(date, SYSDATETIME())));
DECLARE @today datetime2 = CONVERT(date, @now);
DECLARE @year nvarchar(4) = CONVERT(nvarchar(4), YEAR(@now));

BEGIN TRANSACTION;

-- In a new database that the application has not opened yet: the same starting values that it would add itself
IF NOT EXISTS (SELECT 1 FROM TriageCategories)
    INSERT TriageCategories ([Level], Name, Colour, TargetMinutes, Description, IsActive)
    SELECT v.L, v.N, v.C, v.M, N'Starting value. To be reviewed by the hospital''s clinical lead before use.', 1 FROM (VALUES (1, N'Immediate', N'#c0392b', 0), (2, N'Very urgent', N'#d35400', 10), (3, N'Urgent', N'#b7950b', 60), (4, N'Standard', N'#1e8449', 120), (5, N'Non-urgent', N'#2471a3', 240)) v(L, N, C, M) ORDER BY v.L;
IF NOT EXISTS (SELECT 1 FROM RosterShifts)
    INSERT RosterShifts (Name, StartTime, EndTime, IsActive) SELECT v.N, v.S, v.E, 1 FROM (VALUES (1, N'Morning', '07:00', '15:00'), (2, N'Evening', '15:00', '23:00'), (3, N'Night', '23:00', '07:00')) v(K, N, S, E) ORDER BY v.K;

-- The demo staff of each hospital
DECLARE @team TABLE (H int PRIMARY KEY, DocId nvarchar(450), Doc nvarchar(256), NurseId nvarchar(450), Nurse nvarchar(256), Lab nvarchar(256), Pharm nvarchar(256), AdminId nvarchar(450), Adm nvarchar(256));
INSERT @team
SELECT x.H, d.Id, d.UserName, n.Id, n.UserName, l.UserName, p.UserName, a.Id, a.UserName
FROM (VALUES (1, N'main'), (2, N'isb'), (3, N'khi')) x(H, S)
JOIN AspNetUsers d ON d.UserName = N'doctor.' + x.S JOIN AspNetUsers n ON n.UserName = N'nurse.' + x.S
JOIN AspNetUsers l ON l.UserName = N'lab.' + x.S JOIN AspNetUsers p ON p.UserName = N'pharmacy.' + x.S
JOIN AspNetUsers a ON a.UserName = N'admin.' + x.S;

-- The patients in a bed now (a record without a hospital belongs to the default hospital)
DECLARE @in TABLE (A int PRIMARY KEY, P int, H int);
INSERT @in SELECT Id, PatientId, ISNULL(HospitalId, 1) FROM IPDAdmissions WHERE Status = N'Admitted' AND Id IN (1, 3, 5, 101, 102, 104, 105);

-- ── Patient chart ──────────────────────────────────────────
INSERT PatientAllergies (PatientId, Substance, AllergyType, Reaction, Severity, Status, StatusReason, RecordedBy, RecordedAt, UpdatedBy, UpdatedAt)
SELECT v.P, v.Sub, v.T, v.R, v.Sev, N'Active', N'', t.Nurse, DATEADD(day, -v.D, @now), N'', NULL
FROM (VALUES (1, 1, N'Penicillin', N'Medication', N'Skin rash', N'Moderate', 40), (2, 1, N'Sulfonamides', N'Medication', N'Itching and rash', N'Moderate', 38),
 (5, 1, N'Aspirin', N'Medication', N'Wheezing', N'Severe', 36), (7, 1, N'Diclofenac', N'Medication', N'Asthma attack', N'Severe', 30),
 (11, 1, N'Iodine contrast', N'Medication', N'Hives', N'Moderate', 28), (18, 1, N'Methotrexate', N'Medication', N'Mouth ulcers', N'Moderate', 25),
 (20, 1, N'Latex', N'Environment', N'Contact rash', N'Mild', 20), (13, 1, N'Peanuts', N'Food', N'Swelling of the lips', N'Severe', 15),
 (102, 2, N'Penicillin', N'Medication', N'Skin rash', N'Moderate', 12), (105, 2, N'Aspirin', N'Medication', N'Stomach bleeding', N'Severe', 34),
 (108, 3, N'Sulfonamides', N'Medication', N'Rash', N'Mild', 9)) v(P, H, Sub, T, R, Sev, D)
JOIN @team t ON t.H = v.H JOIN Patients p ON p.Id = v.P;
INSERT PatientAllergyEvents (PatientAllergyId, Action, Details, UserName, OccurredAt)
SELECT Id, N'Recorded', Substance + N', ' + LOWER(Severity), RecordedBy, RecordedAt FROM PatientAllergies;
INSERT PatientAllergyReviews (PatientAllergyId, PatientId, SubstanceKey, IsActive, VerificationStatus, Basis, ResponsibleClinician, VerifiedBy, VerifiedAt)
SELECT a.Id, a.PatientId, LOWER(a.Substance), 1, CASE WHEN a.PatientId IN (1, 5, 105) THEN N'Verified' ELSE N'Unverified' END,
 CASE WHEN a.PatientId IN (1, 5, 105) THEN N'History taken with the patient' ELSE N'' END, CASE WHEN a.PatientId IN (1, 5, 105) THEN N'doctor.main' ELSE N'' END,
 CASE WHEN a.PatientId IN (1, 5, 105) THEN N'doctor.main' ELSE N'' END, CASE WHEN a.PatientId IN (1, 5, 105) THEN DATEADD(day, 1, a.RecordedAt) END
FROM PatientAllergies a;

INSERT PatientProblems (PatientId, Description, Code, CodeSystem, Status, OnsetDate, ResolvedDate, Notes, RecordedBy, RecordedAt, UpdatedBy, UpdatedAt)
SELECT v.P, v.Txt, v.C, CASE WHEN v.C = N'' THEN N'' ELSE N'ICD-10' END, v.S, DATEADD(day, -v.D, @today), CASE WHEN v.S = N'Resolved' THEN DATEADD(day, -v.D + 20, @today) END, v.N, t.Doc, DATEADD(day, -v.D + 1, @today), N'', NULL
FROM (VALUES (1, 1, N'Hypertension', N'I10', N'Active', 900, N'Home readings kept in a diary'), (2, 1, N'Type 2 diabetes', N'E11', N'Active', 1400, N'Seen every three months'),
 (4, 1, N'Hypothyroidism', N'E03.9', N'Active', 700, N''), (5, 1, N'Coronary artery disease', N'I25.1', N'Active', 1100, N'Angioplasty in the past'),
 (7, 1, N'Asthma', N'J45', N'Active', 2500, N'Worse in the pollen season'), (8, 1, N'Osteoarthritis of the right knee', N'M17', N'Resolved', 600, N'Knee replaced'),
 (11, 1, N'COPD', N'J44', N'Active', 2000, N'Former smoker'), (15, 1, N'Heart failure', N'I50', N'Active', 1300, N'Daily weight at home'),
 (17, 1, N'Kidney stones', N'N20', N'Resolved', 500, N''), (18, 1, N'Rheumatoid arthritis', N'M06.9', N'Active', 2200, N''),
 (20, 1, N'Type 1 diabetes', N'E10', N'Active', 5000, N''), (101, 1, N'Hypertension', N'I10', N'Active', 800, N''),
 (103, 1, N'Asthma', N'J45', N'Active', 1500, N'Inhaler technique checked'), (104, 2, N'Osteoporosis', N'M81', N'Active', 900, N''),
 (105, 2, N'Type 2 diabetes', N'E11', N'Active', 3000, N''), (105, 2, N'Ischaemic heart disease', N'I25', N'Active', 1500, N''),
 (107, 3, N'COPD', N'J44', N'Active', 2600, N''), (108, 3, N'Pregnancy, third trimester', N'', N'Active', 200, N'Second pregnancy')) v(P, H, Txt, C, S, D, N)
JOIN @team t ON t.H = v.H;

INSERT PatientHistoryEntries (PatientId, Category, Description, WhenText, IsEnteredInError, RecordedBy, RecordedAt)
SELECT v.P, v.C, v.Txt, v.W, 0, t.Doc, DATEADD(day, -20, @now)
FROM (VALUES (1, 1, N'Family', N'Father had a stroke at 62', N''), (1, 1, N'Social', N'Office work, walks 30 minutes a day, does not smoke', N''), (2, 1, N'Family', N'Mother has type 2 diabetes', N''),
 (5, 1, N'Surgical', N'Angioplasty', N'2022'), (5, 1, N'Social', N'Stopped smoking', N'2021'), (8, 1, N'Surgical', N'Right knee replacement', N'2025'), (11, 1, N'Social', N'Smoked 20 a day for 30 years, stopped', N'2018'),
 (15, 1, N'Medical', N'Admitted for fluid overload', N'2024'), (18, 1, N'Family', N'Sister has rheumatoid arthritis', N''), (104, 2, N'Medical', N'Wrist fracture after a fall', N'2023'),
 (105, 2, N'Medical', N'Heart attack', N'2021'), (107, 3, N'Social', N'Smoked for 35 years, stopped', N'2019'), (108, 3, N'Surgical', N'Caesarean section', N'2023')) v(P, H, C, Txt, W)
JOIN @team t ON t.H = v.H;

INSERT Immunizations (PatientId, Vaccine, DoseNumber, GivenOn, BatchNumber, Site, NextDueOn, IsEnteredInError, RecordedBy, RecordedAt)
SELECT v.P, v.V, v.N, DATEADD(day, -v.D, @today), v.B, N'Left upper arm', CASE WHEN v.X > 0 THEN DATEADD(day, v.X, @today) END, 0, t.Nurse, DATEADD(day, -v.D, @now)
FROM (VALUES (1, 1, N'Influenza', N'2026', 60, N'DEMO-F26A', 305), (5, 1, N'Influenza', N'2026', 58, N'DEMO-F26A', 307), (11, 1, N'Pneumococcal', N'1', 200, N'DEMO-P11', 0), (13, 1, N'Tetanus-diphtheria', N'Booster', 120, N'DEMO-T07', 0),
 (15, 1, N'Influenza', N'2026', 55, N'DEMO-F26B', 310), (103, 1, N'Hepatitis B', N'3', 400, N'DEMO-H31', 0), (105, 2, N'Influenza', N'2026', 62, N'DEMO-F26B', 303), (107, 3, N'Influenza', N'2026', 65, N'DEMO-F26C', 300)) v(P, H, V, N, D, B, X)
JOIN @team t ON t.H = v.H;

INSERT PatientConsents (PatientId, ConsentType, Decision, GivenBy, Details, ValidUntil, RecordedBy, RecordedAt)
SELECT v.P, v.C, v.D, v.G, v.X, NULL, t.Doc, DATEADD(day, -v.Ago, @now)
FROM (VALUES (5, 1, N'Treatment', N'Given', N'Vikram Patel', N'Care on the ward', 30), (15, 1, N'Treatment', N'Given', N'Balram Singh', N'', 28), (8, 1, N'Surgery / procedure', N'Given', N'Kavita Joshi', N'Knee operation, risks explained', 60),
 (104, 2, N'Surgery / procedure', N'Given', N'Sobia Anwar', N'Repair of the hip fracture', 4), (105, 2, N'Treatment', N'Given', N'Zeeshan Haider', N'', 5), (108, 3, N'Surgery / procedure', N'Given', N'Nazia Parveen', N'Planned caesarean section', 3),
 (2, 1, N'Telemedicine', N'Given', N'Sunita Verma', N'Video follow-up', 14), (9, 1, N'Research', N'Refused', N'Arjun Reddy', N'', 21)) v(P, H, C, D, G, X, Ago)
JOIN @team t ON t.H = v.H;

-- Vital signs: four readings of each patient in a bed, one of some outpatients
INSERT VitalSigns (PatientId, EncounterType, EncounterId, RecordedAt, Temperature, Pulse, RespiratoryRate, SystolicBp, DiastolicBp, OxygenSaturation, OnOxygen, Consciousness, PainScore, BloodGlucose, WeightKg, HeightCm, Notes, RecordedBy, IsStruckOut, StrikeOutReason)
SELECT i.P, N'IPD', i.A, DATEADD(hour, -n.H, @now), 36.6 + (i.P + n.K) % 6 * 0.1, 72 + (i.P * 3 + n.K * 4) % 22, 14 + (i.P + n.K) % 6, 118 + (i.P * 5 + n.K * 3) % 28, 70 + (i.P * 2 + n.K) % 16,
 95 + (i.P + n.K) % 5, CASE WHEN i.P IN (15, 107) THEN 1 ELSE 0 END, N'Alert', (i.P + n.K) % 5, NULL, CASE WHEN n.K = 4 THEN 58 + i.P % 25 END, CASE WHEN n.K = 4 THEN 158 + i.P % 22 END, N'', t.Nurse, 0, N''
FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES (1, 2), (2, 10), (3, 18), (4, 26)) n(K, H);
INSERT VitalSigns (PatientId, EncounterType, EncounterId, RecordedAt, Temperature, Pulse, RespiratoryRate, SystolicBp, DiastolicBp, OxygenSaturation, OnOxygen, Consciousness, PainScore, BloodGlucose, WeightKg, HeightCm, Notes, RecordedBy, IsStruckOut, StrikeOutReason)
SELECT v.P, N'OPD', v.O, DATEADD(minute, 585, o.VisitDate), v.T, v.Pu, 16, v.S, v.D, 98, 0, N'Alert', v.Pain, v.G, v.W, v.Ht, N'', t.Nurse, 0, N''
FROM (VALUES (101, 101, 1, 36.8, 84, 158, 96, 2, NULL, 82.0, 176), (102, 102, 1, 36.7, 76, 116, 74, 3, NULL, 61.5, 163), (103, 105, 1, 37.1, 92, 108, 68, 0, NULL, 44.0, 152), (2, 2, 1, 36.6, 78, 132, 82, 0, 10.3, 68.0, 160)) v(P, O, H, T, Pu, S, D, Pain, G, W, Ht)
JOIN OPDVisits o ON o.Id = v.O AND o.PatientId = v.P JOIN @team t ON t.H = v.H;

INSERT ClinicalNotes (PatientId, EncounterType, EncounterId, NoteType, Title, Body, RootNoteId, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, AuthorRole, WrittenAt)
SELECT i.P, N'IPD', i.A, v.NT, v.Ti, v.B, NULL, 1, 1, N'', CASE v.R WHEN N'Doctor' THEN t.DocId ELSE t.NurseId END, CASE v.R WHEN N'Doctor' THEN t.Doc ELSE t.Nurse END, v.R, DATEADD(hour, -v.H, @now)
FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES
 (N'Progress note', N'Ward round', N'Comfortable overnight. Observations stable. Results reviewed with the patient. Continue the present plan and review tomorrow.', N'Doctor', 5),
 (N'Nursing progress note', N'Morning shift', N'Washed and out of bed with help. Ate breakfast. Call bell within reach. No new concerns.', N'Nurse', 3),
 (N'Consultation', N'Admission review', N'History, examination and earlier records reviewed. Plan explained to the patient and family; questions answered.', N'Doctor', 29)) v(NT, Ti, B, R, H);
INSERT ClinicalNotes (PatientId, EncounterType, EncounterId, NoteType, Title, Body, RootNoteId, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, AuthorRole, WrittenAt)
SELECT o.PatientId, N'OPD', o.Id, N'Consultation', N'Outpatient visit', N'Seen for: ' + o.Symptoms + N'. Assessment: ' + o.Diagnosis + N'. Plan: ' + o.Treatment + N'.', NULL, 1, 1, N'', t.DocId, t.Doc, N'Doctor', DATEADD(hour, 11, o.VisitDate)
FROM OPDVisits o JOIN @team t ON t.H = o.HospitalId WHERE o.Id BETWEEN 101 AND 118;

-- ── Emergency department ───────────────────────────────────
INSERT EmergencyVisits (HospitalId, VisitNumber, PatientId, ArrivedAt, ArrivalMode, PresentingComplaint, AccompaniedBy, Status, TriageCategoryId, TriagedAt, TriagedBy, TriageNotes, DoctorId, SeenAt, BedId, EscalatedAt, EscalationLevel, DispositionAt, DispositionBy, DispositionNotes, Diagnosis, TransferredTo, IPDAdmissionId, BillId, CreatedBy, CreatedDate)
SELECT v.H, N'ED-DEMO-' + RIGHT(N'000' + CONVERT(nvarchar(3), ROW_NUMBER() OVER (ORDER BY v.M DESC)), 3), v.P, DATEADD(minute, -v.M, @now), v.Arr, v.C, v.Acc, v.S, c.Id, CASE WHEN v.L > 0 THEN DATEADD(minute, 6 - v.M, @now) END, CASE WHEN v.L > 0 THEN t.Nurse ELSE N'' END, v.TN,
 CASE WHEN v.Seen > 0 THEN v.Dr END, CASE WHEN v.Seen > 0 THEN DATEADD(minute, v.Seen - v.M, @now) END, NULL, NULL, 0, CASE WHEN v.Out > 0 THEN DATEADD(minute, v.Out - v.M, @now) END, CASE WHEN v.Out > 0 THEN t.Doc ELSE N'' END, v.DN, v.Dx, v.Tr, NULL, NULL, t.Nurse, DATEADD(minute, -v.M, @now)
FROM (VALUES
 (1, 9, 25, N'Walk-in', N'Twisted ankle while running', N'Friend', N'Waiting', 4, N'Walks with a limp, no open wound', 0, 6, 0, N'', N'', N''),
 (1, 14, 8, N'Walk-in', N'Headache since this morning', N'', N'Awaiting triage', 0, N'', 0, 1, 0, N'', N'', N''),
 (1, 7, 70, N'Ambulance', N'Short of breath, known asthma', N'Wife', N'In treatment', 2, N'Speaks in short sentences', 9, 1, 0, N'', N'', N''),
 (1, 17, 160, N'Referral', N'Pain in the right side', N'', N'Observation', 3, N'Pain score 6 on arrival', 35, 2, 0, N'', N'', N''),
 (1, 19, 1500, N'Walk-in', N'Cut on the left hand', N'', N'Discharged', 4, N'Bleeding stopped with pressure', 40, 2, 95, N'Wound cleaned and closed. Dressing advice given.', N'Laceration of the left hand', N''),
 (1, 12, 2950, N'Walk-in', N'Fever and sore throat', N'Husband', N'Discharged', 5, N'', 90, 1, 130, N'Advice given, see the family doctor if not better in three days.', N'Viral infection of the throat', N''),
 (2, 106, 45, N'Walk-in', N'Stomach pain after a meal', N'Brother', N'In treatment', 3, N'', 25, 103, 0, N'', N'', N''),
 (2, 104, 5900, N'Ambulance', N'Fall at home, hip pain', N'Daughter', N'Transferred', 2, N'Cannot stand', 15, 104, 180, N'Moved after imaging.', N'Suspected hip fracture', N'City orthopaedic centre'),
 (3, 109, 30, N'Walk-in', N'Fever for two days', N'', N'Waiting', 3, N'', 0, 106, 0, N'', N'', N''),
 (3, 110, 4400, N'Police', N'Road accident, minor injuries', N'', N'Left before treatment', 4, N'Walking, talking', 0, 106, 100, N'Did not answer when called three times.', N'', N'')
) v(H, P, M, Arr, C, Acc, S, L, TN, Seen, Dr, Out, DN, Dx, Tr)
JOIN @team t ON t.H = v.H LEFT JOIN TriageCategories c ON c.Level = v.L AND c.IsActive = 1;

-- ── Orders, results, medication chart ──────────────────────
DECLARE @lab TABLE (N int, P int, H int, Code nvarchar(20), St nvarchar(20), Val nvarchar(200), Inter nvarchar(200), Ago int);
INSERT @lab VALUES (1, 5, 1, N'RFT', N'Completed', N'Creatinine:1.1, Urea:32', N'Within range', 30), (2, 15, 1, N'CBC', N'Completed', N'Hb:12.4, WBC:7800, Plt:240000', N'Mild anaemia', 28),
 (3, 18, 1, N'LFT', N'In Progress', N'', N'', 4), (4, 105, 2, N'HBA1C', N'Completed', N'8.1', N'High', 26), (5, 104, 2, N'CBC', N'Ordered', N'', N'', 2),
 (6, 108, 3, N'CBC', N'Completed', N'Hb:11.2, WBC:9100, Plt:230000', N'Low normal', 24), (7, 107, 3, N'SPUTUM', N'In Progress', N'', N'', 6), (8, 1, 1, N'LIPID', N'Completed', N'TC:198, LDL:121, HDL:46, TG:150', N'Borderline', 50);
INSERT LabResults (PatientId, LabTestId, OrderNumber, OrderDate, ResultDate, ResultValue, NormalRange, Unit, Interpretation, Status, PerformedBy, VerifiedBy, Notes, CreatedDate, SampleType, SampleStatus, CollectedAt, CollectedBy, ReceivedAt, ReceivedBy, RejectionReason, ResultEnteredAt, ResultEnteredBy, SignedOffBy, SignedOffByUserId, SignatureHash, HospitalId)
SELECT l.P, x.Id, N'LAB-DEMO-' + RIGHT(N'000' + CONVERT(nvarchar(3), l.N), 3), DATEADD(hour, -l.Ago, @now), CASE WHEN l.St = N'Completed' THEN DATEADD(hour, 4 - l.Ago, @now) END, l.Val, x.NormalRange, x.Unit, l.Inter, l.St, CASE WHEN l.St = N'Completed' THEN t.Lab ELSE N'' END, N'', N'', DATEADD(hour, -l.Ago, @now),
 CASE l.Code WHEN N'CBC' THEN N'Whole blood (EDTA)' WHEN N'SPUTUM' THEN N'Sputum' ELSE N'Serum' END, CASE WHEN l.St = N'Ordered' THEN N'Pending' ELSE N'Received' END, CASE WHEN l.St <> N'Ordered' THEN DATEADD(hour, 1 - l.Ago, @now) END, CASE WHEN l.St <> N'Ordered' THEN t.Nurse ELSE N'' END,
 CASE WHEN l.St <> N'Ordered' THEN DATEADD(hour, 2 - l.Ago, @now) END, CASE WHEN l.St <> N'Ordered' THEN t.Lab ELSE N'' END, N'', CASE WHEN l.St = N'Completed' THEN DATEADD(hour, 4 - l.Ago, @now) END, CASE WHEN l.St = N'Completed' THEN t.Lab ELSE N'' END, N'', N'', N'', l.H
FROM @lab l JOIN LabTests x ON x.TestCode = l.Code JOIN @team t ON t.H = l.H;
INSERT LabSampleEvents (LabResultId, EventType, OccurredAt, UserId, UserName, Details)
SELECT r.Id, e.T, e.At, N'', e.U, N'' FROM LabResults r CROSS APPLY (VALUES (N'Collected', r.CollectedAt, r.CollectedBy), (N'Received', r.ReceivedAt, r.ReceivedBy)) e(T, At, U) WHERE r.OrderNumber LIKE N'LAB-DEMO-%' AND e.At IS NOT NULL;

DECLARE @rad TABLE (N int, P int, H int, Code nvarchar(20), St nvarchar(20), Step nvarchar(30), F nvarchar(400), I nvarchar(300), Ago int);
INSERT @rad VALUES (1, 15, 1, N'CXR-PA', N'Completed', N'Authorised', N'Heart enlarged. Small fluid line at the right base.', N'Findings fit heart failure', 27), (2, 17, 1, N'USG-ABD', N'Ordered', N'Scheduled', N'', N'', 2),
 (3, 104, 2, N'XR-KNEE', N'In Progress', N'Images acquired', N'', N'', 5), (4, 107, 3, N'CXR-PA', N'Completed', N'Reported', N'Hyperinflated lungs, no consolidation.', N'Chronic changes, no pneumonia', 25), (5, 105, 2, N'ECHO', N'Completed', N'Authorised', N'Ejection fraction 48%.', N'Mildly reduced function', 22);
INSERT RadiologyResults (PatientId, RadiologyTestId, OrderNumber, OrderDate, ResultDate, Findings, Impression, Status, PerformedBy, VerifiedBy, ImagePath, Notes, CreatedDate, HospitalId)
SELECT r.P, x.Id, N'RAD-DEMO-' + RIGHT(N'000' + CONVERT(nvarchar(3), r.N), 3), DATEADD(hour, -r.Ago, @now), CASE WHEN r.St = N'Completed' THEN DATEADD(hour, 3 - r.Ago, @now) END, r.F, r.I, r.St, CASE WHEN r.St = N'Completed' THEN t.Doc ELSE N'' END, CASE WHEN r.Step = N'Authorised' THEN t.Doc ELSE N'' END, N'', N'', DATEADD(hour, -r.Ago, @now), r.H
FROM @rad r JOIN RadiologyTests x ON x.TestCode = r.Code JOIN @team t ON t.H = r.H;
INSERT ImagingStudies (HospitalId, RadiologyResultId, WorkflowStatus, ScheduledAt, Room, StudyInstanceUid, AuthorisedBy, AuthorisedAt, UpdatedAt, UpdatedBy)
SELECT r.H, x.Id, r.Step, DATEADD(hour, CASE WHEN r.Step = N'Scheduled' THEN 20 ELSE 1 - r.Ago END, @now), N'Room ' + CONVERT(nvarchar(2), 1 + r.N % 3), N'', CASE WHEN r.Step = N'Authorised' THEN t.Doc ELSE N'' END, CASE WHEN r.Step = N'Authorised' THEN DATEADD(hour, 4 - r.Ago, @now) END, DATEADD(hour, -1, @now), t.Doc
FROM @rad r JOIN RadiologyResults x ON x.OrderNumber = N'RAD-DEMO-' + RIGHT(N'000' + CONVERT(nvarchar(3), r.N), 3) JOIN @team t ON t.H = r.H;

INSERT ClinicalOrders (HospitalId, OrderNumber, PatientId, EncounterType, EncounterId, OrderType, Description, Priority, ClinicalReason, Status, LabTestId, RadiologyTestId, LabResultId, RadiologyResultId, MedicationOrderId, OrderedByUserId, OrderedBy, OrderedAt, AuthorisedBy, AuthorisedAt, CompletedAt, CancelReason, Outcome)
SELECT r.HospitalId, N'DEMO-' + r.OrderNumber, r.PatientId, CASE WHEN i.A IS NULL THEN N'Chart' ELSE N'IPD' END, i.A, N'Laboratory', x.TestName, CASE WHEN r.Status = N'Ordered' THEN N'Urgent' ELSE N'Routine' END, N'Follow-up of treatment', CASE r.Status WHEN N'Completed' THEN N'Completed' ELSE N'In progress' END, x.Id, NULL, r.Id, NULL, NULL, t.DocId, t.Doc, r.OrderDate, t.Doc, r.OrderDate, r.ResultDate, N'', N''
FROM LabResults r JOIN LabTests x ON x.Id = r.LabTestId JOIN @team t ON t.H = r.HospitalId LEFT JOIN @in i ON i.P = r.PatientId WHERE r.OrderNumber LIKE N'LAB-DEMO-%'
UNION ALL
SELECT r.HospitalId, N'DEMO-' + r.OrderNumber, r.PatientId, CASE WHEN i.A IS NULL THEN N'Chart' ELSE N'IPD' END, i.A, N'Imaging', x.TestName, N'Routine', N'As discussed on the ward round', CASE r.Status WHEN N'Completed' THEN N'Completed' ELSE N'In progress' END, NULL, x.Id, NULL, r.Id, NULL, t.DocId, t.Doc, r.OrderDate, t.Doc, r.OrderDate, r.ResultDate, N'', N''
FROM RadiologyResults r JOIN RadiologyTests x ON x.Id = r.RadiologyTestId JOIN @team t ON t.H = r.HospitalId LEFT JOIN @in i ON i.P = r.PatientId WHERE r.OrderNumber LIKE N'RAD-DEMO-%'
UNION ALL
SELECT i.H, N'DEMO-PROC-' + CONVERT(nvarchar(10), i.A), i.P, N'IPD', i.A, N'Procedure', N'Change of dressing', N'Routine', N'Wound review', CASE WHEN i.H = 1 THEN N'Completed' ELSE N'Authorised' END, NULL, NULL, NULL, NULL, NULL, t.DocId, t.Doc, DATEADD(hour, -20, @now), t.Doc, DATEADD(hour, -20, @now), CASE WHEN i.H = 1 THEN DATEADD(hour, -6, @now) END, N'', CASE WHEN i.H = 1 THEN N'Dressing changed, wound clean.' ELSE N'' END
FROM @in i JOIN @team t ON t.H = i.H WHERE i.A IN (5, 102);

DECLARE @med TABLE (P int, G nvarchar(100), Dose nvarchar(100), Rt nvarchar(30), Fr nvarchar(60), Ti nvarchar(200), Prn bit, Ins nvarchar(300));
INSERT @med VALUES (5, N'Atenolol', N'50 mg', N'Oral', N'Once daily', N'08:00', 0, N''), (5, N'Isosorbide Dinitrate', N'5 mg', N'Sublingual', N'As needed', N'', 1, N'For chest pain. Call the doctor.'),
 (15, N'Paracetamol', N'500 mg', N'Oral', N'Three times daily', N'08:00,14:00,20:00', 0, N''), (18, N'Paracetamol', N'500 mg', N'Oral', N'As needed', N'', 1, N'For pain'),
 (105, N'Metformin HCl', N'500 mg', N'Oral', N'Twice daily', N'08:00,20:00', 0, N'With food'), (104, N'Paracetamol', N'500 mg', N'Oral', N'Three times daily', N'08:00,14:00,20:00', 0, N''),
 (107, N'Salbutamol', N'2 puffs', N'Inhaled', N'Four times daily', N'06:00,12:00,18:00,22:00', 0, N'With a spacer'), (108, N'Paracetamol', N'500 mg', N'Oral', N'As needed', N'', 1, N'For pain');
INSERT MedicationOrders (HospitalId, PatientId, EncounterType, EncounterId, MedicineId, MedicineName, GenericName, Dose, Route, Frequency, ScheduleTimes, IsPrn, StartAt, EndAt, Instructions, Status, PrescriberUserId, PrescriberName, OrderedAt, PharmacistName, PharmacistVerifiedAt, StoppedBy, StoppedAt, StopReason)
SELECT i.H, i.P, N'IPD', i.A, x.Id, x.Name, x.GenericName, m.Dose, m.Rt, m.Fr, m.Ti, m.Prn, DATEADD(day, -1, @today), DATEADD(day, 5, @today), m.Ins, N'Active', t.DocId, t.Doc, DATEADD(day, -1, @today), t.Pharm, DATEADD(minute, 30, DATEADD(day, -1, @today)), N'', NULL, N''
FROM @med m JOIN @in i ON i.P = m.P JOIN @team t ON t.H = i.H CROSS APPLY (SELECT TOP 1 * FROM Medicines x WHERE x.GenericName = m.G AND (x.HospitalId = i.H OR x.HospitalId IS NULL) ORDER BY CASE WHEN x.HospitalId = i.H THEN 0 ELSE 1 END, x.Id) x;
INSERT ClinicalOrders (HospitalId, OrderNumber, PatientId, EncounterType, EncounterId, OrderType, Description, Priority, ClinicalReason, Status, LabTestId, RadiologyTestId, LabResultId, RadiologyResultId, MedicationOrderId, OrderedByUserId, OrderedBy, OrderedAt, AuthorisedBy, AuthorisedAt, CompletedAt, CancelReason, Outcome)
SELECT m.HospitalId, N'DEMO-MED-' + CONVERT(nvarchar(10), m.Id), m.PatientId, m.EncounterType, m.EncounterId, N'Medication', LEFT(m.MedicineName + N' ' + m.Dose + N' ' + LOWER(m.Route) + N', ' + m.Frequency, 300), N'Routine', N'', N'Authorised', NULL, NULL, NULL, NULL, m.Id, m.PrescriberUserId, m.PrescriberName, m.OrderedAt, m.PharmacistName, m.PharmacistVerifiedAt, NULL, N'', N''
FROM MedicationOrders m;
INSERT ClinicalOrderEvents (ClinicalOrderId, Status, Details, UserName, OccurredAt)
SELECT Id, N'Authorised', N'', AuthorisedBy, AuthorisedAt FROM ClinicalOrders UNION ALL SELECT Id, N'Completed', Outcome, OrderedBy, CompletedAt FROM ClinicalOrders WHERE CompletedAt IS NOT NULL;
-- Every dose that was due up to now is documented; one was refused, one withheld.
;WITH due AS (SELECT m.Id, m.Dose, m.HospitalId, DATEADD(minute, DATEDIFF(minute, 0, CONVERT(time, s.value)), DATEADD(day, d.D, @today)) At, ROW_NUMBER() OVER (ORDER BY m.Id, d.D, s.value) K
 FROM MedicationOrders m CROSS JOIN (VALUES (-1), (0)) d(D) CROSS APPLY STRING_SPLIT(m.ScheduleTimes, N',') s WHERE m.IsPrn = 0 AND m.ScheduleTimes <> N'')
INSERT MedicationAdministrations (MedicationOrderId, ScheduledAt, Outcome, AdministeredAt, DoseGiven, Reason, VerificationMethod, NurseUserId, NurseName, WitnessName, RecordedAt)
SELECT u.Id, u.At, CASE u.K WHEN 4 THEN N'Refused' WHEN 9 THEN N'Withheld' ELSE N'Given' END, CASE WHEN DATEADD(minute, 8, u.At) > @now THEN @now ELSE DATEADD(minute, 8, u.At) END, CASE WHEN u.K IN (4, 9) THEN N'' ELSE u.Dose END,
 CASE u.K WHEN 4 THEN N'Patient felt sick, doctor told' WHEN 9 THEN N'On the doctor''s instruction' ELSE N'' END, CASE WHEN u.K IN (4, 9) THEN N'' ELSE N'Manual' END, t.NurseId, t.Nurse, N'', CASE WHEN DATEADD(minute, 9, u.At) > @now THEN @now ELSE DATEADD(minute, 9, u.At) END
FROM due u JOIN @team t ON t.H = u.HospitalId WHERE u.At <= @now;

-- ── Nursing ────────────────────────────────────────────────
INSERT NurseAssignments (IPDAdmissionId, NurseUserId, NurseName, ShiftDate, ShiftName, AssignedBy, AssignedAt)
SELECT i.A, t.NurseId, t.Nurse, DATEADD(day, d.D, @today), s.Name, t.Adm, DATEADD(hour, -30, @now) FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES (-1), (0), (1)) d(D) CROSS APPLY (SELECT TOP 1 Name FROM RosterShifts WHERE IsActive = 1 ORDER BY Id) s;
INSERT CareTasks (HospitalId, PatientId, EncounterType, EncounterId, Title, DueAt, Priority, Status, CreatedBy, CreatedDate, CompletedBy, CompletedAt, Outcome)
SELECT i.H, i.P, N'IPD', i.A, v.T, DATEADD(hour, v.H, @now), v.Pr, v.S, t.Nurse, DATEADD(hour, -12, @now), CASE WHEN v.S = N'Done' THEN t.Nurse ELSE N'' END, CASE WHEN v.S = N'Done' THEN DATEADD(hour, v.H, @now) END, CASE WHEN v.S = N'Done' THEN N'Done, no problems' ELSE N'' END
FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES (N'Weigh the patient', -5, N'Routine', N'Done'), (N'Check the dressing', 3, N'Routine', N'Pending'), (N'Explain the discharge plan to the family', 20, N'Routine', N'Pending'), (N'Send the blood sample', 1, N'Urgent', N'Pending')) v(T, H, Pr, S);
INSERT NursingCarePlans (PatientId, IPDAdmissionId, Problem, Goal, Interventions, ReviewDate, Status, Evaluation, CreatedBy, CreatedDate, UpdatedBy, UpdatedAt)
SELECT i.P, i.A, v.P, v.G, v.I, DATEADD(day, 2, @today), v.S, v.E, t.Nurse, DATEADD(day, -1, @now), N'', NULL
FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES (N'Risk of falling', N'No fall during the stay', N'Bed low, call bell within reach, help when walking', N'Active', N''), (N'Pain when moving', N'Patient says the pain is acceptable', N'Ask about pain at every round, help with position', N'Goal met', N'Moves without pain')) v(P, G, I, S, E);
INSERT FluidRecords (PatientId, IPDAdmissionId, RecordedAt, Direction, FluidType, VolumeMl, Notes, RecordedBy, IsStruckOut)
SELECT i.P, i.A, DATEADD(hour, -v.H, @now), v.D, v.T, v.V + i.P % 5 * 10, N'', t.Nurse, 0 FROM @in i JOIN @team t ON t.H = i.H CROSS JOIN (VALUES (2, N'Intake', N'Oral', 250), (6, N'Intake', N'Oral', 300), (9, N'Intake', N'IV fluid', 500), (4, N'Output', N'Urine', 350), (10, N'Output', N'Urine', 400)) v(H, D, T, V);
INSERT ShiftHandovers (IPDAdmissionId, PatientId, HandoverType, Situation, Background, Assessment, Recommendation, FromUserId, FromName, CreatedAt, AcceptedBy, AcceptedAt)
SELECT i.A, i.P, N'Shift', N'Stable, no new complaints.', a.Diagnosis, N'Observations in the usual range for this patient.', N'Continue the care plan. Check the open tasks.', t.NurseId, t.Nurse, DATEADD(hour, -9, @now), t.Adm, DATEADD(hour, -8, @now)
FROM @in i JOIN IPDAdmissions a ON a.Id = i.A JOIN @team t ON t.H = i.H;
INSERT BedEvents (BedId, PatientId, EventType, Details, UserName, OccurredAt)
SELECT a.BedId, a.PatientId, N'Admitted', a.Diagnosis, t.Nurse, a.AdmissionDate FROM IPDAdmissions a JOIN @team t ON t.H = a.HospitalId JOIN Beds b ON b.Id = a.BedId WHERE a.Id > 100
UNION ALL SELECT a.BedId, a.PatientId, N'Discharged', N'', t.Nurse, a.DischargeDate FROM IPDAdmissions a JOIN @team t ON t.H = a.HospitalId JOIN Beds b ON b.Id = a.BedId WHERE a.Id > 100 AND a.DischargeDate IS NOT NULL;

-- ── Structured forms, specialist services ──────────────────
INSERT ClinicalFormEntries (FormKey, PatientId, EncounterType, EncounterId, OTScheduleId, DataJson, RootEntryId, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, WrittenAt)
SELECT N'nursing-admission', i.P, N'IPD', i.A, NULL, N'{"reason":"Came in because of the present illness","mobility":"Needs one person","personalCare":"Needs some help","eating":"Normal diet","continence":"Continent","communication":"No difficulty","skin":"Intact, no marks","dischargeNeeds":"Help at home for the first week"}', NULL, 1, 1, N'', t.NurseId, t.Nurse, DATEADD(hour, -28, @now) FROM @in i JOIN @team t ON t.H = i.H
UNION ALL SELECT N'nursing-daily', i.P, N'IPD', i.A, NULL, N'{"general":"Improved","breathing":"Quiet and regular","skin":"No redness","nutrition":"Ate half of the meals","pain":"Comfortable at rest"}', NULL, 1, 1, N'', t.NurseId, t.Nurse, DATEADD(hour, -4, @now) FROM @in i JOIN @team t ON t.H = i.H;

INSERT SpecialtyCases (HospitalId, CaseNumber, Specialty, PatientId, Reason, DoctorId, OpenedOn, NextReviewOn, Status, ClosedOn, CloseSummary, CreatedBy, CreatedDate)
SELECT v.H, N'SP-DEMO-' + RIGHT(N'000' + CONVERT(nvarchar(3), v.N), 3), v.S, v.P, v.R, v.Dr, DATEADD(day, -v.D, @today), DATEADD(day, v.X, @today), N'Active', NULL, N'', t.Doc, DATEADD(day, -v.D, @now)
FROM (VALUES (1, 1, N'cardiology', 5, N'Coronary artery disease', 5, 60, 14), (2, 1, N'chronic-disease', 2, N'Type 2 diabetes', 1, 90, 21), (3, 1, N'oncology', 10, N'Follow-up after treatment', 1, 120, 30), (4, 1, N'mental-health', 12, N'Low mood', 1, 30, 7), (5, 1, N'physiotherapy', 8, N'Exercises after knee replacement', 6, 45, 5),
 (6, 2, N'rehabilitation', 104, N'Walking after hip fracture', 104, 10, 6), (7, 2, N'cardiology', 105, N'After a heart attack', 103, 20, 10), (8, 3, N'maternity', 108, N'Second pregnancy', 105, 150, 4), (9, 3, N'dialysis', 107, N'Assessment for dialysis', 106, 15, 3), (10, 3, N'specialist-opd', 109, N'Review after dengue fever', 106, 12, 9)) v(N, H, S, P, R, Dr, D, X)
JOIN @team t ON t.H = v.H;
INSERT ClinicalFormEntries (FormKey, PatientId, EncounterType, EncounterId, OTScheduleId, DataJson, RootEntryId, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, WrittenAt)
SELECT v.F, c.PatientId, N'Specialty', c.Id, NULL, v.J, NULL, 1, 1, N'', t.DocId, t.Doc, DATEADD(day, -3, @now)
FROM (VALUES (N'cardiology', N'card-assessment', N'{"symptoms":"No chest pain at rest, tired after stairs","examination":"Regular pulse, no swelling of the legs","ejectionFraction":"48","plan":"Continue treatment, review at the next visit"}'),
 (N'chronic-disease', N'chronic-review', N'{"condition":"Type 2 diabetes","control":"Partly controlled","measurements":"HbA1c 9.2","goals":"Walk 30 minutes on five days a week"}'),
 (N'mental-health', N'mh-session', N'{"type":"Individual","summary":"Sleeping better, went back to work","riskChange":"No change","plan":"Next session in one week"}'),
 (N'maternity', N'mat-antenatal', N'{"gestation":"36","bloodPressure":"116/74","urine":"Clear","fetalHeart":"142","movements":"Yes","plan":"Planned caesarean section as discussed"}')) v(S, F, J)
JOIN SpecialtyCases c ON c.Specialty = v.S AND c.CaseNumber LIKE N'SP-DEMO-%' JOIN @team t ON t.H = c.HospitalId;

-- ── Operation theatre ──────────────────────────────────────
INSERT SurgicalTeamMembers (OTScheduleId, TeamRole, Name)
SELECT o.Id, v.R, v.N FROM OTSchedules o CROSS JOIN (VALUES (N'Anaesthetist', N'Dr. Demo Anaesthetist'), (N'Scrub nurse', N'Sana Malik'), (N'Circulating nurse', N'Demo Nurse')) v(R, N) WHERE o.Id IN (1, 2, 3, 4);
INSERT ClinicalFormEntries (FormKey, PatientId, EncounterType, EncounterId, OTScheduleId, DataJson, RootEntryId, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, WrittenAt)
SELECT v.F, o.PatientId, N'Chart', NULL, o.Id, v.J, NULL, 1, 1, N'', t.DocId, t.Doc, DATEADD(hour, v.H, o.ScheduledDate)
FROM OTSchedules o JOIN @team t ON t.H = 1 CROSS JOIN (VALUES
 (N'ot-preop', -3, N'{"history":"No earlier problems with anaesthesia","medicines":"None that thin the blood","allergies":"Confirmed with the patient","consentSigned":"Yes","siteMarked":"Yes","fitness":"Fit to proceed"}'),
 (N'ot-checklist', 0, N'{"inIdentity":"Yes","inSite":"Yes","inEquipment":"Yes","inAllergy":"Yes","inAirway":"Yes","inBlood":"Yes","outTeam":"Yes","outConfirm":"Yes","outAntibiotic":"Yes","outCritical":"Yes","outImaging":"Yes","offProcedure":"Yes","offCounts":"Yes","offSpecimen":"Yes","offRecovery":"Yes"}'),
 (N'ot-recovery', 2, N'{"arrivedAt":"2025-04-06T11:00","consciousness":"Awake","airway":"Breathing on own, no oxygen needed","pain":"3","nausea":"No","handedTo":"Ward nurse"}')) v(F, H, J)
WHERE o.Id IN (1, 2) AND o.Status = N'Completed';
INSERT OTBlocks (OperationTheatreId, StartsAt, EndsAt, Reason, CreatedBy, CreatedAt) SELECT TOP 1 Id, DATEADD(hour, 13, DATEADD(day, 3, @today)), DATEADD(hour, 17, DATEADD(day, 3, @today)), N'Yearly service of the lights', N'admin.main', @now FROM OperationTheatres WHERE HospitalId = 1 ORDER BY Id DESC;

-- ── Infection control, laboratory quality, quality ─────────
INSERT InfectionCases (HospitalId, PatientId, InfectionType, Organism, DetectedOn, Origin, IsolationRequired, Notes, Status, ClosedOn, ReportedBy, CreatedDate)
SELECT v.H, v.P, v.T, v.O, DATEADD(day, -v.D, @today), v.Org, v.I, v.N, v.S, CASE WHEN v.S = N'Closed' THEN DATEADD(day, -v.D + 7, @today) END, t.Nurse, DATEADD(day, -v.D, @now)
FROM (VALUES (1, 11, N'Respiratory', N'H. influenzae', 30, N'Present on arrival', 0, N'', N'Closed'), (1, 18, N'Urinary tract', N'E. coli', 3, N'Hospital acquired', 0, N'Catheter removed', N'Open'), (2, 104, N'Surgical site', N'', 2, N'Under investigation', 0, N'Sample sent', N'Open'), (3, 107, N'Respiratory', N'Influenza A', 4, N'Present on arrival', 1, N'Single room', N'Open')) v(H, P, T, O, D, Org, I, N, S)
JOIN @team t ON t.H = v.H;
INSERT LabQcRuns (HospitalId, LabTestId, ControlLevel, LotNumber, TargetMean, StandardDeviation, MeasuredValue, RunAt, Analyser, Outcome, CorrectiveAction, PerformedBy)
SELECT 1, x.Id, l.L, N'DEMO-QC-01', l.M, l.SD, l.M + l.SD * v.Z, DATEADD(hour, 7, DATEADD(day, -v.D, @today)), N'Demo analyser A', v.O, CASE WHEN v.O = N'Rejected' THEN N'New control opened and run again' ELSE N'' END, N'lab.main'
FROM LabTests x CROSS JOIN (VALUES (N'Normal', 90.0, 3.0), (N'High', 250.0, 8.0)) l(L, M, SD) CROSS JOIN (VALUES (7, 0.3, N'Accepted'), (6, -0.8, N'Accepted'), (5, 1.2, N'Accepted'), (4, 3.2, N'Rejected'), (3, 0.1, N'Accepted'), (2, -1.1, N'Accepted'), (1, 0.6, N'Accepted')) v(D, Z, O) WHERE x.TestCode = N'FBS';
INSERT ControlledDocuments (DocumentNumber, Title, Category, Department, ReviewIntervalMonths, Status, NextReviewDate, CreatedAt, CreatedBy)
VALUES (N'DEMO-SOP-001', N'Hand hygiene on the wards', N'Procedure (SOP)', N'Nursing', 12, N'Draft', DATEADD(month, 11, @today), DATEADD(day, -40, @now), N'admin.main'), (N'DEMO-POL-001', N'Visitor policy', N'Policy', N'Administration', 24, N'Draft', DATEADD(month, 20, @today), DATEADD(day, -60, @now), N'admin.main');
INSERT InternalAudits (HospitalId, AuditNumber, Title, Scope, Standard, PlannedDate, LeadAuditor, Status, CompletedDate, Summary, CreatedAt, CreatedBy)
VALUES (1, N'IA-' + @year + N'-001', N'Medicine storage', N'Pharmacy and ward cupboards', N'Internal checklist', DATEADD(day, -30, @today), N'Ayesha Siddiqui', N'Completed', DATEADD(day, -29, @today), N'Storage is in order. One finding.', DATEADD(day, -45, @now), N'admin.main'),
 (1, N'IA-' + @year + N'-002', N'Hand hygiene', N'All wards', N'Internal checklist', DATEADD(day, -1, @today), N'Ayesha Siddiqui', N'In progress', NULL, N'', DATEADD(day, -12, @now), N'admin.main'),
 (2, N'IA-' + @year + N'-003', N'Patient records', N'Outpatients', N'ISO 9001', DATEADD(day, 20, @today), N'Kamran Haider', N'Planned', NULL, N'', DATEADD(day, -5, @now), N'admin.isb');
INSERT AuditFindings (AuditId, FindingType, Clause, Description, Status, CreatedAt)
SELECT Id, N'Observation', N'', N'The refrigerator log of one day was not signed.', N'Open', DATEADD(day, -29, @now) FROM InternalAudits WHERE AuditNumber = N'IA-' + @year + N'-001';

-- ── Purchasing, roster, leave balances ─────────────────────
INSERT PurchaseRequests (HospitalId, RequestNumber, Department, NeededBy, Reason, Status, RequestedByUserId, RequestedBy, CreatedAt, DecidedBy, DecidedAt, DecisionNote)
SELECT v.H, N'PR-DEMO-00' + CONVERT(nvarchar(1), v.N), v.D, DATEADD(day, v.X, @today), v.R, v.S, t.NurseId, t.Nurse, DATEADD(day, -v.Ago, @now), CASE WHEN v.S = N'Submitted' THEN N'' ELSE t.Adm END, CASE WHEN v.S = N'Submitted' THEN NULL ELSE DATEADD(day, 1 - v.Ago, @now) END, N''
FROM (VALUES (1, 1, N'General Medicine', 5, N'Stock is low', N'Ordered', 6), (2, 1, N'Emergency', 9, N'New shift room', N'Submitted', 1), (3, 2, N'ICU', 7, N'Monthly supply', N'Approved', 3)) v(N, H, D, X, R, S, Ago) JOIN @team t ON t.H = v.H;
INSERT PurchaseRequestItems (PurchaseRequestId, InventoryItemId, Description, Quantity)
SELECT r.Id, i.Id, LEFT(i.Name, 200), 20 FROM PurchaseRequests r CROSS APPLY (SELECT TOP 2 Id, Name FROM InventoryItems WHERE HospitalId = r.HospitalId ORDER BY Id) i WHERE r.RequestNumber LIKE N'PR-DEMO-%';
INSERT PurchaseOrders (HospitalId, OrderNumber, VendorId, PurchaseRequestId, ExpectedDate, Status, TotalAmount, Notes, PurchaseBillId, CreatedBy, CreatedAt)
SELECT r.HospitalId, N'PO-DEMO-001', (SELECT MIN(Id) FROM Vendors WHERE Category = N'Surgical consumables'), r.Id, r.NeededBy, N'Open', (SELECT SUM(x.Quantity * i.UnitCost) FROM PurchaseRequestItems x JOIN InventoryItems i ON i.Id = x.InventoryItemId WHERE x.PurchaseRequestId = r.Id), N'', NULL, N'admin.main', DATEADD(day, -4, @now)
FROM PurchaseRequests r WHERE r.RequestNumber = N'PR-DEMO-001';
INSERT PurchaseOrderItems (PurchaseOrderId, InventoryItemId, Description, Quantity, UnitCost)
SELECT o.Id, x.InventoryItemId, x.Description, x.Quantity, i.UnitCost FROM PurchaseOrders o JOIN PurchaseRequestItems x ON x.PurchaseRequestId = o.PurchaseRequestId JOIN InventoryItems i ON i.Id = x.InventoryItemId WHERE o.OrderNumber = N'PO-DEMO-001';

INSERT RosterEntries (HospitalId, StaffId, StaffName, ShiftDate, RosterShiftId, Department, Notes, CreatedBy, CreatedAt)
SELECT t.H, s.Id, s.FirstName + N' ' + s.LastName, DATEADD(day, d.D, @today), r.Id, LEFT(ISNULL(s.Department, N''), 100), N'', t.Adm, @now
FROM @team t JOIN Staff s ON s.Id IN (t.DocId, t.NurseId) CROSS JOIN (VALUES (-2), (-1), (0), (1), (2), (3), (4), (5), (6), (7)) d(D) CROSS APPLY (SELECT TOP 1 Id FROM RosterShifts WHERE IsActive = 1 ORDER BY Id) r;

IF NOT EXISTS (SELECT 1 FROM LeaveTypes)
    INSERT LeaveTypes (Name, Description, DefaultDaysPerYear, IsActive, CreatedDate) VALUES (N'Annual leave', N'', 20, 1, @now), (N'Sick leave', N'', 10, 1, @now), (N'Casual leave', N'', 8, 1, @now);
INSERT LeaveBalances (StaffId, LeaveTypeId, [Year], AllocatedDays, UsedDays, RemainingDays, CreatedDate, UpdatedDate)
SELECT s.Id, l.Id, YEAR(@now), l.DefaultDaysPerYear, 0, l.DefaultDaysPerYear, @now, NULL FROM Staff s CROSS JOIN LeaveTypes l
WHERE s.About LIKE N'Demo account%' AND l.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM LeaveBalances b WHERE b.StaffId = s.Id AND b.LeaveTypeId = l.Id AND b.[Year] = YEAR(@now));
INSERT LeaveRequests (StaffId, LeaveTypeId, StartDate, EndDate, TotalDays, Status, Reason, ApproverId, ApprovedDate, ApproverRemarks, CreatedDate, UpdatedDate)
SELECT s.Id, l.Id, DATEADD(day, 14 + t.H, @today), DATEADD(day, 16 + t.H, @today), 3, N'Pending', N'Family visit', N'', NULL, N'', DATEADD(day, -1, @now), NULL
FROM @team t JOIN Staff s ON s.Id = t.NurseId CROSS APPLY (SELECT TOP 1 Id FROM LeaveTypes WHERE IsActive = 1 ORDER BY Id) l;
INSERT IdCardRecords (StaffId, CardNumber, IssueDate, ExpiryDate, Status, Notes, CreatedDate)
SELECT s.Id, N'ID-DEMO-' + s.EmployeeId, DATEADD(day, -90, @today), DATEADD(year, 2, @today), N'Active', N'', DATEADD(day, -90, @now) FROM Staff s WHERE s.About LIKE N'Demo account%';
INSERT CertificateRecords (StaffId, CertificateType, Title, Content, IssueDate, GeneratedBy, CreatedDate)
SELECT s.Id, N'Experience', N'Certificate of employment', N'This is to certify that ' + s.FirstName + N' ' + s.LastName + N' works in this hospital as ' + s.Designation + N'.', DATEADD(day, -20, @today), t.Adm, DATEADD(day, -20, @now) FROM @team t JOIN Staff s ON s.Id IN (t.DocId, t.NurseId);

-- ── Insurance, bed reservations ────────────────────────────
INSERT PatientInsurances (PatientId, ProviderName, PolicyNumber, InsurancePlan, HolderName, ValidFrom, ValidTo, ContactNumber, Notes, IsActive, CreatedAtUtc, UpdatedAtUtc)
SELECT p.Id, v.N, N'DEMO-POL-' + CONVERT(nvarchar(10), p.Id), v.Pl, p.FirstName + N' ' + p.LastName, DATEADD(month, -6, @today), DATEADD(month, 6, @today), N'', N'', 1, SYSUTCDATETIME(), NULL
FROM (VALUES (2, N'Demo Health Insurance', N'Family'), (5, N'Demo Health Insurance', N'Gold'), (15, N'Example Care Cover', N'Senior'), (104, N'Example Care Cover', N'Standard'), (105, N'Demo Health Insurance', N'Gold'), (108, N'Example Care Cover', N'Family')) v(P, N, Pl) JOIN Patients p ON p.Id = v.P;
INSERT TpaClaimEvents (TpaClaimId, Status, Amount, Details, UserName, OccurredAt)
SELECT c.Id, c.Status, c.ClaimedAmount, N'', N'System', c.ClaimDate FROM TpaClaims c WHERE NOT EXISTS (SELECT 1 FROM TpaClaimEvents e WHERE e.TpaClaimId = c.Id);
INSERT BedReservations (BedId, PatientId, ReservedUntil, Reason, Status, CreatedBy, CreatedDate)
SELECT TOP 1 b.Id, 9, DATEADD(day, -8, @now), N'Planned admission, came on another day', N'Cancelled', N'nurse.main', DATEADD(day, -9, @now) FROM Beds b JOIN Wards w ON w.Id = b.WardId WHERE w.HospitalId = 1 AND b.Status = N'Available' ORDER BY b.Id;

-- ── Messages, notifications, privacy ───────────────────────
INSERT InternalMessages (SenderId, RecipientId, Subject, Body, IsRead, IsBroadcast, ParentMessageId, SentAt, ReadAt, IsDeletedBySender, IsDeletedByRecipient)
SELECT t.AdminId, t.DocId, N'Roster for next week', N'The roster for next week is ready. Please tell me by Thursday if you need a change.', 0, 0, NULL, DATEADD(hour, -5, @now), NULL, 0, 0 FROM @team t
UNION ALL SELECT t.NurseId, t.DocId, N'Family would like to talk', N'The family of a patient on the ward asks for ten minutes with you after the round.', 1, 0, NULL, DATEADD(hour, -22, @now), DATEADD(hour, -20, @now), 0, 0 FROM @team t
UNION ALL SELECT t.DocId, t.NurseId, N'Thank you', N'Thank you for the quick help this morning.', 0, 0, NULL, DATEADD(hour, -3, @now), NULL, 0, 0 FROM @team t;
INSERT SystemNotifications (UserId, PatientId, Title, Message, [Type], RelatedEntityType, RelatedEntityId, IsRead, CreatedAtUtc, ReadAtUtc)
SELECT u.Id, NULL, N'Welcome to MedyxHMS', N'The demo records of the clinical modules are ready.', N'Info', N'', N'', 0, SYSUTCDATETIME(), NULL FROM AspNetUsers u WHERE u.UserName LIKE N'%.main' OR u.UserName LIKE N'%.isb' OR u.UserName LIKE N'%.khi';
INSERT PrivacyRequests (PatientId, Kind, Details, Status, ReceivedAt, DueAt, Answer, AnsweredBy, AnsweredAt)
VALUES (6, N'See my information', N'Please send me a copy of my record.', N'New', DATEADD(day, -3, @now), DATEADD(day, 27, @now), N'', N'', NULL), (4, N'Correct my information', N'My telephone number has changed.', N'Answered', DATEADD(day, -15, @now), DATEADD(day, 15, @now), N'The number was corrected.', N'admin.main', DATEADD(day, -13, @now));

INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate)
VALUES (N'SampleData:Clinical', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo records of the clinical modules were added on this date.', 1, @now, N'System', @now);
COMMIT TRANSACTION;
PRINT N'Clinical demo data added.';
GO

-- ── Video consultations of the demo doctors (a doctor sees only the own ones) ──
SET NOCOUNT ON; SET XACT_ABORT ON;
IF EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Video')
BEGIN
    DECLARE @today datetime2 = CONVERT(date, SYSDATETIME()), @now datetime2 = SYSDATETIME();
    BEGIN TRANSACTION;
    INSERT LiveConsultationSessions (PatientId, DoctorUserId, DoctorName, PatientName, ScheduledAt, DurationMinutes, Platform, MeetingLink, MeetingId, MeetingPassword, Status, Notes, BillId, CreatedDate, HospitalId)
    SELECT p.Id, u.Id, N'Dr. ' + u.FirstName + N' ' + u.LastName, p.FirstName + N' ' + p.LastName, DATEADD(hour, v.Hr, DATEADD(day, v.D, @today)), 20, N'MedyxHMS', N'', N'', N'', v.S, N'Demo video consultation', NULL, DATEADD(day, -8, @now), h.H
    FROM (VALUES (1, N'doctor.main', 2), (2, N'doctor.isb', 106), (3, N'doctor.khi', 110)) h(H, U, P) JOIN AspNetUsers u ON u.UserName = h.U JOIN Patients p ON p.Id = h.P
    CROSS JOIN (VALUES (-6, 10, N'Completed'), (1, 11, N'Scheduled'), (7, 15, N'Scheduled')) v(D, Hr, S);
    INSERT VideoVisits (LiveConsultationSessionId, ConsentAt, ConsentText, PatientArrivedAt, AdmittedAt, EndedAt, EndedBy, ConnectionProblems, PatientSummary, SummaryReleasedAt, SummaryReleasedBy, FollowUpOn, StatusReason)
    SELECT s.Id, DATEADD(minute, -6, s.ScheduledAt), N'I agree to a video consultation. It is not recorded.', DATEADD(minute, -5, s.ScheduledAt), s.ScheduledAt, DATEADD(minute, 17, s.ScheduledAt), u.UserName, 0, N'We talked about your readings at home. Please keep the diary and bring it to the next visit.', DATEADD(minute, 25, s.ScheduledAt), u.UserName, DATEADD(day, 28, CONVERT(date, s.ScheduledAt)), N''
    FROM LiveConsultationSessions s JOIN AspNetUsers u ON u.Id = s.DoctorUserId WHERE s.Notes = N'Demo video consultation' AND s.Status = N'Completed'
    UNION ALL SELECT s.Id, NULL, N'', NULL, NULL, NULL, N'', 0, N'', NULL, N'', NULL, N'' FROM LiveConsultationSessions s WHERE s.Notes = N'Demo video consultation' AND s.Status = N'Scheduled';
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Video', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo video consultations were added on this date.', 1, @now, N'System', @now);
    COMMIT TRANSACTION;
    PRINT N'Demo video consultations added.';
END;
GO
-- ── Blood bank: numbered bags of the counted stock, tested blood groups and transfusions of demo patients ──
SET NOCOUNT ON; SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.BloodUnits') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Blood')
BEGIN
    DECLARE @today datetime2 = CONVERT(date, SYSDATETIME()), @now datetime2 = SYSDATETIME();
    BEGIN TRANSACTION;
    -- At most four bags per group and hospital; the other counted units have no number yet
    INSERT BloodUnits (HospitalId, BagNumber, BloodGroup, Component, VolumeMl, ExpiresOn, Source, Status, ReservedForPatientId, ReceivedAt, ReceivedBy, DiscardReason, DiscardedBy, DiscardedAt)
    SELECT ISNULL(b.HospitalId, 1), CONCAT(N'DEMO-', b.Id, N'-', n.N), b.BloodGroup, CASE n.N WHEN 4 THEN N'Plasma' ELSE N'Red cells' END, CASE n.N WHEN 4 THEN 250 ELSE 280 END,
        DATEADD(day, CASE n.N WHEN 1 THEN 2 WHEN 2 THEN 12 WHEN 3 THEN 24 ELSE 200 END, @today), N'Demo blood service', N'Available', NULL, DATEADD(day, -6, @now), N'lab.main', N'', N'', NULL
    FROM BloodInventories b CROSS JOIN (VALUES (1), (2), (3), (4)) n(N) WHERE n.N <= b.UnitsAvailable;
    INSERT BloodGroupTests (PatientId, SampleNumber, BloodGroup, AntibodyScreen, Status, TestedAt, TestedByUserId, TestedBy, SecondBloodGroup, ConfirmedBy, ConfirmedAt, WithdrawnReason, WithdrawnBy)
    SELECT p.Id, CONCAT(N'DEMO-S', p.Id), p.BloodGroup, N'Negative', N'Confirmed', DATEADD(day, -5, @now), N'', N'lab.main', p.BloodGroup, N'lab.isb', DATEADD(hour, 1, DATEADD(day, -5, @now)), N'', N''
    FROM Patients p WHERE p.Id IN (1, 2, 3, 5, 101, 102, 104) AND p.BloodGroup IN (N'O-', N'O+', N'A-', N'A+', N'B-', N'B+', N'AB-', N'AB+');
    -- Two transfusions of the past days with bags that are used up; the second one had a mild reaction
    DECLARE @past TABLE (P int, Bag nvarchar(50), D int, S nvarchar(20), V int);
    INSERT @past VALUES (1, N'DEMO-OLD-1', 3, N'Completed', 280), (3, N'DEMO-OLD-2', 2, N'Stopped', 90);
    INSERT BloodUnits (HospitalId, BagNumber, BloodGroup, Component, VolumeMl, ExpiresOn, Source, Status, ReservedForPatientId, ReceivedAt, ReceivedBy, DiscardReason, DiscardedBy, DiscardedAt)
    SELECT 1, x.Bag, t.BloodGroup, N'Red cells', 280, DATEADD(day, 9, @today), N'Demo blood service', N'Transfused', NULL, DATEADD(day, -6, @now), N'lab.main', N'', N'', NULL FROM @past x JOIN BloodGroupTests t ON t.PatientId = x.P;
    INSERT BloodCrossMatches (HospitalId, PatientId, BloodUnitId, SampleNumber, SampleTakenAt, Result, TestedAt, TestedBy, ValidUntil, ReleasedAt)
    SELECT 1, x.P, u.Id, CONCAT(N'DEMO-S', x.P), DATEADD(day, -x.D, @now), N'Compatible', DATEADD(day, -x.D, @now), N'lab.main', DATEADD(day, 3 - x.D, @now), NULL FROM @past x JOIN BloodUnits u ON u.BagNumber = x.Bag;
    INSERT BloodIssues (HospitalId, PatientId, BloodGroup, UnitsIssued, IssueDate, RequestedBy, CrossMatchStatus, Notes, BillId, CreatedDate)
    SELECT 1, x.P, u.BloodGroup, 1, DATEADD(day, -x.D, @now), N'doctor.main', N'Compatible', CONCAT(N'Demo ', x.Bag), NULL, DATEADD(day, -x.D, @now) FROM @past x JOIN BloodUnits u ON u.BagNumber = x.Bag;
    INSERT BloodTransfusions (HospitalId, PatientId, BloodUnitId, BloodIssueId, Status, IssuedAt, IssuedBy, EmergencyRelease, EmergencyReason, StartedAt, StartedBy, CheckedBy, EndedAt, EndedBy, VolumeGivenMl, Notes)
    SELECT 1, x.P, u.Id, i.Id, x.S, DATEADD(day, -x.D, @now), N'lab.main', 0, N'', DATEADD(minute, 20, DATEADD(day, -x.D, @now)), N'nurse.main', N'doctor.main', DATEADD(minute, 150, DATEADD(day, -x.D, @now)), N'nurse.main', x.V, CASE x.S WHEN N'Stopped' THEN N'Stopped because of a reaction' ELSE N'' END
    FROM @past x JOIN BloodUnits u ON u.BagNumber = x.Bag JOIN BloodIssues i ON i.Notes = CONCAT(N'Demo ', x.Bag);
    INSERT TransfusionReactions (HospitalId, PatientId, BloodTransfusionId, Severity, Signs, ActionTaken, NoticedAt, ReportedBy, ReportedAt, Status, Conclusion, ClosedBy, ClosedAt)
    SELECT 1, t.PatientId, t.Id, N'Mild', N'Itching and a few hives on the arms', N'Transfusion stopped, doctor informed', t.EndedAt, N'nurse.main', t.EndedAt, N'Closed', N'Allergic reaction without danger. Demo record.', N'doctor.main', DATEADD(hour, 20, t.EndedAt)
    FROM BloodTransfusions t JOIN BloodUnits u ON u.Id = t.BloodUnitId WHERE u.BagNumber = N'DEMO-OLD-2';
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Blood', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo records of the blood bank were added on this date.', 1, @now, N'System', @now);
    COMMIT TRANSACTION;
    PRINT N'Demo records of the blood bank added.';
END;
GO

-- ── Double records: one patient registered twice with a typing error, and twins who are two people ──
SET NOCOUNT ON; SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.PatientMerges') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Double')
BEGIN
    BEGIN TRANSACTION;
    INSERT Patients (PatientId, FirstName, LastName, Email, Phone, DateOfBirth, Gender, Address, City, State, Country, PostalCode, BloodGroup, EmergencyContactName, EmergencyContactPhone, EmergencyContactRelation,
        MedicalHistory, Allergies, GuardianName, GuardianPhone, MaritalStatus, Occupation, UserId, ProfileImagePath, IsActive, CreatedDate, LastVisitDate, HasInsurance)
    SELECT d.Number, d.FirstName, d.LastName, d.Email, d.Phone, d.Born, d.Gender, N'', N'', N'', N'', N'', N'', N'', N'', N'', N'', d.Allergies, N'', N'', N'', N'', NULL, N'', 1, DATEADD(day, -d.Days, SYSDATETIME()), NULL, 0
    FROM (SELECT N'DEMO-D1' AS Number, p.FirstName, p.LastName + N'a' AS LastName, N'second.record@example.com' AS Email, p.Phone, p.DateOfBirth AS Born, p.Gender, N'Latex' AS Allergies, 9 AS Days FROM Patients p WHERE p.PatientId = N'PAT00002'
        UNION ALL SELECT N'DEMO-D2', N'Tara', N'Demotwin', N'demotwin@example.com', N'0400 222 333', '2015-04-09', N'Female', N'', 8
        UNION ALL SELECT N'DEMO-D3', N'Nina', N'Demotwin', N'demotwin@example.com', N'0400 222 333', '2015-04-09', N'Female', N'', 8) d
    WHERE NOT EXISTS (SELECT 1 FROM Patients x WHERE x.PatientId = d.Number);
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Double', CONVERT(nvarchar(16), SYSDATETIME(), 120), N'string', N'SampleData', N'The demo double records were added on this date.', 1, SYSDATETIME(), N'System', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo double records added.';
END;
GO

-- ── Medicines at home: one stay is compared, one is waiting with a filled list, the others have no list yet ──
SET NOCOUNT ON; SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.HomeMedicines') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:HomeMedicines')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME();
    INSERT HomeMedicines (PatientId, MedicineId, MedicineName, GenericName, Dose, Route, Frequency, Reason, LastTaken, Source, Status, StatusReason, RecordedBy, RecordedAt, ChangedBy, ChangedAt)
    SELECT p.Id, (SELECT MIN(m.Id) FROM Medicines m WHERE m.Name = d.Name), d.Name, d.Generic, d.Dose, CASE d.Name WHEN N'Sorbitrate 5' THEN N'Sublingual' ELSE N'Oral' END, d.Often, d.Why, d.Last, d.Source, N'Taken', N'', N'nurse.main', DATEADD(hour, -20, @now), N'', NULL
    FROM (VALUES (5, N'Atenolol 50', N'Atenolol', N'50 mg', N'Once daily', N'Blood pressure', N'This morning', N'Medicine packs brought along'),
        (5, N'Sorbitrate 5', N'Isosorbide Dinitrate', N'5 mg', N'As needed', N'Chest pain', N'Two days ago', N'Patient'),
        (5, N'Demo vitamin D3', N'', N'1000 units', N'Once daily', N'', N'Yesterday', N'Family or carer'),
        (105, N'Glycomet 500', N'Metformin HCl', N'500 mg', N'Three times daily', N'Diabetes', N'This morning', N'Medicine packs brought along'),
        (105, N'Atenolol 50', N'Atenolol', N'25 mg', N'Once daily', N'Blood pressure', N'Yesterday', N'Patient'),
        (1, N'Cetirizine 10', N'Cetirizine HCl', N'10 mg', N'At night', N'Hay fever', N'Last night', N'Patient')) d(P, Name, Generic, Dose, Often, Why, Last, Source)
    JOIN Patients p ON p.Id = d.P;
    DECLARE @stay int = (SELECT TOP 1 Id FROM IPDAdmissions WHERE PatientId = 5 AND Status = N'Admitted' ORDER BY Id DESC), @r int;
    IF @stay IS NOT NULL
    BEGIN
        INSERT MedicineReconciliations (HospitalId, PatientId, IPDAdmissionId, Stage, Version, WardId, WardName, NoHomeMedicines, CheckedWith, Notes, CompletedByUserId, CompletedBy, CompletedAt)
        SELECT ISNULL(a.HospitalId, 1), 5, a.Id, N'Admission', 1, w.Id, ISNULL(w.Name, N''), 0, N'Medicine packs brought along', N'', N'', N'doctor.main', DATEADD(hour, -19, @now)
        FROM IPDAdmissions a LEFT JOIN Beds b ON b.Id = a.BedId LEFT JOIN Wards w ON w.Id = b.WardId WHERE a.Id = @stay;
        SET @r = SCOPE_IDENTITY();
        INSERT MedicineDecisions (MedicineReconciliationId, HomeMedicineId, MedicationOrderId, MedicineName, AtHome, InHospital, Decision, Dose, Route, Frequency, Reason)
        SELECT @r, h.Id, o.Id, h.MedicineName, CONCAT(h.Dose, N', ', LOWER(h.Route), N', ', h.Frequency), CASE WHEN o.Id IS NULL THEN N'' ELSE CONCAT(o.Dose, N', ', LOWER(o.Route), N', ', o.Frequency) END,
            CASE WHEN o.Id IS NULL THEN N'Pause' ELSE N'Continue' END, h.Dose, h.Route, h.Frequency, CASE WHEN o.Id IS NULL THEN N'Not needed during the short stay. Demo record.' ELSE N'' END
        FROM HomeMedicines h OUTER APPLY (SELECT TOP 1 * FROM MedicationOrders x WHERE x.PatientId = 5 AND x.MedicineName = h.MedicineName AND x.Status = N'Active' ORDER BY x.Id) o WHERE h.PatientId = 5;
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:HomeMedicines', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo home medicines were added.', 0, @now, N'', NULL);
    COMMIT TRANSACTION;
    PRINT N'Demo home medicines added.';
END;

-- Early warning score: an invented scale as a draft. It is not approved here on purpose; to show the score, a second demo doctor approves it in the application.
IF OBJECT_ID(N'dbo.EarlyWarningScales') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:EarlyWarning')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @made datetime2 = SYSDATETIME();
    INSERT EarlyWarningScales (Name, VersionNumber, Status, FromMonths, BelowMonths, OnlyWhenChosen, Definition, SourceReference, ChangeReason, CreatedBy, CreatedAt, ApprovingAuthority, DecidedBy, DecisionNote, EndedBy, EndReason)
    SELECT N'Demonstration only (invented)', 1, N'Draft', 192, NULL, 0, N'{"Measurements":{"RespiratoryRate":[{"From":null,"To":9,"Points":2},{"From":10,"To":24,"Points":0},{"From":25,"To":null,"Points":2}],"OxygenSaturation":[{"From":null,"To":90,"Points":2},{"From":91,"To":null,"Points":0}],"SystolicBp":[{"From":null,"To":89,"Points":2},{"From":90,"To":179,"Points":0},{"From":180,"To":null,"Points":1}],"Pulse":[{"From":null,"To":49,"Points":2},{"From":50,"To":109,"Points":0},{"From":110,"To":129,"Points":1},{"From":130,"To":null,"Points":2}],"Temperature":[{"From":null,"To":34.9,"Points":1},{"From":35,"To":38.4,"Points":0},{"From":38.5,"To":null,"Points":1}]},"OxygenPoints":1,"Consciousness":{"Alert":0,"Confused":1,"Voice":2,"Pain":2,"Unresponsive":2},"Steps":[{"FromTotal":0,"FromSingle":null,"Name":"Demo: usual","Severity":"Info","Instruction":"Go on with the usual observations.","RepeatMinutes":480,"AnswerMinutes":0,"DoctorAnswers":false},{"FromTotal":2,"FromSingle":null,"Name":"Demo: watch","Severity":"Warning","Instruction":"Tell the nurse in charge and look at the patient again.","RepeatMinutes":60,"AnswerMinutes":30,"DoctorAnswers":false},{"FromTotal":4,"FromSingle":null,"Name":"Demo: urgent","Severity":"Critical","Instruction":"Call the doctor of the patient.","RepeatMinutes":15,"AnswerMinutes":10,"DoctorAnswers":true}]}', N'Invented for the demonstration. Never use it for patients.', N'To show how the page works', N'doctor.main', @made, N'', N'', N'', N'', N''
    WHERE NOT EXISTS (SELECT 1 FROM EarlyWarningScales);
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:EarlyWarning', CONVERT(nvarchar(16), @made, 120), N'string', N'SampleData', N'The demo draft of an early warning scale was added.', 0, @made, N'', NULL);
    COMMIT TRANSACTION;
    PRINT N'Demo draft of an early warning scale added.';
END;
GO

/* A register of controlled medicines with an invented medicine: a delivery, a ward, one dose and a count that agrees. */
IF OBJECT_ID(N'dbo.ControlledMedicines') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:ControlledMedicines')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @who nvarchar(256) = N'Demo data', @medicine int, @controlled int, @pharmacy int, @ward int, @wardName nvarchar(150), @place int, @main int, @sub int, @count int, @patient int, @stay int;
    SELECT TOP 1 @ward = w.Id, @wardName = w.Name, @patient = a.PatientId, @stay = a.Id FROM IPDAdmissions a JOIN Beds b ON b.Id = a.BedId JOIN Wards w ON w.Id = b.WardId WHERE a.Status = N'Admitted' AND ISNULL(a.HospitalId, 1) = 1 ORDER BY a.Id;
    IF @ward IS NOT NULL AND NOT EXISTS (SELECT 1 FROM ControlledMedicines)
    BEGIN
        INSERT Medicines (Name, GenericName, Category, DosageForm, Strength, Manufacturer, UnitPrice, StockQuantity, MinStockLevel, ExpiryDate, BatchNumber, IsActive, CreatedDate, HospitalId)
        VALUES (N'Demonstrol (invented)', N'Demonstrol', N'Demonstration', N'Tablet', N'10mg', N'Demonstration only', 1.50, 180, 20, DATEADD(year, 2, @now), N'DEMO-1', 1, @now, 1);
        SET @medicine = SCOPE_IDENTITY();
        INSERT ControlledMedicines (HospitalId, MedicineId, Unit, LegalClass, MarkedBy, MarkedAt, EndedBy, EndReason) VALUES (1, @medicine, N'tablet', N'Demonstration class', @who, DATEADD(day, -3, @now), N'', N'');
        SET @controlled = SCOPE_IDENTITY();
        INSERT ControlledPlaces (HospitalId, Name, IsPharmacy, WardId, CountEvery, IsActive, CreatedAt, CreatedBy, LastCountAt) VALUES (1, N'Pharmacy', 1, NULL, N'Every week', 1, DATEADD(day, -3, @now), @who, DATEADD(hour, -4, @now));
        SET @pharmacy = SCOPE_IDENTITY();
        INSERT ControlledPlaces (HospitalId, Name, IsPharmacy, WardId, CountEvery, IsActive, CreatedAt, CreatedBy, LastCountAt) VALUES (1, @wardName, 0, @ward, N'Every week', 1, DATEADD(day, -3, @now), @who, DATEADD(hour, -2, @now));
        SET @place = SCOPE_IDENTITY();
        INSERT ControlledRegisters (HospitalId, ControlledMedicineId, ControlledPlaceId, Balance, LastEntry) VALUES (1, @controlled, @pharmacy, 180, 3);
        SET @main = SCOPE_IDENTITY();
        INSERT ControlledRegisters (HospitalId, ControlledMedicineId, ControlledPlaceId, Balance, LastEntry) VALUES (1, @controlled, @place, 17, 3);
        SET @sub = SCOPE_IDENTITY();
        INSERT ControlledEntries (HospitalId, ControlledRegisterId, EntryNumber, RecordedAt, Kind, QuantityIn, QuantityOut, QuantityDiscarded, BalanceAfter, PatientId, Details, EnteredByUserId, EnteredBy, SecondUserId, SecondPerson, NoSecondReason, CheckedBy, CheckNote)
        VALUES (1, @main, 1, DATEADD(day, -3, @now), N'First count', 100, 0, 0, 100, NULL, N'Agrees with the pharmacy stock.', N'', @who, N'', @who, N'', N'', N''),
               (1, @main, 2, DATEADD(day, -2, @now), N'Received', 100, 0, 0, 200, NULL, N'From Demonstration supplier, document DEMO-DN-1', N'', @who, N'', @who, N'', N'', N''),
               (1, @main, 3, DATEADD(day, -1, @now), N'Sent', 0, 20, 0, 180, NULL, N'To ' + @wardName, N'', @who, N'', @who, N'', N'', N''),
               (1, @sub, 1, DATEADD(day, -1, @now), N'Received', 20, 0, 0, 20, NULL, N'From Pharmacy, entry 3', N'', @who, N'', @who, N'', N'', N''),
               (1, @sub, 2, DATEADD(hour, -5, @now), N'Given', 0, 1, 0.5, 19, @patient, N'Ordered by Demo doctor. Half a tablet was given', N'', @who, N'', @who, N'', N'', N''),
               (1, @sub, 3, DATEADD(hour, -3, @now), N'Discarded', 0, 2, 2, 17, NULL, N'Dropped on the floor', N'', @who, N'', @who, N'', N'', N'');
        INSERT ControlledCounts (HospitalId, ControlledPlaceId, CountedAt, ShiftName, CountedByUserId, CountedBy, SecondUserId, SecondPerson, Note) VALUES (1, @place, DATEADD(hour, -2, @now), N'', N'', @who, N'', @who, N'');
        SET @count = SCOPE_IDENTITY();
        INSERT ControlledCountLines (ControlledCountId, ControlledRegisterId, Expected, Counted, Status, Explanation, ClosedBy) VALUES (@count, @sub, 17, 17, N'Agrees', N'', N'');
        INSERT ControlledCounts (HospitalId, ControlledPlaceId, CountedAt, ShiftName, CountedByUserId, CountedBy, SecondUserId, SecondPerson, Note) VALUES (1, @pharmacy, DATEADD(hour, -4, @now), N'', N'', @who, N'', @who, N'');
        SET @count = SCOPE_IDENTITY();
        INSERT ControlledCountLines (ControlledCountId, ControlledRegisterId, Expected, Counted, Status, Explanation, ClosedBy) VALUES (@count, @main, 180, 180, N'Agrees', N'', N'');
        INSERT MedicationOrders (HospitalId, PatientId, EncounterType, EncounterId, MedicineId, MedicineName, GenericName, Dose, Route, Frequency, ScheduleTimes, IsPrn, StartAt, Instructions, Status, PrescriberUserId, PrescriberName, OrderedAt, PharmacistName, PharmacistVerifiedAt, StoppedBy, StopReason)
        VALUES (1, @patient, N'IPD', @stay, @medicine, N'Demonstrol (invented)', N'Demonstrol', N'1 tablet', N'Oral', N'As needed', N'', 1, DATEADD(day, -1, @now), N'Demonstration only', N'Active', N'', @who, DATEADD(day, -1, @now), @who, DATEADD(day, -1, @now), N'', N'');
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:ControlledMedicines', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo register of controlled medicines was added.', 0, @now, N'', NULL);
    COMMIT TRANSACTION;
    PRINT N'Demo register of controlled medicines added.';
END;
GO

/* Order sets with invented content: one that can be used, and one that waits for the approval of a doctor. */
IF OBJECT_ID(N'dbo.OrderSets') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:OrderSets')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @at datetime2 = SYSDATETIME(), @by nvarchar(256) = N'Demo data', @set int, @version int, @tablet int;
    IF NOT EXISTS (SELECT 1 FROM OrderSets)
    BEGIN
        SELECT TOP 1 @tablet = Id FROM Medicines WHERE Name = N'Demonstrol (invented)' AND HospitalId = 1 AND IsActive = 1;
        INSERT OrderSets (HospitalId, Name, IsActive, SwitchedBy, SwitchReason, CreatedBy, CreatedAt) VALUES (1, N'Demonstration set (invented)', 1, N'', N'', @by, DATEADD(day, -5, @at));
        SET @set = SCOPE_IDENTITY();
        INSERT OrderSetVersions (OrderSetId, VersionNumber, Status, Name, Purpose, SourceReference, ChangeReason, CreatedBy, CreatedAt, WriterIds, SubmittedBy, SubmittedAt, DecidedByUserId, DecidedBy, DecidedAt, DecisionNote, ReviewOn)
        VALUES (@set, 1, N'Approved', N'Demonstration set (invented)', N'Shows how an order set works. It is not a treatment and must never be used for patients.', N'Invented for the demonstration', N'', @by, DATEADD(day, -5, @at), N';demo;', @by, DATEADD(day, -4, @at), N'', @by, DATEADD(day, -3, @at), N'Only for the demonstration.', CAST(DATEADD(year, 1, @at) AS date));
        SET @version = SCOPE_IDENTITY();
        INSERT OrderSetLines (OrderSetVersionId, Position, OrderType, Priority, IsPreselected, Advice, LabTestId, Description, Dose, Route, Frequency, ScheduleTimes, IsPrn, Instructions)
        SELECT @version, ROW_NUMBER() OVER (ORDER BY Id), N'Laboratory', N'Routine', 1, N'', Id, N'', N'', N'', N'', N'', 0, N'' FROM (SELECT TOP 2 Id FROM LabTests WHERE IsActive = 1 ORDER BY Id) t;
        INSERT OrderSetLines (OrderSetVersionId, Position, OrderType, Priority, IsPreselected, Advice, RadiologyTestId, Description, Dose, Route, Frequency, ScheduleTimes, IsPrn, Instructions)
        SELECT TOP 1 @version, 3, N'Imaging', N'Routine', 0, N'Demo advice: choose it only when it is needed.', Id, N'', N'', N'', N'', N'', 0, N'' FROM RadiologyTests WHERE IsActive = 1 ORDER BY Id;
        IF @tablet IS NOT NULL
            INSERT OrderSetLines (OrderSetVersionId, Position, OrderType, Priority, IsPreselected, Advice, MedicineId, Description, Dose, Route, Frequency, ScheduleTimes, IsPrn, DurationDays, Instructions)
            VALUES (@version, 4, N'Medication', N'Routine', 1, N'Demo advice: the dose is decided for each patient.', @tablet, N'', N'', N'Oral', N'Twice a day', N'08:00,20:00', 0, 3, N'Demonstration only');
        INSERT OrderSetLines (OrderSetVersionId, Position, OrderType, Priority, IsPreselected, Advice, Description, Dose, Route, Frequency, ScheduleTimes, IsPrn, Instructions)
        VALUES (@version, 5, N'Procedure', N'Urgent', 1, N'', N'Demo care: explain the plan to the patient', N'', N'', N'', N'', 0, N'');

        INSERT OrderSets (HospitalId, Name, IsActive, SwitchedBy, SwitchReason, CreatedBy, CreatedAt) VALUES (1, N'Demonstration set to approve (invented)', 1, N'', N'', @by, DATEADD(day, -1, @at));
        SET @set = SCOPE_IDENTITY();
        INSERT OrderSetVersions (OrderSetId, VersionNumber, Status, Name, Purpose, SourceReference, ChangeReason, CreatedBy, CreatedAt, WriterIds, SubmittedBy, SubmittedAt, DecidedByUserId, DecidedBy, DecisionNote)
        VALUES (@set, 1, N'Awaiting approval', N'Demonstration set to approve (invented)', N'Shows how a doctor approves a set or sends it back. Never use it for patients.', N'Invented for the demonstration', N'', @by, DATEADD(day, -1, @at), N';demo;', @by, @at, N'', N'', N'');
        SET @version = SCOPE_IDENTITY();
        INSERT OrderSetLines (OrderSetVersionId, Position, OrderType, Priority, IsPreselected, Advice, Description, Dose, Route, Frequency, ScheduleTimes, IsPrn, Instructions)
        VALUES (@version, 1, N'Procedure', N'Routine', 1, N'', N'Demo care: show the patient the ward', N'', N'', N'', N'', 0, N'');
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:OrderSets', CONVERT(nvarchar(16), @at, 120), N'string', N'SampleData', N'The demo order sets were added.', 0, @at, N'', NULL);
    COMMIT TRANSACTION;
    PRINT N'Demo order sets added.';
END;
GO

/* Microbiology with invented organisms and antibiotics: finished cultures of several patients, one that infection control has to decide, one in work. */
IF OBJECT_ID(N'dbo.CultureReports') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Cultures')
BEGIN
    BEGIN TRANSACTION;
    DECLARE @at datetime2 = SYSDATETIME(), @by nvarchar(256) = N'Demo data', @test int, @n int = 1, @patient int, @day datetime2, @result int, @report int, @isolate int, @org int, @a nchar(1), @b nchar(1), @c nchar(1), @text nvarchar(max), @lines nvarchar(max), @material nvarchar(50);
    SELECT TOP 1 @test = Id FROM LabTests WHERE Category = N'Microbiology' AND TestName LIKE N'%culture%' AND IsActive = 1 ORDER BY Id;
    IF @test IS NOT NULL AND NOT EXISTS (SELECT 1 FROM MicroOrganisms)
    BEGIN
        INSERT MicroOrganisms (HospitalId, Name, GroupName, IsActive) VALUES (1, N'Demococcus (invented)', N'Demo group 1', 1), (1, N'Examplebacter (invented)', N'Demo group 2', 1);
        INSERT Antibiotics (HospitalId, Name, GroupName, IsActive) VALUES (1, N'Demomycin (invented)', N'Demo class A', 1), (1, N'Exemplicillin (invented)', N'Demo class A', 1), (1, N'Samplefloxin (invented)', N'Demo class B', 1);
        DECLARE @o1 int = (SELECT Id FROM MicroOrganisms WHERE Name LIKE N'Demococcus%'), @o2 int = (SELECT Id FROM MicroOrganisms WHERE Name LIKE N'Examplebacter%'),
                @d1 int = (SELECT Id FROM Antibiotics WHERE Name LIKE N'Demomycin%'), @d2 int = (SELECT Id FROM Antibiotics WHERE Name LIKE N'Exemplicillin%'), @d3 int = (SELECT Id FROM Antibiotics WHERE Name LIKE N'Samplefloxin%');
        INSERT CultureAlertRules (HospitalId, Name, MicroOrganismId, AntibioticId, IsolationAdvised, IsUrgent, SourceReference, Status, WrittenById, WrittenBy, WrittenAt, ApprovedBy, ApprovedAt, OffReason)
        VALUES (1, N'Demo alert: resistant Demococcus', @o1, @d1, 1, 0, N'Invented for the demonstration', N'Active', N'demo', @by, DATEADD(day, -90, @at), @by, DATEADD(day, -89, @at), N'');
        IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'Microbiology:Standard')
            INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'Microbiology:Standard', N'Invented for the demonstration', N'string', N'Laboratory', N'Standard for reading the tests of antibiotics', 0, @at, N'', NULL);
        WHILE @n <= 9
        BEGIN
            SET @patient = NULL;
            SELECT @patient = Id FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) r FROM Patients WHERE IsActive = 1) p WHERE r = @n + 5;
            IF @patient IS NOT NULL
            BEGIN
                SET @day = DATEADD(day, CASE WHEN @n >= 8 THEN -2 ELSE -7 * (9 - @n) END, @at);
                SET @org = CASE WHEN @n IN (3, 6) THEN @o2 ELSE @o1 END;
                SELECT @a = CASE WHEN @n IN (2, 8) THEN N'R' ELSE N'S' END, @b = CASE WHEN @n IN (2, 3, 6, 8) THEN N'R' WHEN @n = 4 THEN N'I' ELSE N'S' END, @c = CASE WHEN @n = 6 THEN N'R' ELSE N'S' END, @material = N'Sputum';
                INSERT LabResults (HospitalId, PatientId, LabTestId, OrderNumber, OrderDate, ResultDate, ResultValue, NormalRange, Unit, Interpretation, Status, PerformedBy, VerifiedBy, Notes, CreatedDate, AccessionNumber, SampleType, SampleStatus, CollectedAt, CollectedBy, ReceivedAt, ReceivedBy, ResultEnteredBy)
                VALUES (1, @patient, @test, CONCAT(N'LAB-DEMO-C', @n), @day, NULL, N'', N'', N'', N'', N'In Progress', N'', N'', N'', @day, CONCAT(N'DEMO-C', @n), @material, N'Received', @day, @by, DATEADD(hour, 1, @day), @by, N'');
                SET @result = SCOPE_IDENTITY();
                INSERT CultureReports (HospitalId, LabResultId, Site, Microscopy, GrowthResult, Comment, Stage, StartedAt, ChangedBy, ChangedAt)
                VALUES (1, @result, N'', CASE WHEN @n = 9 THEN N'Demo: many cells' ELSE N'' END, CASE WHEN @n = 9 THEN N'' WHEN @n = 7 THEN N'No growth' ELSE N'Growth' END, N'', CASE WHEN @n = 9 THEN N'In work' ELSE N'Final' END, @day, @by, @day);
                SET @report = SCOPE_IDENTITY();
                IF @n < 9
                BEGIN
                    SELECT @lines = N'', @text = N'No growth';
                    IF @n <> 7
                    BEGIN
                        INSERT CultureIsolates (CultureReportId, Number, MicroOrganismId, Quantity, Meaning, Comment, AlertText, IsolationAdvised, AlertedAt, NoCaseReason, DecidedBy, DecidedAt)
                        VALUES (@report, 1, @org, N'many', N'Significant', N'', CASE WHEN @a = N'R' THEN N'Demo alert: resistant Demococcus' ELSE N'' END, CASE WHEN @a = N'R' THEN 1 ELSE 0 END, CASE WHEN @a = N'R' THEN @day END, CASE WHEN @n = 2 THEN N'Demo: known carrier' ELSE N'' END, CASE WHEN @n = 2 THEN @by ELSE N'' END, CASE WHEN @n = 2 THEN @day END);
                        SET @isolate = SCOPE_IDENTITY();
                        INSERT CultureSensitivities (CultureIsolateId, AntibioticId, Result, Mic, IsWithheld) VALUES (@isolate, @d1, @a, N'', 0), (@isolate, @d2, @b, N'', 0), (@isolate, @d3, @c, N'', 0);
                        SELECT @lines = STRING_AGG(CONVERT(nvarchar(max), CONCAT(N'{"AntibioticId":', s.AntibioticId, N',"Antibiotic":"', d.Name, N'","Group":"', d.GroupName, N'","Result":"', s.Result, N'","Mic":"","Withheld":false}')), N',') WITHIN GROUP (ORDER BY d.GroupName, d.Name)
                        FROM CultureSensitivities s JOIN Antibiotics d ON d.Id = s.AntibioticId WHERE s.CultureIsolateId = @isolate;
                        SELECT @text = CONCAT(o.Name, N', many (', (SELECT STRING_AGG(CONCAT(g.Word, N': ', g.Names), N'; ') WITHIN GROUP (ORDER BY g.Place) FROM (SELECT CASE s.Result WHEN N'S' THEN 1 WHEN N'I' THEN 2 ELSE 3 END Place, CASE s.Result WHEN N'S' THEN N'sensitive' WHEN N'I' THEN N'intermediate' ELSE N'resistant' END Word, STRING_AGG(d.Name, N', ') WITHIN GROUP (ORDER BY d.GroupName, d.Name) Names FROM CultureSensitivities s JOIN Antibiotics d ON d.Id = s.AntibioticId WHERE s.CultureIsolateId = @isolate GROUP BY s.Result) g), N')') FROM MicroOrganisms o WHERE o.Id = @org;
                        SELECT @lines = CONCAT(N'{"IsolateId":', @isolate, N',"Number":1,"OrganismId":', @org, N',"Organism":"', Name, N'","Quantity":"many","Meaning":"Significant","Comment":"","Lines":[', @lines, N']}') FROM MicroOrganisms WHERE Id = @org;
                    END;
                    INSERT CultureReleases (CultureReportId, Number, Kind, Content, Summary, ReleasedBy, ReleasedAt, SealHash)
                    SELECT @report, 1, N'Final', CONCAT(N'{"Site":"', c.Site, N'","Microscopy":"","Growth":"', c.GrowthResult, N'","Comment":"","Standard":"Invented for the demonstration","MeaningOfI":"Intermediate","Isolates":[', @lines, N']}'), @text, @by, DATEADD(day, 2, @day), N'' FROM CultureReports c WHERE c.Id = @report;
                    UPDATE LabResults SET ResultValue = @text, Interpretation = CASE WHEN @n = 7 THEN N'Normal' ELSE N'Abnormal' END, Status = N'Completed', PerformedBy = @by, ResultEnteredBy = @by, ResultEnteredAt = DATEADD(day, 2, @day), ResultDate = DATEADD(day, 2, @day) WHERE Id = @result;
                END;
            END;
            SET @n += 1;
        END;
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Cultures', CONVERT(nvarchar(16), @at, 120), N'string', N'SampleData', N'The demo cultures were added.', 0, @at, N'', NULL);
    COMMIT TRANSACTION;
    PRINT N'Demo cultures added.';
END;
GO

-- Waiting list: five patients who wait for one department, a time that a cancelled appointment has left free, and answers about SMS.
IF OBJECT_ID(N'dbo.WaitingListEntries') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:WaitingList')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @doctor int, @department int, @other int, @free datetime2;
    SELECT TOP 1 @doctor = d.Id, @department = d.DepartmentId FROM Doctors d WHERE d.IsActive = 1 ORDER BY d.Id;
    SELECT TOP 1 @other = Id FROM Doctors WHERE IsActive = 1 AND DepartmentId <> @department ORDER BY Id;
    IF @doctor IS NOT NULL
    BEGIN
        DECLARE @people TABLE (Place int, PatientId int);
        INSERT @people SELECT ROW_NUMBER() OVER (ORDER BY Id), Id FROM Patients p WHERE IsActive = 1 AND NOT EXISTS (SELECT 1 FROM DeathRecords r WHERE r.PatientId = p.Id);
        INSERT WaitingListEntries (HospitalId, PatientId, DepartmentId, DoctorId, Urgency, SeeBy, Reason, Availability, ShortNotice, Status, AddedBy, AddedAt, ChangedAt, CloseReason)
        SELECT 1, p.PatientId, CASE WHEN v.OtherDoctor = 1 THEN d.DepartmentId ELSE @department END, CASE WHEN v.OtherDoctor = 1 THEN @other WHEN v.Own = 1 THEN @doctor END, v.Urgency, DATEADD(day, v.SeeBy, CONVERT(date, @now)), v.Reason, v.Availability, v.ShortNotice, N'Waiting', N'demo', DATEADD(day, -v.Waited, @now), DATEADD(day, -v.Waited, @now), N''
        FROM (VALUES (3, 1, 0, N'Urgent', 10, N'Demo: new complaint, letter of the family doctor', N'', 1, 4),
                     (5, 0, 0, N'Soon', 21, N'Demo: check after a change of treatment', N'Only in the morning', 0, 12),
                     (7, 0, 0, N'Routine', -3, N'Demo: yearly check', N'', 1, 48),
                     (9, 1, 0, N'Routine', NULL, N'Demo: second opinion', N'Not on Fridays', 0, 30),
                     (11, 0, 1, N'Soon', 14, N'Demo: review of results', N'', 1, 6)) v(Place, Own, OtherDoctor, Urgency, SeeBy, Reason, Availability, ShortNotice, Waited)
        JOIN @people p ON p.Place = v.Place LEFT JOIN Doctors d ON d.Id = @other
        WHERE v.OtherDoctor = 0 OR @other IS NOT NULL;
        INSERT WaitingListEvents (WaitingListEntryId, At, [By], [Text])
        SELECT Id, AddedAt, N'demo', CONCAT(N'Added: ', Urgency, CASE WHEN SeeBy IS NOT NULL THEN CONCAT(N', latest day ', FORMAT(SeeBy, 'dd-MMM-yyyy', 'en-US')) END) FROM WaitingListEntries WHERE AddedBy = N'demo';
        INSERT PatientSmsChoices (PatientId, Allowed, How, RecordedBy, RecordedAt)
        SELECT PatientId, CASE WHEN Place = 5 THEN 0 ELSE 1 END, N'Told the staff', N'demo', DATEADD(day, -4, @now) FROM @people WHERE Place IN (3, 5, 7);
        -- A free time in one week. Not taken by another appointment of the demo data.
        SET @free = DATEADD(minute, 16 * 60 + 40, CONVERT(datetime2, CONVERT(date, DATEADD(day, 7, @now))));
        INSERT Appointments (HospitalId, PatientId, DoctorId, StaffId, AppointmentDate, AppointmentTime, Status, AppointmentType, Priority, Symptoms, Notes, CreatedDate, CreatedBy, UpdatedDate, UpdatedBy)
        SELECT 1, PatientId, @doctor, CONVERT(nvarchar(20), @doctor), CONVERT(date, @free), CONVERT(time, @free), N'Cancelled', N'Consultation', N'Normal', N'', N'Demo: cancelled by the patient', DATEADD(day, -10, @now), N'demo', DATEADD(day, -1, @now), N'demo' FROM @people WHERE Place = 13;
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:WaitingList', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo waiting list was added.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo waiting list added.';
END;
GO

-- Patient portal: messages of patients and a parent who may open the portal of a child. The two demo accounts have no password, so nobody
-- can sign in with them. A patient of the portal who has an account already also gets a child and a conversation, to show both sides.
IF OBJECT_ID(N'dbo.PatientConversations') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:PortalCare')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @role nvarchar(450) = (SELECT Id FROM AspNetRoles WHERE Name = N'Patient'), @age int = 14, @member int, @memberUser nvarchar(450), @nurse nvarchar(450), @doctor nvarchar(450), @desk nvarchar(450);
    SELECT @nurse = Id FROM AspNetUsers WHERE UserName = N'nurse.main';
    SELECT @doctor = Id FROM AspNetUsers WHERE UserName = N'doctor.main';
    SELECT @desk = Id FROM AspNetUsers WHERE UserName = N'admin.main';
    -- An account that somebody can sign in with, when there is one.
    SELECT TOP 1 @member = p.Id, @memberUser = p.UserId FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE p.IsActive = 1 AND u.IsActive = 1 AND u.PasswordHash IS NOT NULL AND p.DateOfBirth <= DATEADD(year, -18, @now) ORDER BY p.Id;
    DECLARE @grown TABLE (Place int, PatientId int); DECLARE @children TABLE (Place int, PatientId int);
    INSERT @grown SELECT TOP 4 ROW_NUMBER() OVER (ORDER BY Id), Id FROM Patients p WHERE IsActive = 1 AND ISNULL(UserId, N'') = N'' AND DateOfBirth <= DATEADD(year, -25, @now) AND NOT EXISTS (SELECT 1 FROM DeathRecords r WHERE r.PatientId = p.Id) AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id AND r.IsActive = 1);
    INSERT @children SELECT TOP 2 ROW_NUMBER() OVER (ORDER BY DateOfBirth DESC), Id FROM Patients p WHERE IsActive = 1 AND ISNULL(UserId, N'') = N'' AND DateOfBirth > DATEADD(year, -(@age - 1), @now) AND NOT EXISTS (SELECT 1 FROM DeathRecords r WHERE r.PatientId = p.Id) AND NOT EXISTS (SELECT 1 FROM PatientRestrictions r WHERE r.PatientId = p.Id AND r.IsActive = 1);
    IF @role IS NOT NULL AND @nurse IS NOT NULL AND @doctor IS NOT NULL AND @desk IS NOT NULL AND (SELECT COUNT(*) FROM @grown) = 4
    BEGIN
        INSERT AspNetUsers (Id, EmployeeId, FirstName, LastName, IsActive, CreatedDate, MFAEnabled, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
        SELECT CONVERT(nvarchar(36), NEWID()), CONCAT(N'DEMO-PORTAL-', g.Place), p.FirstName, p.LastName, 1, @now, 0, CONCAT(N'demo.portal', g.Place), CONCAT(N'DEMO.PORTAL', g.Place), CONCAT(N'demo.portal', g.Place, N'@example.invalid'), CONCAT(N'DEMO.PORTAL', g.Place, N'@EXAMPLE.INVALID'), 1, CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()), 0, 0, 1, 0
        FROM @grown g JOIN Patients p ON p.Id = g.PatientId WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.NormalizedUserName = CONCAT(N'DEMO.PORTAL', g.Place));
        INSERT AspNetUserRoles (UserId, RoleId) SELECT u.Id, @role FROM AspNetUsers u WHERE u.UserName LIKE N'demo.portal_' AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles r WHERE r.UserId = u.Id);
        UPDATE p SET UserId = u.Id FROM Patients p JOIN @grown g ON g.PatientId = p.Id JOIN AspNetUsers u ON u.UserName = CONCAT(N'demo.portal', g.Place);

        INSERT PortalAccesses (PatientId, CarerUserId, CarerName, Basis, Evidence, MayAppointments, MayRecords, MayBills, MayMessages, GrantedBy, GrantedAt, EndsAt, LastUsedAt, EndedBy, EndReason)
        SELECT c.PatientId, p.UserId, CONCAT(p.FirstName, N' ', p.LastName), N'Parent of a child', N'Demo: identity card and birth certificate', 1, 1, 1, 1, N'admin.main', DATEADD(day, -20, @now), DATEADD(year, @age, CONVERT(datetime2, CONVERT(date, k.DateOfBirth))), CASE WHEN c.Place = 1 THEN DATEADD(day, -2, @now) END, N'', N''
        FROM @children c JOIN Patients k ON k.Id = c.PatientId JOIN Patients p ON p.Id = CASE WHEN c.Place = 1 THEN (SELECT PatientId FROM @grown WHERE Place = 1) ELSE ISNULL(@member, (SELECT PatientId FROM @grown WHERE Place = 2)) END;
        INSERT PortalAccesses (PatientId, CarerUserId, CarerName, Basis, Evidence, MayAppointments, MayRecords, MayBills, MayMessages, GrantedBy, GrantedAt, EndsAt, EndedAt, EndedBy, EndReason)
        SELECT a.PatientId, p.UserId, CONCAT(p.FirstName, N' ', p.LastName), N'Agreement of the patient', N'Demo: written agreement, both people were at the desk', 1, 0, 1, 0, N'admin.main', DATEADD(day, -40, @now), DATEADD(month, 6, CONVERT(datetime2, CONVERT(date, @now))), CASE WHEN a.Place = 4 THEN DATEADD(day, -3, @now) END, CASE WHEN a.Place = 4 THEN N'nurse.main' ELSE N'' END, CASE WHEN a.Place = 4 THEN N'Demo: the patient asked for it' ELSE N'' END
        FROM @grown a JOIN @grown b ON b.Place = CASE a.Place WHEN 3 THEN 2 ELSE 1 END JOIN Patients p ON p.Id = b.PatientId WHERE a.Place IN (3, 4);

        DECLARE @talk TABLE (Id int IDENTITY, PatientId int, WithPatient int, Topic nvarchar(50), Subject nvarchar(200), Question nvarchar(500), Answer nvarchar(500), Hours int, ByNurse bit, Closed bit);
        INSERT @talk (PatientId, WithPatient, Topic, Subject, Question, Answer, Hours, ByNurse, Closed)
        SELECT g.PatientId, g.PatientId, v.Topic, v.Subject, v.Question, v.Answer, v.Hours, v.ByNurse, v.Closed
        FROM (VALUES (1, N'My health', N'Demo: dressing after the operation', N'Demo: may I have a shower with the dressing?', NULL, 5, 1, 0),
                     (2, N'Medicines', N'Demo: tablets are nearly finished', N'Demo: I have tablets for three more days. How do I get new ones?', NULL, 70, 0, 0),
                     (3, N'Appointments', N'Demo: another day', N'Demo: can I come on another day next week?', N'Demo: yes. Please choose a new time under My Appointments.', 26, 0, 0),
                     (4, N'Test results', N'Demo: question about my results', N'Demo: what does the mark next to the result mean?', N'Demo: the doctor explains it at your visit on Monday.', 90, 0, 1)) v(Place, Topic, Subject, Question, Answer, Hours, ByNurse, Closed)
        JOIN @grown g ON g.Place = v.Place;
        INSERT @talk (PatientId, WithPatient, Topic, Subject, Question, Answer, Hours, ByNurse, Closed)
        SELECT c.PatientId, (SELECT PatientId FROM @grown WHERE Place = 1), N'My health', N'Demo: vaccination of my child', N'Demo: is the next vaccination due this month?', N'Demo: yes. Bring the vaccination record, please.', 50, 1, 0 FROM @children c WHERE c.Place = 1;
        IF @member IS NOT NULL INSERT @talk (PatientId, WithPatient, Topic, Subject, Question, Answer, Hours, ByNurse, Closed) VALUES (@member, @member, N'My health', N'Demo: exercises at home', N'Demo: how often should I do the exercises?', N'Demo: twice a day. Stop when it hurts, and call us.', 30, 1, 0);

        DECLARE @i int = 1, @last int = (SELECT MAX(Id) FROM @talk), @new int;
        WHILE @i <= @last
        BEGIN
            INSERT PatientConversations (HospitalId, PatientId, Topic, Subject, WithUserId, WithName, WithCarer, Status, StartedAt, LastAt, WaitingSince, TakenByUserId, TakenBy)
            SELECT 1, t.PatientId, t.Topic, t.Subject, p.UserId, CONCAT(p.FirstName, N' ', p.LastName), CASE WHEN t.PatientId <> t.WithPatient THEN 1 ELSE 0 END, CASE WHEN t.Closed = 1 THEN N'Closed' WHEN t.Answer IS NULL THEN N'Open' ELSE N'Answered' END, DATEADD(hour, -t.Hours, @now), DATEADD(hour, CASE WHEN t.Answer IS NULL THEN -t.Hours ELSE 3 - t.Hours END, @now), CASE WHEN t.Answer IS NULL THEN DATEADD(hour, -t.Hours, @now) END,
                CASE WHEN t.Answer IS NULL THEN N'' WHEN t.Topic = N'Appointments' THEN @desk WHEN t.ByNurse = 1 THEN @nurse ELSE @doctor END, CASE WHEN t.Answer IS NULL THEN N'' WHEN t.Topic = N'Appointments' THEN N'admin.main' WHEN t.ByNurse = 1 THEN N'nurse.main' ELSE N'doctor.main' END
            FROM @talk t JOIN Patients p ON p.Id = t.WithPatient WHERE t.Id = @i;
            SET @new = SCOPE_IDENTITY();
            INSERT PatientMessages (PatientConversationId, PatientId, Kind, Body, SenderUserId, SenderName, SentAt, ReadAt, ReadBy)
            SELECT @new, t.PatientId, N'Patient', t.Question, c.WithUserId, c.WithName, c.StartedAt, CASE WHEN t.Answer IS NOT NULL THEN DATEADD(hour, 2, c.StartedAt) END, c.TakenBy FROM @talk t JOIN PatientConversations c ON c.Id = @new WHERE t.Id = @i;
            INSERT PatientMessages (PatientConversationId, PatientId, Kind, Body, SenderUserId, SenderName, SentAt, ReadBy)
            SELECT @new, t.PatientId, N'Staff', t.Answer, c.TakenByUserId, ISNULL(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), N'Hospital staff'), c.LastAt, N'' FROM @talk t JOIN PatientConversations c ON c.Id = @new JOIN AspNetUsers u ON u.Id = c.TakenByUserId WHERE t.Id = @i AND t.Answer IS NOT NULL;
            INSERT PatientMessages (PatientConversationId, PatientId, Kind, Body, SenderUserId, SenderName, SentAt, ReadBy)
            SELECT @new, t.PatientId, N'Note', CASE WHEN t.Closed = 1 THEN N'Finished.' ELSE N'Demo: told the ward as well.' END, c.TakenByUserId, c.TakenBy, DATEADD(minute, 5, c.LastAt), N'' FROM @talk t JOIN PatientConversations c ON c.Id = @new WHERE t.Id = @i AND (t.Closed = 1 OR t.PatientId <> t.WithPatient);
            SET @i += 1;
        END;
    END;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:PortalCare', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo messages and carers of the portal were added.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo messages and carers of the portal added.';
END;
GO
-- Growth of three children, expected discharges and planned admissions. All values are invented.
-- The CDC table and the books of the ledger are not filled here: they are loaded and opened on their pages, so that approval and posting are real.
IF OBJECT_ID(N'dbo.GrowthMeasurements') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Growth')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @today date = CONVERT(date, SYSDATETIME());
    DECLARE @child TABLE (Place int, PatientId int, Born date);
    INSERT @child SELECT TOP 3 ROW_NUMBER() OVER (ORDER BY DateOfBirth DESC, Id), Id, DateOfBirth FROM Patients WHERE IsActive = 1 AND DateOfBirth > DATEADD(year, -15, @now) AND DateOfBirth < DATEADD(month, -3, @now) ORDER BY DateOfBirth DESC, Id;
    INSERT GrowthMeasurements (PatientId, MeasuredOn, WeightKg, LengthCm, Lying, HeadCm, Notes, RecordedBy, RecordedAt, IsStruckOut, StrikeOutReason, StruckOutBy)
    SELECT c.PatientId, DATEADD(day, c.Place, DATEADD(month, v.Age, c.Born)), v.Kg * (0.90 + 0.06 * c.Place), v.Cm * (0.97 + 0.015 * c.Place), CASE WHEN v.Age < 24 THEN 1 ELSE 0 END, v.Head, CASE WHEN v.Age = 0 THEN N'Demo: measured after birth' ELSE N'' END, N'nurse.main', DATEADD(day, c.Place, DATEADD(month, v.Age, c.Born)), 0, N'', N''
    FROM @child c CROSS JOIN (VALUES (0, 3.4, 50.0, 34.5), (2, 5.3, 58.0, 39.0), (4, 6.9, 64.0, 41.5), (6, 7.8, 67.0, 43.3), (9, 9.0, 72.0, 45.0), (12, 9.8, 76.0, 46.0), (18, 11.1, 82.0, 47.3), (24, 12.4, 87.0, 48.3), (36, 14.5, 96.0, NULL),
        (48, 16.5, 103.0, NULL), (60, 18.6, 110.0, NULL), (72, 21.0, 116.0, NULL), (96, 26.0, 128.0, NULL), (120, 33.0, 139.0, NULL), (144, 41.0, 150.0, NULL)) v(Age, Kg, Cm, Head)
    WHERE DATEADD(day, c.Place, DATEADD(month, v.Age, c.Born)) <= @today;
    INSERT GestationRecords (PatientId, Weeks, Days, RecordedBy, RecordedAt) SELECT PatientId, CASE Place WHEN 1 THEN 39 WHEN 2 THEN 34 ELSE 40 END, 2, N'nurse.main', DATEADD(day, 1, CONVERT(datetime2, Born)) FROM @child;

    -- Two of three patients in the hospital have an expected day; one of them has passed.
    INSERT DischargeEstimates (IPDAdmissionId, ExpectedOn, WaitsFor, IsCurrent, SetBy, SetAt)
    SELECT Id, DATEADD(day, CASE Place % 3 WHEN 1 THEN 2 ELSE -1 END, @today), CASE Place % 3 WHEN 1 THEN N'Demo: transport home' ELSE N'Demo: last blood result' END, 1, N'nurse.main', DATEADD(day, -2, @now)
    FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) Place FROM IPDAdmissions WHERE Status = N'Admitted') a WHERE Place % 3 <> 0;

    INSERT PlannedAdmissions (HospitalId, PatientId, WardId, PlannedFor, ExpectedNights, Reason, Status, CreatedBy, CreatedAt, ClosedBy, CloseReason)
    SELECT 1, p.Id, w.Id, DATEADD(day, p.Place, @today), p.Place + 1, CHOOSE(p.Place, N'Demo: operation of a hernia', N'Demo: check of the heart', N'Demo: new knee joint'), N'Planned', N'doctor.main', @now, N'', N''
    FROM (SELECT TOP 3 Id, ROW_NUMBER() OVER (ORDER BY Id DESC) Place FROM Patients p WHERE IsActive = 1 AND DateOfBirth < DATEADD(year, -25, @now) AND NOT EXISTS (SELECT 1 FROM IPDAdmissions a WHERE a.PatientId = p.Id AND a.Status = N'Admitted') AND NOT EXISTS (SELECT 1 FROM DeathRecords d WHERE d.PatientId = p.Id) ORDER BY Id DESC) p
    JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) Place FROM Wards WHERE IsActive = 1 AND HospitalId = 1) w ON w.Place = p.Place;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Growth', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo growth values, expected discharges and planned admissions were added.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo growth values, expected discharges and planned admissions added.';
END;
GO
-- Drafts of notes: switched on for the demo, with notes of a stay that a draft can be made from. No draft is stored: it is made on the page.
IF OBJECT_ID(N'dbo.NoteDrafts') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Drafts')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @patient int, @stay int, @author nvarchar(450), @name nvarchar(256);
    SELECT TOP 1 @stay = Id, @patient = PatientId FROM IPDAdmissions WHERE Status = N'Admitted' AND ISNULL(HospitalId, 1) = 1 ORDER BY Id;
    SELECT @author = Id, @name = UserName FROM AspNetUsers WHERE UserName = N'doctor.main';
    IF @stay IS NOT NULL
        INSERT ClinicalNotes (PatientId, EncounterType, EncounterId, NoteType, Title, Body, Version, IsCurrent, AmendReason, AuthorUserId, AuthorName, AuthorRole, WrittenAt)
        SELECT @patient, N'IPD', @stay, v.Kind, v.Title, v.Body, 1, 1, N'', @author, @name, N'Doctor', DATEADD(hour, -v.Hours, @now)
        FROM (VALUES (30, N'Progress note', N'Second day', N'No chest pain since yesterday evening. Walked to the bathroom with help. Lungs clear. No swelling of the legs.'),
            (20, N'Procedure note', N'Ultrasound of the heart', N'Ultrasound of the heart at the bedside. Ejection fraction 50 %. No fluid around the heart.'),
            (6, N'Progress note', N'Third day', N'Slept well. Denies chest pain and shortness of breath. Walks on the ward without help. Wound of the puncture site dry.')) v(Hours, Kind, Title, Body);
    IF EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'Drafts:Enabled') UPDATE Settings SET [Value] = N'true' WHERE [Key] = N'Drafts:Enabled';
    ELSE INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'Drafts:Enabled', N'true', N'bool', N'Clinical', N'Doctors may ask for a draft of a note, written by the language model on the hospital''s own computer. Only after the hospital has approved it.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    DELETE Settings WHERE [Key] = N'Drafts:ApprovedBy' AND [Value] = N'';
    IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'Drafts:ApprovedBy') INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'Drafts:ApprovedBy', N'nobody, demo data only', N'string', N'Clinical', N'Who approved the use of drafts in the hospital.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Drafts', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo notes for drafts were added and drafts were switched on.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo notes for drafts added, drafts switched on.';
END;
GO
-- Patient safety: decisions about care, a dose limit for the invented medicine, kidney values and diets. Nothing here is medical advice.
IF OBJECT_ID(N'dbo.DietOrders') IS NOT NULL AND EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical') AND NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = N'SampleData:Clinical:Safety')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @now datetime2 = SYSDATETIME(), @today datetime2 = CONVERT(date, SYSDATETIME()), @doctor nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE UserName = N'doctor.main'), @pharmacist nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE UserName = N'pharmacy.main');
    DECLARE @stay table (Place int, Id int, PatientId int, HospitalId int, AdmittedAt datetime2);
    INSERT @stay SELECT ROW_NUMBER() OVER (ORDER BY Id), Id, PatientId, HospitalId, AdmissionDate FROM IPDAdmissions WHERE Status = N'Admitted';

    -- The review of the third decision is late, so the lists show how that looks.
    INSERT ResuscitationDecisions (PatientId, Decision, Goal, Limits, Reason, DiscussedWith, Discussion, ReviewOn, DecidedByUserId, DecidedBy, DecidedAt, EndedBy, EndReason)
    SELECT s.PatientId, v.Decision, v.Goal, v.Limits, v.Reason, v.Talk, v.Said, DATEADD(day, v.Days, @today), ISNULL(@doctor, N''), N'doctor.main', CASE WHEN s.AdmittedAt > DATEADD(hour, -20, @now) THEN s.AdmittedAt ELSE DATEADD(hour, -20, @now) END, N'', N''
    FROM @stay s JOIN (VALUES (1, N'For resuscitation', N'Full treatment', N'', N'Demo: the patient wishes every treatment.', N'Patient', N'', 90),
        (2, N'Not for resuscitation', N'Comfort care', N'Demo: medicines against pain and shortness of breath, no ventilation.', N'Demo: advanced illness, wish of the patient.', N'Patient and family', N'Demo: the daughter was there.', 7),
        (4, N'For resuscitation', N'Ward treatment, no intensive care', N'', N'Demo: agreed with the patient.', N'Patient', N'', -2)) v(Place, Decision, Goal, Limits, Reason, Talk, Said, Days) ON v.Place = s.Place;
    INSERT AdvanceCareDocuments (PatientId, Kind, PersonName, Relationship, Phone, Summary, SignedOn, WhereKept, RecordedBy, RecordedAt, EndedBy, EndReason)
    SELECT s.PatientId, v.Kind, v.Person, v.Relation, v.Phone, v.Says, DATEADD(month, -8, @today), v.Kept, N'nurse.main', @now, N'', N''
    FROM @stay s CROSS JOIN (VALUES (N'Substitute decision maker', N'Demo Person', N'Daughter', N'000-0000', N'', N''), (N'Advance care directive', N'', N'', N'', N'Demo: no ventilation when there is no hope of recovery.', N'Demo: copy in the paper file')) v(Kind, Person, Relation, Phone, Says, Kept) WHERE s.Place = 2;

    INSERT DoseLimits (Substance, Route, Unit, MaxSingle, MaxDaily, KidneyBelow, Avoid, Severity, Advice, Source, Status, EnteredByUserId, EnteredBy, EnteredAt, DecidedBy, DecidedAt, DecisionNote, ReviewOn, EndedBy, EndReason)
    VALUES (N'Demonstrol', N'', N'mg', 10, 30, NULL, 0, N'Critical', N'', N'Invented for the demo, not for patients', N'Approved', ISNULL(@pharmacist, N''), N'pharmacy.main', DATEADD(day, -3, @now), N'doctor.main', DATEADD(day, -2, @now), N'', DATEADD(year, 1, @today), N'', N''),
        (N'Demonstrol', N'', N'mg', NULL, NULL, 30, 1, N'Critical', N'Demo: choose another medicine.', N'Invented for the demo, not for patients', N'Draft', ISNULL(@pharmacist, N''), N'pharmacy.main', DATEADD(day, -1, @now), N'', NULL, N'', NULL, N'', N'');
    INSERT KidneyValues (PatientId, MeasuredOn, Value, Method, RecordedBy, RecordedAt, IsStruckOut, StrikeOutReason, StruckOutBy)
    SELECT PatientId, DATEADD(day, -Place, @today), CASE Place WHEN 1 THEN 62 WHEN 2 THEN 24 ELSE 85 END, N'eGFR reported by a laboratory', N'nurse.main', @now, 0, N'', N'' FROM @stay WHERE Place <= 3;

    INSERT PatientAllergies (PatientId, Substance, AllergyType, Reaction, Severity, Status, StatusReason, RecordedBy, RecordedAt, UpdatedBy)
    SELECT PatientId, N'Peanuts', N'Food', N'Demo: swelling of the lips', N'Severe', N'Active', N'', N'nurse.main', DATEADD(day, -1, @now), N'' FROM @stay s WHERE Place = 5 AND NOT EXISTS (SELECT 1 FROM PatientAllergies a WHERE a.PatientId = s.PatientId AND a.Substance = N'Peanuts');
    INSERT DietOrders (HospitalId, PatientId, IPDAdmissionId, Kind, SpecialNeeds, Texture, DrinkThickness, FluidLimitMl, NeedsHelp, Notes, StartAt, OrderedBy, OrderedAt, CancelledBy, CancelReason)
    SELECT ISNULL(s.HospitalId, 1), s.PatientId, s.Id, v.Kind, v.Needs, v.Texture, v.Drinks, v.Fluid, v.Help, v.Notes, DATEADD(hour, v.Hours, @now), N'nurse.main', DATEADD(minute, -30, @now), N'', N''
    FROM @stay s JOIN (VALUES (1, N'Food and drink', N'Diabetic, Low salt', N'Regular', N'Thin (0)', 1500, 0, N'', -12), (1, N'Nil by mouth', N'', N'Regular', N'Thin (0)', NULL, 0, N'Demo: operation tomorrow morning', 12),
        (2, N'Food and drink', N'High energy', N'Pureed (4)', N'Mildly thick (2)', NULL, 1, N'Demo: small portions', -12), (4, N'Food and drink', N'Diabetic, Halal', N'Regular', N'Thin (0)', NULL, 0, N'', -12),
        (5, N'Food and drink', N'Halal', N'Regular', N'Thin (0)', NULL, 0, N'Demo: no nuts in any form', -12), (6, N'Nil by mouth', N'', N'Regular', N'Thin (0)', NULL, 0, N'Demo: until the examination at noon', -3)) v(Place, Kind, Needs, Texture, Drinks, Fluid, Help, Notes, Hours) ON v.Place = s.Place;
    INSERT Settings ([Key], [Value], [Type], Category, Description, IsSystem, CreatedDate, ModifiedBy, ModifiedDate) VALUES (N'SampleData:Clinical:Safety', CONVERT(nvarchar(16), @now, 120), N'string', N'SampleData', N'The demo decisions about care, dose limits, kidney values and diets were added.', 1, SYSDATETIME(), N'demo', SYSDATETIME());
    COMMIT TRANSACTION;
    PRINT N'Demo decisions about care, dose limit, kidney values and diets added.';
END;
GO
