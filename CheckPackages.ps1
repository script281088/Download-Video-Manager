$packages = @{
    'yt-dlp.exe' = '4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6'
    'ffmpeg-master-latest-win64-gpl.zip' = '51AE6B6504F94D19D21C76995DFA990866BD145BD95789EF24EC46ACA8BCBF21'
    'deno-x86_64-pc-windows-msvc.zip' = 'A450F28DE01BCAD49005EB4A1963883E871C19A0A1F642292882E5D079F3482D'
}
foreach ($name in $packages.Keys) {
    $path = Join-Path $PSScriptRoot "packages\$name"
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $name. See BUILD.md." }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $packages[$name]) {
        throw "Unexpected SHA256 for $name. See BUILD.md."
    }
}
