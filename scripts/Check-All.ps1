param(
    [string]$ServiceDeskApi = "http://localhost:5001",
    [string]$TelemetryApi = "http://localhost:5000",
    [string]$ConnectionString = $env:ConnectionStrings__ServiceDesk,
    [string]$DbQuery = "SELECT TOP (1) name FROM sys.tables"
)

Write-Host "=== DurkarIT Platform Health Check ===" -ForegroundColor Cyan

function Write-Result {
    param([string]$Message, [bool]$Success)
    if ($Success) { Write-Host "[OK] $Message" -ForegroundColor Green }
    else { Write-Host "[FAIL] $Message" -ForegroundColor Red }
}

function Invoke-Check {
    param([string]$Name, [ScriptBlock]$Action)
    try {
        & $Action
        Write-Result $Name $true
    }
    catch {
        Write-Result "$Name - $($_.Exception.Message)" $false
    }
}

function Ensure-SqlServerModule {
    if (-not (Get-Module -ListAvailable -Name SqlServer)) {
        Write-Host "[INFO] SqlServer module not found. Installing for current user..." -ForegroundColor Yellow
        $repo = Get-PSRepository -Name PSGallery
        if ($repo.InstallationPolicy -ne "Trusted") {
            Set-PSRepository -Name PSGallery -InstallationPolicy Trusted -ErrorAction Stop
        }
        Install-Module SqlServer -Scope CurrentUser -Force -AllowClobber -ErrorAction Stop
    }

    if (-not (Get-Module -Name SqlServer)) {
        Import-Module SqlServer -ErrorAction Stop | Out-Null
    }
}

Invoke-Check "ServiceDesk API" { Invoke-RestMethod -Method Get -Uri "$ServiceDeskApi/api/dashboard" -TimeoutSec 10 | Out-Null }
Invoke-Check "Telemetry API" { Invoke-RestMethod -Method Get -Uri "$TelemetryApi/health" -TimeoutSec 10 | Out-Null }

if (-not $ConnectionString) {
    Write-Host "[WARN] Connection string missing; skipping DB check" -ForegroundColor Yellow
} else {
    Ensure-SqlServerModule
    Invoke-Check "Database connectivity" { Invoke-Sqlcmd -ConnectionString $ConnectionString -Query $DbQuery | Out-Null }
}

Invoke-Check "Pending migrations" {
    dotnet ef migrations list `
        --project src/ITHelpDesk.ServiceDesk.Infrastructure/ITHelpDesk.ServiceDesk.Infrastructure.csproj `
        --startup-project src/ITHelpDesk.ServiceDesk.Api/ITHelpDesk.ServiceDesk.Api.csproj `
        --connection $ConnectionString | Out-Null
}

Write-Host "Health check complete" -ForegroundColor Cyan
