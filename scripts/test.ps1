[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [switch]$Window
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$tests = @('cpu', 'core', 'video', 'keyboard', 'sound', 'tape', 'tape-rom', 'disk', 'wait', 'rtc', 'dma', 'host', 'integration')
if ($Window) { $tests += 'window' }
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Path '.work' -Force | Out-Null
    foreach ($test in $tests) {
        Write-Host "Testing $test"
        & $sigma "tests/$test.fs"
        if ($LASTEXITCODE -ne 0) { throw "$test failed (exit $LASTEXITCODE)" }
    }
}
finally {
    Pop-Location
}
