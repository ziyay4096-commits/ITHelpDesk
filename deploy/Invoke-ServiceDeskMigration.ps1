param(
    [string]$Configuration = "Release",
    [string]$Framework = "net10.0",
    [string]$ProjectRoot = "..\src",
    [switch]$NoBuild
)

<#
.SYNOPSIS
Runs Entity Framework Core migrations for the ServiceDesk database.

.DESCRIPTION
Invokes `dotnet ef database update` using the ServiceDesk.Infrastructure project and
the ServiceDesk.Api startup project. Ensures dotnet-ef is available and forwards
common build parameters for on-prem automation.

.PARAMETER Configuration
The build configuration to use (default: Release).

.PARAMETER Framework
Target framework to build for (default: net10.0).

.PARAMETER ProjectRoot
Relative path to the source directory containing the projects.

.PARAMETER NoBuild
Skips building before running migrations.

.NOTES
Requires `dotnet-ef` to be installed (`dotnet tool install --global dotnet-ef`).
ConnectionStrings__ServiceDesk must be set in the environment prior to execution.
#>

$infraProject = Join-Path $ProjectRoot "ITHelpDesk.ServiceDesk.Infrastructure\ITHelpDesk.ServiceDesk.Infrastructure.csproj"
$apiProject   = Join-Path $ProjectRoot "ITHelpDesk.ServiceDesk.Api\ITHelpDesk.ServiceDesk.Api.csproj"

if (-not (Test-Path $infraProject) -or -not (Test-Path $apiProject)) {
    throw "Unable to locate project files. Ensure ProjectRoot is correct."
}

$efTool = (Get-Command dotnet-ef -ErrorAction SilentlyContinue)
if (-not $efTool) {
    throw "dotnet-ef not found. Install with: dotnet tool install --global dotnet-ef"
}

$arguments = @(
    "ef", "database", "update",
    "--project", $infraProject,
    "--startup-project", $apiProject,
    "--configuration", $Configuration,
    "--framework", $Framework
)

if ($NoBuild) {
    $arguments += "--no-build"
}

Write-Host "Running EF Core migrations..." -ForegroundColor Cyan
dotnet $arguments

