param([Parameter(Mandatory)][string]$BackupFile, [string]$PostgresBin = 'C:\Program Files\PostgreSQL\15\bin')
$ErrorActionPreference = 'Stop'
$portalBackup = (Resolve-Path -LiteralPath $BackupFile).Path
$portalRestoreDatabase = 'partner_portal_restore_' + [Guid]::NewGuid().ToString('N')
$portalPsql = Join-Path $PostgresBin 'psql.exe'
$portalRestore = Join-Path $PostgresBin 'pg_restore.exe'
$portalCreated = $false
try {
    "CREATE DATABASE $portalRestoreDatabase;" | & $portalPsql -w -d postgres -v ON_ERROR_STOP=1
    if ($LASTEXITCODE -ne 0) { throw 'Could not create an isolated restore database.' }
    $portalCreated = $true
    & $portalRestore -w --exit-on-error --no-owner --dbname $portalRestoreDatabase $portalBackup
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    & $portalPsql -w -d $portalRestoreDatabase -v ON_ERROR_STOP=1 -c 'SELECT count(*) AS applied_migrations FROM "__EFMigrationsHistory";'
    if ($LASTEXITCODE -ne 0) { throw 'The restored portal schema could not be verified.' }
    Write-Output 'Database restore verified in a disposable database. Token decryption additionally requires the matching Data Protection keys.'
} finally {
    if ($portalCreated -and $portalRestoreDatabase -match '^partner_portal_restore_[a-f0-9]{32}$') {
        "DROP DATABASE $portalRestoreDatabase WITH (FORCE);" | & $portalPsql -w -d postgres -v ON_ERROR_STOP=1
        if ($LASTEXITCODE -ne 0) { throw 'Could not remove the disposable restore database.' }
    }
}
