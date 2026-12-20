# Starts the application against a COPY of the database, so development and tests never touch live patient data.
# Make the copy first (BACKUP ... WITH COPY_ONLY, then RESTORE under the name given in -Database).
param(
    [string]$Database = "MedyxHMS_Upgrade",
    [string]$Server = ".\SQLEXPRESS",
    [int]$Port = 5600,
    [switch]$NoBuild
)
if ($Database -eq "MedyxHMS") { throw "MedyxHMS is the live database. Use a copy." }
$connection = "Server=$Server;Database=$Database;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true"
$env:ConnectionStrings__DefaultConnection = $connection
$env:ConnectionStrings__MedyxHMSConnection = $connection
$env:ASPNETCORE_ENVIRONMENT = "Development"
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $arguments = @("run", "--project", "MedyxHMS.csproj", "--no-launch-profile")
    if ($NoBuild) { $arguments += "--no-build" }
    & dotnet @arguments -- --urls "http://localhost:$Port"
}
finally { Pop-Location }
