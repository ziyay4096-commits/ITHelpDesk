<#
.SYNOPSIS
    Runs a full DurkarIT smoke test covering APIs and SQL persistence.

.DESCRIPTION
    - Executes Check-All health script.
    - Performs Test-AgentTelemetry (register + heartbeat + performance).
    - Validates telemetry persistence in SQL (PerfMetricIngest, Heartbeatingest, Alerts).
    - Optionally generates a short summary output for CI usage.

.PARAMETER ServiceDeskApi
    Base URL for ServiceDesk API (dashboard endpoint).

.PARAMETER TelemetryApi
    Base URL for Agent Telemetry API.

.PARAMETER ConnectionString
    SQL Server connection string. Defaults to ConnectionStrings__ServiceDesk environment variable.

.PARAMETER ApiKey
    API key for telemetry calls. Defaults to 'local-dev-key'.

.PARAMETER Batch
    Use the batch performance endpoint instead of single sample.

.PARAMETER Quiet
    Suppress verbose output (useful in CI). Exit code still reflects failure.
#>
param(
    [string]$ServiceDeskApi = "http://localhost:5001",
    [string]$TelemetryApi = "http://localhost:5000",
    [string]$ConnectionString = $env:ConnectionStrings__ServiceDesk,
    [string]$ApiKey = "local-dev-key",
    [switch]$Batch,
    [switch]$Quiet
)

$ErrorActionPreference = 'Stop'
$scriptsRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

function Write-Step {
    param([string]$Message)
    if (-not $Quiet) {
        Write-Host $Message -ForegroundColor Cyan
    }
}

if (-not $ConnectionString) {
    throw "Connection string required. Pass -ConnectionString or set ConnectionStrings__ServiceDesk."
}

Write-Step "Running platform health check..."
& "$scriptsRoot\Check-All.ps1" -ServiceDeskApi $ServiceDeskApi -TelemetryApi $TelemetryApi -ConnectionString $ConnectionString | Out-Null

Write-Step "Running telemetry scenario..."
$telemetryResult = & "$scriptsRoot\Test-AgentTelemetry.ps1" -BaseUrl $TelemetryApi -ApiKey $ApiKey -Batch:$Batch -PassThru 2>&1

if ($telemetryResult -is [System.Management.Automation.ErrorRecord]) {
    throw $telemetryResult
}

$kartId = $telemetryResult.KartId
if (-not $kartId) {
    throw "Telemetry script did not return a KartId."
}

function Ensure-SqlModule {
    if (-not (Get-Module -ListAvailable -Name SqlServer)) {
        throw "PowerShell module 'SqlServer' is not installed. Install-Module SqlServer -Scope CurrentUser"
    }

    if (-not (Get-Module -Name SqlServer)) {
        Import-Module SqlServer -ErrorAction Stop | Out-Null
    }
}

Ensure-SqlModule

Write-Step "Validating SQL persistence for KartId $kartId..."
$metricCount = Invoke-Sqlcmd -ConnectionString $ConnectionString -Query @"
SELECT COUNT(*) AS MetricCount
FROM perf.PerfMetricIngest
WHERE KartId = $kartId
  AND TsUtc > DATEADD(MINUTE, -10, SYSUTCDATETIME());
"@

$heartbeatCount = Invoke-Sqlcmd -ConnectionString $ConnectionString -Query @"
SELECT COUNT(*) AS HeartbeatCount
FROM ops.Heartbeatingest
WHERE KartId = $kartId
  AND TsUtc > DATEADD(MINUTE, -10, SYSUTCDATETIME());
"@

$activeAlerts = Invoke-Sqlcmd -ConnectionString $ConnectionString -Query @"
SELECT AgentAlertId, MetricName, MetricValue, Threshold, CreatedUtc, ResolvedUtc
FROM ops.Alerts
WHERE AgentDeviceId = $kartId
ORDER BY CreatedUtc DESC;
"@

$metricCountValue = $metricCount.MetricCount
$heartbeatCountValue = $heartbeatCount.HeartbeatCount

if (-not $Quiet) {
    Write-Host "Metrics persisted: $metricCountValue" -ForegroundColor Green
    Write-Host "Heartbeats persisted: $heartbeatCountValue" -ForegroundColor Green

    if ($activeAlerts) {
        Write-Host "Alerts for KartId $kartId:" -ForegroundColor Yellow
        $activeAlerts | Format-Table
    } else {
        Write-Host "No alerts recorded for KartId $kartId (within retention window)." -ForegroundColor Yellow
    }
}

if ($metricCountValue -lt 2 -and -not $Batch) {
    throw "Expected performance metrics not found for KartId $kartId."
}

if ($heartbeatCountValue -lt 1) {
    throw "Heartbeat record not found for KartId $kartId."
}

if (-not $Quiet) {
    Write-Host "Full telemetry smoke test completed successfully." -ForegroundColor Cyan
}

[pscustomobject]@{
    KartId = $kartId
    Telemetry = $telemetryResult
    Metrics = $metricCountValue
    Heartbeats = $heartbeatCountValue
    Alerts = $activeAlerts
}

