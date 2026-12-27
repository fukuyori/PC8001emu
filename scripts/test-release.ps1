# SPDX-License-Identifier: GPL-3.0-or-later

<#
.SYNOPSIS
Verify a staged release against this checkout, then exercise its own runtime and sources.
.PARAMETER ReleaseDirectory
Release folder created by build-release.ps1 or the release stage of build-installer.ps1.
.PARAMETER RomDirectory
Optional user ROM folder. Enables all six model/mode startup checks; ROMs are never copied.
.PARAMETER Window
Also run each model/mode in a real window with PCM. Requires RomDirectory.
.PARAMETER ReportPath
Optional JSON destination for the file checks and startup results.
.EXAMPLE
.\scripts\test-release.ps1 -ReleaseDirectory dist\release -RomDirectory roms\system -Window -ReportPath .work\release-check.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ReleaseDirectory,
    [string]$RomDirectory,
    [switch]$Window,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$release = (Resolve-Path -LiteralPath $ReleaseDirectory).Path
if ($Window -and -not $RomDirectory) { throw '-Window requires -RomDirectory.' }
$roms = if ($RomDirectory) { (Resolve-Path -LiteralPath $RomDirectory).Path } else { $null }
$script:checks = 0
function Assert-Release([bool]$Condition, [string]$Message) {
    $script:checks++
    if (-not $Condition) { throw $Message }
}
function Invoke-Release([string]$Program, [string[]]$Arguments) {
    $lines = @(& $Program @Arguments 2>&1)
    if ($LASTEXITCODE -ne 0) { throw "Release command failed: $Program $($Arguments -join ' ')`n$($lines -join "`n")" }
    $script:checks++
    return ($lines -join "`n").Trim()
}
foreach ($directory in @('roms', '.work', '.git', 'build', 'dist')) {
    Assert-Release (-not (Test-Path -LiteralPath (Join-Path $release $directory))) "Unexpected release directory: $directory"
}
$forbidden = @(Get-ChildItem -LiteralPath $release -File -Recurse | Where-Object {
    $_.Extension.ToLowerInvariant() -in @('.rom', '.d88', '.t88', '.cmt', '.wav', '.pcm', '.bin')
})
Assert-Release ($forbidden.Count -eq 0) 'ROM/media/audio data was found in the release.'
# Compare the delivered source closure and full notices to the checkout, not only file names.
$expected = @('pc8001.fs', 'build-app.fs', 'VERSION', 'LICENSE', 'README.md', 'THIRD_PARTY_NOTICES.md',
    'vendor/sigma/LICENSE', 'vendor/ym2203/README.md', 'vendor/ym2203/LICENSE-MIT.txt',
    'vendor/ym2203/LICENSE-BSD-3-Clause.txt')
foreach ($group in @(
    @('src', '*.fs'), @('src', '*.tcl'), @('vendor/sigma', '*.fs'), @('vendor/ym2203', '*.fs'),
    @('tests', '*.fs'), @('tests', '*.py'), @('scripts', '*.ps1'), @('scripts', '*.fs'),
    @('docs', '*.md'), @('docs/patches', '*.patch'), @('installer', '*.iss')
)) {
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $root $group[0]) -Filter $group[1] -File) {
        $expected += Join-Path $group[0] $file.Name
    }
}
foreach ($relative in $expected) {
    $delivered = Join-Path $release $relative
    Assert-Release (Test-Path -LiteralPath $delivered -PathType Leaf) "Missing release input: $relative"
    Assert-Release ((Get-FileHash -LiteralPath $delivered).Hash -eq
        (Get-FileHash -LiteralPath (Join-Path $root $relative)).Hash) "Changed release input: $relative"
}
$runtime = Join-Path $release sigma.exe
$app = Join-Path $release PC8001emu.exe
$sigmaNotice = Get-Content -LiteralPath (Join-Path $release 'licenses/sigma/THIRD_PARTY_NOTICES.md') -Raw
Assert-Release ($sigmaNotice.Contains('## ymfm') -and $sigmaNotice.Contains('BSD 3-Clause License') -and
    $sigmaNotice.Contains('Copyright (c) 2021, Aaron Giles')) 'The native ymfm notice and license are missing.'
$foreign = Join-Path $root ('.work/release-cwd-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $foreign -Force | Out-Null
$starts = @()
Push-Location -LiteralPath $foreign
try {
    $savedHelp = Invoke-Release $app @('--help')
    $sourceHelp = Invoke-Release $runtime @((Join-Path $release pc8001.fs), '--help')
    Assert-Release ($savedHelp -ceq $sourceHelp) 'Source and saved application help differ.'
    $version = (Get-Content -LiteralPath (Join-Path $root VERSION) -Raw).Trim()
    foreach ($command in @(@($app), @($runtime, (Join-Path $release pc8001.fs)))) {
        $baseArgs = @($command | Select-Object -Skip 1)
        $actual = Invoke-Release $command[0] ($baseArgs + @('--app-version'))
        Assert-Release ($actual -ceq "PC8001emu $version") 'Release application version mismatch.'
        if ($roms) {
            foreach ($config in @(@('8001','n'), @('8001mk2','n'), @('8001mk2','n80'),
                @('8001mk2sr','n'), @('8001mk2sr','n80'), @('8001mk2sr','n80sr'))) {
                $options = @('--model', $config[0], '--mode', $config[1], '--rom-dir', $roms, '--no-disk')
                $text = Invoke-Release $command[0] ($baseArgs + $options + @('--headless','--frames','120'))
                Assert-Release ($text -match 'PC8001emu: 120 frames; CPU T-states [1-9][0-9]*') 'Headless startup did not complete.'
                $starts += [pscustomobject]@{Entry=(Split-Path $command[0] -Leaf); Model=$config[0]; Mode=$config[1]; RequestedFrames=120; Window=$false; ExitCode=0}
                if ($Window) {
                    $text = Invoke-Release $command[0] ($baseArgs + $options + @('--frames','180'))
                    # Normal window startup has no frame summary; --frames bounds its run.
                    Assert-Release ($text -notmatch 'Audio unavailable') "Window PCM was unavailable: $text"
                    $starts += [pscustomobject]@{Entry=(Split-Path $command[0] -Leaf); Model=$config[0]; Mode=$config[1]; RequestedFrames=180; Window=$true; ExitCode=0}
                }
            }
        }
    }
} finally { Pop-Location }
Push-Location -LiteralPath $release
try {
    # These execute delivered includes, detecting absent dependency files without any ROM.
    foreach ($test in @('app', 'sr-opn', 'sr-opn-native')) {
        $text = Invoke-Release $runtime @("tests/$test.fs")
        Assert-Release ($text -match '[,;]\s+0 failures\b') "Packaged $test regression did not pass: $text"
    }
} finally { Pop-Location }
$report = [ordered]@{ReleaseDirectory=$release; Checks=$script:checks; SourceFiles=$expected.Count;
    NoROMs=$true; HelpIdentical=$true; Startups=$starts; InstallerExecuted=$false}
if ($ReportPath) { $report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ReportPath -Encoding utf8 }
Write-Output "Release checks passed: $($script:checks) checks; $($starts.Count) startup runs."
