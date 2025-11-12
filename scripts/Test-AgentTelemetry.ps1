param(
    [string]$BaseUrl = "http://localhost:5000",
    [string]$ApiKey = "local-dev-key",
    [switch]$Batch,
    [switch]$PassThru
)

if (-not $BaseUrl.EndsWith('/')) {
    $BaseUrl += '/'
}

$summary = [ordered]@{
    BaseUrl = $BaseUrl.TrimEnd('/')
    ApiKeyProvided = [bool]$ApiKey
    UsedBatchEndpoint = [bool]$Batch
    KartId = $null
    HeartbeatAccepted = $false
    PerformanceAccepted = $false
    Policy = $null
}

function Invoke-AgentApi {
    param(
        [Parameter(Mandatory = $true)][string]$Method,
        [Parameter(Mandatory = $true)][string]$Path,
        [object]$Body
    )

    $headers = @{}
    if ($ApiKey) {
        $headers['X-Api-Key'] = $ApiKey
    }

    $uri = "$BaseUrl$Path"
    if ($Body) {
        $json = $Body | ConvertTo-Json -Depth 6
        return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers -Body $json -ContentType 'application/json'
    }

    return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers
}

Write-Host "Registering agent..." -ForegroundColor Cyan
$registration = @{
    hostname       = "agent-$( [guid]::NewGuid().ToString('N').Substring(0,8) )"
    agentVersion   = "1.0.0"
    environment    = "Diagnostics"
    machineName    = $env:COMPUTERNAME
    operatingSystem = [System.Runtime.InteropServices.RuntimeInformation]::OSDescription
    operatingUser  = $env:USERNAME
    ipAddress      = $null
    macAddress     = $null
}

try {
    $registerResponse = Invoke-AgentApi -Method Post -Path 'api/telemetry/register' -Body $registration
} catch {
    Write-Error "Registration failed: $($_.Exception.Message)"
    return
}

$kartId = $registerResponse.kartId
$summary.KartId = $kartId
Write-Host "Registered KartId: $kartId" -ForegroundColor Green

Write-Host "Sending heartbeat..." -ForegroundColor Cyan
$heartbeatBody = @{
    kartId = $kartId
    timestampUtc = (Get-Date).ToUniversalTime().ToString("o")
}
try {
    Invoke-AgentApi -Method Post -Path 'api/telemetry/heartbeat' -Body $heartbeatBody | Out-Null
    Write-Host "Heartbeat accepted" -ForegroundColor Green
    $summary.HeartbeatAccepted = $true
} catch {
    Write-Warning "Heartbeat failed: $($_.Exception.Message)"
}

$sample = @{
    kartId = $kartId
    timestampUtc = (Get-Date).ToUniversalTime().ToString("o")
    cpuPercent = 52.5
    ramPercent = 61.2
    metrics = @{ DiskPercent = 70; TempCelsius = 55 }
}

if ($Batch) {
    Write-Host "Sending performance batch..." -ForegroundColor Cyan
    $batchBody = @{ samples = @($sample) }
    try {
        Invoke-AgentApi -Method Post -Path 'api/telemetry/performance/batch' -Body $batchBody | Out-Null
        Write-Host "Batch accepted" -ForegroundColor Green
        $summary.PerformanceAccepted = $true
    } catch {
        Write-Warning "Batch failed: $($_.Exception.Message)"
    }
} else {
    Write-Host "Sending single performance sample..." -ForegroundColor Cyan
    try {
        Invoke-AgentApi -Method Post -Path 'api/telemetry/performance' -Body $sample | Out-Null
        Write-Host "Sample accepted" -ForegroundColor Green
        $summary.PerformanceAccepted = $true
    } catch {
        Write-Warning "Sample failed: $($_.Exception.Message)"
    }
}

Write-Host "Fetching current policy..." -ForegroundColor Cyan
try {
    $policy = Invoke-AgentApi -Method Get -Path "api/telemetry/policy/$kartId"
    $summary.Policy = $policy
    $policy | ConvertTo-Json -Depth 4
} catch {
    Write-Warning "Policy lookup failed: $($_.Exception.Message)"
}

if ($PassThru) {
    [pscustomobject]$summary
}
