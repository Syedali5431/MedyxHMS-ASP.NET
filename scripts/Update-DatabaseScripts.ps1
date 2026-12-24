<#
  Brings New-Database.sql and New-Database-Empty.sql up to the tables that the program creates itself.
  Developers run it after a change of the clinical model. It reads two scratch databases and never changes a database.

    1. Deploy the present New-Database.sql, StoredProcedures_Reports.sql and CreateIndexes.sql under two new names (see README.md, "Another database name").
    2. Start the program once with the first one. It adds the missing tables.
    3. .\Update-DatabaseScripts.ps1 -Complete <first> -Present <second>
    4. .\Validate-DatabaseDeployment.ps1 -Full -AllScripts      and the same with -Empty

  -Compare <database> lists the differences between a database and -Complete, and writes no file.
#>
param(
    [Parameter(Mandatory)][string]$Complete,
    [string]$Present,
    [string]$Compare,
    [string]$Server = ".\SQLEXPRESS"
)
$ErrorActionPreference = "Stop"
function Read-Rows([string]$Database, [string]$Sql) {
    $c = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True"
    $t = New-Object System.Data.DataTable
    try { (New-Object System.Data.SqlClient.SqlDataAdapter $Sql, $c).Fill($t) | Out-Null } finally { $c.Dispose() }
    foreach ($r in $t.Rows) { $r }
}
$type = "TYPE_NAME(c.user_type_id) + CASE WHEN TYPE_NAME(c.user_type_id) IN ('nvarchar','nchar') THEN IIF(c.max_length = -1, '(max)', CONCAT('(', c.max_length / 2, ')')) WHEN TYPE_NAME(c.user_type_id) IN ('varchar','char','varbinary','binary') THEN IIF(c.max_length = -1, '(max)', CONCAT('(', c.max_length, ')')) WHEN TYPE_NAME(c.user_type_id) IN ('decimal','numeric') THEN CONCAT('(', c.precision, ', ', c.scale, ')') WHEN TYPE_NAME(c.user_type_id) IN ('datetime2','time','datetimeoffset') AND c.scale <> 7 THEN CONCAT('(', c.scale, ')') ELSE '' END"
$columns = "SELECT t.name AS T, c.name AS C, $type AS Ty, c.is_nullable AS N, c.is_identity AS I, ISNULL(d.definition, '') AS D, ISNULL(d.name, '') AS DN, ISNULL((SELECT TOP 1 OBJECT_NAME(f.referenced_object_id) FROM sys.foreign_key_columns f WHERE f.parent_object_id = c.object_id AND f.parent_column_id = c.column_id AND OBJECT_NAME(f.referenced_object_id) IN ('AspNetUsers', 'Staff', 'AspNetRoles')), '') AS R, c.is_computed AS Co FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id LEFT JOIN sys.default_constraints d ON d.object_id = c.default_object_id ORDER BY t.name, c.column_id"
$indexes = "SELECT t.name AS T, i.name AS X, i.is_primary_key AS P, i.is_unique AS U, i.type_desc AS K, ISNULL(i.filter_definition, '') AS F, (SELECT STRING_AGG(CONCAT('[', COL_NAME(k.object_id, k.column_id), ']', IIF(k.is_descending_key = 1, ' DESC', '')), ', ') WITHIN GROUP (ORDER BY k.key_ordinal) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0) AS Keys, ISNULL((SELECT STRING_AGG(CONCAT('[', COL_NAME(k.object_id, k.column_id), ']'), ', ') WITHIN GROUP (ORDER BY k.index_column_id) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 1), '') AS Inc FROM sys.tables t JOIN sys.indexes i ON i.object_id = t.object_id WHERE i.type > 0 ORDER BY t.name, i.name"
$keys = "SELECT OBJECT_NAME(f.parent_object_id) AS T, f.name AS X, OBJECT_NAME(f.referenced_object_id) AS RT, f.delete_referential_action_desc AS Del, (SELECT STRING_AGG(CONCAT('[', COL_NAME(k.parent_object_id, k.parent_column_id), ']'), ', ') WITHIN GROUP (ORDER BY k.constraint_column_id) FROM sys.foreign_key_columns k WHERE k.constraint_object_id = f.object_id) AS Cols, (SELECT STRING_AGG(CONCAT('[', COL_NAME(k.referenced_object_id, k.referenced_column_id), ']'), ', ') WITHIN GROUP (ORDER BY k.constraint_column_id) FROM sys.foreign_key_columns k WHERE k.constraint_object_id = f.object_id) AS RCols FROM sys.foreign_keys f ORDER BY 1, 2"

if ($Compare) {
    # Names of keys and constraints are left out: some are made by SQL Server and differ in every database.
    $sign = { param($db)
        Read-Rows $db $columns | ForEach-Object { "column $($_.T).$($_.C) $($_.Ty) null=$($_.N) identity=$($_.I) default=$($_.D)" }
        Read-Rows $db $indexes | ForEach-Object { "index $($_.T) ($($_.Keys)) include($($_.Inc)) where$($_.F) unique=$($_.U) primary=$($_.P)" }
        Read-Rows $db $keys | ForEach-Object { "key $($_.T) $($_.Cols) -> $($_.RT) $($_.RCols) $($_.Del)" } }
    $difference = @(Compare-Object @(& $sign $Complete) @(& $sign $Compare))
    $difference | ForEach-Object { "$(if ($_.SideIndicator -eq '<=') { 'only in ' + $Complete } else { 'only in ' + $Compare }): $($_.InputObject)" }
    "$($difference.Count) differences"
    exit [int]($difference.Count -gt 0)
}
if (-not $Present) { throw "Name the database of the present script with -Present." }

