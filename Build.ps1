$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
. .\CheckPackages.ps1
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$flags=@('/nologo','/target:winexe','/platform:x64','/optimize+',"/lib:$fx\WPF",'/r:PresentationCore.dll,WindowsBase.dll,PresentationFramework.dll,System.Xaml.dll,System.Web.Extensions.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,Microsoft.CSharp.dll,System.Windows.Forms.dll')
& "$fx\csc.exe" @flags /out:IconBuilder.exe Theme.cs Common.cs Icon.cs
if($LASTEXITCODE){throw "Icon build failed"}
$iconProcess=Start-Process -FilePath ".\IconBuilder.exe" -WindowStyle Hidden -Wait -PassThru
if($iconProcess.ExitCode -or !(Test-Path logo.ico)){throw "Icon generation failed"}
if(Test-Path logo.ico){$flags += '/win32icon:logo.ico'}
& "$fx\csc.exe" @flags /out:DownloadVideo.exe /define:DOWNLOADER Theme.cs Common.cs Motion.cs App.cs Actions.cs Tools.cs
if($LASTEXITCODE){throw "App build failed"}
& "$fx\csc.exe" @flags /out:Uninstall.exe Theme.cs Common.cs Motion.cs Setup.cs
if($LASTEXITCODE){throw "Uninstaller build failed"}
$notices = @("LICENSE","THIRD_PARTY_NOTICES.md","SOURCE_CODE.md","BUILD.md","licenses\GPL-3.0.txt","licenses\Deno-MIT.txt","licenses\yt-dlp-THIRD_PARTY_LICENSES.txt","licenses\FFmpeg-buildconf.txt")
$legalResources = foreach ($n in $notices) { "/resource:$n,$(Split-Path -Leaf $n)" }
& "$fx\csc.exe" @flags @legalResources /resource:logo.ico,icon /resource:DownloadVideo.exe,payload /resource:Uninstall.exe,remove /resource:packages\yt-dlp.exe,yt /resource:packages\ffmpeg-master-latest-win64-gpl.zip,ff /resource:packages\deno-x86_64-pc-windows-msvc.zip,deno /resource:Components.txt,notes /out:DownloadVideo-Setup-x64.exe Theme.cs Common.cs Motion.cs Setup.cs
if($LASTEXITCODE){throw "Setup build failed"}
foreach($name in 'DownloadVideo','DownloadVideo-Setup-x64'){
$p=Start-Process -FilePath ".\$name.exe" -ArgumentList '/test' -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode){Get-Content failure.log;throw "Test failed"}
}
if((Get-FileHash payload.test).Hash -ne (Get-FileHash DownloadVideo.exe).Hash){throw "Payload mismatch"}
$testFolder = Get-Content last-test.txt -Raw
foreach ($n in $notices) {
    $installed = Join-Path $testFolder.Trim() $n
    if ((Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash -LiteralPath $n).Hash) { throw "Notice mismatch: $n" }
}
Write-Host "OK"






