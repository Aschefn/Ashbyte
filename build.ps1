param([string]$SigningThumbprint)
 $ErrorActionPreference="Stop"
New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
Push-Location "$PSScriptRoot\src"
try {
$f='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$f\csc.exe" /nologo "@resources.rsp" /target:winexe /win32icon:Ashbyte.ico /resource:Ashbyte.ico,Ashbyte.ico /platform:x64 /out:..\dist\Ashbyte-Setup.exe /r:System.ServiceProcess.dll /r:"$f\WPF\PresentationFramework.dll" /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Security.dll /r:System.Web.Extensions.dll /resource:Brand.png,Brand.png Ashbyte.cs Branding.cs


if($LASTEXITCODE -ne 0){throw "Compilation failed"}
} finally { Pop-Location }

if ($SigningThumbprint) {
    $cert=Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object { $_.Thumbprint -eq $SigningThumbprint -and $_.HasPrivateKey }
    if (!$cert) { throw "Code signing certificate not found" }
    $result=Set-AuthenticodeSignature -FilePath "$PSScriptRoot\dist\Ashbyte-Setup.exe" -Certificate $cert -HashAlgorithm SHA256 -TimestampServer "http://timestamp.digicert.com"
    if ($result.Status -ne "Valid" -or !$result.TimeStamperCertificate) { throw "Signature verification failed" }
}

