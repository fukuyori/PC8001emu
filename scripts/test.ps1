[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [switch]$Window
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$tests = @('cpu', 'core', 'video', 'keyboard', 'sound', 'tape', 'tape-rom', 'wav', 'wav-rom', 'expansion', 'disk', 'disk-menu', 'wait', 'rtc', 'dma', 'host', 'integration', 'app')
if ((Test-Path -LiteralPath (Join-Path $root 'roms/system/disk.rom')) -and
    (Test-Path -LiteralPath (Join-Path $root 'roms/system/mk2fr_disk.rom'))) {
    $tests += 'disk-rom'
}
if ($Window) { $tests += @('window', 'disk-menu-window') }
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Path '.work' -Force | Out-Null
    foreach ($test in $tests) {
        if ($test -eq 'wav') {
            & python 'tests/generate-wav-fixtures.py'
            if ($LASTEXITCODE -ne 0) { throw 'WAV fixture generation failed' }
        }
        Write-Host "Testing $test"
        & $sigma "tests/$test.fs"
        if ($LASTEXITCODE -ne 0) { throw "$test failed (exit $LASTEXITCODE)" }
    }
}
finally {
    Pop-Location
}
