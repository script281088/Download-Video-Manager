$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$dir=Get-Content last-test.txt
& "$dir\bin\ffmpeg.exe" -hide_banner -loglevel error -f lavfi -i testsrc=size=320x180:rate=25 -f lavfi -i sine=frequency=440 -t 2 -c:v libx264 -pix_fmt yuv420p -c:a aac -y sample.mp4
$p=(Resolve-Path sample.mp4).Path.Replace('\','/')
@{id='sample';title='Проверка 1.0';ext='mp4';url="file:///$p";webpage_url='https://example.org/clip';extractor='generic';extractor_key='Generic';duration=2;width=320;height=180} | ConvertTo-Json | Set-Content -Encoding utf8 sample.json
& "$fx\csc.exe" /nologo /target:exe /platform:x64 /define:DOWNLOADER "/lib:$fx\WPF" /r:PresentationCore.dll,WindowsBase.dll,PresentationFramework.dll,System.Xaml.dll,System.Web.Extensions.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,Microsoft.CSharp.dll,System.Windows.Forms.dll /out:OfflineTest.exe /main:Downloader.OfflineTest Theme.cs Common.cs Motion.cs App.cs Actions.cs Tools.cs OfflineTest.cs
if($LASTEXITCODE){throw "Compilation failed"}
.\OfflineTest.exe
if($LASTEXITCODE){throw "Test failed"}
