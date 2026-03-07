param(
    [string]$Path = "TestResults",
    [string[]]$Include = @("*.trx", "*.log", "*.txt")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $Path)) {
    Write-Output "Skip sensitive scan: path not found -> $Path"
    exit 0
}

$patterns = @(
    '(?i)\b(adminkey|apikey|licensekey|recoverytoken|hardwarefingerprint)\b\s*[:=]\s*(?!\*{6})[^\s<",;]+',
    '(?i)\bX-Auth-Key\b\s*[:=]\s*(?!\*{6})[^\s<",;]+'
)

$files = Get-ChildItem -Path $Path -Recurse -File | Where-Object {
    $name = $_.Name
    foreach ($glob in $Include) {
        if ($name -like $glob) {
            return $true
        }
    }
    return $false
}

$matched = @()
foreach ($file in $files) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($pattern in $patterns) {
        if ($content -match $pattern) {
            $matched += $file.FullName
            break
        }
    }
}

if ($matched.Count -gt 0) {
    Write-Error ("Sensitive plain text detected in files:`n" + ($matched | Sort-Object -Unique | Out-String))
    exit 1
}

Write-Output "Sensitive scan passed."
