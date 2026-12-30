<#
.SYNOPSIS
Run the emulator regression tests using an installed Sigma runtime.
.PARAMETER SigmaPath
Sigma executable name or path. Defaults to sigma on PATH.
.PARAMETER Window
Include native window and PCM device tests.
.PARAMETER MediaUI
Test the F11 Tk selector and its native-window integration. Requires Tcl/Tk.
.PARAMETER NativeOpn
Include native YM2203 integration tests. Requires a compatible Sigma runtime.
.PARAMETER Media
Include mkII/SR CMT, T88, WAV and Disk BASIC roundtrips using local ROMs and
BASIC system disks. Requires NativeOpn. Writes generated media only to .work.
.PARAMETER Games
Include the selected Mario Bros. Special T88 and Mappy D88 compatibility tests.
Requires NativeOpn, local machine ROMs and the user-supplied game media.
.EXAMPLE
.\scripts\test.ps1 -Window -NativeOpn -Media
#>
[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [switch]$Window,
    [switch]$MediaUI,
    [switch]$NativeOpn,
    [switch]$Media,
    [switch]$Games
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$tests = @('cpu', 'core', 'model', 'video', 'video-mask', 'mk2', 'mk2-video', 'mk2-expansion', 'mk2-dma', 'keyboard', 'sound', 'sr-opn', 'sr-opn-equivalence', 'tape', 'tape-rom', 'wav', 'wav-rom', 'expansion', 'disk', 'sd', 'disk-menu', 'wait', 'rtc', 'dma', 'host', 'integration', 'app')
$tests += @('boot-script', 'gamepad', 'sr-memory', 'sr-alu', 'sr-board', 'sr-video', 'sr-video-oracle', 'sr-irq')
if ($NativeOpn) {
    $tests += @('sr-opn-native', 'sr-opn-native-fifo', 'sr-opn-native-boundaries', 'sr-opn-native-compare', 'sr-audio-machine', 'sr-audio-host', 'mk2-sr-peripherals')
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
if ($Media) {
    if (-not $NativeOpn) { throw '-Media requires -NativeOpn and a Sigma runtime with native YM2203 support.' }
    $mediaFiles = @(
        'roms/system/disk.rom', 'roms/system/mk2fr_disk.rom',
        'roms/games/BASIC/PC-8001/N-BASIC System Disk PC-8034-2W.d88',
        'roms/games/BASIC/PC-8001mkII/N80-BASIC System Disk.d88',
        'roms/games/BASIC/PC-8001mkIISR/N80SR-BASIC System Disk PC-8037SR.d88'
    )
    $missingMedia = @($mediaFiles | Where-Object {
        -not (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf)
    })
    if ($missingModelRoms.Count -gt 0 -or $missingMedia.Count -gt 0) {
        throw ('Media tests require local ROMs and BASIC system disks: ' +
            (($missingModelRoms + $missingMedia) -join ', '))
    }
    $tests += @('disk-basic', 'mk2-sr-tape', 'mk2-sr-wav', 'mk2-sr-disk')
}
if ($Games) {
    if (-not $NativeOpn) { throw '-Games requires -NativeOpn and a Sigma runtime with native YM2203 support.' }
    $selectedMarioMedia = 'roms/games/1984/PC-8001mkII/Mario Bros. Special (1984)(Hudson Soft).t88'
    $selectedGameFiles = @(
        'roms/system/disk.rom', $selectedMarioMedia,
        'roms/games/1986/PC-8001mkIISR/Mappy (1986)(Dempa).d88'
    )
    $missingGames = @($selectedGameFiles | Where-Object {
        -not (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf)
    })
    if ($missingModelRoms.Count -gt 0 -or $missingGames.Count -gt 0) {
        throw ('Selected game tests require local ROMs and private media: ' +
            (($missingModelRoms + $missingGames) -join ', '))
    }
    $tests += @('mario-special', 'mappy')
}
if ($Window) { $tests += @('window', 'disk-menu-window', 'tape-fast-rom') }
if ($MediaUI) { $tests += @('media-ui', 'pad-ui', 'media-window') }
if ($Window -and $hasMk2Roms) { $tests += 'mk2-window' }
if ($Window -and $missingModelRoms.Count -eq 0) { $tests += 'sr-window' }
if ($Window -and $NativeOpn -and $missingModelRoms.Count -eq 0) { $tests += 'sr-native-window' }
Push-Location -LiteralPath $root
try {
    New-Item -ItemType Directory -Path '.work' -Force | Out-Null
    foreach ($test in $tests) {
        if ($test -eq 'mk2-sr-wav') {
            foreach ($configuration in @('mk2-n', 'mk2-n80', 'sr-n', 'sr-n80', 'sr-sr')) {
                & python 'tests/generate-wav-fixtures.py' --cmt ".work/$configuration-tape.cmt" --output ".work/$configuration-tape.wav"
                if ($LASTEXITCODE -ne 0) { throw "WAV encoding failed for $configuration" }
            }
        }
        if ($test -eq 'sr-video-oracle') {
            & python 'tests/generate-sr-video-fixtures.py'
            if ($LASTEXITCODE -ne 0) { throw 'SR video fixture generation failed' }
        }
        if ($test -eq 'wav') {
            & python 'tests/generate-wav-fixtures.py'
            if ($LASTEXITCODE -ne 0) { throw 'WAV fixture generation failed' }
        }
        Write-Host "Testing $test"
        $testArguments = @("tests/$test.fs")
        if ($test -eq 'mario-special') { $testArguments += (Join-Path $root $selectedMarioMedia) }
        & $sigma @testArguments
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
