# Package the real Windows player. Never archive the QA build, captures, server logs or tokens.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$dist=Join-Path $repo 'dist'
$game=Join-Path $dist 'Festival'
$notice=Join-Path $game 'Licenses'
foreach ($relative in 'Sillyeok.exe','UnityPlayer.dll','Sillyeok_Data\level0','Relay\FortuneRelay.exe','Relay\FestivalTransit.exe','Relay\FestivalTransit-NOTICES.txt') {
    if (-not (Test-Path -LiteralPath (Join-Path $game $relative))) { throw 'Run Build-Unity.ps1 -Target Festival first.' }
}
if ([IO.File]::ReadAllLines((Join-Path $game 'Sillyeok_Data\app.info'))[1] -ne '실력겜') {
    throw 'Unexpected player product identifier'
}
. (Join-Path $PSScriptRoot 'FestivalVersion.ps1')
$build=Get-FestivalVersion
$stamp=Join-Path $game 'festival.version'
if(!(Test-Path -LiteralPath $stamp -PathType Leaf) -or [IO.File]::ReadAllText($stamp).Trim() -cne $build) {
    throw "Run Build-Unity.ps1 -Target Festival to publish version $build first."
}
Assert-FestivalBuildHashes $game
$firstLine=Get-Content -LiteralPath (Join-Path $repo 'docs\fortune-start.txt') -Encoding UTF8 -TotalCount 1
if(!$firstLine.TrimEnd().EndsWith(" $build")) {throw "Version $build missing on the first line of fortune-start.txt"}
[void][IO.Directory]::CreateDirectory($notice)
Copy-Item -LiteralPath (Join-Path $repo 'unity\Assets\Resources\OFL.txt') -Destination (Join-Path $notice 'NotoSansCJK-OFL.txt') -Force
Copy-Item -LiteralPath (Join-Path $repo 'unity\Assets\Fortune\Art\Gaegu-OFL.txt') -Destination (Join-Path $notice 'Gaegu-OFL.txt') -Force
# Keep the reference intact. Both files share the verified player version.
Copy-Item -LiteralPath (Join-Path $repo 'docs\fortune-start.txt') -Destination (Join-Path $game '상세안내.txt') -Force
$steps=[IO.File]::ReadAllLines((Join-Path $repo 'docs\fortune-quick.txt'))
[IO.File]::WriteAllLines((Join-Path $game '시작하기.txt'),[string[]](@($firstLine,'')+$steps),[Text.UTF8Encoding]::new($true))

# The offline guide must describe exactly the same parts as the Windows player.
Push-Location -LiteralPath $repo
try {
    & node 'scripts\Sync-Night.cjs' --check
    if ($LASTEXITCODE -ne 0) { throw 'Guide and combat definitions differ.' }
    & node 'docs\fortune-guide\check.cjs'
    if ($LASTEXITCODE -ne 0) { throw 'Invalid expedition guide.' }
    & node 'docs\fortune-guide\export.cjs'
    if ($LASTEXITCODE -ne 0) { throw 'Failed to export the offline guide.' }
} finally { Pop-Location }
Copy-Item -LiteralPath (Join-Path $dist '실력겜-막차원정-도감.html') -Destination (Join-Path $game '막차원정-도감.html') -Force

# Use notices from the versions actually published by the SDK.
$restore=Get-Content -LiteralPath (Join-Path $repo 'server\FortuneRelay\obj\project.assets.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$deps=Get-Content -LiteralPath (Join-Path $game 'Relay\FortuneRelay.deps.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$copied=0
foreach ($key in $deps.libraries.PSObject.Properties.Name) {
    if ($key -notmatch '^runtimepack\.(Microsoft\.(NETCore|AspNetCore)\.App\.Runtime\.win-x64)/([0-9a-z.\-]+)$') { continue }
    $pack=$matches[1].ToLowerInvariant()
    $label=$matches[2]
    $version=$matches[3]
    $paths=@($restore.packageFolders.PSObject.Properties.Name | ForEach-Object { Join-Path $_ "$pack\$version" })
    $folder=$paths | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $folder) { throw "Missing published runtime package $pack" }
    foreach ($file in 'LICENSE.txt','THIRD-PARTY-NOTICES.txt') {
        Copy-Item -LiteralPath (Join-Path $folder $file) -Destination (Join-Path $notice "$label-$version-$file") -Force
    }
    $copied++
}
if ($copied -ne 2) { throw 'Runtime notices were not found' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=Join-Path $dist "Sillyeok-PC-$build-preview.zip"
$temp=Join-Path $dist ('Festival-'+[guid]::NewGuid().ToString('N')+'.tmp')
$files=@(foreach ($item in 'D3D12','MonoBleedingEdge','Sillyeok_Data','Relay','Licenses') {
    if (Test-Path -LiteralPath (Join-Path $game $item)) {
        Get-ChildItem -LiteralPath (Join-Path $game $item) -File -Recurse |
            Where-Object { $_.Extension -notin '.pdb','.log','.tmp','.bak' }
    }
})
$files+=foreach ($item in 'Sillyeok.exe','UnityCrashHandler64.exe','UnityPlayer.dll','시작하기.txt','상세안내.txt','막차원정-도감.html') {
    Get-Item -LiteralPath (Join-Path $game $item)
}
$zip=[IO.Compression.ZipFile]::Open($temp,'Create')
try {
    foreach ($file in $files) {
        $path='Sillyeok/'+$file.FullName.Substring($game.Length+1).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$path,'Optimal')
    }
} finally { $zip.Dispose() }

$zip=[IO.Compression.ZipFile]::OpenRead($temp)
$sha=[Security.Cryptography.SHA256]::Create()
try {
    if ($zip.Entries.Count -ne $files.Count) { throw 'Archive entry count mismatch' }
    foreach ($entry in $zip.Entries) {
        $source=Join-Path $game $entry.FullName.Substring('Sillyeok/'.Length)
        $stream=$entry.Open()
        try { $actual=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','') } finally { $stream.Dispose() }
        if ($actual -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Bad archive entry $source" }
    }
} finally { $zip.Dispose(); $sha.Dispose() }
Move-Item -LiteralPath $temp -Destination $archive -Force
$checksum=(Get-FileHash -LiteralPath $archive).Hash
[IO.File]::WriteAllText($archive+'.sha256',$checksum+'  '+[IO.Path]::GetFileName($archive)+[Environment]::NewLine)
Write-Output ("Verified {0} files, {1:N1} MiB, {2}" -f $files.Count,((Get-Item -LiteralPath $archive).Length/1MB),$archive)
Write-Output "SHA256 $checksum"
