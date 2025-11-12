<#
.SYNOPSIS
    Executes routine cleanup tasks for DurkarIT telemetry data.

.DESCRIPTION
    - Archives agent logs via ops.usp_ArchiveAgentLogs.
    - Truncates old heartbeat and performance metric rows based on retention windows.
    - Optionally records execution details into ops.CleanupLog.

.PARAMETER ConnectionString
    SQL Server connection string. Defaults to ConnectionStrings__ServiceDesk environment variable.

.PARAMETER LogRetentionDays
    Number of days to retain agent logs before archiving. Defaults to 30.

.PARAMETER MetricRetentionDays
    Number of days to retain performance metrics. Defaults to 14.

.PARAMETER HeartbeatRetentionDays
    Number of days to retain heartbeat entries. Defaults to 14.

.PARAMETER RecordCleanupLog
    When set, inserts an entry into ops.CleanupLog summarising the run.
#>
param(
    [string]$ConnectionString = $env:ConnectionStrings__ServiceDesk,
    [int]$LogRetentionDays = 30,
    [int]$MetricRetentionDays = 14,
    [int]$HeartbeatRetentionDays = 14,
    [switch]$RecordCleanupLog
)

if (-not $ConnectionString) {
    throw "Connection string not provided. Pass -ConnectionString or set ConnectionStrings__ServiceDesk."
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

$startUtc = Get-Date -AsUTC
Write-Host "=== Cleanup started @ $startUtc ===" -ForegroundColor Cyan

function Invoke-NonQuery {
    param(
        [string]$Query,
        [hashtable]$Parameters = @{}
    )
    Invoke-Sqlcmd -ConnectionString $ConnectionString -Query $Query -QueryTimeout 0 -Variables $Parameters | Out-Null
}

function Invoke-Scalar {
    param(
        [string]$Query,
        [hashtable]$Parameters = @{}
    )
    return (Invoke-Sqlcmd -ConnectionString $ConnectionString -Query $Query -Variables $Parameters | Select-Object -First 1).Column1
}

Write-Host "Archiving agent logs older than $LogRetentionDays day(s)..." -ForegroundColor Yellow
Invoke-NonQuery -Query "EXEC ops.usp_ArchiveAgentLogs @RetainDays = $( $LogRetentionDays )"

$metricCutoff = (Get-Date -AsUTC).AddDays(-$MetricRetentionDays)
$heartbeatCutoff = (Get-Date -AsUTC).AddDays(-$HeartbeatRetentionDays)

Write-Host "Pruning perf.PerfMetricIngest older than $MetricRetentionDays day(s)..." -ForegroundColor Yellow
$metricsDeleted = Invoke-Scalar -Query @"
DECLARE @Cut DATETIME2 = CAST('$( $metricCutoff.ToString("O") )' AS DATETIME2);
WITH Removed AS (
    DELETE FROM perf.PerfMetricIngest
    OUTPUT 1
    WHERE TsUtc < @Cut
)
SELECT COUNT(*) AS Column1 FROM Removed;
"@

Write-Host "Removed $metricsDeleted metric row(s)." -ForegroundColor Green

Write-Host "Pruning ops.Heartbeatingest older than $HeartbeatRetentionDays day(s)..." -ForegroundColor Yellow
$heartbeatsDeleted = Invoke-Scalar -Query @"
DECLARE @Cut DATETIME2 = CAST('$( $heartbeatCutoff.ToString("O") )' AS DATETIME2);
WITH Removed AS (
    DELETE FROM ops.Heartbeatingest
    OUTPUT 1
    WHERE TsUtc < @Cut
)
SELECT COUNT(*) AS Column1 FROM Removed;
"@

Write-Host "Removed $heartbeatsDeleted heartbeat row(s)." -ForegroundColor Green

if ($RecordCleanupLog) {
    $endUtc = Get-Date -AsUTC
    $details = @{
        LogRetain  = $LogRetentionDays
        MetricCut  = $metricCutoff.ToString("O")
        MetricsRemoved = $metricsDeleted
        HeartbeatCut = $heartbeatCutoff.ToString("O")
        HeartbeatsRemoved = $heartbeatsDeleted
    } | ConvertTo-Json -Depth 3

    Write-Host "Recording cleanup summary..." -ForegroundColor Yellow
    Invoke-NonQuery -Query @"
INSERT INTO ops.CleanupLog (TaskName, StartedUtc, CompletedUtc, RecordsAffected, Status, Details)
VALUES
(
    'TelemetryRetention',
    CAST('$( $startUtc.ToString("O") )' AS DATETIME2),
    CAST('$( (Get-Date -AsUTC).ToString("O") )' AS DATETIME2),
    $( ($metricsDeleted + $heartbeatsDeleted) ),
    'Success',
    '$( $details.Replace("'", "''") )'
);
"@
}

Write-Host "=== Cleanup completed ===" -ForegroundColor Cyan

