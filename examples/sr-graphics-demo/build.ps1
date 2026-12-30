# SPDX-License-Identifier: GPL-3.0-or-later
<#
.SYNOPSIS
Build demo.cmt from demo.bas with the real N80SR ROM and check all four scenes and the music.
.DESCRIPTION
Parts of the source are typed in parallel emulators, then the tokenized parts are
joined with their line links relocated. Work files and pictures go to .work.
#>
[CmdletBinding()]
param(
    [string]$SigmaPath = 'sigma',
    [string]$Source = (Join-Path $PSScriptRoot demo.bas),
    [string]$Output = (Join-Path $PSScriptRoot demo.cmt),
    [int]$Parts = 12,
    [switch]$SkipCheck,
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot ../..)).Path
$sigma = (Get-Command $SigmaPath -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$work = '.work/sr-graphics-demo'
$workFull = Join-Path $root $work
$Source = (Resolve-Path $Source).Path
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
New-Item -ItemType Directory -Force $workFull | Out-Null

function Invoke-Parallel([object[]]$Jobs) {
    $running = foreach ($job in $Jobs) {
        $log = Join-Path $workFull "$($job.Name).log"
        $p = Start-Process $sigma -ArgumentList $job.Arguments -WorkingDirectory $root -NoNewWindow -PassThru `
            -RedirectStandardOutput $log -RedirectStandardError "$log.err"
        $null = $p.Handle
        [pscustomobject]@{ Name = $job.Name; Process = $p; Log = $log }
    }
    $failed = $false
    foreach ($r in $running) {
        $r.Process.WaitForExit()
        Write-Host "[$($r.Name)] exit $($r.Process.ExitCode)"
        Get-Content $r.Log, "$($r.Log).err" | Write-Host
        if ($r.Process.ExitCode -ne 0) { $failed = $true }
    }
    if ($failed) { throw 'A Sigma process failed.' }
}

if (-not $CheckOnly) {
# Split at line boundaries into parts with a similar number of characters to type.
$lines = @(Get-Content $Source | Where-Object { $_ -ne '' })
$total = ($lines | Measure-Object Length -Sum).Sum
$groups = @(1..$Parts | ForEach-Object { , [Collections.Generic.List[string]]::new() })
$seen = 0
foreach ($line in $lines) {
    $groups[[Math]::Min($Parts - 1, [Math]::Floor($seen * $Parts / $total))].Add($line)
    $seen += $line.Length
}
$jobs = for ($i = 0; $i -lt $Parts; $i++) {
    [IO.File]::WriteAllLines((Join-Path $workFull "part$i.bas"), $groups[$i])
    Remove-Item (Join-Path $workFull "part$i.cmt") -ErrorAction Ignore
    @{ Name = "part$i"; Arguments = @('examples/sr-graphics-demo/enter.fs', "$work/part$i.bas", "$work/part$i.cmt") }
}
Invoke-Parallel $jobs

# CMT: 10 x D3, 6-byte name, linked lines, 00 00 end link, trailer.
$joined = [Collections.Generic.List[byte]]::new()
$shift = 0; $count = 0; $tail = $null
for ($i = 0; $i -lt $Parts; $i++) {
    [byte[]]$data = [IO.File]::ReadAllBytes((Join-Path $workFull "part$i.cmt"))
    for ($h = 0; $h -lt 10; $h++) { if ($data[$h] -ne 0xD3) { throw "part$i has no BASIC tape header" } }
    if ($i -eq 0) { $joined.AddRange([byte[]]$data[0..15]) }
    $first = 16; $pos = 16; $base = $null
    while (($link = $data[$pos] + 256 * $data[$pos + 1]) -ne 0) {
        # A line ends at the first zero after its number; tokens for constants may hold zeros,
        # so the end is taken from the link and the first link fixes the load address.
        if ($null -eq $base) {
            $end = $pos + 4
            while ($data[$end] -ne 0) { $end++ }
            $base = $link - ($end + 1 - $first)
        }
        $next = $link - $base + $first
        if ($next -le $pos -or $data[$next - 1] -ne 0) { throw "part$i has a broken line link" }
        $new = $link + $shift
        $joined.Add([byte]($new -band 255)); $joined.Add([byte]($new -shr 8))
        $joined.AddRange([byte[]]$data[($pos + 2)..($next - 1)])
        $pos = $next; $count++
    }
    $shift += $pos - $first
    $tail = [byte[]]$data[$pos..($data.Length - 1)]
}
$joined.AddRange($tail)
if ($count -ne $lines.Count) { throw "Joined $count lines, expected $($lines.Count)" }
[IO.File]::WriteAllBytes($Output, $joined.ToArray())
Write-Host "$Output : $count lines, $($joined.Count) bytes"
}

if (-not $SkipCheck) {
    Copy-Item $Output (Join-Path $workFull check.cmt) -Force
    Invoke-Parallel (1..4 | ForEach-Object {
        @{ Name = "scene$_"; Arguments = @('examples/sr-graphics-demo/check.fs', "$work/check.cmt", "$_", "$work/scene$_.png") }
    })
}
