# SPDX-License-Identifier: GPL-3.0-or-later

<#
.SYNOPSIS
Builds an Inno Setup installer. -Sign signs the app, setup and uninstaller.
.EXAMPLE
.\scripts\build-installer.ps1 -SigmaPath sigma -Sign
#>
[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [string]$OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\installer'),
    [string]$IsccPath = 'ISCC.exe',
    [string]$SignToolPath,
    [switch]$Sign,
    [switch]$Smoke
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$version = (Get-Content -LiteralPath (Join-Path $root VERSION) -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must contain MAJOR.MINOR.PATCH.' }
. (Join-Path $PSScriptRoot sign.ps1)
$signing = if ($Sign) { Get-PC8001SigningContext -SignToolPath $SignToolPath } else { $null }
$compiler = Get-Command $IsccPath -CommandType Application -ErrorAction SilentlyContinue
if (-not $compiler -and $IsccPath -eq 'ISCC.exe') {
    foreach ($programFiles in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
        if (-not $programFiles) { continue }
        $candidate = Join-Path $programFiles 'Inno Setup 6\ISCC.exe'
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $compiler = Get-Command $candidate -CommandType Application; break }
    }
}
if (-not $compiler) { throw 'ISCC.exe was not found. Install Inno Setup 6 or pass -IsccPath.' }
$output = [IO.Path]::GetFullPath($OutputDirectory, (Get-Location).Path)
New-Item -ItemType Directory -Path $output -Force | Out-Null
if (@(Get-ChildItem -LiteralPath $output -Force).Count -ne 0) {
    throw 'OutputDirectory must be empty. Choose a new directory; this script does not delete existing files.'
}
$work = Join-Path $root ('build/installer-' + [Guid]::NewGuid().ToString('N'))
$release = Join-Path $work release
$receipts = Join-Path $work sign-receipts
New-Item -ItemType Directory -Path $work -Force | Out-Null
$releaseArguments = @{ SigmaPath = $SigmaPath; OutputDirectory = $release; Smoke = $Smoke }
if ($Sign) { $releaseArguments.Sign = $true; $releaseArguments.SignToolPath = $signing.Tool }
$null = & (Join-Path $PSScriptRoot build-release.ps1) @releaseArguments
$arguments = @("/DAppVersion=$version", "/DReleaseDirectory=$release", "/O$output")
if ($Sign) {
    $command = Get-PC8001InnoSignCommand -Context $signing -ScriptPath (Join-Path $PSScriptRoot sign.ps1) -ReceiptPath $receipts
    $arguments += @('/DEnableSigning', "/Spc8001=$command")
}
$arguments += Join-Path $root installer/pc8001emu.iss
if ($Sign) {
    # The native compiler/signing diagnostics may contain certificate selectors.
    $null = & $compiler.Source @arguments 2>&1
} else { & $compiler.Source @arguments | Out-Host }
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed (exit $LASTEXITCODE)." }
$installer = Join-Path $output "PC8001emu-$version-windows-x64-setup.exe"
if (-not (Test-Path -LiteralPath $installer -PathType Leaf)) { throw 'Inno Setup did not produce the expected installer.' }
if ($Sign) {
    Assert-PC8001Signature -Path $installer -Context $signing
    $signed = @(Get-ChildItem -LiteralPath $receipts -Filter '*.json' -File | ForEach-Object {
        Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json
    })
    $installerHash = (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash
    if ($signed.Count -lt 2 -or -not @($signed | Where-Object SHA256 -EQ $installerHash).Count -or
        -not @($signed | Where-Object SHA256 -NE $installerHash).Count -or
        @($signed | Where-Object { -not $_.SignatureValid -or -not $_.Timestamped }).Count) {
        throw 'Signing receipts did not confirm timestamped signatures for setup and uninstaller.'
    }
    Write-Host 'Timestamped app, setup and uninstaller signatures verified.'
}
Write-Output $installer
