# Proves that a backup can really be used: restores it under a NEW database name, checks it and compares it with its source.
# It never touches an existing database: the target must not exist, and only the database made here is removed again.
param(
    [Parameter(Mandatory)][string]$BackupFile,
    [string]$Server = ".\SQLEXPRESS",
    [string]$CompareWith = "",
    [string]$FilesArchive = "",
    [switch]$Keep
)
$ErrorActionPreference = "Stop"
$target = "MedyxHMS_RestoreTest_" + (Get-Date -Format "yyyyMMddHHmmss")
$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=master;Integrated Security=True;TrustServerCertificate=True"
$connection.Open()
function Invoke-Query([string]$sql, [hashtable]$values = @{}) {
    $command = $connection.CreateCommand(); $command.CommandText = $sql; $command.CommandTimeout = 3600
    foreach ($k in $values.Keys) { [void]$command.Parameters.AddWithValue($k, $values[$k]) }
    $table = New-Object System.Data.DataTable
    (New-Object System.Data.SqlClient.SqlDataAdapter $command).Fill($table) | Out-Null
    , $table
}
function Get-Counts([string]$database) {
    $result = @{}
    foreach ($row in (Invoke-Query "SELECT s.name + '.' + t.name AS n, SUM(p.rows) AS r FROM [$database].sys.tables t JOIN [$database].sys.schemas s ON s.schema_id = t.schema_id JOIN [$database].sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1) GROUP BY s.name, t.name").Rows) { $result[$row.n] = [long]$row.r }
    $result
}
$made = $false; $watch = [Diagnostics.Stopwatch]::StartNew()
try {
    if ((Invoke-Query "SELECT DB_ID(@n) AS id" @{ "@n" = $target }).Rows[0].id -isnot [DBNull]) { throw "$target exists already." }
    [void](Invoke-Query "RESTORE VERIFYONLY FROM DISK = @f WITH CHECKSUM" @{ "@f" = $BackupFile })
    "PASS  the backup file is complete"
    $folder = (Invoke-Query "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400)) AS p").Rows[0].p
    $moves = @(); $n = 0
    foreach ($file in (Invoke-Query "RESTORE FILELISTONLY FROM DISK = @f" @{ "@f" = $BackupFile }).Rows) {
        $n++; $moves += "MOVE N'$($file.LogicalName.Replace("'", "''"))' TO N'$folder$target`_$n$(if ($file.Type -eq 'L') { '.ldf' } else { '.mdf' })'"
    }
    $made = $true
    [void](Invoke-Query "RESTORE DATABASE [$target] FROM DISK = @f WITH $($moves -join ', '), CHECKSUM" @{ "@f" = $BackupFile })
    "PASS  restored as $target in $([int]$watch.Elapsed.TotalSeconds) s"
    $problems = (Invoke-Query "DBCC CHECKDB ([$target]) WITH NO_INFOMSGS, TABLERESULTS").Rows.Count
    if ($problems -gt 0) { throw "DBCC CHECKDB found $problems problems." }
    "PASS  the restored database has no damage (DBCC CHECKDB)"
    $restored = Get-Counts $target
    "INFO  $($restored.Count) tables, $(($restored.Values | Measure-Object -Sum).Sum) rows"
    foreach ($needed in "dbo.Patients", "dbo.AspNetUsers", "dbo.AuditLogs", "dbo.Settings", "dbo.Bills") { if (-not $restored[$needed]) { throw "$needed is missing or empty." } }
    "PASS  patients, accounts, bills, settings and the audit log are there"
    if ($CompareWith) {
        $source = Get-Counts $CompareWith
        $missing = @($source.Keys | Where-Object { -not $restored.ContainsKey($_) })
        if ($missing.Count) { throw "Tables are missing: $($missing -join ', ')" }
        # The source may have gone on since the backup, so differences are shown and only a loss of a whole table is an error.
        $different = @($source.Keys | Where-Object { $source[$_] -ne $restored[$_] } | Sort-Object)
        "PASS  every table of $CompareWith is there; different number of rows in: $(if ($different.Count) { ($different | ForEach-Object { "$_ ($($restored[$_]) / $($source[$_]) now)" }) -join ', ' } else { 'none' })"
    }
    if ($FilesArchive) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $place = Join-Path ([IO.Path]::GetTempPath()) $target
        try {
            [IO.Compression.ZipFile]::ExtractToDirectory($FilesArchive, $place)
            "PASS  the archive of uploaded files was unpacked: $(@(Get-ChildItem $place -Recurse -File).Count) files"
        } finally { if (Test-Path $place) { Remove-Item $place -Recurse -Force } }
    }
    "Restore test passed in $([int]$watch.Elapsed.TotalSeconds) s."
}
catch { "FAIL  $($_.Exception.Message)"; $failed = $true }
finally {
    if ($made -and -not $Keep) { [void](Invoke-Query "IF DB_ID('$target') IS NOT NULL BEGIN ALTER DATABASE [$target] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$target]; END") }
    $connection.Close()
}
if ($failed) { exit 1 }
