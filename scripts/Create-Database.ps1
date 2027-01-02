# Creates a NEW database under any name with the scripts of this folder. An existing database is never touched.
#   .\Create-Database.ps1 -Database MedyxHMS_Test -DemoData
#   .\Create-Database.ps1 -Database MedyxHMS_Show -DemoData -ClinicalDemo     (also fills the clinical and ward modules)
# Do not rename the database with "replace all" in New-Database.sql: the product name of the licence is the same word.
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z][A-Za-z0-9_-]{0,99}$')][string]$Database,
    [string]$Server = ".\SQLEXPRESS",
    [switch]$Empty,
    [switch]$DemoData,
    [switch]$ClinicalDemo
)
$ErrorActionPreference = "Stop"
if ($ClinicalDemo -and -not $DemoData) { throw "-ClinicalDemo needs -DemoData: its records belong to the demo patients." }
if ($Empty -and $DemoData) { throw "Demo data needs the baseline data. Leave out -Empty." }
function Invoke-File([string]$File, [string]$In) {
    $output = & sqlcmd -S $Server -E -C -I -b -d $In -i $File
    if ($LASTEXITCODE -ne 0) { $output | Select-Object -Last 5; throw "$(Split-Path $File -Leaf) failed." }
    $output | Where-Object { $_ -match '^Note:' }
    "$(Split-Path $File -Leaf): done"
}
$exists = & sqlcmd -S $Server -E -C -b -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = N'$Database'"
if ($LASTEXITCODE -ne 0) { throw "SQL Server $Server does not answer." }
if ("$exists".Trim() -ne '0') { throw "The database $Database exists already. Choose another name." }
$name = if ($Empty) { "New-Database-Empty.sql" } else { "New-Database.sql" }
$text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot $name))
$text = $text.Replace("IF DB_ID(N'MedyxHMS') IS NULL", "IF DB_ID(N'$Database') IS NULL").Replace("CREATE DATABASE [MedyxHMS]", "CREATE DATABASE [$Database]").Replace("USE [MedyxHMS]", "USE [$Database]")
$temporary = Join-Path $env:TEMP "medyx-create-$([guid]::NewGuid().ToString('N')).sql"
try {
    [IO.File]::WriteAllText($temporary, $text, (New-Object Text.UTF8Encoding($true)))
    Invoke-File $temporary "master"
} finally { Remove-Item $temporary -ErrorAction SilentlyContinue }
$rest = @("StoredProcedures_Reports.sql", "CreateIndexes.sql"); if ($DemoData) { $rest += "SeedDemoData.sql" }; if ($ClinicalDemo) { $rest += "SeedDemoData-Clinical.sql" }; if ($DemoData) { $rest += "SeedDemoData-Reports.sql" }
foreach ($f in $rest) { Invoke-File (Join-Path $PSScriptRoot $f) $Database }
"Database $Database is ready. Start a test copy with: .\Start-TestCopy.ps1 -Database $Database"
