$ErrorActionPreference = 'Stop'

$servicePath = 'C:\Users\Re\source\repos\PharmacyGRA_1\PharmacyGRA_1\drug_search_api_out'
$pythonPath = 'C:\Users\Re\source\repos\PharmacyGRA_1\tmp\service-tests\drug-venv\Scripts\python.exe'
$stdoutPath = 'C:\Users\Re\source\repos\PharmacyGRA_1\tmp\service-tests\drug-service.log'
$stderrPath = 'C:\Users\Re\source\repos\PharmacyGRA_1\tmp\service-tests\drug-service.err.log'

$process = $null
try {
    $process = Start-Process `
        -FilePath $pythonPath `
        -ArgumentList @('-m', 'uvicorn', 'app.main:app', '--host', '127.0.0.1', '--port', '8010') `
        -WorkingDirectory $servicePath `
        -WindowStyle Hidden `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -PassThru

    $health = $null
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        try {
            $health = Invoke-RestMethod 'http://127.0.0.1:8010/health' -TimeoutSec 2
            break
        }
        catch {
            Start-Sleep -Milliseconds 500
        }
    }
    if ($null -eq $health) {
        $details = Get-Content $stderrPath -Raw -ErrorAction SilentlyContinue
        throw "Drug service did not become ready. $details"
    }

    $results = [ordered]@{}
    $results.health = $health
    $results.openapi_status = (Invoke-WebRequest 'http://127.0.0.1:8010/openapi.json' -UseBasicParsing -TimeoutSec 5).StatusCode
    $results.panadol_get = Invoke-RestMethod 'http://127.0.0.1:8010/api/search?q=panadol%20extar&limit=3' -TimeoutSec 10
    $results.augmentin_ar = Invoke-RestMethod 'http://127.0.0.1:8010/api/search?q=%D8%A7%D9%88%D8%AC%D9%85%D9%86%D8%AA%D9%8A%D9%86&limit=3' -TimeoutSec 10
    $results.keyboard = Invoke-RestMethod 'http://127.0.0.1:8010/api/search?q=hsfdvdk&limit=3' -TimeoutSec 10
    $results.random = Invoke-RestMethod 'http://127.0.0.1:8010/api/search?q=xyzxyzxyz&limit=3' -TimeoutSec 10

    $postBody = @{ query = 'aspirin'; limit = 2 } | ConvertTo-Json
    $results.post = Invoke-RestMethod `
        'http://127.0.0.1:8010/api/search' `
        -Method Post `
        -ContentType 'application/json' `
        -Body $postBody `
        -TimeoutSec 10

    try {
        Invoke-WebRequest 'http://127.0.0.1:8010/api/search?q=&limit=21' -UseBasicParsing -TimeoutSec 5 | Out-Null
        $results.validation = 'unexpected-success'
    }
    catch {
        $results.validation = [int]$_.Exception.Response.StatusCode
    }

    $results | ConvertTo-Json -Depth 8
}
finally {
    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
    Write-Output '---STDERR---'
    Get-Content $stderrPath -ErrorAction SilentlyContinue | Select-Object -Last 30
}
