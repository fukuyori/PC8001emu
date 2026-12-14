# SPDX-License-Identifier: GPL-3.0-or-later
# Shared by the release and installer scripts. Dot-sourcing performs no signing.
[CmdletBinding()]
param([string]$TargetPath, [string]$ToolExecutable, [string]$ReceiptDirectory)
Set-StrictMode -Version Latest

function Get-PC8001SigningContext {
    [CmdletBinding()]
    param([string]$SignToolPath)
    if ([string]::IsNullOrWhiteSpace($env:CODESIGN_CERT)) {
        throw 'Set CODESIGN_CERT to the certificate subject before using -Sign.'
    }
    if ($SignToolPath) {
        $tool = (Get-Command $SignToolPath -CommandType Application -ErrorAction Stop).Source
    }
    else {
        $command = Get-Command signtool.exe -CommandType Application -ErrorAction SilentlyContinue
        $tool = if ($command) { $command.Source } else { $null }
        if (-not $tool) {
            foreach ($programFiles in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
                if (-not $programFiles) { continue }
                $kits = Join-Path $programFiles 'Windows Kits\10\bin'
                if (-not (Test-Path -LiteralPath $kits -PathType Container)) { continue }
                $tool = Get-ChildItem -LiteralPath $kits -Filter signtool.exe -File -Recurse -ErrorAction SilentlyContinue |
                    Where-Object DirectoryName -Match '[\\/]x64$' |
                    Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
                if ($tool) { break }
            }
        }
    }
    if (-not $tool) { throw 'signtool.exe was not found. Install the Windows SDK signing tools or pass -SignToolPath.' }
    $timestamp = if ([string]::IsNullOrWhiteSpace($env:CODESIGN_TIMESTAMP_URL)) {
        'http://timestamp.digicert.com'
    } else { $env:CODESIGN_TIMESTAMP_URL }
    $uri = $null
    if (-not [Uri]::TryCreate($timestamp, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -notin @('http', 'https') -or $timestamp.Contains('"')) {
        throw 'CODESIGN_TIMESTAMP_URL must be an absolute HTTP(S) URL without double quotes.'
    }
    [pscustomobject]@{ Tool = $tool; Certificate = $env:CODESIGN_CERT; Timestamp = $timestamp }
}

function Invoke-PC8001Sign {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)]$Context)
    $arguments = @('sign', '/n', $Context.Certificate, '/fd', 'SHA256', '/tr', $Context.Timestamp, '/td', 'SHA256', $Path)
    # Do not print certificate selectors, token details or signer tool diagnostics.
    $null = & $Context.Tool @arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Signing failed for $(Split-Path -Leaf $Path) (exit $LASTEXITCODE)." }
    Assert-PC8001Signature -Path $Path -Context $Context
    Write-Host "Signed $(Split-Path -Leaf $Path)"
}

function Assert-PC8001Signature {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)]$Context)
    $null = & $Context.Tool verify /pa /all $Path 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed for $(Split-Path -Leaf $Path) (exit $LASTEXITCODE)." }
    $signature = Get-AuthenticodeSignature -LiteralPath $Path
    if ($signature.Status -ne 'Valid' -or -not $signature.TimeStamperCertificate) {
        throw "A valid timestamped signature was not found on $(Split-Path -Leaf $Path)."
    }
}

function Get-PC8001InnoSignCommand {
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Context, [Parameter(Mandatory)][string]$ScriptPath,
        [Parameter(Mandatory)][string]$ReceiptPath)
    # Inno Setup substitutes $q as a quote and $f as the filename to sign.
    # Escape its literal dollar syntax in paths/selectors before composition.
    $tool = $Context.Tool.Replace('$', '$$')
    $shell = (Join-Path $PSHOME pwsh.exe).Replace('$', '$$')
    $script = $ScriptPath.Replace('$', '$$')
    $receipts = $ReceiptPath.Replace('$', '$$')
    # The certificate selector stays in the environment, not ISCC's command line.
    '$q{0}$q -NoProfile -NonInteractive -File $q{1}$q -TargetPath $f -ToolExecutable $q{2}$q -ReceiptDirectory $q{3}$q' -f $shell, $script, $tool, $receipts
}

function Assert-PC8001SignedImageSupport {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][string]$ProbePath,
        [Parameter(Mandatory)][string]$Version)
    # Authenticode appends an aligned WIN_CERTIFICATE after SAVESYS's footer.
    # This unsigned, empty certificate container tests the loader's location logic,
    # without selecting a certificate, signing, requesting a PIN or validating trust.
    $original = [IO.File]::ReadAllBytes($Path)
    if ($original.Length -lt 64 -or $original[0] -ne 0x4D -or $original[1] -ne 0x5A) { throw 'The SAVESYS output is not a Windows PE executable.' }
    $pe = [BitConverter]::ToInt32($original, 0x3C)
    if ($pe -lt 0 -or $pe -gt $original.Length - 26 -or [BitConverter]::ToUInt32($original, $pe) -ne 0x4550) {
        throw 'The SAVESYS output has an invalid PE header.'
    }
    $optional = $pe + 24
    $magic = [BitConverter]::ToUInt16($original, $optional)
    if ($magic -eq 0x20B) { $directory = $optional + 112 + 32 }
    elseif ($magic -eq 0x10B) { $directory = $optional + 96 + 32 }
    else { throw 'The SAVESYS output uses an unsupported PE optional header.' }
    $optionalSize = [BitConverter]::ToUInt16($original, $pe + 20)
    if ($directory + 8 -gt $original.Length -or $directory + 8 -gt $optional + $optionalSize) {
        throw 'The SAVESYS output has no PE security directory slot.'
    }
    $certificateOffset = ($original.Length + 7) -band -8
    $probe = [byte[]]::new($certificateOffset + 8)
    [Array]::Copy($original, $probe, $original.Length)
    [BitConverter]::GetBytes([uint32]$certificateOffset).CopyTo($probe, $directory)
    [BitConverter]::GetBytes([uint32]8).CopyTo($probe, $directory + 4)
    [BitConverter]::GetBytes([uint32]8).CopyTo($probe, $certificateOffset)
    [BitConverter]::GetBytes([uint16]0x200).CopyTo($probe, $certificateOffset + 4)
    [BitConverter]::GetBytes([uint16]2).CopyTo($probe, $certificateOffset + 6)
    [IO.File]::WriteAllBytes($ProbePath, $probe)
    $text = & $ProbePath --app-version 2>&1
    if ($LASTEXITCODE -ne 0 -or -not ($text -join "`n").Contains($Version)) {
        throw 'This Sigma runtime cannot start a SAVESYS image after a PE certificate trailer. Signing was not started; use a runtime with signed-SAVESYS support.'
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    $ErrorActionPreference = 'Stop'
    if (-not $TargetPath) { throw 'Pass -TargetPath when invoking sign.ps1 directly.' }
    $context = Get-PC8001SigningContext -SignToolPath $ToolExecutable
    Invoke-PC8001Sign -Path $TargetPath -Context $context
    if ($ReceiptDirectory) {
        New-Item -ItemType Directory -Path $ReceiptDirectory -Force | Out-Null
        $receipt = [ordered]@{
            Filename = Split-Path -Leaf $TargetPath
            SHA256 = (Get-FileHash -LiteralPath $TargetPath -Algorithm SHA256).Hash
            SignatureValid = $true
            Timestamped = $true
        }
        $receiptFile = Join-Path $ReceiptDirectory ([Guid]::NewGuid().ToString('N') + '.json')
        $receipt | ConvertTo-Json | Set-Content -LiteralPath $receiptFile -Encoding utf8
    }
}
