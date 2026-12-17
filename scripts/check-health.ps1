param([Parameter(Mandatory)][uri]$BaseUrl)
$ErrorActionPreference = 'Stop'
try {
    $portalHealth = Invoke-RestMethod -Uri ([uri]::new($BaseUrl, '/health')) -TimeoutSec 15
    if ($portalHealth.status -ne 'Healthy') { throw 'Portal readiness is unhealthy.' }
    Write-Output 'Partner Portal: Healthy'
    exit 0
} catch { Write-Output 'Partner Portal: Unhealthy or unreachable'; exit 1 }
