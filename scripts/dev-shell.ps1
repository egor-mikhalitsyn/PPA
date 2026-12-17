# Dot-source from the project root: . .\scripts\dev-shell.ps1
# Keep SDK sentinels and NuGet caches inside the workspace in restricted environments.
$portalRoot = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $portalRoot '.local\dotnet'
$env:NUGET_PACKAGES = Join-Path $portalRoot '.local\nuget'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
