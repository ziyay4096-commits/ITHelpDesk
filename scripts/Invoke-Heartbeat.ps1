param(
    [long]$KartId,
    [string]$BaseUrl = "http://localhost:5000",
    [string]$ApiKey = "local-dev-key"
)

$headers = @{ 'X-Api-Key' = $ApiKey }
$payload = [PSCustomObject]@{
    kartId = $KartId
    timestampUtc = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json

try {
    Invoke-WebRequest -Uri "$BaseUrl/api/telemetry/heartbeat" -Method Post -Headers $headers -Body $payload -ContentType 'application/json'
    Write-Host "Heartbeat success" -ForegroundColor Green
}
catch {
    $response = $_.Exception.Response
    if ($response) {
        $reader = New-Object System.IO.StreamReader($response.GetResponseStream())
        $body = $reader.ReadToEnd()
        Write-Host "Heartbeat failed:" -ForegroundColor Red
        Write-Host $body
    }
    else {
        Write-Error $_
    }
}
