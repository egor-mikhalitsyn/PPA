param([ValidateRange(1,3)][int]$Passes = 3)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & python -X utf8 build_mockups.py
    if ($LASTEXITCODE -ne 0) { throw 'Не удалось создать макеты.' }
    for ($pass = 1; $pass -le $Passes; $pass++) {
        & xelatex -interaction=nonstopmode -halt-on-error report.tex
        if ($LASTEXITCODE -ne 0) { throw "Ошибка сборки PDF, проход $pass. См. report.log." }
    }
    & python -X utf8 verify_report.py --finalize
    if ($LASTEXITCODE -ne 0) { throw 'Проверка итогового отчёта не пройдена. См. checks/validation.json.' }
} finally {
    Pop-Location
}
