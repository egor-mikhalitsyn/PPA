param([string]$Psql = 'C:\Program Files\PostgreSQL\15\bin\psql.exe', [switch]$Isolated, [string[]]$TestFiles = @())
$ErrorActionPreference = 'Stop'
$portalRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'dev-shell.ps1')
if (-not (Test-Path -LiteralPath $Psql)) { throw 'Specify -Psql with the PostgreSQL psql executable path.' }
# psql uses normal PGHOST/PGPORT/PGUSER/PGPASSWORD configuration, never a production connection.
$portalTestDatabase = 'partner_portal_e2e_' + [Guid]::NewGuid().ToString('N')
$portalVariables = @('ConnectionStrings__DefaultConnection','DevelopmentSeed__AdminPassword','DevelopmentSeed__PartnerPassword','DevelopmentSeed__ExampleContent','PORTAL_E2E_PASSWORD','PORTAL_E2E_TEST_DIR','PORTAL_API_URL','PORTAL_FRONTEND_PORT','PORTAL_E2E_API_ASSEMBLY')
$portalPrevious = @{}
foreach ($portalVariable in $portalVariables) { $portalPrevious[$portalVariable] = [Environment]::GetEnvironmentVariable($portalVariable) }
$portalCreated = $false
$portalTestFolder = $null
$portalUserName = if ($env:PGUSER) { $env:PGUSER } else { 'postgres' }
try {
    if ($Isolated) {
        $env:PORTAL_API_URL = 'http://localhost:5081'
        $env:PORTAL_FRONTEND_PORT = '5174'
        $portalOutput = (Join-Path $portalRoot '.local/e2e-build').TrimEnd('\','/')
        $env:PORTAL_E2E_API_ASSEMBLY = (Join-Path $portalOutput 'PartnerPortal.Api.dll') -replace '\\', '/'
    }
    "CREATE DATABASE $portalTestDatabase;" | & $Psql -w -U $portalUserName -v ON_ERROR_STOP=1 -d postgres
    if ($LASTEXITCODE -ne 0) { throw 'Could not create an isolated E2E database.' }
    $portalCreated = $true
    $portalHostName = if ($env:PGHOST) { $env:PGHOST } else { 'localhost' }
    $portalPort = if ($env:PGPORT) { $env:PGPORT } else { '5432' }
    $env:ConnectionStrings__DefaultConnection = "Host=$portalHostName;Port=$portalPort;Database=$portalTestDatabase;Username=$portalUserName"
    if ($env:PGPASSWORD) { $env:ConnectionStrings__DefaultConnection += ";Password=$env:PGPASSWORD" }
    $env:PORTAL_E2E_PASSWORD = 'E2e-' + [Guid]::NewGuid().ToString('N') + '!'
    $env:DevelopmentSeed__AdminPassword = $env:PORTAL_E2E_PASSWORD
    $env:DevelopmentSeed__PartnerPassword = $env:PORTAL_E2E_PASSWORD
    $env:DevelopmentSeed__ExampleContent = 'true'
    # OneDrive cloud files are reported as symlinks by Node and skipped by Playwright.
    # Run copies from a normal temporary directory while keeping original source files.
    $portalTestFolder = Join-Path ([System.IO.Path]::GetTempPath()) ('partner-portal-e2e-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $portalTestFolder | Out-Null
    $portalPlaywrightImport = ((Join-Path $portalRoot 'frontend/node_modules/@playwright/test/index.js') -replace '\\', '/') | ConvertTo-Json -Compress
    foreach ($portalTestFile in Get-ChildItem -LiteralPath (Join-Path $portalRoot 'frontend/e2e') -File) {
        $portalTestContent = (Get-Content -LiteralPath $portalTestFile.FullName -Raw -Encoding UTF8).Replace("from '@playwright/test'", "from $portalPlaywrightImport")
        Set-Content -LiteralPath (Join-Path $portalTestFolder $portalTestFile.Name) -Value $portalTestContent -Encoding UTF8
    }
    $env:PORTAL_E2E_TEST_DIR = $portalTestFolder
    Push-Location $portalRoot
    try {
        if ($Isolated) { dotnet build PartnerPortal.sln --no-restore "-p:OutputPath=$portalOutput" }
        else { dotnet build PartnerPortal.sln --no-restore }
        if ($LASTEXITCODE -ne 0) { throw 'Backend build failed.' }
    } finally { Pop-Location }
    Push-Location (Join-Path $portalRoot 'frontend')
    try {
        # Windows PowerShell treats native stderr warnings as errors when redirected.
        $ErrorActionPreference = 'Continue'
        npm.cmd run build
        $portalFrontendBuildExit = $LASTEXITCODE
        if ($portalFrontendBuildExit -ne 0) { $ErrorActionPreference = 'Stop'; throw 'Frontend build failed.' }
        npm.cmd run test:e2e -- @TestFiles
        $portalE2eExit = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        if ($portalE2eExit -ne 0) { throw 'Frontend E2E checks failed.' }
    } finally { $ErrorActionPreference = 'Stop'; Pop-Location }
} finally {
    if ($portalCreated) {
        if ($portalTestDatabase -notmatch '^partner_portal_e2e_[a-f0-9]{32}$') { throw 'Refusing to drop an unexpected database.' }
        "DROP DATABASE IF EXISTS $portalTestDatabase WITH (FORCE);" | & $Psql -w -U $portalUserName -v ON_ERROR_STOP=1 -d postgres
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Temporary E2E database cleanup failed.' }
    }
    foreach ($portalVariable in $portalVariables) { [Environment]::SetEnvironmentVariable($portalVariable, $portalPrevious[$portalVariable]) }
    if ($portalTestFolder) {
        # Delete only the copied files and empty directory; no recursive filesystem deletion.
        foreach ($portalCopiedFile in Get-ChildItem -LiteralPath $portalTestFolder -File) { Remove-Item -LiteralPath $portalCopiedFile.FullName }
        Remove-Item -LiteralPath $portalTestFolder
    }
}
