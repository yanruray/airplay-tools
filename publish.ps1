[CmdletBinding()]
param([switch]$NoRestore)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $output = Join-Path $PSScriptRoot 'dist'
    $stage = Join-Path $PSScriptRoot 'obj\signed-release'
    $exe = Join-Path $stage 'AirPlayTools.exe'
    $options = @('publish', 'AirPlayTools.csproj', '-c', 'Release',
        '-r', 'win-x64', '--self-contained', 'true', '-o', $stage,
        '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-p:DebugType=None', '-p:DebugSymbols=false')
    if ($NoRestore) { $options += '--no-restore' }
    & dotnet @options
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe)) {
        throw 'Publish failed. The previous release was preserved.'
    }

    $label = 'Yanru - AirPlay Tools Code Signing'
    $now = Get-Date
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
        Where-Object {
            $_.Subject -eq 'CN=Yanru' -and $_.Issuer -eq $_.Subject -and
            $_.FriendlyName -eq $label -and $_.HasPrivateKey -and
            $_.NotBefore -le $now -and $_.NotAfter -gt $now
        } | Sort-Object NotAfter -Descending | Select-Object -First 1
    if (!$cert) {
        $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=Yanru' `
            -FriendlyName $label -CertStoreLocation Cert:\CurrentUser\My `
            -KeyAlgorithm RSA -KeyLength 3072 -KeyExportPolicy NonExportable `
            -HashAlgorithm SHA256 -NotAfter $now.AddYears(3)
        Write-Host 'Created a new signing identity. Verify its fingerprint before trusting it.'
    }
    Write-Host "Signer: $($cert.Subject)"
    Set-AuthenticodeSignature -LiteralPath $exe -Certificate $cert -HashAlgorithm SHA256 | Out-Null
    $signature = Get-AuthenticodeSignature -LiteralPath $exe
    # PowerShell can report CERT_E_UNTRUSTEDROOT as UnknownError.
    $rootError = [ComponentModel.Win32Exception]::new([int]0x800B0109).Message
    $untrustedRoot = $signature.Status -in @('NotTrusted', 'UnknownError') -and
        $signature.StatusMessage.Trim() -eq $rootError.Trim()
    if (!$signature.SignerCertificate -or $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or
        ($signature.Status -ne 'Valid' -and !$untrustedRoot)) {
        throw "Signature verification failed: $($signature.Status) - $($signature.StatusMessage)"
    }
    if ($untrustedRoot) {
        Write-Warning 'Signed, but the certificate is not trusted on this PC. Trust settings were left unchanged.'
    }
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    Copy-Item -LiteralPath $exe -Destination $output -Force
    Copy-Item -LiteralPath 'README.md', 'THIRD_PARTY_LICENSES.txt' -Destination $output -Force
    Write-Host "Published $output\AirPlayTools.exe"
} finally {
    Pop-Location
}
