# Signs in as each test account and opens every staff page of the sidebar (or the patient portal pages).
# Hospital accounts (SeedDemoData.sql) also check the hospital choice at sign-in: the number of hospitals
# offered and that the chosen hospital is shown after signing in. Accounts that must use two-step login
# (superadmin, admin.uat) are reported as such - their pages redirect to the two-step login.
param(
    [string]$BaseUrl = "http://localhost:5000",
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $root "temp_build_output\uat-role-run-current.json"
}

$staffRoutes = (Get-Content "$root\Views\Shared\Components\SidebarNav\Default.cshtml" -Raw |
    Select-String -Pattern 'href="/[^"#]+' -AllMatches).Matches.Value |
    ForEach-Object { $_.Substring(6) } |
    Sort-Object -Unique
$staffRoutes += @('/Dashboard', '/BedManagement', '/bed-management', '/api/beds', '/Account/Profile', '/Chatbot')
$staffRoutes = $staffRoutes | Sort-Object -Unique

$patientRoutes = @(
    '/PatientPortal/Dashboard',
    '/PatientPortal/Appointments/Index',
    '/PatientPortal/Bills/Index',
    '/PatientPortal/MedicalRecords/Index',
    '/PatientPortal/DischargeReports/Index',
    '/PatientPortal/Dashboard/Profile',
    '/PatientPortal/Settings/Index'
)

# Hospitals = number of hospitals offered at sign-in (0 = not checked); Hospital = name or city to choose.
$users = @(
    @{ Name = 'superadmin'; Email = 'superadmin@hospital.com'; Password = 'SuperAdmin@123!'; Role = 'SuperAdmin'; Routes = $staffRoutes },
    @{ Name = 'admin'; Email = 'admin.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Admin'; Routes = $staffRoutes },
    @{ Name = 'doctor'; Email = 'doctor.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Doctor'; Routes = $staffRoutes },
    @{ Name = 'nurse'; Email = 'nurse.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Nurse'; Routes = $staffRoutes },
    @{ Name = 'accountant'; Email = 'accountant.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Accountant'; Routes = $staffRoutes },
    @{ Name = 'receptionist'; Email = 'receptionist.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Receptionist'; Routes = $staffRoutes },
    @{ Name = 'multirole-doctor'; Email = 'multirole.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Doctor'; Routes = $staffRoutes },
    @{ Name = 'multirole-nurse'; Email = 'multirole.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Nurse'; Routes = $staffRoutes },
    @{ Name = 'patient'; Email = 'patient.uat@hospital.com'; Password = 'UatRole@123!'; Role = 'Patient'; Routes = $patientRoutes },
    # Demo hospital accounts (SeedDemoData.sql)
    @{ Name = 'tester (Islamabad)'; Email = 'tester'; Password = 'Tester@123!'; Role = 'Admin'; Hospitals = 3; Hospital = 'Islamabad'; Routes = $staffRoutes },
    @{ Name = 'admin.region (Karachi)'; Email = 'admin.region'; Password = 'Hospital@123!'; Role = 'Admin'; Hospitals = 2; Hospital = 'Karachi'; Routes = $staffRoutes },
    @{ Name = 'nurse.khi'; Email = 'nurse.khi'; Password = 'Hospital@123!'; Role = 'Nurse'; Hospitals = 1; Hospital = 'Karachi'; Routes = $staffRoutes },
    @{ Name = 'accounts.main'; Email = 'accounts.main'; Password = 'Hospital@123!'; Role = 'Accountant'; Hospitals = 1; Hospital = 'Lahore'; Routes = $staffRoutes }
)

# Opens one address without following redirects and gives the status and the redirect target.
# (Invoke-WebRequest of Windows PowerShell 5.1 hides both when it is not allowed to follow a redirect.)
function Get-Page([string]$Url, $Session) {
    $req = [System.Net.HttpWebRequest]::Create($Url)
    $req.CookieContainer = $Session.Cookies; $req.AllowAutoRedirect = $false; $req.Timeout = 30000
    try { $res = $req.GetResponse() } catch [System.Net.WebException] { $res = $_.Exception.Response; if (-not $res) { return @{ Status = -1; Location = ''; Note = $_.Exception.Message } } }
    try { return @{ Status = [int]$res.StatusCode; Location = [string]$res.Headers['Location']; Note = '' } } finally { $res.Close() }
}

