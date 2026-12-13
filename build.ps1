 $ErrorActionPreference="Stop"
New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
Push-Location "$PSScriptRoot\src"
try {
$f='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$f\csc.exe" /nologo "@resources.rsp" /target:winexe /win32icon:Ashbyte.ico /resource:Ashbyte.ico,Ashbyte.ico /platform:x64 /out:..\dist\Ashbyte-Setup.exe /r:System.ServiceProcess.dll /r:"$f\WPF\PresentationFramework.dll" /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\WindowsBase.dll" /r:System.Xaml.dll /resource:Brand.png,Brand.png Ashbyte.cs Branding.cs


if($LASTEXITCODE -ne 0){throw "Compilation failed"}
} finally { Pop-Location }
