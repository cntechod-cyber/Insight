param(
    [string]$Project = "Insight.Web/Insight.Web.csproj",
    [string]$BaseUrl = "http://127.0.0.1:5299",
    [int]$WarmupRequests = 2,
    [int]$BurstRequests = 20,
    [int]$RecoveryWaitSeconds = 11,
    [string]$ApiPath = "/api/v1/system/status"
)

$ErrorActionPreference = "Stop"

$env:ASPNETCORE_ENVIRONMENT = "Development"
if ([string]::IsNullOrWhiteSpace($env:Authentication__ApiKey)) {
    $env:Authentication__ApiKey = "perf-rate-limit-key"
}
if ([string]::IsNullOrWhiteSpace($env:GatewayRateLimiting__PermitLimit)) {
    $env:GatewayRateLimiting__PermitLimit = "5"
}
if ([string]::IsNullOrWhiteSpace($env:GatewayRateLimiting__WindowSeconds)) {
    $env:GatewayRateLimiting__WindowSeconds = "10"
}
if ([string]::IsNullOrWhiteSpace($env:GatewayRateLimiting__QueueLimit)) {
    $env:GatewayRateLimiting__QueueLimit = "0"
}

$healthUrl = "$BaseUrl/health/live"
$targetUrl = "$BaseUrl$ApiPath"
$headers = @{ "X-Forwarded-For" = "198.51.100.19" }

$process = Start-Process -FilePath "dotnet" -ArgumentList @("run", "--no-build", "--project", $Project, "--urls", $BaseUrl) -PassThru -WindowStyle Hidden

try {
    $started = $false
    for ($i = 0; $i -lt 45; $i++) {
        Start-Sleep -Seconds 1
        try {
            $probe = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
            if ($probe.StatusCode -eq 200) {
                $started = $true
                break
            }
        } catch {
        }
    }

    if (-not $started) {
        throw "service startup timeout"
    }

    $warmupSuccess = 0
    for ($i = 0; $i -lt $WarmupRequests; $i++) {
        try {
            $response = Invoke-WebRequest -Uri $targetUrl -Headers $headers -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -eq 200) {
                $warmupSuccess++
            }
        } catch {
        }
    }

    $tooMany = 0
    $ok = 0
    for ($i = 0; $i -lt $BurstRequests; $i++) {
        try {
            $response = Invoke-WebRequest -Uri $targetUrl -Headers $headers -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -eq 200) {
                $ok++
            }
            elseif ($response.StatusCode -eq 429) {
                $tooMany++
            }
        } catch {
            if ($_.Exception.Response -and $_.Exception.Response.StatusCode.value__ -eq 429) {
                $tooMany++
            }
        }
    }

    Start-Sleep -Seconds $RecoveryWaitSeconds
    $recoveryStatus = 0
    try {
        $recovery = Invoke-WebRequest -Uri $targetUrl -Headers $headers -UseBasicParsing -TimeoutSec 5
        $recoveryStatus = $recovery.StatusCode
    } catch {
        if ($_.Exception.Response) {
            $recoveryStatus = $_.Exception.Response.StatusCode.value__
        }
    }

    Write-Output "warmup_ok=$warmupSuccess burst_ok=$ok burst_429=$tooMany recovery_status=$recoveryStatus"

    if ($tooMany -le 0) {
        throw "rate limit threshold was not triggered"
    }

    if ($recoveryStatus -ne 200) {
        throw "rate limit did not recover after wait window"
    }
}
finally {
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
}
