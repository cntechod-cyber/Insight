param(
    [string]$Environment = "Development",
    [string]$ConnectionString = "",
    [string]$StartupProject = "Insight.Web/Insight.Web.csproj",
    [string]$Project = "Insight.Infrastructure/Insight.Infrastructure.csproj",
    [string]$Context = "AppDbContext"
)

$ErrorActionPreference = "Stop"

$arguments = @(
    "ef",
    "database",
    "update",
    "--project", $Project,
    "--startup-project", $StartupProject,
    "--context", $Context
)

if (-not [string]::IsNullOrWhiteSpace($ConnectionString)) {
    $arguments += @("--connection", $ConnectionString)
}

$env:ASPNETCORE_ENVIRONMENT = $Environment
dotnet @arguments
