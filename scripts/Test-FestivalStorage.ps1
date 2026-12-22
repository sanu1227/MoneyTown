# Exercise the actual cleanup functions against tiny, isolated trees.
$ErrorActionPreference='Stop'
$workRoot=Join-Path (Split-Path -Parent $PSScriptRoot) 'build\stage-checks'
$caseName=[guid]::NewGuid().ToString('N')
$work=Join-Path $workRoot $caseName
$probes=Join-Path $work 'dist\FestivalQA\Checks'
$storage=Join-Path $work 'scripts'
$blocks=Join-Path $work 'build'
foreach ($folder in $storage,$probes,$blocks) {[void][IO.Directory]::CreateDirectory($folder)}
foreach ($file in 'FestivalStorage.ps1','FestivalStage.ps1','FestivalMovie.ps1') {Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $storage}
. (Join-Path $storage 'FestivalStorage.ps1')
. (Join-Path $storage 'FestivalMovie.ps1')

function Set-StorageFixture([string]$Folder,[string]$Name,[string]$Text='test') {
    $path=Join-Path $Folder $Name
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
    [IO.File]::WriteAllText($path,$Text)
}
function Assert-StorageFixture([string]$Folder,[string]$Name,[bool]$Expected) {
    if ((Test-Path -LiteralPath (Join-Path $Folder $Name)) -ne $Expected) {throw "Unexpected retention of $Folder\$Name"}
}
$printNames=@('turns-prints\실력겜_블랙박스_20261222_154713_615_fad621.png',
    'night-prints\파도랜드_사원증_20261222_154713_615_fad621.png','night-prints\파도랜드_사고첩_20261222_154715_625_fad621.png',
    'press-prints\파도일보_20261222_154713_615_fad621.png','press-prints\파도랜드_기념사진_20261222_154715_625_fad621.png')
$otherPrints=@('turns\FrontPages\실력겜_블랙박스_20261222_154713_615_fad621.png','turns-prints\other.png',
    'turns-prints\실력겜_블랙박스_가족.png','night-prints\파도일보_20261222_154713_615_fad621.png',
    'press-prints\파도일보_20261222_154713_615_fad621.png.tmp')
