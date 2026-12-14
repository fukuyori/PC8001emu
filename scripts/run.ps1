# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$SigmaPath = 'sigma',
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$AppArguments
)
$ErrorActionPreference = 'Stop'
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop).Source
$entry = Join-Path (Split-Path -Parent $PSScriptRoot) pc8001.fs
& $sigma $entry @AppArguments
exit $LASTEXITCODE
