param(
    [string]$Project = "Insight.Web/Insight.Web.csproj",
    [string]$BaseUrl = "http://127.0.0.1:5099",
    [int]$StartupTimeoutSeconds = 45
)

$ErrorActionPreference = "Stop"

$healthLiveUrl = "$BaseUrl/health/live"
$healthReadyUrl = "$BaseUrl/health/ready"
$healthDefaultUrl = "$BaseUrl/health"

$env:ASPNETCORE_ENVIRONMENT = "Development"
if ([string]::IsNullOrWhiteSpace($env:Authentication__ApiKey)) {
    $env:Authentication__ApiKey = "ci-health-probe-key"
}

$process = Start-Process -FilePath "dotnet" -ArgumentList @("run", "--no-build", "--project", $Project, "--urls", $BaseUrl) -PassThru -WindowStyle Hidden

try {
    $started = $false
    for ($i = 0; $i -lt $StartupTimeoutSeconds; $i++) {
        Start-Sleep -Seconds 1
        try {
            $response = Invoke-WebRequest -Uri $healthLiveUrl -UseBasicParsing -TimeoutSec 3
            if ($response.StatusCode -eq 200) {
                $started = $true
                break
            }
        } catch {
        }
    }

    if (-not $started) {
        throw "web app did not become ready in $StartupTimeoutSeconds seconds"
    }

    $liveResponse = Invoke-WebRequest -Uri $healthLiveUrl -UseBasicParsing -TimeoutSec 5
    $readyResponse = Invoke-WebRequest -Uri $healthReadyUrl -UseBasicParsing -TimeoutSec 5
    $defaultResponse = Invoke-WebRequest -Uri $healthDefaultUrl -UseBasicParsing -TimeoutSec 5

    if ($liveResponse.StatusCode -ne 200) {
        throw "live probe failed with status $($liveResponse.StatusCode)"
    }

    if ($readyResponse.StatusCode -ne 200) {
        throw "ready probe failed with status $($readyResponse.StatusCode)"
    }

    if ($defaultResponse.StatusCode -ne 200) {
        throw "default health probe failed with status $($defaultResponse.StatusCode)"
    }

    Write-Output "Health probe smoke passed."
}
finally {
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
}
