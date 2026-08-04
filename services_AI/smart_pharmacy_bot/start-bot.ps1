$ErrorActionPreference = "Stop"

$botDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$listener = Get-NetTCPConnection -LocalPort 8000 -State Listen -ErrorAction SilentlyContinue

if ($listener) {
    Write-Host "Smart Pharmacy Bot is already running at http://127.0.0.1:8000" -ForegroundColor Green
    exit 0
}

$venvPython = Join-Path $botDirectory ".venv\Scripts\python.exe"
if (-not (Test-Path -LiteralPath $venvPython)) {
    throw "Python environment is missing. Run: python -m venv .venv; .\.venv\Scripts\python.exe -m pip install -r requirements.txt"
}
$env:KMP_DUPLICATE_LIB_OK = "TRUE"

Push-Location $botDirectory
try {
    Write-Host "Starting Smart Pharmacy Bot..." -ForegroundColor Cyan
    Write-Host "API docs: http://127.0.0.1:8000/docs" -ForegroundColor DarkGray
    & $venvPython -m uvicorn app:app --host 127.0.0.1 --port 8000 --workers 1
}
finally {
    Pop-Location
}
