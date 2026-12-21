# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [string]$RomRoot = (Join-Path (Split-Path -Parent $PSScriptRoot) 'roms/system')
)
$ErrorActionPreference = 'Stop'
# Identity reference: MAME pc8001.cpp, 602f43d94ba77208dbb80e09e78f21b98931f328.
# Matching a BAD_DUMP entry does not establish that the dump is correct.
$entries = @(
    @('pc8001mk2/n80_2.rom', 32768, 'c12d34e42021110930fed45a8af98db52136f1fb', 'registered'),
    @('pc8001mk2/kanji1.rom', 131072, '82e11a177af6a5091dd67f50a2f4bafda84d6556', 'registered'),
    @('pc8001mk2sr/n80_2sr.rom', 32768, 'e8db5dc5eae11da14e48656d324874e59f2e3844', 'registered'),
    @('pc8001mk2sr/n80_3.rom', 40960, '9bfa5009d703cd31caa734d932d2a847d74cbfa6', 'BAD_DUMP'),
    @('pc8001mk2sr/font80sr.rom', 4096, '565dc8e5e46b1633cb434d12b4d8b3a662546b33', 'registered'),
    @('pc8001mk2sr/fonthira.rom', 2048, '10c5f85adcce540cbd0a11352e2c38a84c989a26', 'registered'),
    @('font.rom', 2048, '84b90f69671d4b72e8f219e1fe7cd667e976cf7f', 'SR fontkata identity')
)
$mismatches = 0
foreach ($entry in $entries) {
    $path = Join-Path $RomRoot $entry[0]
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        $mismatches++
        [pscustomobject]@{ File = $entry[0]; Match = $false; Reference = $entry[3]; Bytes = $null; SHA1 = $null; SHA256 = $null }
        continue
    }
    $file = Get-Item -LiteralPath $path
    $sha1 = (Get-FileHash -LiteralPath $path -Algorithm SHA1).Hash.ToLowerInvariant()
    $sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    $match = $file.Length -eq $entry[1] -and $sha1 -eq $entry[2]
    if (-not $match) { $mismatches++ }
    [pscustomobject]@{ File = $entry[0]; Match = $match; Reference = $entry[3]; Bytes = $file.Length; SHA1 = $sha1; SHA256 = $sha256 }
}
if ($mismatches) {
    throw "$mismatches ROM entries missing or different from the reference; check version and layout before diagnosing corruption."
}
Write-Warning 'n80_3.rom matches a MAME BAD_DUMP entry. Identity match is not proof of a correct dump.'
