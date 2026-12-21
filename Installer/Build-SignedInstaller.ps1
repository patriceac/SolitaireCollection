param(
    [ValidatePattern('^[0-9A-Fa-f]{40}$')]
    [string]$Thumbprint,
    [switch]$Offline
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Thumbprint) {
    $local = Join-Path $PSScriptRoot 'SigningThumbprint.local'
    if (-not (Test-Path -LiteralPath $local)) { throw 'Supply a code-signing certificate with -Thumbprint.' }
    $Thumbprint = (Get-Content -LiteralPath $local -Raw).Trim()
    if ($Thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Invalid local certificate thumbprint.' }
}
$cert = Get-Item -LiteralPath "Cert:\CurrentUser\My\$Thumbprint"
if (-not $cert.HasPrivateKey -or $cert.NotAfter -lt (Get-Date)) { throw 'The signing certificate is unavailable or expired.' }
$tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $tool) { throw 'Install the Windows SDK signing tools.' }

# Sign a staging copy so a failed build cannot damage the portable release.
$stage = Join-Path $root 'obj\SignedSetup'
New-Item -Path $stage -ItemType Directory -Force | Out-Null
$app = Join-Path $stage 'SolitaireCollection.exe'
Copy-Item -LiteralPath (Join-Path $root 'Release\SolitaireCollection.exe') -Destination $app -Force
$flags = @('sign','/fd','SHA256','/sha1',$cert.Thumbprint)
if (-not $Offline) { $flags += @('/tr','http://timestamp.digicert.com','/td','SHA256') }
& $tool @flags $app
if ($LASTEXITCODE -ne 0) { throw 'Application signing failed.' }
$command = '$q' + $tool + '$q ' + ($flags -join ' ') + ' $f'
& ISCC.exe "/DSignedPayload=$app" "/SSolitaireAuthenticode=$command" "/O$stage" (Join-Path $PSScriptRoot 'SolitaireCollection.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer signing failed.' }

$version = (Get-Item -LiteralPath $app).VersionInfo.ProductVersion
$setup = Join-Path $stage "SolitaireCollection-$version-x64-Setup.exe"
foreach ($file in @($app,$setup)) {
    $sig = Get-AuthenticodeSignature -FilePath $file
    if ($sig.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or
        $sig.Status -in @('NotSigned','HashMismatch') -or
        (-not $Offline -and -not $sig.TimeStamperCertificate)) { throw "Signature check failed for $file" }
    Write-Output "$file (Windows trust result $($sig.Status))"
}
Copy-Item -LiteralPath $app,$setup -Destination (Join-Path $root 'Release') -Force
