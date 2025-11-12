$ErrorActionPreference = 'Stop'
$ticketBody = [ordered]@{
    title = 'VPN erisim sorunu'
    description = 'Kullanici VPN''e baglanamiyor'
    requesterId = 1001
    ownerTeamId = 5
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri 'http://localhost:5001/api/tickets' -Body $ticketBody -ContentType 'application/json'
