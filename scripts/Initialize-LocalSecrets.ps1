param(
    [string]$Project = "PharmacyGRA_1/PharmacyGRA_1.csproj"
)

$ErrorActionPreference = "Stop"

function Read-RequiredValue([string]$Prompt) {
    do {
        $value = Read-Host $Prompt
    } while ([string]::IsNullOrWhiteSpace($value))

    return $value.Trim()
}

function Read-RequiredSecret([string]$Prompt) {
    $secureValue = Read-Host $Prompt -AsSecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureValue)
    try {
        $plainValue = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
        if ([string]::IsNullOrWhiteSpace($plainValue)) {
            throw "$Prompt cannot be empty."
        }

        return $plainValue
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

$googleApiKey = Read-RequiredSecret "New restricted Google Places API key"
$adminEmail = Read-RequiredValue "Local admin email"
$adminFullName = Read-RequiredValue "Local admin full name"
$adminPassword = Read-RequiredSecret "Strong local admin password"

$jwtBytes = [byte[]]::new(64)
[Security.Cryptography.RandomNumberGenerator]::Fill($jwtBytes)
$jwtSecret = [Convert]::ToBase64String($jwtBytes)

$configuration = [ordered]@{
    "Jwt:SecretKey" = $jwtSecret
    "GooglePlaces:ApiKey" = $googleApiKey
    "AdminAccount:Enabled" = "true"
    "AdminAccount:Email" = $adminEmail
    "AdminAccount:FullName" = $adminFullName
    "AdminAccount:Password" = $adminPassword
}

$configuration | ConvertTo-Json -Compress | dotnet user-secrets set --project $Project
if ($LASTEXITCODE -ne 0) {
    throw "Failed to store local secrets."
}

$googleApiKey = $null
$adminPassword = $null
$jwtSecret = $null
$configuration = $null

Write-Host "Local secrets configured. Run the API once to create the admin account."
Write-Host "After the first successful startup, run scripts/Disable-LocalAdminBootstrap.ps1."
