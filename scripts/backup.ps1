param([string]$PgDump = 'C:\Program Files\PostgreSQL\15\bin\pg_dump.exe', [string]$Database = 'partner_portal', [string]$OutputDirectory, [string]$KeyDirectory)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $PgDump)) { throw 'Specify -PgDump with the PostgreSQL executable path.' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) '.local/backups' }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$portalBackupPrefix = 'partner-portal-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
$portalDatabaseDump = Join-Path $OutputDirectory ($portalBackupPrefix + '.dump')
# Authentication comes from PostgreSQL's PGPASSWORD/pgpass mechanism, not command-line arguments.
& $PgDump -w --format=custom --file $portalDatabaseDump --dbname $Database
if ($LASTEXITCODE -ne 0) { throw 'Database backup failed.' }
if ($KeyDirectory) {
    $portalResolvedKeys = (Resolve-Path -LiteralPath $KeyDirectory).Path
    Compress-Archive -LiteralPath $portalResolvedKeys -DestinationPath (Join-Path $OutputDirectory ($portalBackupPrefix + '-keys.zip'))
}
Write-Output "Backup created: $portalDatabaseDump"
if (-not $KeyDirectory) { Write-Output 'Data Protection keys were not included. Back up the configured key directory separately.' }
