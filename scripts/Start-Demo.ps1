# Starts a demo of MedyxHMS with its own fresh database, beside the live application. See docs/demo/DEMO_SCRIPT.html.
#   .\Start-Demo.ps1            new demo database with invented patients, then one browser window for each person of the story
#   .\Start-Demo.ps1 -Keep      starts the demo again with the records and the password it has
#   .\Start-Demo.ps1 -Stop      ends the demo
# Only a database that this script has made is ever deleted. The live application, its database and its files are not used.
param(
    [ValidatePattern('^MedyxHMS_Demo[A-Za-z0-9_]{0,40}$')][string]$Database = "MedyxHMS_Demo",
    [string]$Server = ".\SQLEXPRESS",
    [ValidateRange(1024, 65535)][int]$Port = 5050,
    [string]$Folder,
    [switch]$Keep, [switch]$Stop, [switch]$NoWindows
)
$ErrorActionPreference = "Stop"
if ($Port -eq 5000) { throw "Port 5000 belongs to the live application." }
$root = Split-Path $PSScriptRoot -Parent
if (-not $Folder) { $Folder = Join-Path (Split-Path $root -Parent) "MedyxHMS-Demo" }
$Folder = [IO.Path]::GetFullPath($Folder).TrimEnd('\'); $exe = Join-Path $Folder "MedyxHMS.exe"; $card = Join-Path $Folder "DEMO-ACCOUNTS.txt"
if ((Test-Path $Folder) -and (Get-ChildItem $Folder -Force | Select-Object -First 1) -and -not (Test-Path (Join-Path $Folder "demo.commit"))) { throw "$Folder holds files that are not from a demo. Choose another -Folder." }

function Invoke-Sql([string]$Query, [string]$In = "master") {
    $out = & sqlcmd -S $Server -E -C -I -b -h -1 -W -d $In -Q "SET NOCOUNT ON; $Query"
    if ($LASTEXITCODE -ne 0) { throw "SQL Server: $out" }
    "$out".Trim()
}
# Only the program in the demo folder is stopped, never another copy.
Get-Process MedyxHMS -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | ForEach-Object { Stop-Process -Id $_.Id -Force; $_.WaitForExit(10000) | Out-Null }
if ($Stop) { "The demo has ended."; return }
if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) { throw "Port $Port is in use by another program. Choose another -Port." }

$exists = (Invoke-Sql "SELECT COUNT(*) FROM sys.databases WHERE name = '$Database'") -ne '0'
if ($exists -and (Invoke-Sql "SELECT COUNT(*) FROM sys.extended_properties WHERE class = 0 AND name = 'MedyxDemo'" $Database) -eq '0') { throw "$Database exists and was not made by this script. It is left as it is; choose another -Database." }
if ($Keep -and -not ($exists -and (Test-Path $card))) { throw "There is no demo to go on with. Start without -Keep." }

$commit = "$(& git -C $root rev-parse HEAD 2>$null)$(if (& git -C $root status --porcelain -- . 2>$null) { '+' })"
$built = if (Test-Path (Join-Path $Folder "demo.commit")) { (Get-Content (Join-Path $Folder "demo.commit") -Raw).Trim() }
if (-not (Test-Path $exe) -or -not $commit -or $commit.EndsWith('+') -or $built -ne $commit) {
    "Building the application (about a minute) ..."
    New-Item -ItemType Directory -Force $Folder | Out-Null; Set-Content (Join-Path $Folder "demo.commit") "building"
    $log = & dotnet publish (Join-Path $root "MedyxHMS.csproj") -c Release -o $Folder -v q --nologo
    if ($LASTEXITCODE -ne 0) { $log | Select-Object -Last 10; throw "The application could not be built." }
    Set-Content (Join-Path $Folder "demo.commit") $commit
}

# The licence is not in git. Nobody can sign in without it, so its absence is said here and not in front of the audience.
$licence = Join-Path $root "MedyxHMS.lic"
if (Test-Path $licence) { Copy-Item $licence $Folder -Force } elseif (-not (Test-Path (Join-Path $Folder "MedyxHMS.lic"))) { throw "No licence found. Put MedyxHMS.lic into $root." }
# The public key that proves the signature of the licence. Only files with this name are copied, never a private key.
New-Item -ItemType Directory -Force (Join-Path $Folder "MedyxHMS-Lic\current") | Out-Null
Copy-Item (Join-Path $root "MedyxHMS-Lic\current\medyxhms-public-key-*.json") (Join-Path $Folder "MedyxHMS-Lic\current") -Force

