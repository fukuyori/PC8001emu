[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [switch]$Window
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$tests = @('cpu', 'core', 'model', 'video', 'video-mask', 'mk2', 'mk2-video', 'mk2-expansion', 'mk2-dma', 'keyboard', 'sound', 'sr-opn', 'sr-opn-equivalence', 'tape', 'tape-rom', 'wav', 'wav-rom', 'expansion', 'disk', 'disk-menu', 'wait', 'rtc', 'dma', 'host', 'integration', 'app')
$modelRoms = @('n80v110.rom', 'font.rom', 'pc8001mk2/n80_2.rom',
    'pc8001mk2sr/n80_2sr.rom', 'pc8001mk2sr/n80_3.rom',
    'pc8001mk2sr/font80sr.rom', 'pc8001mk2sr/fonthira.rom')
$missingModelRoms = @($modelRoms | Where-Object {
    -not (Test-Path -LiteralPath (Join-Path $root "roms/system/$_") -PathType Leaf)
})
if ($missingModelRoms.Count -eq 0) {
    $tests += 'model-rom'
} else {
    Write-Host ('Model ROM loader verification requires: ' + ($missingModelRoms -join ', '))
}
$hasMk2Roms = (Test-Path -LiteralPath (Join-Path $root 'roms/system/pc8001mk2/n80_2.rom')) -and
    (Test-Path -LiteralPath (Join-Path $root 'roms/system/font.rom'))
if ($hasMk2Roms) {
    $tests += @('mk2-rom', 'mk2-graphics-rom')
}
if ((Test-Path -LiteralPath (Join-Path $root 'roms/system/disk.rom')) -and
    (Test-Path -LiteralPath (Join-Path $root 'roms/system/mk2fr_disk.rom'))) {
    $tests += 'disk-rom'
}
if ($Window) { $tests += @('window', 'disk-menu-window') }
if ($Window -and $hasMk2Roms) { $tests += 'mk2-window' }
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
