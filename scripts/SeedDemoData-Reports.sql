-- ============================================================
--  MedyxHMS demo data for the reports: no report is empty in any hospital
--  Looks at every hospital and adds a few invented records only where a report has none: operations, blood issues,
--  insurance (TPA) claims, ambulance trips, births, deaths, referrals, discharge reports, open pharmacy bills, and the
--  log of e-mails and text messages.
--
--  Usage (last, after SeedDemoData.sql and SeedDemoData-Clinical.sql; runs in the database you connect to, any name):
--    sqlcmd -S .\SQLEXPRESS -E -C -I -b -d MedyxHMS -i SeedDemoData-Reports.sql
--
--  Safe to run again: what has records is left alone. One transaction: everything is added or nothing.
--  It never changes or deletes a record that exists, and it sends no message. The records say "Demo record".
--  Stops when the database has patients other than the demo patients. Never use it where real patients are treated.
-- ============================================================
SET NOCOUNT ON; SET XACT_ABORT ON; SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; SET ANSI_WARNINGS ON; SET ANSI_PADDING ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET NUMERIC_ROUNDABORT OFF;

IF OBJECT_ID(N'dbo.DischargeSummaries') IS NULL OR OBJECT_ID(N'dbo.NotificationDeliveryLogs') IS NULL
BEGIN RAISERROR(N'Run New-Database.sql first: the tables are missing.', 16, 1); RETURN; END;
IF NOT EXISTS (SELECT 1 FROM Patients WHERE Id = 101 AND FirstName = N'Ali' AND LastName = N'Raza')
   OR NOT EXISTS (SELECT 1 FROM Patients WHERE Id = 1 AND FirstName = N'Amit' AND LastName = N'Sharma')
BEGIN RAISERROR(N'The demo patients of SeedDemoData.sql are not in this database. Nothing was added.', 16, 1); RETURN; END;
IF EXISTS (SELECT 1 FROM Patients WHERE NOT (Id BETWEEN 1 AND 20 AND PatientId LIKE N'PAT000__') AND NOT (Id BETWEEN 101 AND 110 AND PatientId LIKE N'PAT001__') AND PatientId NOT LIKE N'DEMO-%' AND Email <> N'patient.uat@hospital.com')
BEGIN RAISERROR(N'This database has patients that are not demo patients. Nothing was added.', 16, 1); RETURN; END;

DECLARE @now datetime2 = CONVERT(datetime2(0), SYSDATETIME()), @today datetime2 = CONVERT(date, SYSDATETIME()), @main int = (SELECT MIN(Id) FROM Hospitals), @n int;
DECLARE @note nvarchar(50) = N'Demo record';

-- Three patients of each hospital who were seen there before, with the doctor of their last visit
DECLARE @p TABLE (H int, N int, PatientId int, Name nvarchar(200), Phone nvarchar(50), Email nvarchar(200), BloodGroup nvarchar(5), DoctorId int, Doctor nvarchar(150), PRIMARY KEY (H, N));
WITH Seen AS (
    SELECT ISNULL(HospitalId, @main) H, PatientId, DoctorId, VisitDate At FROM OPDVisits
    UNION ALL SELECT ISNULL(HospitalId, @main), PatientId, DoctorId, AdmissionDate FROM IPDAdmissions),
LastSeen AS (SELECT *, ROW_NUMBER() OVER (PARTITION BY H, PatientId ORDER BY At DESC, DoctorId) L FROM Seen),
Ranked AS (SELECT *, ROW_NUMBER() OVER (PARTITION BY H ORDER BY At DESC, PatientId) N FROM LastSeen WHERE L = 1)
INSERT @p SELECT r.H, r.N, p.Id, CONCAT(p.FirstName, N' ', p.LastName), p.Phone, CONCAT(N'patient', p.Id, N'@example.com'), LEFT(p.BloodGroup, 5), d.Id, LEFT(CONCAT(N'Dr. ', d.FirstName, N' ', d.LastName), 150)
FROM Ranked r JOIN Patients p ON p.Id = r.PatientId JOIN Doctors d ON d.Id = r.DoctorId JOIN Hospitals h ON h.Id = r.H WHERE r.N <= 3;

BEGIN TRANSACTION;

-- R14 Operations: two done, one planned
INSERT OTSchedules (PatientId, ProcedureName, SurgeonName, ScheduledDate, EstimatedDurationMinutes, OperationTheatreNumber, Status, Notes, CreatedDate, HospitalId, SurgeonDoctorId, IsEmergency, CancelReason, StartedAt, CompletedAt)
SELECT p.PatientId, v.Name, p.Doctor, t.At, v.M, N'OT-1', v.S, @note, DATEADD(day, CASE WHEN v.D > 0 THEN 0 ELSE v.D - 1 END, @today), p.H, p.DoctorId, v.E, N'',
    CASE v.S WHEN N'Completed' THEN t.At END, CASE v.S WHEN N'Completed' THEN DATEADD(minute, v.M, t.At) END
