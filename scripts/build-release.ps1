# SPDX-License-Identifier: GPL-3.0-or-later

<#
.SYNOPSIS
Builds a SAVESYS executable and a Sigma .fs distribution, without ROMs or media.
.EXAMPLE
.\scripts\build-release.ps1 -SigmaPath 'D:\tools\Sigma\bin\sigma.exe' -Smoke
.EXAMPLE
.\scripts\build-release.ps1 -SigmaPath sigma -Sign
#>
[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [string]$OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\release'),
    [switch]$Sign,
    [string]$SignToolPath,
    [switch]$Smoke
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$output = [IO.Path]::GetFullPath($OutputDirectory, (Get-Location).Path)
$version = (Get-Content -LiteralPath (Join-Path $root VERSION) -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must contain MAJOR.MINOR.PATCH.' }
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$sigmaDirectory = Split-Path -Parent $sigma
$sigmaLicense = $null
foreach ($candidate in @(
    (Join-Path $sigmaDirectory 'licenses/sigma/LICENSE'),
    (Join-Path $sigmaDirectory LICENSE),
    (Join-Path (Split-Path -Parent $sigmaDirectory) LICENSE),
    (Join-Path (Split-Path -Parent (Split-Path -Parent $sigmaDirectory)) LICENSE)
)) {
    if ((Test-Path -LiteralPath $candidate -PathType Leaf) -and
        (Get-Content -LiteralPath $candidate -TotalCount 1) -eq 'MIT License') {
        $sigmaLicense = $candidate
        break
    }
}
if (-not $sigmaLicense) { throw 'The Sigma MIT LICENSE was not found beside the runtime or its distribution/source root.' }
$sigmaNotices = Join-Path (Split-Path -Parent $sigmaLicense) THIRD_PARTY_NOTICES.md
if (-not (Test-Path -LiteralPath $sigmaNotices -PathType Leaf)) { throw 'The Sigma THIRD_PARTY_NOTICES.md file is missing.' }
. (Join-Path $PSScriptRoot sign.ps1)
$signing = if ($Sign) { Get-PC8001SigningContext -SignToolPath $SignToolPath } else { $null }

foreach ($required in @('pc8001.fs', 'build-app.fs', 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'vendor/sigma/LICENSE',
    'vendor/ym2203/opn.fs', 'vendor/ym2203/README.md',
    'vendor/ym2203/LICENSE-MIT.txt', 'vendor/ym2203/LICENSE-BSD-3-Clause.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $required) -PathType Leaf)) { throw "Missing build input: $required" }
}
foreach ($required in @('SDL3.dll', 'SDL3-LICENSE.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $sigmaDirectory $required) -PathType Leaf)) {
        throw "The Sigma runtime must include $required beside sigma.exe."
    }
}
if ($output.TrimEnd('\', '/') -eq $root.TrimEnd('\', '/')) { throw 'OutputDirectory must not be the repository root.' }
New-Item -ItemType Directory -Path $output -Force | Out-Null
# Do not reuse an old output tree that might contain user ROMs or obsolete source files.
if (@(Get-ChildItem -LiteralPath $output -Force).Count -ne 0) {
    throw 'OutputDirectory must be empty. Choose a new directory; this script does not delete existing files.'
}
$buildRelative = 'build/savesys-' + [Guid]::NewGuid().ToString('N')
$buildDirectory = Join-Path $root $buildRelative
New-Item -ItemType Directory -Path $buildDirectory -Force | Out-Null
$savedRelative = "$buildRelative/PC8001emu.exe"
Push-Location -LiteralPath $root
try {
    # SAVESYS reads a filename token. This relative staging name cannot contain spaces.
    & $sigma build-app.fs -e "SAVESYS $savedRelative BYE" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "SAVESYS failed (exit $LASTEXITCODE)." }
    $saved = Join-Path $root $savedRelative
    if (-not (Test-Path -LiteralPath $saved -PathType Leaf)) { throw 'SAVESYS did not create PC8001emu.exe.' }
    if ($Sign) {
        Assert-PC8001SignedImageSupport -Path $saved -ProbePath (Join-Path $buildDirectory signed-image-probe.exe) -Version $version
    }
    Copy-Item -LiteralPath $saved -Destination (Join-Path $output PC8001emu.exe)
    Copy-Item -LiteralPath $sigma -Destination (Join-Path $output sigma.exe)
    foreach ($name in @('SDL3.dll', 'SDL3-LICENSE.txt')) {
        Copy-Item -LiteralPath (Join-Path $sigmaDirectory $name) -Destination (Join-Path $output $name)
    }
    foreach ($name in @('pc8001.fs', 'build-app.fs', 'VERSION', 'LICENSE', 'README.md', 'THIRD_PARTY_NOTICES.md')) {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination (Join-Path $output $name)
    }
    $sourceGroups = @(
        @{ Directory = 'src'; Filter = '*.fs' },
        @{ Directory = 'src'; Filter = '*.tcl' },
        @{ Directory = 'vendor/sigma'; Filter = '*.fs' },
        @{ Directory = 'vendor/ym2203'; Filter = '*.fs' },
        @{ Directory = 'vendor/ym2203'; Filter = 'README.md' },
        @{ Directory = 'vendor/ym2203'; Filter = 'LICENSE-MIT.txt' },
        @{ Directory = 'vendor/ym2203'; Filter = 'LICENSE-BSD-3-Clause.txt' },
        @{ Directory = 'tests'; Filter = '*.fs' },
        @{ Directory = 'tests'; Filter = '*.py' },
        @{ Directory = 'scripts'; Filter = '*.ps1' },
        @{ Directory = 'scripts'; Filter = '*.fs' },
        @{ Directory = 'installer'; Filter = '*.iss' },
        @{ Directory = 'docs'; Filter = '*.md' },
        @{ Directory = 'docs/patches'; Filter = '*.patch' }
    )
    foreach ($group in $sourceGroups) {
        $sourceDirectory = Join-Path $root $group.Directory
        if (-not (Test-Path -LiteralPath $sourceDirectory -PathType Container)) { continue }
        $destination = Join-Path $output $group.Directory
        New-Item -ItemType Directory -Path $destination -Force | Out-Null
        Get-ChildItem -LiteralPath $sourceDirectory -Filter $group.Filter -File |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $destination $_.Name) }
    }
    Copy-Item -LiteralPath (Join-Path $root vendor/sigma/LICENSE) -Destination (Join-Path $output vendor/sigma/LICENSE)
    # Include only the root Sigma libraries, never its bundled emulator ROMs.
    $includeDirectory = Join-Path $sigmaDirectory include
    if (Test-Path -LiteralPath $includeDirectory -PathType Container) {
        $destination = Join-Path $output include
        New-Item -ItemType Directory -Path $destination -Force | Out-Null
        Get-ChildItem -LiteralPath $includeDirectory -Filter '*.fs' -File |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $destination $_.Name) }
    }
    $sigmaLicenseDirectory = Join-Path $output licenses/sigma
    New-Item -ItemType Directory -Path $sigmaLicenseDirectory -Force | Out-Null
    Copy-Item -LiteralPath $sigmaLicense -Destination (Join-Path $sigmaLicenseDirectory LICENSE)
    Copy-Item -LiteralPath $sigmaNotices -Destination (Join-Path $sigmaLicenseDirectory THIRD_PARTY_NOTICES.md)
    if ($Sign) {
        Invoke-PC8001Sign -Path (Join-Path $output PC8001emu.exe) -Context $signing
        Invoke-PC8001Sign -Path (Join-Path $output sigma.exe) -Context $signing
    }
    if ($Smoke -or $Sign) {
        $foreignDirectory = Join-Path $buildDirectory foreign-cwd
        New-Item -ItemType Directory -Path $foreignDirectory -Force | Out-Null
        Push-Location -LiteralPath $foreignDirectory
        try {
            $helpText = & (Join-Path $output PC8001emu.exe) --help 2>&1
            if ($LASTEXITCODE -ne 0 -or ($helpText -join "`n") -notmatch 'PC8001') { throw 'Standalone --help smoke check failed.' }
            # Sigma 0.15.2 reserves a sole --version before dispatching saved apps.
            $versionText = & (Join-Path $output PC8001emu.exe) --app-version 2>&1
            if ($LASTEXITCODE -ne 0 -or -not ($versionText -join "`n").Contains($version)) { throw 'Standalone --app-version smoke check failed.' }
        }
        finally { Pop-Location }
        Push-Location -LiteralPath $output
        try {
            & (Join-Path $output sigma.exe) pc8001.fs --help | Out-Host
            if ($LASTEXITCODE -ne 0) { throw 'Sigma source --help smoke check failed.' }
        }
        finally { Pop-Location }
        if (@(Get-ChildItem -LiteralPath $output -Directory -Recurse | Where-Object Name -EQ roms).Count) {
            throw 'The distribution unexpectedly contains a ROM directory.'
        }
        Write-Host 'Smoke checks passed: standalone help/version from another directory, Sigma source help, no ROM directory.'
    }
}
finally { Pop-Location }
Write-Output $output