if (-not $Keep) {
    "Making a fresh demo database ..."
    if ($exists) { Invoke-Sql "ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]" | Out-Null }
    & (Join-Path $PSScriptRoot "Create-Database.ps1") -Database $Database -Server $Server -DemoData -ClinicalDemo | Out-Null
    Invoke-Sql "EXEC sp_addextendedproperty 'MedyxDemo', 'Made by Start-Demo.ps1. It is deleted and made again before each demo.'" $Database | Out-Null
    # One new password for this demo, easy to type and never the one of another system. Letters that look alike are left out.
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    function Get-Letters([string]$From, [int]$Count) { -join (1..$Count | ForEach-Object { $b = New-Object byte[] 4; $random.GetBytes($b); $From[[BitConverter]::ToUInt32($b, 0) % $From.Length] }) }
    $password = "Demo-" + (Get-Letters "abcdefghjkmnpqrstuvwxyz" 5) + "-" + (Get-Letters "23456789" 4)
    $salt = New-Object byte[] 16; $random.GetBytes($salt)
    $key = (New-Object Security.Cryptography.Rfc2898DeriveBytes($password, $salt, 100000, [Security.Cryptography.HashAlgorithmName]::SHA512)).GetBytes(32)
    $hash = [Convert]::ToBase64String([byte[]](@(1, 0, 0, 0, 2, 0, 1, 0x86, 0xA0, 0, 0, 0, 16) + $salt + $key))   # the form ASP.NET Core Identity stores
    $env:Hash = $hash   # sqlcmd reads it from there; as an argument it would stumble over the signs at the end
    try { $out = & sqlcmd -S $Server -E -C -I -b -d $Database -i (Join-Path $PSScriptRoot "DemoKit.sql") } finally { Remove-Item Env:Hash }
    if ($LASTEXITCODE -ne 0) { throw "DemoKit.sql: $out" }
    # A SuperAdmin password of its own: Seeding:SuperAdminInitialPassword in appsettings.Production.json of the demo folder, never in git.
    # The program sets it at its start when the account has no password.
    $own = Join-Path $Folder "appsettings.Production.json"
    if ((Test-Path $own) -and (Get-Content $own -Raw | ConvertFrom-Json).Seeding.SuperAdminInitialPassword) { Invoke-Sql "UPDATE AspNetUsers SET PasswordHash = NULL WHERE UserName = 'superadmin'" $Database | Out-Null }
    @("MedyxHMS demo - http://localhost:$Port", "Password for all: $password", "",
      "1  reception.main     Bilal Ahmed     Reception", "2  nurse.main         Sana Malik      Nurse", "3  doctor.main        Imran Qureshi   Doctor",
      "4  lab.main           Zainab Raza     Laboratory", "5  pathologist.main   Nadia Aslam     Pathologist", "6  accounts.main      Hina Javed      Accounts",
      "7  admin.main         Ayesha Siddiqui Administrator", "", "Invented patients only. The password changes with every new demo.") | Set-Content $card -Encoding UTF8
}

"Starting ..."
$connection = "Server=$Server;Database=$Database;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true"
$set = @{ ConnectionStrings__DefaultConnection = $connection; ConnectionStrings__MedyxHMSConnection = $connection; ASPNETCORE_ENVIRONMENT = "Production"; ASPNETCORE_URLS = "http://localhost:$Port" }
$before = @{}; foreach ($k in $set.Keys) { $before[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $set[$k]) }
try { $program = Start-Process $exe -WorkingDirectory $Folder -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $Folder "demo.log") -RedirectStandardError (Join-Path $Folder "demo-errors.log") }
finally { foreach ($k in $set.Keys) { [Environment]::SetEnvironmentVariable($k, $before[$k]) } }
$ready = $false
foreach ($i in 1..60) { if ($program.HasExited) { break }; try { $ready = (Invoke-WebRequest "http://localhost:$Port/Account/Login" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }; if ($ready) { break }; Start-Sleep 1 }
if (-not $ready) { throw "The demo did not start. Look at $Folder\demo.log." }
if (-not $NoWindows) {
    # Each window has a profile of its own, so all seven people can be signed in at the same time.
    $browser = @("$env:ProgramFiles\Google\Chrome\Application\chrome.exe", "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe", "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($browser) { foreach ($n in 7..1) { Start-Process $browser "--user-data-dir=`"$Folder\windows\$n`" --no-first-run --no-default-browser-check --new-window http://localhost:$Port/Account/Login"; Start-Sleep -Milliseconds 700 } }
}
Get-Content $card
"This list is also in $card"
