# SPDX-License-Identifier: GPL-3.0-or-later
<#
.SYNOPSIS
Tests a signed installer in a fresh repository-local folder, then uninstalls it.
.DESCRIPTION
Refuses to run if PC8001emu is already registered or its default folder exists.
Uses no ROMs, creates no shortcuts, and preserves a synthetic user file on uninstall.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$InstallerPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$installer = (Resolve-Path -LiteralPath $InstallerPath).Path
$version = (Get-Content -LiteralPath (Join-Path $root VERSION) -Raw).Trim()
$appKey = '{01EC33A8-1495-43F8-B871-52B70A103BC5}_is1'
$registryRoots = @(
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall',
    'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall',
    'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall'
)
$registryKeys = @($registryRoots | ForEach-Object { Join-Path $_ $appKey })
foreach ($key in $registryKeys) {
    if (Test-Path -LiteralPath $key) { throw 'PC8001emu is already registered; this test does not modify existing installations.' }
}
if (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'Programs\PC8001emu')) {
    throw 'The default PC8001emu directory already exists; this test does not modify it.'
}
function Assert-TestSignature([string]$Path) {
    $signature = Get-AuthenticodeSignature -LiteralPath $Path
    if ($signature.Status -ne 'Valid' -or -not $signature.TimeStamperCertificate) {
        throw "A valid timestamped signature is required: $(Split-Path -Leaf $Path)"
    }
}
Assert-TestSignature $installer
$runId = [Guid]::NewGuid().ToString('N')
$testRoot = Join-Path $root "build/install-test-$runId"
$installDir = Join-Path $testRoot app
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$installLog = Join-Path $testRoot install.log
$uninstallLog = Join-Path $testRoot uninstall.log
$report = [ordered]@{ Installer = $installer; Version = $version; InstallDirectory = $installDir }
function Invoke-InstallerProcess([string]$Path, [string[]]$Arguments) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(60000)) { throw "Installer operation exceeded 60 seconds; inspect $testRoot before continuing." }
    if ($process.ExitCode -ne 0) { throw "Installer operation failed (exit $($process.ExitCode)); inspect $testRoot." }
}
Invoke-InstallerProcess $installer @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/SP-', '/NORESTART', '/NOICONS',
    ('/DIR="{0}"' -f $installDir), ('/LOG="{0}"' -f $installLog))
$registration = @($registryKeys | Where-Object { Test-Path -LiteralPath $_ })
if ($registration.Count -ne 1) { throw 'Expected exactly one uninstall registration after installation.' }
$registered = Get-ItemProperty -LiteralPath $registration[0]
if ($registered.DisplayVersion -ne $version -or
    $registered.InstallLocation.TrimEnd('\') -ne $installDir.TrimEnd('\')) {
    throw 'The uninstall registration does not match this test installation.'
}
$app = Join-Path $installDir PC8001emu.exe
$runtime = Join-Path $installDir sigma.exe
$uninstaller = Join-Path $installDir unins000.exe
foreach ($file in @($app, $runtime, $uninstaller)) { Assert-TestSignature $file }
$report.InstalledSignaturesValid = $true
$report.InstalledSignaturesTimestamped = $true
if (Test-Path -LiteralPath (Join-Path $installDir roms)) { throw 'The installer unexpectedly supplied a ROM directory.' }
$report.NoBundledROMs = $true
Push-Location -LiteralPath $testRoot
try {
    $help = & $app --help 2>&1
    if ($LASTEXITCODE -ne 0 -or ($help -join "`n") -notmatch 'F11 disks') { throw 'Installed standalone help failed.' }
    $appVersion = & $app --app-version 2>&1
    if ($LASTEXITCODE -ne 0 -or ($appVersion -join "`n").Trim() -ne "PC8001emu $version") { throw 'Installed application version mismatch.' }
    $sourceVersion = & $runtime (Join-Path $installDir pc8001.fs) --app-version 2>&1
    if ($LASTEXITCODE -ne 0 -or ($sourceVersion -join "`n").Trim() -ne "PC8001emu $version") {
        throw 'Installed Sigma source startup/version check failed.'
    }
}
finally { Pop-Location }
$report.InstalledStartupPassed = $true
# A synthetic user-owned file must survive uninstall. No user ROM is copied.
$userDirectory = Join-Path $installDir roms
New-Item -ItemType Directory -Path $userDirectory | Out-Null
$userFile = Join-Path $userDirectory keep-user-data.txt
[IO.File]::WriteAllText($userFile, 'PC8001emu installer preservation fixture')
$userHash = (Get-FileHash -LiteralPath $userFile -Algorithm SHA256).Hash
# Uninstall only after checking the target, registration and executable signature.
if (-not $installDir.StartsWith($testRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The uninstall target escaped the test directory.'
}
Invoke-InstallerProcess $uninstaller @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART',
    ('/LOG="{0}"' -f $uninstallLog))
# Inno's launcher can exit before its temporary uninstaller finishes removing files.
$removedFiles = @($app, $runtime, $uninstaller, (Join-Path $installDir src\app.fs))
$deadline = [DateTime]::UtcNow.AddSeconds(10)
do {
    $remaining = @(@($registryKeys) + @($removedFiles) | Where-Object { Test-Path -LiteralPath $_ })
    if ($remaining.Count -eq 0) { break }
    Start-Sleep -Milliseconds 100
} while ([DateTime]::UtcNow -lt $deadline)
foreach ($key in $registryKeys) {
    if (Test-Path -LiteralPath $key) { throw 'The uninstall registration remains.' }
}
foreach ($file in $removedFiles) {
    if (Test-Path -LiteralPath $file) { throw 'An installed application file remains after uninstall.' }
}
if (-not (Test-Path -LiteralPath $userFile) -or
    (Get-FileHash -LiteralPath $userFile -Algorithm SHA256).Hash -ne $userHash) {
    throw 'Uninstall did not preserve the synthetic user file.'
}
$report.UninstallPassed = $true
$report.UserFilePreserved = $true
$report | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $testRoot result.json) -Encoding utf8
Write-Output "Installer lifecycle checks passed: $testRoot"