$q = { param($s) "N'" + "$s".Replace("'", "''") + "'" }
$known = @{}; Read-Rows $Present $columns | ForEach-Object { $known["$($_.T)"] = 1; $known["$($_.T).$($_.C)"] = 1 }
$knownX = @{}; Read-Rows $Present $indexes | ForEach-Object { $knownX["$($_.T).$($_.X)"] = 1 }
$knownK = @{}; Read-Rows $Present $keys | ForEach-Object { $knownK["$($_.T).$($_.X)"] = 1 }
$cols = Read-Rows $Complete $columns; $idx = Read-Rows $Complete $indexes; $fks = Read-Rows $Complete $keys
if ($cols | Where-Object { $_.Co -and -not $known["$($_.T).$($_.C)"] }) { throw "A computed column needs to be written by hand." }
$define = { param($c)
    $t = switch ("$($c.R)") { 'AspNetUsers' { '{{UserId}}' } 'Staff' { '{{StaffId}}' } 'AspNetRoles' { '{{RoleId}}' } default { "$($c.Ty)" } }
    "[$($c.C)] $t$(if ($c.I) { ' IDENTITY(1, 1)' })$(if ($c.N) { ' NULL' } else { ' NOT NULL' })$(if ($c.D) { " CONSTRAINT [$($c.DN)] DEFAULT $($c.D)" })" }
$out = New-Object System.Text.StringBuilder; $line = { param($s) [void]$out.Append($s + "`r`n") }
$newTables = $cols | ForEach-Object { "$($_.T)" } | Select-Object -Unique | Where-Object { -not $known[$_] }
foreach ($t in $newTables) {
    $parts = @($cols | Where-Object { $_.T -eq $t } | ForEach-Object { "        " + (& $define $_) })
    $pk = $idx | Where-Object { $_.T -eq $t -and $_.P } | Select-Object -First 1
    if ($pk) { $parts += "        CONSTRAINT [$($pk.X)] PRIMARY KEY $($pk.K) ($($pk.Keys))" }
    $create = "CREATE TABLE [dbo].[$t] (`r`n" + ($parts -join ",`r`n") + "`r`n    );"
    & $line "IF OBJECT_ID(N'[dbo].[$t]', N'U') IS NULL`r`nBEGIN`r`n    EXEC #ExecWithKeyTypes @Sql = $(& $q $create);`r`n    PRINT N'Created table $t';`r`nEND;`r`nGO`r`n"
}
$n = 0; foreach ($c in $cols | Where-Object { $known["$($_.T)"] -and -not $known["$($_.T).$($_.C)"] }) { $n++; & $line "EXEC #EnsureColumn $(& $q $c.T), $(& $q $c.C), $(& $q "ALTER TABLE [dbo].[$($c.T)] ADD $(& $define $c);");" }
if ($n) { & $line "GO" }
$i = 0; foreach ($x in $idx | Where-Object { -not $_.P -and -not $knownX["$($_.T).$($_.X)"] }) {
    $i++; $plain = "$($x.Keys)" -replace '\[|\]| DESC', '' -replace ', ', ','
    $ddl = "CREATE $(if ($x.U) { 'UNIQUE ' })INDEX [$($x.X)] ON [dbo].[$($x.T)] ($($x.Keys))$(if ($x.Inc) { " INCLUDE ($($x.Inc))" })$(if ($x.F) { " WHERE $($x.F)" });"
    & $line "EXEC #EnsureIndex $(& $q $x.T), $(& $q $x.X), $(& $q $plain), $(& $q $ddl), $([int]$x.U)$(if ($x.F) { ", $(& $q $x.F)" });"
}
& $line "GO"
$k = 0; foreach ($f in $fks | Where-Object { -not $knownK["$($_.T).$($_.X)"] }) {
    $k++; $single = "$($f.Cols)" -notmatch ','; $name = { param($s) if ($single) { & $q ("$s".Trim('[', ']')) } else { 'NULL' } }
    $rule = if ($f.Del -eq 'NO_ACTION') { '' } else { ' ON DELETE ' + "$($f.Del)".Replace('_', ' ') }
    & $line "EXEC #EnsureForeignKey $(& $q $f.T), $(& $q $f.X), $(& $name $f.Cols), $(& $q $f.RT), $(& $name $f.RCols), $(& $q "FOREIGN KEY ($($f.Cols)) REFERENCES [dbo].[$($f.RT)] ($($f.RCols))$rule");"
}
& $line "GO"

$begin = "/* === Tables the program also creates itself. Made by Update-DatabaseScripts.ps1 === */"; $end = "/* === End of the part made by Update-DatabaseScripts.ps1 === */"
foreach ($file in 'New-Database.sql', 'New-Database-Empty.sql') {
    $path = Join-Path $PSScriptRoot $file; $text = [IO.File]::ReadAllText($path)
    # A second run adds to the part of the first one.
    if ($text.Contains($end)) { $text = $text.Replace($end, $out.ToString() + $end) }
    else {
        $views = $text.IndexOf("CREATE OR ALTER"); if ($views -lt 0) { throw "$file has no views to put the tables before." }
        $text = $text.Insert($views, "$begin`r`n$($out.ToString())$end`r`n`r`n")
    }
    [IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($true)))
}
"$(@($newTables).Count) tables, $n columns, $i indexes, $k foreign keys added to both scripts"
