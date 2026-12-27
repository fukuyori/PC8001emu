# SPDX-License-Identifier: GPL-3.0-or-later
# Run the unchanged ROM test in separate processes. Report overlap, never discard a slow run.
[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [ValidateRange(1,100)][int]$Runs = 5
)
$ErrorActionPreference = 'Stop'
$sigma = (Get-Command $SigmaPath -CommandType Application).Source
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $dir = New-Item -ItemType Directory -Path ".work/sr-$([guid]::NewGuid().ToString('N'))"
    Write-Host "Logs $($dir.FullName)"
    & $sigma --version
    $results = foreach ($run in 1..$Runs) {
        $log = Join-Path $dir.FullName "$run.log"
        $others = @{}
        $p = Start-Process $sigma -ArgumentList 'tests/sr-audio-rom.fs' -NoNewWindow -PassThru -RedirectStandardOutput $log
        try {
            while (!$p.WaitForExit(100)) {
                foreach ($q in (Get-Process sigma -ErrorAction SilentlyContinue)) {
                    if ($q.Id -ne $p.Id) { $others[$q.Id] = $true }
                }
            }
            $p.WaitForExit()
            if ((Get-Content $log -Raw) -notmatch 'guest-us=(\d+)\s+wall-us=(\d+)') {
                throw "Missing measurement in $log"
            }
            [pscustomobject]@{
                Run = $run
                GuestUs = [long]$Matches[1]
                WallUs = [long]$Matches[2]
                Speed = [double]$Matches[1] / [double]$Matches[2]
                ProcessCpuSeconds = $p.TotalProcessorTime.TotalSeconds
                OtherSigmaPids = $others.Keys -join ','
                ExitCode = $p.ExitCode
            }
        } finally { $p.Dispose() }
    }
    $results | Export-Csv (Join-Path $dir.FullName 'runs.csv') -NoTypeInformation
    $results
    if ($results | Where-Object ExitCode -ne 0) { throw 'SR ROM test failed. See run logs.' }
    if ($results | Where-Object OtherSigmaPids) { Write-Warning 'Other Sigma processes were detected.' }
} finally { Pop-Location }
