$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /platform:x64 /out:ExtractPackages.exe ExtractPackages.cs
if ($LASTEXITCODE) { throw 'Unable to build package extractor' }
.\ExtractPackages.exe
if ($LASTEXITCODE) { throw 'Unable to extract original packages' }
. .\CheckPackages.ps1
