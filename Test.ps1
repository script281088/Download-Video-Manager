. .\Build.ps1
if(!(Test-Path work)){New-Item work -ItemType Directory}elseif(!(Test-Path work\demo.mp4)){throw 'Use a fresh directory'}
$src=@("/define:DOWNLOADER","Motion.cs","Theme.cs","Common.cs","App.cs","Actions.cs","Tools.cs","Test.cs")
& "$fx\csc.exe" @flags /target:exe /main:Stub /out:work\yt-dlp.exe @src
if($LASTEXITCODE){throw "Stub"}
Set-Content work\ffmpeg.exe -Value 'test'
& "$fx\csc.exe" @flags /main:Downloader.Verify /out:Verify.exe @src
if($LASTEXITCODE){throw "Test"}
$p=Start-Process -FilePath ".\Verify.exe" -WindowStyle Hidden -Wait -PassThru
Get-Content test.log
if($p.ExitCode){throw 'Queue test failed'}




