# Exercise the actual cleanup functions against tiny, isolated trees.
$ErrorActionPreference='Stop'
$workRoot=Join-Path (Split-Path -Parent $PSScriptRoot) 'build\stage-checks'
$caseName=[guid]::NewGuid().ToString('N')
$work=Join-Path $workRoot $caseName
$probes=Join-Path $work 'dist\FestivalQA\Checks'
$storage=Join-Path $work 'scripts'
$blocks=Join-Path $work 'build'
foreach ($folder in $storage,$probes,$blocks) {[void][IO.Directory]::CreateDirectory($folder)}
foreach ($file in 'FestivalStorage.ps1','FestivalStage.ps1') {Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $storage}
. (Join-Path $storage 'FestivalStorage.ps1')

function Set-StorageFixture([string]$Folder,[string]$Name,[string]$Text='test') {
    $path=Join-Path $Folder $Name
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
    [IO.File]::WriteAllText($path,$Text)
}
function Assert-StorageFixture([string]$Folder,[string]$Name,[bool]$Expected) {
    if ((Test-Path -LiteralPath (Join-Path $Folder $Name)) -ne $Expected) {throw "Unexpected retention of $Folder\$Name"}
}
function New-CaptureFixture([int]$Number,[string]$Mode='Turns',[switch]$Pin) {
    $id=$Number.ToString('x10')
    $path=Join-Path $probes $id
    foreach ($name in 'turns-result0.png','frames\shot0020.jpg','strips\20.jpg','guide\001.jpg',
        'turns.log','other.png','save.bak','turns\FrontPages\comic.png','movie.mp4','clip.wav') {
        Set-StorageFixture $path $name
    }
    Complete-FestivalCaptures $id $Mode -KeepCaptures:$Pin | Out-Null
    $mark=Join-Path $path '.festival-captures.json'
    if (!$Pin) {[IO.File]::SetLastWriteTimeUtc($mark,[datetime]::UtcNow.Date.AddDays(-1).AddSeconds($Number))}
    return $path
}
function New-CacheFixture([int]$Index) {
    $files=@('Assets\Editor\FestivalBuild.cs','Assets\Scenes\Festival.unity','Assets\Fortune\Example.cs',
        'Packages\manifest.json','ProjectSettings\ProjectVersion.txt')
    $version='v'+$Index
    $dir=Get-FestivalStage $blocks $files $version
    foreach ($file in $files) {Set-StorageFixture $dir $file}
    Set-StorageFixture $dir 'ProjectSettings\ProjectVersion.txt' $version
    Set-StorageFixture $dir 'Library\example' 'cache'
    Complete-FestivalBuildCache $dir | Out-Null
    $stamp=Join-Path $dir '.festival-stage.json'
    [IO.File]::SetLastWriteTimeUtc($stamp,[datetime]::UtcNow.Date.AddDays(-1).AddSeconds($Index))
    return $dir
}

