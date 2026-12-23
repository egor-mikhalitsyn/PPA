param([switch]$SkipModels)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not $SkipModels) {
        & python -X utf8 build_models.py
        if ($LASTEXITCODE -ne 0) { throw 'Ошибка генерации диаграмм. См. manifest.json.' }
    }
    for ($pass = 1; $pass -le 3; $pass++) {
        & xelatex -interaction=nonstopmode -halt-on-error report.tex
        if ($LASTEXITCODE -ne 0) { throw "Ошибка сборки отчёта, проход $pass. См. report.log." }
    }
    # Windows PowerShell otherwise turns the first stderr line into a terminating
    # NativeCommandError and hides the actual Python traceback in redirected builds.
    $taskPreviousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & python -X utf8 verify_report.py --finalize 1> checks/verify-build.stdout.log 2> checks/verify-build.stderr.log
        $taskVerifyExit = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $taskPreviousPreference
    }
    Get-Content -LiteralPath checks/verify-build.stdout.log
    if ($taskVerifyExit -ne 0) {
        Get-Content -LiteralPath checks/verify-build.stderr.log
        throw 'Проверка отчёта не пройдена. См. checks/validation.json и checks/verify-build.stderr.log.'
    }
} finally {
    Pop-Location
}
