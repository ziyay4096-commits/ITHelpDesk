param(
    [Parameter(Mandatory = $true)]
    [string]$ConnectionString,

    [Parameter()]
    [switch]$MachineScope
)

<#
.SYNOPSIS
Sets the ConnectionStrings__ServiceDesk environment variable for on-prem deployments.

.DESCRIPTION
Updates the ConnectionStrings__ServiceDesk environment variable so that both
ITHelpDesk.ServiceDesk.Api and ITHelpDesk.AgentTelemetry.Api can read the SQL Server
connection string at runtime.

.PARAMETER ConnectionString
The full SQL Server connection string to store.

.PARAMETER MachineScope
When specified, writes the environment variable at the machine level. Otherwise,
only the current user scope is updated.

.EXAMPLE
.\Set-ServiceDeskConnectionString.ps1 -ConnectionString "Server=SQL01;Database=ITHelpDeskDB;User Id=svc;Password=******;"

.EXAMPLE
.\Set-ServiceDeskConnectionString.ps1 -ConnectionString "Server=SQL01;Database=ITHelpDeskDB;Integrated Security=True;TrustServerCertificate=True;" -MachineScope
#>

Write-Host "Setting ConnectionStrings__ServiceDesk..." -ForegroundColor Cyan

if ($MachineScope) {
    setx ConnectionStrings__ServiceDesk $ConnectionString /M | Out-Null
    Write-Host "Machine-level environment variable updated. Please restart any running services to pick up the change." -ForegroundColor Green
} else {
    setx ConnectionStrings__ServiceDesk $ConnectionString | Out-Null
    Write-Host "User-level environment variable updated. Sign out/in or restart shells to use the new value." -ForegroundColor Green
}

