# Makes an account with the role Admin (never SuperAdmin) for people who try out the program, with a new random password.
#   .\New-DemoAdmin.ps1 -Database MedyxHMS -Card D:\Private\demo-admin.txt           new account demo.admin in all hospitals
#   .\New-DemoAdmin.ps1 -Database MedyxHMS -Card D:\Private\demo-admin.txt -Reset    new password, two-step sign-in set up again
# The password is written only into the file given with -Card, which must be outside this repository.
# Two-step sign-in stays required: the first person who signs in sets it up with an authenticator app.
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_]{1,100}$')][string]$Database,
    [Parameter(Mandatory)][string]$Card,
    [ValidatePattern('^[a-z0-9.]{4,40}$')][string]$UserName = "demo.admin",
    [string]$Server = ".\SQLEXPRESS",
    [switch]$Reset
)
$ErrorActionPreference = "Stop"
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent)).TrimEnd('\') + '\'
$Card = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Card)
if ($Card.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { throw "The password must not be kept in the repository. Choose another -Card." }
if (-not (Test-Path (Split-Path $Card -Parent))) { throw "The folder of $Card does not exist." }
if ((Test-Path $Card) -and -not $Reset) { throw "$Card exists. Use -Reset for a new password, or choose another -Card." }

# Letters that look alike are left out. Each letter is drawn without preferring any.
$random = [Security.Cryptography.RandomNumberGenerator]::Create()
function Get-Letters([string]$From, [int]$Count) { -join (1..$Count | ForEach-Object { do { $b = New-Object byte[] 1; $random.GetBytes($b) } while ($b[0] -ge 256 - 256 % $From.Length); $From[$b[0] % $From.Length] }) }
$lower = "abcdefghjkmnpqrstuvwxyz"
$password = (Get-Letters "ABCDEFGHJKMNPQRSTUVWXYZ" 1) + (Get-Letters $lower 4) + "-" + (Get-Letters $lower 5) + "-" + (Get-Letters $lower 5) + "-" + (Get-Letters "23456789" 4)
$salt = New-Object byte[] 16; $random.GetBytes($salt)
$key = (New-Object Security.Cryptography.Rfc2898DeriveBytes($password, $salt, 100000, [Security.Cryptography.HashAlgorithmName]::SHA512)).GetBytes(32)
$hash = [Convert]::ToBase64String([byte[]](@(1, 0, 0, 0, 2, 0, 1, 0x86, 0xA0, 0, 0, 0, 16) + $salt + $key))   # the form ASP.NET Core Identity stores

$sql = @'
SET NOCOUNT ON; SET XACT_ABORT ON;
DECLARE @name nvarchar(256) = N'$(DemoUser)', @reset bit = $(DemoReset), @id nvarchar(450), @now datetime2 = SYSDATETIME();
DECLARE @role nvarchar(450) = (SELECT Id FROM AspNetRoles WHERE NormalizedName = N'ADMIN');
IF @role IS NULL THROW 50001, 'The role Admin is missing. Start the program once with this database.', 1;
SELECT @id = Id FROM AspNetUsers WHERE NormalizedUserName = UPPER(@name);
IF @id IS NOT NULL AND @reset = 0 THROW 50002, 'This account exists. Use -Reset for a new password.', 1;
IF @id IS NULL AND @reset = 1 THROW 50003, 'This account does not exist.', 1;
IF @id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Staff WHERE UserId = @id AND About = N'Demo account (New-DemoAdmin.ps1)') THROW 50004, 'This account was not made by this script. It is left as it is.', 1;
BEGIN TRAN;
IF @id IS NULL
BEGIN
    SET @id = CONVERT(nvarchar(36), NEWID());
    INSERT AspNetUsers (Id, EmployeeId, FirstName, LastName, IsActive, CreatedDate, MFAEnabled, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
    VALUES (@id, N'DEMO-ADMIN', N'Demo', N'Administrator', 1, @now, 0, @name, UPPER(@name), @name + N'@medyxdemo.pk', UPPER(@name + N'@medyxdemo.pk'), 1, N'$(DemoHash)', CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()), 0, 0, 1, 0);
    INSERT AspNetUserRoles (UserId, RoleId) VALUES (@id, @role);
    INSERT Staff (Id, EmployeeId, FirstName, LastName, Department, Designation, DateOfJoining, Salary, Phone, Address, Email, About, IsActive, CreatedDate, UserId)
    VALUES (@id, N'DEMO-ADMIN', N'Demo', N'Administrator', N'Administration', N'Demo administrator', @now, 0, N'', N'', @name + N'@medyxdemo.pk', N'Demo account (New-DemoAdmin.ps1)', 1, @now, @id);
    INSERT StaffRoles (StaffId, RoleId, AssignedDate, AssignedBy) SELECT @id, Id, @now, N'New-DemoAdmin.ps1' FROM Roles WHERE Name = N'Admin';
    INSERT UserHospitalAccesses (UserId, HospitalId, IsDefault, CreatedDate) SELECT @id, Id, CASE WHEN Id = (SELECT MIN(Id) FROM Hospitals) THEN 1 ELSE 0 END, @now FROM Hospitals;
END
ELSE
BEGIN
    UPDATE AspNetUsers SET PasswordHash = N'$(DemoHash)', SecurityStamp = CONVERT(nvarchar(36), NEWID()), AccessFailedCount = 0, LockoutEnd = NULL,
        MFAEnabled = 0, TwoFactorEnabled = 0, MFASecretKey = NULL, MFATempSecret = NULL, MFARecoveryCodes = NULL WHERE Id = @id;
END
INSERT AuditLogs (UserId, Action, EntityName, EntityId, OldValues, NewValues, Details, IpAddress, UserAgent, Timestamp, SessionId)
VALUES (NULL, CASE @reset WHEN 1 THEN N'DEMO_ADMIN_RESET' ELSE N'DEMO_ADMIN_CREATED' END, N'User', @id, N'', @name + N' (role Admin), by New-DemoAdmin.ps1', @name + N' (role Admin), by New-DemoAdmin.ps1', N'', N'', GETDATE(), N'');
COMMIT;
SELECT CONCAT((SELECT STRING_AGG(r.Name, ', ') FROM AspNetUserRoles x JOIN AspNetRoles r ON r.Id = x.RoleId WHERE x.UserId = @id), ' in ', (SELECT COUNT(*) FROM UserHospitalAccesses WHERE UserId = @id), ' hospital(s)');
'@
# The hash goes to sqlcmd through the environment: as an argument it would stumble over the signs at the end.
$file = [IO.Path]::GetTempFileName()
$env:DemoUser = $UserName; $env:DemoHash = $hash; $env:DemoReset = [int][bool]$Reset
try {
    [IO.File]::WriteAllText($file, $sql)
    $out = & sqlcmd -S $Server -E -C -I -b -h -1 -W -d $Database -i $file
    if ($LASTEXITCODE -ne 0) { throw "SQL Server: $out" }
}
finally { Remove-Item $file; Remove-Item Env:DemoUser, Env:DemoHash, Env:DemoReset }
@("MedyxHMS demo administrator ($Database)", "", "User name : $UserName", "Password  : $password", "Role      : $("$out".Trim()), not SuperAdmin", "",
    "At the first sign-in the program asks for two-step sign-in with an authenticator app.", "Switch the account off in User Management when the tests are over.") | Set-Content $Card -Encoding UTF8
"$UserName is ready: $("$out".Trim()). The password is in $Card"
