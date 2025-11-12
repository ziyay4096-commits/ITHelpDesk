param(
    [string]$ServiceDeskApi = "http://localhost:5001",
    [string]$TelemetryApi = "http://localhost:5000",
    [string]$ConnectionString = $env:ConnectionStrings__ServiceDesk,
    [string]$ApiKey = "local-dev-key",
    [switch]$Batch
)

try {
    $root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
    $result = & "$root\Test-API-Full.ps1" -ServiceDeskApi $ServiceDeskApi -TelemetryApi $TelemetryApi -ConnectionString $ConnectionString -ApiKey $ApiKey -Batch:$Batch -Quiet
    $result | ConvertTo-Json -Depth 4
    exit 0
} catch {
    Write-Error $_
    exit 1
}

