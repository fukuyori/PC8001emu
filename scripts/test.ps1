[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [switch]$Window,
    [switch]$NativeOpn
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$tests = @('cpu', 'core', 'model', 'video', 'video-mask', 'mk2', 'mk2-video', 'mk2-expansion', 'mk2-dma', 'keyboard', 'sound', 'sr-opn', 'sr-opn-equivalence', 'tape', 'tape-rom', 'wav', 'wav-rom', 'expansion', 'disk', 'disk-menu', 'wait', 'rtc', 'dma', 'host', 'integration', 'app')
$tests += @('sr-memory', 'sr-alu', 'sr-board', 'sr-video', 'sr-video-oracle', 'sr-irq')
if ($NativeOpn) {
    $tests += @('sr-opn-native', 'sr-opn-native-fifo', 'sr-opn-native-boundaries', 'sr-opn-native-compare', 'sr-audio-machine', 'sr-audio-host')
}
$modelRoms = @('n80v110.rom', 'font.rom', 'pc8001mk2/n80_2.rom',
    'pc8001mk2sr/n80_2sr.rom', 'pc8001mk2sr/n80_3.rom',
    'pc8001mk2sr/font80sr.rom', 'pc8001mk2sr/fonthira.rom')
$missingModelRoms = @($modelRoms | Where-Object {
    -not (Test-Path -LiteralPath (Join-Path $root "roms/system/$_") -PathType Leaf)
})
if ($missingModelRoms.Count -eq 0) {
    $tests += @('model-rom', 'sr-graphics-rom', 'sr-integration-rom', 'sr-transfer-rom')
    if ($NativeOpn) { $tests += 'sr-audio-rom' }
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
if ($Window -and $missingModelRoms.Count -eq 0) { $tests += 'sr-window' }
if ($Window -and $NativeOpn -and $missingModelRoms.Count -eq 0) { $tests += 'sr-native-window' }
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Path '.work' -Force | Out-Null
    foreach ($test in $tests) {
        if ($test -eq 'sr-video-oracle') {
            & python 'tests/generate-sr-video-fixtures.py'
            if ($LASTEXITCODE -ne 0) { throw 'SR video fixture generation failed' }
        }
        if ($test -eq 'wav') {
            & python 'tests/generate-wav-fixtures.py'
            if ($LASTEXITCODE -ne 0) { throw 'WAV fixture generation failed' }
        }
        Write-Host "Testing $test"
        & $sigma "tests/$test.fs"
        if ($LASTEXITCODE -ne 0) { throw "$test failed (exit $LASTEXITCODE)" }
    }
    if ($NativeOpn) {
        $quitOutput = @('INCLUDE tests/sr-opn-native-quit.fs', 'AFTER-QUIT') | & $sigma
        $quitExit = $LASTEXITCODE
        $quitOutput | Out-Host
        if ($quitExit -ne 0 -or ($quitOutput -join "`n") -notmatch 'native QUIT: 7 checks; 0 failures') {
            throw 'Native OPN QUIT persistence failed'
        }
        & $sigma 'tests/sr-opn-native-image.fs' -e 'SAVESYS .work/sr-opn-native-image.exe BYE'
        if ($LASTEXITCODE -ne 0) { throw 'Native OPN image save failed' }
        & (Join-Path $root '.work/sr-opn-native-image.exe')
        if ($LASTEXITCODE -ne 0) { throw 'Native OPN image restore failed' }
        & $sigma 'tests/sr-audio-image.fs' -e 'SAVESYS .work/sr-audio-app-image.exe BYE'
        if ($LASTEXITCODE -ne 0) { throw 'SR audio application image save failed' }
        & (Join-Path $root '.work/sr-audio-app-image.exe')
        if ($LASTEXITCODE -ne 0) { throw 'SR audio application image restore failed' }
    }
}
finally {
    Pop-Location
}
