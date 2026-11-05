$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    for ($pass = 1; $pass -le 2; $pass++) {
        & xelatex -interaction=nonstopmode -halt-on-error report.tex
        if ($LASTEXITCODE -ne 0) { throw "Ошибка сборки PDF, проход $pass. См. report.log." }
    }
} finally {
    Pop-Location
}
