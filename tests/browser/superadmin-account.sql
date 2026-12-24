SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON;
IF DB_NAME() = 'MedyxHMS' THROW 50000,'This is the live database. Use a test copy.',1;
IF NOT EXISTS(SELECT 1 FROM AspNetUsers WHERE Email='superadmin.uat@hospital.com')
BEGIN
 DECLARE @c nvarchar(max),@s nvarchar(max),@id nvarchar(36)=LOWER(NEWID());
 SELECT @c=STRING_AGG(CAST(QUOTENAME(name) AS nvarchar(max)),','), @s=STRING_AGG(CAST(CASE name
  WHEN 'Id' THEN '@id' WHEN 'Email' THEN '''superadmin.uat@hospital.com''' WHEN 'NormalizedEmail' THEN '''SUPERADMIN.UAT@HOSPITAL.COM'''
  WHEN 'UserName' THEN '''superadmin.uat''' WHEN 'NormalizedUserName' THEN '''SUPERADMIN.UAT''' WHEN 'EmployeeId' THEN '''UAT-SUP-001'''
  WHEN 'LastName' THEN '''Superadmin''' WHEN 'Designation' THEN '''System owner''' ELSE QUOTENAME(name) END AS nvarchar(max)),',')
 FROM sys.columns WHERE object_id=OBJECT_ID('AspNetUsers') AND is_computed=0 AND is_identity=0;
 SET @s='INSERT AspNetUsers('+@c+') SELECT '+@s+' FROM AspNetUsers WHERE Email=''nurse2.uat@hospital.com''';
 EXEC sp_executesql @s,N'@id nvarchar(36)',@id;
 INSERT AspNetUserRoles(UserId,RoleId) SELECT @id,Id FROM AspNetRoles WHERE Name='SuperAdmin';
END
-- The rights come from the staff record, as for the real SuperAdmin.
DECLARE @u nvarchar(450)=(SELECT Id FROM AspNetUsers WHERE Email='superadmin.uat@hospital.com');
IF NOT EXISTS(SELECT 1 FROM Staff WHERE Id=@u)
BEGIN
 DECLARE @sc nvarchar(max),@sv nvarchar(max);
 SELECT @sc=STRING_AGG(CAST(QUOTENAME(name) AS nvarchar(max)),','), @sv=STRING_AGG(CAST(CASE name WHEN 'Id' THEN '@u' WHEN 'EmployeeId' THEN '''UAT-SUP-001'''
  WHEN 'Email' THEN '''superadmin.uat@hospital.com''' WHEN 'LastName' THEN '''Superadmin''' WHEN 'Designation' THEN '''System owner''' ELSE QUOTENAME(name) END AS nvarchar(max)),',')
 FROM sys.columns WHERE object_id=OBJECT_ID('Staff') AND is_computed=0 AND is_identity=0;
 SET @sv='INSERT Staff('+@sc+') SELECT '+@sv+' FROM Staff WHERE Id=(SELECT Id FROM AspNetUsers WHERE Email=''nurse2.uat@hospital.com'')';
 EXEC sp_executesql @sv,N'@u nvarchar(450)',@u;
END
IF NOT EXISTS(SELECT 1 FROM StaffRoles WHERE StaffId=@u)
BEGIN
 DECLARE @rc nvarchar(max),@rv nvarchar(max);
 SELECT @rc=STRING_AGG(CAST(QUOTENAME(name) AS nvarchar(max)),','), @rv=STRING_AGG(CAST(CASE name WHEN 'StaffId' THEN '@u' WHEN 'RoleId' THEN '(SELECT Id FROM Roles WHERE Name=''SuperAdmin'')' ELSE QUOTENAME(name) END AS nvarchar(max)),',')
 FROM sys.columns WHERE object_id=OBJECT_ID('StaffRoles') AND is_identity=0;
 SET @rv='INSERT StaffRoles('+@rc+') SELECT TOP 1 '+@rv+' FROM StaffRoles WHERE StaffId=(SELECT Id FROM AspNetUsers WHERE Email=''nurse2.uat@hospital.com'')';
 EXEC sp_executesql @rv,N'@u nvarchar(450)',@u;
END
SELECT Email,UserName,EmployeeId,IsActive FROM AspNetUsers WHERE Email='superadmin.uat@hospital.com';
