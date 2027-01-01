-- Makes a fresh demo database ready to be shown (used by Start-Demo.ps1 only): a named pathologist and one new password for all accounts.
-- Refuses every database whose name does not begin with MedyxHMS_Demo.
SET NOCOUNT ON; SET XACT_ABORT ON;
IF DB_NAME() NOT LIKE 'MedyxHMS[_]Demo%' THROW 50001, 'This script is for demo databases only.', 1;
BEGIN TRAN;
DECLARE @from nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE UserName = 'lab.main'), @id nvarchar(450) = CONVERT(nvarchar(36), NEWID()), @role nvarchar(450) = (SELECT Id FROM AspNetRoles WHERE Name = 'Pathologist');
IF @from IS NULL OR @role IS NULL THROW 50002, 'The demo accounts are missing.', 1;
IF NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE UserName = 'pathologist.main')
BEGIN
    INSERT AspNetUsers (Id, EmployeeId, FirstName, LastName, IsActive, CreatedDate, MFAEnabled, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
    VALUES (@id, 'MAIN-PTH-01', 'Nadia', 'Aslam', 1, GETDATE(), 0, 'pathologist.main', 'PATHOLOGIST.MAIN', 'pathologist.main@medyxdemo.pk', 'PATHOLOGIST.MAIN@MEDYXDEMO.PK', 1, CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()), 0, 0, 1, 0);
    INSERT AspNetUserRoles (UserId, RoleId) VALUES (@id, @role);
    INSERT Staff (Id, EmployeeId, FirstName, LastName, Department, Designation, DateOfJoining, Salary, Phone, Address, Email, About, IsActive, CreatedDate, UserId)
    SELECT CONVERT(nvarchar(36), NEWID()), 'MAIN-PTH-01', 'Nadia', 'Aslam', Department, 'Pathologist', DateOfJoining, Salary, '+92 300 0000000', Address, 'pathologist.main@medyxdemo.pk', '', 1, GETDATE(), @id FROM Staff WHERE UserId = @from;
    INSERT StaffRoles (StaffId, RoleId, AssignedDate, AssignedBy) SELECT s.Id, r.Id, GETDATE(), 'demo' FROM Staff s CROSS JOIN Roles r WHERE s.UserId = @id AND r.Name = 'Pathologist';
    INSERT UserHospitalAccesses (UserId, HospitalId, IsDefault, CreatedDate) SELECT @id, HospitalId, IsDefault, GETDATE() FROM UserHospitalAccesses WHERE UserId = @from;
END
UPDATE AspNetUsers SET PasswordHash = N'$(Hash)', AccessFailedCount = 0, LockoutEnd = NULL;
COMMIT;
