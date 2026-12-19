SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON;
IF DB_NAME() <> 'MedyxHMS_Upgrade' THROW 50000,'wrong db',1;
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
 INSERT StaffRoles(StaffId,RoleId,AssignedDate,AssignedBy) VALUES(@id,1,GETDATE(),'Browser test');
END
SELECT Email,UserName,EmployeeId,IsActive FROM AspNetUsers WHERE Email='superadmin.uat@hospital.com';