function Get-Token([string]$html) {
    $m = [regex]::Match($html, 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"')
    if (-not $m.Success) {
        $m = [regex]::Match($html, 'name="__RequestVerificationToken"\s+value="([^"]+)"')
    }
    if ($m.Success) { return $m.Groups[1].Value }
    return $null
}

$report = [ordered]@{
    TimestampUtc = [DateTime]::UtcNow.ToString('o')
    BaseUrl      = $BaseUrl
    Results      = @()
}

foreach ($u in $users) {
    $entry = [ordered]@{
        User         = $u.Name
        Email        = $u.Email
        Role         = $u.Role
        Login        = ''
        Hospital     = ''
        ValidateRoles = ''
        RouteChecks  = @()
        Summary      = @{}
    }

    $sess = New-Object Microsoft.PowerShell.Commands.WebRequestSession

    try {
        $loginGet = Invoke-WebRequest -Uri "$BaseUrl/Account/Login" -WebSession $sess -UseBasicParsing -TimeoutSec 20
        $token = Get-Token $loginGet.Content
        if ([string]::IsNullOrWhiteSpace($token)) { throw 'Missing antiforgery token on login page' }

        $validateBody = @{
            email = $u.Email
            password = $u.Password
            __RequestVerificationToken = $token
        }
        $validateResp = Invoke-WebRequest -Uri "$BaseUrl/Account/ValidateCredentials" -Method Post -Body $validateBody -WebSession $sess -UseBasicParsing -TimeoutSec 20 -ContentType 'application/x-www-form-urlencoded'
        $validateJson = $validateResp.Content | ConvertFrom-Json
        $entry.ValidateRoles = ($validateJson | ConvertTo-Json -Compress)

        if (-not $validateJson.success) { throw "ValidateCredentials failed: $($validateJson.message)" }
        if (-not ($validateJson.roles -contains $u.Role)) { throw "Role $($u.Role) not offered for user" }

        # Hospital choice: one hospital = signed in directly, several = the user chooses.
        $chosen = $null
        $offered = @($validateJson.hospitals | Where-Object { $_.value -ne 'all' })
        if ($u.Hospitals) {
            if ($offered.Count -ne $u.Hospitals) { throw "Expected $($u.Hospitals) hospital(s) at sign-in, got $($offered.Count): $(($offered | ForEach-Object { $_.name }) -join ', ')" }
            $chosen = $offered | Where-Object { $_.name -like "*$($u.Hospital)*" -or $_.city -like "*$($u.Hospital)*" } | Select-Object -First 1
            if (-not $chosen) { throw "Hospital '$($u.Hospital)' not offered" }
        }

        $loginGet2 = Invoke-WebRequest -Uri "$BaseUrl/Account/Login" -WebSession $sess -UseBasicParsing -TimeoutSec 20
        $token2 = Get-Token $loginGet2.Content
        $loginBody = @{
            Email = $u.Email
            Password = $u.Password
            RememberMe = 'false'
            SelectedRole = $u.Role
            __RequestVerificationToken = $token2
        }
        if ($chosen) { $loginBody.SelectedHospital = $chosen.value }
        $null = Invoke-WebRequest -Uri "$BaseUrl/Account/Login" -Method Post -Body $loginBody -WebSession $sess -UseBasicParsing -TimeoutSec 25 -ContentType 'application/x-www-form-urlencoded'
        $entry.Login = 'OK'

        # Two-step login: without the authenticator code every page redirects to the two-step pages.
        $location = (Get-Page "$BaseUrl/Dashboard" $sess).Location
        # Still not signed in, but the two-step page is waiting for this account's code.
        if ($location -match '/Account/Login' -and (Get-Page "$BaseUrl/Account/VerifyMFA" $sess).Status -eq 200) { $location = 'VerifyMFA' }
        elseif ($location -match '/Account/Login') { throw 'Signed in, but the session was not kept' }
        if ($location -match 'EnableMFA|VerifyMFA') {
            $entry.Login = 'OK - two-step login required (pages not checked)'
            $report.Results += $entry
            continue
        }
        if ($chosen) {
            $dash = Invoke-WebRequest -Uri "$BaseUrl/Dashboard" -WebSession $sess -UseBasicParsing -TimeoutSec 20
            $entry.Hospital = if ($dash.Content -match [regex]::Escape($chosen.name)) { "OK - working in $($chosen.name)" } else { "FAILED - $($chosen.name) not shown after sign-in" }
        }

        foreach ($r in $u.Routes) {
            $status = 0
            $ok = $false
            $note = ''
            $routeErr = $null
            $resp = $null

            # Opened, or refused because the role may not open it: fine. Sent back to sign in, or an error: a fault.
            $page = Get-Page ($BaseUrl + $r) $sess
            $status = $page.Status
            $note = if ($page.Location) { "-> $($page.Location)" } else { $page.Note }
            $ok = $status -eq 200 -or ($status -in 301, 302, 303, 307, 308 -and $page.Location -notmatch '/Account/Login|PatientPortal/Account/Login|MFA') -or $status -eq 403
            $null = $resp, $routeErr
            $entry.RouteChecks += [ordered]@{
                Route = $r
                Status = $status
                Acceptable = $ok
                Note = $note
            }
        }

        $total = $entry.RouteChecks.Count
        $bad = @($entry.RouteChecks | Where-Object { -not $_.Acceptable })
        $entry.Summary = [ordered]@{
            Total = $total
            FailCount = $bad.Count
            PassCount = ($total - $bad.Count)
        }
    }
    catch {
        $entry.Login = 'FAILED: ' + $_.Exception.Message
    }

    $report.Results += $entry
}

$report | ConvertTo-Json -Depth 8 | Set-Content -Path $OutputPath

$flat = @()
foreach ($r in $report.Results) {
    $fails = if ($r.RouteChecks) { @($r.RouteChecks | Where-Object { -not $_.Acceptable }).Count } else { -1 }
    $flat += [pscustomobject]@{
        User  = $r.User
        Role  = $r.Role
        Login = $r.Login
        Hospital = $r.Hospital
        Total = if ($r.Summary.Total) { $r.Summary.Total } else { 0 }
        Fails = $fails
    }
}

$flat | Format-Table User, Role, Login, Hospital, Total, Fails -AutoSize
Write-Output "RESULT_FILE=$OutputPath"
# Exit code 1 when a sign-in or a page failed, so the script can be used in automated checks.
if ($flat | Where-Object { $_.Login -like 'FAILED*' -or $_.Fails -gt 0 -or $_.Hospital -like 'FAILED*' }) { exit 1 }