function New-CaptureFixture([int]$Number,[string]$Mode='Turns',[switch]$Pin) {
    $id=$Number.ToString('x10')
    $path=Join-Path $probes $id
    foreach ($name in 'turns-result0.png','frames\shot0020.jpg','strips\20.jpg','guide\001.jpg',
        'turns.log','other.png','save.bak','turns\FrontPages\comic.png','movie.mp4','clip.wav') {
        Set-StorageFixture $path $name
    }
    foreach ($name in $printNames+$otherPrints) {Set-StorageFixture $path $name}
    foreach ($kind in 'night','turns','press') {
        Set-StorageFixture $path ($kind+'.log') "FESTIVAL_PROBE_OK $kind 800x450"
    }
    Complete-FestivalCaptures $id $Mode -KeepCaptures:$Pin | Out-Null
    $mark=Join-Path $path '.festival-captures.json'
    if (!$Pin) {[IO.File]::SetLastWriteTimeUtc($mark,[datetime]::UtcNow.Date.AddDays(-1).AddSeconds($Number))}
    return $path
}
function New-TestMixFixture([int]$Number,[string]$Mode='Sound',[switch]$Pin,[switch]$Incomplete) {
    $id=$Number.ToString('x10')
    $dir=Join-Path $probes $id
    Set-StorageFixture $dir 'clip.wav' 'personal recording'
    # PCM, 24 kHz stereo, one stereo sample. Same header as SaveMix.
    $bytes=[byte[]](
        82,73,70,70,40,0,0,0,87,65,86,69,102,109,116,32,
        16,0,0,0,1,0,2,0,192,93,0,0,0,119,1,0,4,0,16,0,
        100,97,116,97,4,0,0,0,0,0,0,0)
    [IO.File]::WriteAllBytes((Join-Path $dir 'sound.wav'),$bytes)
    if ($Mode -eq 'TurnClip') {Set-StorageFixture $dir 'frames\shot0000.jpg'}
    Complete-FestivalCaptures $id $Mode -KeepCaptures:$Pin -VerifiedMix:(!$Incomplete) | Out-Null
    $mark=Join-Path $dir '.festival-captures.json'
    if (Test-Path -LiteralPath $mark) {
        [IO.File]::SetLastWriteTimeUtc($mark,[datetime]::UtcNow.Date.AddDays(-1).AddSeconds($Number))
    }
    return $dir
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
    foreach ($name in $printNames) {
        Assert-StorageFixture $first $name $false
        Assert-StorageFixture $second $name $true
    }
    foreach ($name in $otherPrints) {Assert-StorageFixture $first $name $true}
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
    foreach ($name in $printNames) {
        Assert-StorageFixture $pin $name $true
        Assert-StorageFixture $third $name $true
    }
    $failed=Join-Path $probes 'deadbeef02'
    Set-StorageFixture $failed 'turns.log' 'FESTIVAL_PROBE_FAIL turns'
    Set-StorageFixture $failed $printNames[0]
    $trial=[IO.DirectoryInfo]::new($failed)
    if (@(Get-FestivalCameraFiles $trial).Count) {throw 'Failed prints must be left intact'}
    Set-StorageFixture $failed 'turns.log' 'FESTIVAL_PROBE_OK turns 960x540'
    Set-StorageFixture $failed 'turns-prints\.keep'
    if (@(Get-FestivalCameraFiles $trial).Count) {throw 'Pinned print folder was included'}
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
    $dry=New-TestMixFixture 61 'Actions' -Incomplete
    $pair1=New-TestMixFixture 62 'Actions'
    $pair2=New-TestMixFixture 63 'Actions'
    $pair3=New-TestMixFixture 64 'Actions'
    Assert-StorageFixture $dry 'sound.wav' $true
    Assert-StorageFixture $pair1 'sound.wav' $false
    Assert-StorageFixture $pair1 'clip.wav' $true
    Assert-StorageFixture $pair2 'sound.wav' $true
    Assert-StorageFixture $pair3 'sound.wav' $true
    $wave1=New-TestMixFixture 31
    $wave2=New-TestMixFixture 32
    $wave3=New-TestMixFixture 33
    Assert-StorageFixture $wave1 'sound.wav' $false
    Assert-StorageFixture $wave1 'clip.wav' $true
    Assert-StorageFixture $wave2 'sound.wav' $true
    Assert-StorageFixture $wave3 'sound.wav' $true
    $changed=Join-Path $wave2 'sound.wav'
    $stamp=[IO.File]::GetLastWriteTimeUtc($changed)
    $samples=[IO.File]::ReadAllBytes($changed)
    $samples[46]=4
    [IO.File]::WriteAllBytes($changed,$samples)
    [IO.File]::SetLastWriteTimeUtc($changed,$stamp)
    $saved=New-TestMixFixture 34 -Pin
    $aborted=New-TestMixFixture 35 -Incomplete
    $unknown=New-TestMixFixture 36 'Solo'
    [void](New-TestMixFixture 37)
    [void](New-TestMixFixture 38)
    foreach ($folder in $wave2,$saved,$aborted,$unknown) {Assert-StorageFixture $folder 'sound.wav' $true}
    Assert-StorageFixture $wave3 'sound.wav' $false
    $oldClip=New-TestMixFixture 39 'TurnClip' -Incomplete
    $doneClip=New-TestMixFixture 40 'TurnClip'
    [void](New-TestMixFixture 41 'TurnClip')
    [void](New-TestMixFixture 42 'TurnClip')
    Assert-StorageFixture $oldClip 'frames\shot0000.jpg' $false
    Assert-StorageFixture $oldClip 'sound.wav' $true
    Assert-StorageFixture $doneClip 'frames\shot0000.jpg' $false
    Assert-StorageFixture $doneClip 'sound.wav' $false
    Assert-StorageFixture $doneClip 'clip.wav' $true
    Write-Output 'Mix retention PASS | sound-only, captured video source, changed PCM, protected runs, unmarked audio'
    # A movie can consume only the exact inputs just read by the encoder.
    # Retained, pinned or subsequently changed runs must remain untouched.
    foreach ($test in 51..54) {
        $id=$test.ToString('x10')
        $dir=New-TestMixFixture $test 'TurnClip' -Incomplete
        $run=[IO.DirectoryInfo]::new($dir)
        $frames=@(Get-FestivalCameraFiles $run)
        $mix=Get-FestivalTestMix $run
        $proof=(Get-FestivalOutputKey ($frames+@($mix)))+'-'+(Get-FileHash -LiteralPath $mix.FullName).Hash
        Set-StorageFixture $dir 'movie.mp4'
        if ($test -eq 52) {Set-StorageFixture $dir 'frames\shot0000.jpg' 'changed after encode'}
        if ($test -eq 53) {
            $priorTime=$mix.LastWriteTimeUtc
            $bytes=[IO.File]::ReadAllBytes($mix.FullName)
            $bytes[47]=1
            [IO.File]::WriteAllBytes($mix.FullName,$bytes)
            [IO.File]::SetLastWriteTimeUtc($mix.FullName,$priorTime)
        }
        Complete-FestivalCaptures $id 'TurnClip' -VerifiedMix -MovieKey $proof -KeepCaptures:($test -eq 54) | Out-Null
        foreach ($src in 'frames\shot0000.jpg','sound.wav') {Assert-StorageFixture $dir $src ($test -ne 51)}
        foreach ($keep in 'clip.wav','movie.mp4') {Assert-StorageFixture $dir $keep $true}
    }
    Set-StorageFixture (Join-Path $work 'dist') 'existing.mp4'
    foreach ($name in 'existing','..','..\outside','other.mp4','CON','sub\file','two.dots..','X:bad') {
        $rejected=$false
        try {[void](Get-FestivalMovieTarget $name 960 540)} catch {$rejected=$true}
        if (!$rejected) {throw 'Invalid or occupied movie target accepted'}
    }
    Write-Output 'Export PASS | verified sources, modified frames, changed mix, pins, movie and target path'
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
    Write-Output 'Storage PASS | recent runs, verified print files, protected FrontPages, budget, pinned and modified files, exports, unknowns, links, cache identity, live Unity, compile retry'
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
