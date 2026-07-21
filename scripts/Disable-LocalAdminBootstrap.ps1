param(
    [string]$Project = "PharmacyGRA_1/PharmacyGRA_1.csproj"
)

$ErrorActionPreference = "Stop"

dotnet user-secrets set --project $Project "AdminAccount:Enabled" "false"
if ($LASTEXITCODE -ne 0) { throw "Failed to disable admin bootstrap." }

dotnet user-secrets remove --project $Project "AdminAccount:Password"
if ($LASTEXITCODE -ne 0) { throw "Failed to remove the bootstrap password." }

Write-Host "Admin bootstrap disabled and its password removed from local secrets."
