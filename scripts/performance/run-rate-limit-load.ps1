param(
    [string]$Project = "Insight.Web/Insight.Web.csproj",
    [string]$BaseUrl = "http://127.0.0.1:5299",
    [int]$WarmupRequests = 2,
    [int]$BurstRequests = 20,
    [int]$RecoveryWaitSeconds = 11,
    [string]$ApiPath = "/api/v1/system/status",
    [int]$BaselineP95Ms = 300,
    [int]$BaselineP99Ms = 800,
    [double]$MinSuccessRatePercent = 10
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

function Get-PercentileValue {
    param(
        [double[]]$Values,
        [double]$Percentile
    )

    if ($null -eq $Values -or $Values.Count -eq 0) {
        return 0
    }

    $sorted = $Values | Sort-Object
    $rank = [Math]::Ceiling(($Percentile / 100.0) * $sorted.Count)
    if ($rank -lt 1) {
        $rank = 1
    }

    if ($rank -gt $sorted.Count) {
        $rank = $sorted.Count
    }

    return [Math]::Round($sorted[$rank - 1], 2)
}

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
    $latencyMs = New-Object System.Collections.Generic.List[double]
    for ($i = 0; $i -lt $BurstRequests; $i++) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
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
        } finally {
            $sw.Stop()
            $latencyMs.Add($sw.Elapsed.TotalMilliseconds)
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

    $p95 = Get-PercentileValue -Values $latencyMs.ToArray() -Percentile 95
    $p99 = Get-PercentileValue -Values $latencyMs.ToArray() -Percentile 99
    $successRate = if ($BurstRequests -le 0) { 0 } else { [Math]::Round(($ok / $BurstRequests) * 100, 2) }

    Write-Output "warmup_ok=$warmupSuccess burst_ok=$ok burst_429=$tooMany recovery_status=$recoveryStatus p95_ms=$p95 p99_ms=$p99 success_rate_percent=$successRate"

    if ($tooMany -le 0) {
        throw "rate limit threshold was not triggered"
    }

    if ($recoveryStatus -ne 200) {
        throw "rate limit did not recover after wait window"
    }

    if ($p95 -gt $BaselineP95Ms) {
        throw "p95 latency baseline exceeded: $p95 ms > $BaselineP95Ms ms"
    }

    if ($p99 -gt $BaselineP99Ms) {
        throw "p99 latency baseline exceeded: $p99 ms > $BaselineP99Ms ms"
    }

    if ($successRate -lt $MinSuccessRatePercent) {
        throw "success rate baseline not met: $successRate% < $MinSuccessRatePercent%"
    }
}
finally {
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
}