FROM @p p JOIN (VALUES (1, N'Laparoscopic appendectomy', -20, 60, N'Completed', 1), (2, N'Laparoscopic cholecystectomy', -12, 90, N'Completed', 0), (3, N'Inguinal hernia repair', 4, 75, N'Scheduled', 0)) v(N, Name, D, M, S, E) ON v.N = p.N
CROSS APPLY (SELECT DATEADD(hour, 9 + p.N, DATEADD(day, v.D, @today)) At) t
WHERE NOT EXISTS (SELECT 1 FROM OTSchedules x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Operations added: ', @n);

-- R15 Blood issues
INSERT BloodIssues (PatientId, BloodGroup, UnitsIssued, IssueDate, RequestedBy, CrossMatchStatus, Notes, CreatedDate, HospitalId)
SELECT p.PatientId, p.BloodGroup, 1 + p.N % 2, DATEADD(day, -6 * p.N, @now), p.Doctor, N'Compatible', @note, DATEADD(day, -6 * p.N, @now), p.H
FROM @p p WHERE p.BloodGroup <> N'' AND NOT EXISTS (SELECT 1 FROM BloodIssues x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Blood issues added: ', @n);

-- R20 Insurance claims: one settled, one approved, one waiting
IF NOT EXISTS (SELECT 1 FROM TpaProviders WHERE IsActive = 1)
    INSERT TpaProviders (Name, Code, ContactPerson, ContactEmail, ContactPhone, Address, TpaNetwork, IsActive, Notes, CreatedDate)
    VALUES (N'Demo Health TPA', N'DHT', N'Demo contact', N'claims@demo-health.example', N'+92 300 0000000', N'Lahore', N'Demo panel', 1, @note, @now),
           (N'Sample Life Insurance', N'SLI', N'Demo contact', N'claims@sample-life.example', N'+92 300 0000000', N'Karachi', N'Demo panel', 1, @note, @now);
DECLARE @claims TABLE (Id int, Status nvarchar(30), Amount decimal(18, 2), At datetime2);
INSERT TpaClaims (TpaProviderId, PatientId, ClaimNumber, ClaimedAmount, ApprovedAmount, SettledAmount, Status, ClaimDate, SettlementDate, Remarks, CreatedDate, HospitalId)
OUTPUT inserted.Id, inserted.Status, inserted.ClaimedAmount, inserted.ClaimDate INTO @claims
SELECT CASE p.N WHEN 2 THEN t.B ELSE t.A END, p.PatientId, CONCAT(N'TPA-DEMO-', p.H, N'-', p.N), v.C, v.A, v.T, v.S, DATEADD(day, v.D, @today), CASE WHEN v.T IS NOT NULL THEN DATEADD(day, v.D + 14, @today) END, @note, DATEADD(day, v.D, @today), p.H
FROM @p p JOIN (VALUES (1, N'Settled', 48000, 45000, 45000, -40), (2, N'Approved', 32000, 30000, NULL, -18), (3, N'Pending', 15500, NULL, NULL, -5)) v(N, S, C, A, T, D) ON v.N = p.N
CROSS JOIN (SELECT MIN(Id) A, MAX(Id) B FROM TpaProviders WHERE IsActive = 1) t
WHERE NOT EXISTS (SELECT 1 FROM TpaClaims x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Insurance claims added: ', @n);
IF OBJECT_ID(N'dbo.TpaClaimEvents') IS NOT NULL
    INSERT TpaClaimEvents (TpaClaimId, Status, Amount, Details, UserName, OccurredAt) SELECT Id, Status, Amount, @note, N'System', At FROM @claims;

-- R25 Ambulance: a vehicle where the hospital has none, and three trips
INSERT AmbulanceVehicles (VehicleNumber, DriverName, DriverContact, Model, Status, Notes, CreatedDate, HospitalId)
SELECT CONCAT(N'DEMO-AMB-', h.Id), N'Muhammad Aslam', N'+92 300 0000000', N'Toyota Hiace ambulance', N'Available', @note, DATEADD(day, -60, @today), h.Id
FROM Hospitals h WHERE EXISTS (SELECT 1 FROM @p p WHERE p.H = h.Id) AND NOT EXISTS (SELECT 1 FROM AmbulanceVehicles x WHERE ISNULL(x.HospitalId, @main) = h.Id);
INSERT AmbulanceDispatches (AmbulanceVehicleId, PatientId, PatientName, PickupAddress, ContactNumber, Purpose, DispatchTime, ReturnTime, Status, DistanceKm, Charges, Notes, CreatedDate, HospitalId)
SELECT a.Id, p.PatientId, p.Name, v.Place, p.Phone, v.Purpose, t.At, DATEADD(minute, 70, t.At), N'Completed', v.Km, 1500 + 60 * v.Km, @note, t.At, p.H
FROM @p p JOIN (VALUES (1, N'Home address of the patient', N'Emergency pick-up', 12, -21), (2, N'Hospital main entrance', N'Discharge', 8, -13), (3, N'Hospital main entrance', N'Transfer to another hospital', 19, -6)) v(N, Place, Purpose, Km, D) ON v.N = p.N
CROSS APPLY (SELECT DATEADD(hour, 10 + p.N, DATEADD(day, v.D, @today)) At) t
CROSS APPLY (SELECT MIN(Id) Id FROM AmbulanceVehicles x WHERE ISNULL(x.HospitalId, @main) = p.H) a
WHERE NOT EXISTS (SELECT 1 FROM AmbulanceDispatches x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Ambulance trips added: ', @n);

-- R26 Births and R27 deaths: invented people, never one of the demo patients
INSERT BirthRecords (BabyName, Gender, DateOfBirth, TimeOfBirth, WeightKg, MotherName, FatherName, GuardianContact, DeliveryType, AttendingDoctorName, CertificateNumber, CertificateIssued, Notes, CreatedDate, HospitalId)
SELECT v.Baby, v.G, DATEADD(day, v.D, @today), v.T, v.W, v.Mother, v.Father, N'+92 300 0000000', v.K, p.Doctor, CONCAT(N'BC-DEMO-', p.H, N'-', p.N), 1, @note, DATEADD(day, v.D, @today), p.H
FROM @p p JOIN (VALUES (1, N'Eman', N'Female', -25, N'06:40', 3.1, N'Ayesha Demo', N'Ahmed Demo', N'Normal'), (2, N'Ibrahim', N'Male', -14, N'14:15', 3.4, N'Sana Demo', N'Bilal Demo', N'Caesarean'), (3, N'Zoha', N'Female', -3, N'22:05', 2.9, N'Hira Demo', N'Usman Demo', N'Normal')) v(N, Baby, G, D, T, W, Mother, Father, K) ON v.N = p.N
WHERE NOT EXISTS (SELECT 1 FROM BirthRecords x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Births added: ', @n);
INSERT DeathRecords (PatientName, Gender, DateOfDeath, TimeOfDeath, CauseOfDeath, AttendingDoctorName, NextOfKinName, NextOfKinContact, CertificateNumber, CertificateIssued, Notes, CreatedDate, HospitalId)
SELECT v.Name, v.G, DATEADD(day, v.D, @today), v.T, v.Cause, p.Doctor, N'Demo Relative', N'+92 300 0000000', CONCAT(N'DC-DEMO-', p.H, N'-', p.N), 1, @note, DATEADD(day, v.D, @today), p.H
FROM @p p JOIN (VALUES (1, N'Demo Person One', N'Male', -33, N'04:30', N'End-stage heart failure'), (2, N'Demo Person Two', N'Female', -17, N'19:20', N'Sepsis with multi-organ failure'), (3, N'Demo Person Three', N'Male', -8, N'11:10', N'Advanced metastatic cancer')) v(N, Name, G, D, T, Cause) ON v.N = p.N
WHERE NOT EXISTS (SELECT 1 FROM DeathRecords x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Deaths added: ', @n);

-- R40 Referrals
INSERT Referrals (PatientId, ReferralType, ReferredTo, ReferralReason, ReferralDate, Status, TpaProvider, TpaPolicyNumber, ApprovedAmount, Notes, CreatedDate, HospitalId)
SELECT p.PatientId, v.K, v.Place, v.Reason, DATEADD(day, v.D, @today), v.S, N'', N'', NULL, @note, DATEADD(day, v.D, @today), p.H
FROM @p p JOIN (VALUES (1, N'External', N'Demo Heart Centre', N'Advanced cardiac workup', -19, N'Completed'), (2, N'Internal', N'Cardiology Department', N'Specialist consultation', -9, N'Approved'), (3, N'Internal', N'Physiotherapy Department', N'Exercise plan after the visit', -2, N'Pending')) v(N, K, Place, Reason, D, S) ON v.N = p.N
WHERE NOT EXISTS (SELECT 1 FROM Referrals x WHERE ISNULL(x.HospitalId, @main) = p.H);
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Referrals added: ', @n);

-- R50 Discharge reports of the stays that ended
INSERT DischargeSummaries (HospitalId, IPDAdmissionId, PatientId, AdmissionDate, DischargeDate, ConditionAtDischarge, ReasonForAdmission, FinalDiagnosis, HospitalCourse, ProceduresPerformed, InvestigationsSummary, DischargeMedications, AdviceOnDischarge, FollowUpInstructions, FollowUpDate, AttendingDoctor, Status, CreatedByName, CreatedAt, CompletedByName, CompletedAt)
SELECT ISNULL(a.HospitalId, @main), a.Id, a.PatientId, a.AdmissionDate, a.DischargeDate, N'Improved', LEFT(a.Diagnosis, 1000), LEFT(a.Diagnosis, 1000), N'Demo record: treated on the ward and improved steadily.', N'', N'Demo record: blood count and renal function at admission and before discharge.', N'As on the prescription given at discharge.',
    N'Rest, light meals and plenty of fluids.', N'Review in the OPD with this summary.', DATEADD(day, 7, CONVERT(datetime2, CONVERT(date, a.DischargeDate))), n.Doctor, N'Completed', N'Demo record', a.DischargeDate, n.Doctor, DATEADD(hour, 2, a.DischargeDate)
FROM IPDAdmissions a JOIN Doctors d ON d.Id = a.DoctorId CROSS APPLY (SELECT LEFT(CONCAT(N'Dr. ', d.FirstName, N' ', d.LastName), 150) Doctor) n
WHERE a.Status = N'Discharged' AND a.DischargeDate IS NOT NULL AND NOT EXISTS (SELECT 1 FROM DischargeSummaries x WHERE ISNULL(x.HospitalId, @main) = ISNULL(a.HospitalId, @main));
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Discharge reports added: ', @n);

-- R10 Pharmacy bills with an open balance: one not paid, one paid in part. The stock is not changed.
DECLARE @bills TABLE (Id int, MedicineId int, Price decimal(18, 2), Quantity int, At datetime2);
MERGE PharmacyBills b
USING (SELECT p.H, p.N, p.PatientId, m.Id MedicineId, m.UnitPrice, 20 Quantity, DATEADD(day, -4 * p.N, @now) At FROM @p p
       CROSS APPLY (SELECT TOP 1 Id, UnitPrice FROM Medicines WHERE ISNULL(HospitalId, p.H) = p.H AND IsActive = 1 AND UnitPrice > 0 ORDER BY UnitPrice DESC, Id) m   -- a new database has one list for all hospitals
       WHERE p.N <= 2 AND NOT EXISTS (SELECT 1 FROM PharmacyBills x WHERE ISNULL(x.HospitalId, @main) = p.H AND x.TotalAmount > x.PaidAmount)) s ON 1 = 0
WHEN NOT MATCHED THEN INSERT (BillNumber, PatientId, BillDate, TotalAmount, PaidAmount, Status, PaymentMethod, Notes, CreatedDate, CreatedBy, HospitalId)
    VALUES (CONCAT(N'RX-DEMO-', s.H, N'-', s.N), s.PatientId, s.At, s.UnitPrice * s.Quantity, CASE s.N WHEN 2 THEN s.UnitPrice * 10 ELSE 0 END, N'Pending', N'Cash', @note, s.At, N'demo', s.H)
OUTPUT inserted.Id, s.MedicineId, s.UnitPrice, s.Quantity, s.At INTO @bills;
SET @n = @@ROWCOUNT; PRINT CONCAT(N'Open pharmacy bills added: ', @n);
INSERT Prescriptions (PharmacyBillId, MedicineId, Dosage, Frequency, Duration, Quantity, UnitPrice, TotalPrice, Instructions, CreatedDate)
SELECT Id, MedicineId, N'1 tablet', N'Twice daily', 10, Quantity, Price, Price * Quantity, N'After meals', At FROM @bills;

-- R33 Log of e-mails and text messages (one log for all hospitals). Marked as tests: nothing was sent to anyone.
IF NOT EXISTS (SELECT 1 FROM NotificationDeliveryLogs)
BEGIN
    INSERT NotificationDeliveryLogs (Channel, Provider, Recipient, Subject, MessageBody, Status, ProviderResponse, RelatedEntityType, RelatedEntityId, IsTest, CreatedAt)
    SELECT v.C, N'Demo', CASE v.C WHEN N'Email' THEN p.Email ELSE N'+92 300 0000000' END, v.Subject, N'Demo record. No message was sent.', v.S, N'Demo record. No message was sent.', N'', N'', 1, DATEADD(day, -3 * p.N, @now)
    FROM @p p JOIN (VALUES (1, N'Email', N'Appointment confirmed', N'Sent'), (2, N'SMS', N'Appointment reminder', N'Sent'), (3, N'Email', N'Laboratory result ready', N'Failed')) v(N, C, Subject, S) ON v.N = p.N;
    SET @n = @@ROWCOUNT; PRINT CONCAT(N'Messages in the log added: ', @n);
END;

COMMIT TRANSACTION;
PRINT N'The demo data for the reports is complete.';
GO