try {
    $unmarked=Join-Path $probes 'deadbeef01'
    Set-StorageFixture $unmarked 'turns-result0.png'
    $first=New-CaptureFixture 1
    $second=New-CaptureFixture 2
    $third=New-CaptureFixture 3
    foreach ($name in 'turns-result0.png','frames\shot0020.jpg','strips\20.jpg','guide\001.jpg') {
        Assert-StorageFixture $first $name $false
        Assert-StorageFixture $second $name $true
        Assert-StorageFixture $third $name $true
    }
    foreach ($name in 'turns.log','other.png','save.bak','turns\FrontPages\comic.png','movie.mp4','clip.wav') {
        Assert-StorageFixture $first $name $true
    }
    $pin=New-CaptureFixture 4 -Pin
    Set-StorageFixture $third 'turns-result0.png' 'changed after run'
    $night=New-CaptureFixture 5 'Night'
    [void](New-CaptureFixture 6)
    [void](New-CaptureFixture 7)
    Assert-StorageFixture $second 'turns-result0.png' $false
    foreach ($folder in $pin,$unmarked,$third,$night) {Assert-StorageFixture $folder 'turns-result0.png' $true}
    # Simulate a full budget without reserving gigabytes on disk.
    $huge=New-CaptureFixture 8 'Streets'
    $report=Join-Path $huge '.festival-captures.json'
    $meta=Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
    $meta.bytes=2GB
    [IO.File]::WriteAllText($report,($meta|ConvertTo-Json -Compress))
    [void](New-CaptureFixture 9 'Solo')
    Assert-StorageFixture $huge 'turns-result0.png' $false
    $untouched=Join-Path $work 'outside'
    Set-StorageFixture $untouched 'turns-result0.png' 'user image'
    $invalid=$false
    try { Complete-FestivalCaptures '..\outside' 'Solo' } catch {$invalid=$true}
    if (!$invalid) {throw 'Invalid input accepted'}
    $junction=Join-Path $probes 'abcdef7777'
    if ($IsWindows) {
        $link=New-Item -ItemType Junction -Path $junction -Target $untouched
        try {
            if (Test-FestivalStoragePath $junction) {throw 'Link accepted'}
            Complete-FestivalCaptures 'abcdef7777' 'Solo' | Out-Null
            Assert-StorageFixture $untouched '.festival-captures.json' $false
        } finally {
            $live=Get-Item -LiteralPath $junction -Force
            if ($live.LinkType -ne 'Junction' -or $live.Target -ne $untouched) {throw 'Changed junction'}
            Remove-Item -LiteralPath $junction -Force
        }
    }
    Assert-StorageFixture $untouched 'turns-result0.png' $true
    $a=New-CacheFixture 1
    $b=New-CacheFixture 2
    $c=New-CacheFixture 3
    if (Test-Path -LiteralPath $a) {throw 'Expired cache retained'}
    Set-StorageFixture $b 'Temp\UnityLockfile'
    Set-StorageFixture $c 'Assets\Fortune\Example.cs' 'important change'
    $d=New-CacheFixture 4
    Set-StorageFixture $d '.keep'
    $e=New-CacheFixture 5
    $f=New-CacheFixture 6
    foreach ($dir in $b,$c,$d,$e,$f) {Assert-StorageFixture $dir 'Library\example' $true}
    $lockName='Temp\UnityLockfile'
    $start=[datetime]::UtcNow.AddMinutes(-1)
    foreach ($folder in $untouched,$d,$e) {Set-StorageFixture $folder $lockName ''}
    # Neither an outside directory, an opted-out stage nor a pre-existing
    # nonempty lock can be modified, even with a matching time range.
    foreach ($folder in $untouched,$d,$b) {
        Reset-FestivalFailedBuild $folder $start ([datetime]::UtcNow)
        Assert-StorageFixture $folder $lockName $true
    }
    $file=Join-Path $e $lockName
    Reset-FestivalFailedBuild $e $start.AddMinutes(-1) $start
    Assert-StorageFixture $e $lockName $true
    $busy=[IO.File]::Open($file,[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
    try {
        Reset-FestivalFailedBuild $e $start ([datetime]::UtcNow)
        Assert-StorageFixture $e $lockName $true
    } finally { $busy.Dispose() }
    Reset-FestivalFailedBuild $e $start ([datetime]::UtcNow) | Out-Null
    Assert-StorageFixture $e $lockName $false
    Assert-StorageFixture $e 'Library\example' $true
    Write-Output 'Storage PASS | recent runs, budget, pinned and modified files, exports, unknowns, links, cache identity, live Unity, compile retry'
} finally {
    $here=(Resolve-Path -LiteralPath $work).Path
    if ($here -ne [IO.Path]::GetFullPath((Join-Path $workRoot $caseName)) -or
        [IO.Path]::GetDirectoryName($here) -ne $workRoot -or $caseName -cnotmatch '^[a-f0-9]{32}$' -or
        (Get-Item -LiteralPath $here -Force).Attributes -band [IO.FileAttributes]::ReparsePoint -or
        (Get-ChildItem -LiteralPath $here -Force -Recurse | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint })) {
        throw 'Fixture has unexpected contents'
    }
    Remove-Item -LiteralPath $here -Recurse -Force
}
