# Only completed jobs marked by this checkout are eligible. Never accept a removal
# path from a marker. Keep regular players, archives, finished videos and saves.
. (Join-Path $PSScriptRoot 'FestivalStage.ps1')

function Test-FestivalStoragePath([string]$Path) {
    $repo=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
    $dir=[IO.DirectoryInfo]::new($Path)
    if ($dir.FullName -ne $Path -or !$Path.StartsWith($repo+'\',[StringComparison]::OrdinalIgnoreCase)) {return $false}
    while ($dir) {
        if (!$dir.Exists -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) {return $false}
        if ($dir.FullName -eq $repo) {return $true}
        $dir=$dir.Parent
    }
    return $false
}

function Get-FestivalManagedRuns([string]$Root,[string]$Pattern,[string]$Marker) {
    if (!(Test-FestivalStoragePath $Root)) {return}
    foreach ($dir in [IO.DirectoryInfo]::new($Root).EnumerateDirectories()) {
        if ($dir.Name -cnotmatch $Pattern -or $dir.Attributes -band [IO.FileAttributes]::ReparsePoint) {continue}
        $file=[IO.FileInfo]::new((Join-Path $dir.FullName $Marker))
        if (!$file.Exists -or $file.Length -gt 2048 -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            (Test-Path -LiteralPath (Join-Path $dir.FullName '.keep'))) {continue}
        try {$meta=ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($file.FullName)) -ErrorAction Stop}
        catch {continue}
        if ($meta.v -ne 1 -or $meta.name -cne $dir.Name -or $meta.key -cnotmatch '^[A-F0-9]{12}$' -or
            $meta.mode -notmatch '^[a-z0-9]+$' -or $meta.bytes -notmatch '^\d{1,16}$') {continue}
        $mix=''
        if ($meta.PSObject.Properties['mix']) {
            if ($meta.mix -isnot [string] -or $meta.mix -cnotmatch '^[A-F0-9]{64}$' -or
                $Marker -ne '.festival-captures.json' -or $meta.mode -notmatch '^([a-z]*Clip|Sound|Story|Court|Combat|Actions)$') {continue}
            $mix=$meta.mix
        }
        [pscustomobject]@{Dir=$dir; Marker=$file; Ended=$file.LastWriteTimeUtc; Mode=$meta.mode; Key=$meta.key; Bytes=[long]$meta.bytes; Mix=$mix}
    }
}

function Set-FestivalManagedRun([IO.DirectoryInfo]$Dir,[string]$Marker,[string]$Mode,[string]$Key,[long]$Bytes,[string]$Mix='') {
    $file=Join-Path $Dir.FullName $Marker
    if (!(Test-FestivalStoragePath $Dir.FullName) -or (Test-Path -LiteralPath (Join-Path $Dir.FullName '.keep'))) {return}
    if (Test-Path -LiteralPath $file) {
        $old=Get-Item -LiteralPath $file -Force
        if ($old.PSIsContainer -or ($old.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $old.LinkType) {return}
    }
    $meta=@{v=1; name=$Dir.Name; mode=$Mode; key=$Key; bytes=$Bytes}
    if ($Mix) {$meta.mix=$Mix}
    [IO.File]::WriteAllText($file,($meta|ConvertTo-Json -Compress),[Text.UTF8Encoding]::new($false))
}

function Get-FestivalCameraFiles([IO.DirectoryInfo]$Dir) {
    # The image names below are written by FestivalGame.Shot and the guide
    # export probes. Do not descend into saved comics, albums or profiles.
    foreach ($file in $Dir.EnumerateFiles('*.png')) {
        if ($file.Name -cmatch '^(solo|turns|night|host|guest[23]?|album|latejoin|press|crowd|profile|marathon|sound)-[A-Za-z0-9_-]+\.png$' -and
            !($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {$file}
    }
    foreach ($sub in 'frames','guide','strips') {
        $from=[IO.DirectoryInfo]::new((Join-Path $Dir.FullName $sub))
        if (!$from.Exists -or $from.Attributes -band [IO.FileAttributes]::ReparsePoint) {continue}
        $pattern=switch($sub) {frames {'^shot\d{4,8}\.jpg$'} guide {'^\d{3}\.jpg$'} strips {'^\d{2}\.jpg$'}}
        foreach ($file in $from.EnumerateFiles('*.jpg')) {
            if ($file.Name -cmatch $pattern -and !($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {$file}
        }
    }
    # Exports made by the QA player live in dedicated, flat directories.
    # Never visit FrontPages, including old QA profiles. Ignore failed probes
    # and files not named by NewsPrint.Save, even within a marked run.
    foreach ($probe in 'night','turns','press') {
        $from=[IO.DirectoryInfo]::new((Join-Path $Dir.FullName ($probe+'-prints')))
        if (!$from.Exists -or ($from.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            (Test-Path -LiteralPath (Join-Path $from.FullName '.keep'))) {continue}
        $log=[IO.FileInfo]::new((Join-Path $Dir.FullName ($probe+'.log')))
        if (!$log.Exists -or ($log.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            !(Select-String -LiteralPath $log.FullName -CaseSensitive -Pattern "^FESTIVAL_PROBE_OK $probe [0-9]+x[0-9]+$" -Quiet)) {continue}
        $prefix=switch ($probe) {
            night {'파도랜드_(?:사원증|사고첩)'}
            turns {'실력겜_블랙박스'}
            press {'(?:파도일보|파도랜드_기념사진)'}
        }
        $pattern='^'+$prefix+'_[0-9]{8}_[0-9]{6}_[0-9]{3}_[a-f0-9]{6}\.png$'
        foreach ($file in $from.EnumerateFiles('*.png')) {
            if ($file.Name -cmatch $pattern -and !($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {$file}
        }
    }
}

function Get-FestivalOutputKey([IO.FileInfo[]]$Files) {
    $rows=foreach ($file in $Files) {
        $file.Directory.Name+'\'+$file.Name+'|'+$file.Length+'|'+$file.LastWriteTimeUtc.Ticks
    }
    Get-FestivalFileKey $rows
}

# Audio is opt-in per completed QA run. Old markers cover images only.
# Use only the fixed name and format written by FestivalGame.SaveMix.
function Get-FestivalTestMix([IO.DirectoryInfo]$Dir) {
    $f=[IO.FileInfo]::new((Join-Path $Dir.FullName 'sound.wav'))
    if (!$f.Exists -or $f.Length -le 44 -or $f.Length -gt 40MB -or $f.Length%4 -ne 0 -or
        $f.Attributes -band [IO.FileAttributes]::ReparsePoint -or $f.LinkType) {return}
    $file=$f.OpenRead()
    try {
        $header=[byte[]]::new(44)
        if ($file.Read($header,0,44) -ne 44 -or
            [Text.Encoding]::ASCII.GetString($header,0,4) -ne 'RIFF' -or
            [BitConverter]::ToInt32($header,4) -ne $f.Length-8 -or
            [Text.Encoding]::ASCII.GetString($header,8,8) -ne 'WAVEfmt ' -or
            [BitConverter]::ToInt32($header,16) -ne 16 -or
            [BitConverter]::ToInt16($header,20) -ne 1 -or [BitConverter]::ToInt16($header,22) -ne 2 -or
            [BitConverter]::ToInt32($header,24) -ne 24000 -or [BitConverter]::ToInt32($header,28) -ne 96000 -or
            [BitConverter]::ToInt16($header,32) -ne 4 -or [BitConverter]::ToInt16($header,34) -ne 16 -or
            [Text.Encoding]::ASCII.GetString($header,36,4) -ne 'data' -or
            [BitConverter]::ToInt32($header,40) -ne $f.Length-44) {return}
    } finally {$file.Dispose()}
    $f
}

function Complete-FestivalCaptures([string]$Id,[string]$Mode,[switch]$KeepCaptures,[switch]$VerifiedMix,[string]$MovieKey='') {
    if ($Id -cnotmatch '^[a-f0-9]{10}$' -or $Mode -notmatch '^[a-z0-9]+$') {throw 'Unexpected QA id or mode'}
    $root=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\FestivalQA\Checks'
    $dir=[IO.DirectoryInfo]::new((Join-Path $root $Id))
    if (!(Test-FestivalStoragePath $dir.FullName)) {return}
    $marker='.festival-captures.json'
    if ($KeepCaptures) {
        $keep=Join-Path $dir.FullName '.keep'
        if (!(Test-Path -LiteralPath $keep)) {[IO.File]::Open($keep,[IO.FileMode]::CreateNew).Dispose()}
    } else {
        $frames=@(Get-FestivalCameraFiles $dir)
        $mix=''
        if ($VerifiedMix -and $Mode -match '^([a-z]*Clip|Sound|Story|Court|Combat|Actions)$') {
            $wave=Get-FestivalTestMix $dir
            if ($wave) {
                $mix=(Get-FileHash -Algorithm SHA256 -LiteralPath $wave.FullName).Hash
                $frames+=$wave
            }
        }
        if ($frames.Count) {
            Set-FestivalManagedRun $dir $marker $Mode (Get-FestivalOutputKey $frames) ($frames | Measure-Object Length -Sum).Sum $mix
        }
    }
    $runs=@(Get-FestivalManagedRuns $root '^[a-f0-9]{10}$' $marker | Sort-Object Ended -Descending)
    $seen=@{}
    $used=0L
    $freed=0L
    foreach ($run in $runs) {
        # Retire only the just-verified source frames and WAV. The movie
        # itself is outside Checks. Mismatches keep the normal protection.
        $exported=$run.Dir.Name -ceq $Id -and $VerifiedMix -and $run.Mix -and
            $Mode -match '^([a-z]*Clip|Story|Court|Combat)$' -and $MovieKey -ceq ($run.Key+'-'+$run.Mix)
        if (!$exported) {
            $seen[$run.Mode]++
            if ($run.Dir.Name -eq $Id -or ($seen[$run.Mode] -le 2 -and $used+$run.Bytes -le 2GB)) {
                $used+=$run.Bytes
                continue
            }
        }
        $path=$run.Dir.FullName
        if (!(Test-FestivalStoragePath $path) -or $run.Dir.Parent.FullName -ne $root) {continue}
        $frames=@(Get-FestivalCameraFiles $run.Dir)
        if ($run.Mix) {
            $wave=Get-FestivalTestMix $run.Dir
            if (!$wave -or (Get-FileHash -Algorithm SHA256 -LiteralPath $wave.FullName).Hash -cne $run.Mix) {continue}
            $frames+=$wave
        }
        if (!$frames.Count -or (Get-FestivalOutputKey $frames) -cne $run.Key) {continue}
        # Recheck each parent before touching any file. No recursive QA deletion.
        foreach ($folder in @($frames.DirectoryName | Select-Object -Unique)) {
            if (!(Test-FestivalStoragePath $folder) -or
                ($folder -ne $path -and [IO.Path]::GetDirectoryName($folder) -ne $path)) {throw 'Unexpected image directory'}
        }
        if ((Test-Path -LiteralPath (Join-Path $path '.keep')) -or !$run.Marker.Exists) {continue}
        foreach ($file in $frames) {Remove-Item -LiteralPath $file.FullName -ErrorAction Stop}
        Remove-Item -LiteralPath $run.Marker.FullName -ErrorAction Stop
        $freed+=$run.Bytes
    }
    if ($freed) {Write-Output "Retired $([math]::Round($freed/1MB,1)) MiB of temporary QA captures"}
}

function Get-FestivalStageStamp([IO.DirectoryInfo]$Dir) {
    if ($Dir.Name -cnotmatch '^FestivalCode-[A-F0-9]{12}-[1-9]\d*$' -or !(Test-FestivalStoragePath $Dir.FullName)) {return}
    $names=@('Assets','Library','Logs','Packages','ProjectSettings','UserSettings','.festival-stage.json')
    foreach ($entry in $Dir.EnumerateFileSystemInfos()) {
        if ($entry.Name -notin $names -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {return}
    }
    $relative=[Collections.Generic.List[string]]::new()
    $inputInfo=[Collections.Generic.List[string]]::new()
    $opts=[IO.EnumerationOptions]::new()
    $opts.RecurseSubdirectories=$true
    $opts.IgnoreInaccessible=$false
    $opts.AttributesToSkip=0
    foreach ($entry in $Dir.EnumerateFileSystemInfos('*',$opts)) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) {return}
        if ($entry.Attributes -band [IO.FileAttributes]::Directory) {continue}
        $name=$entry.FullName.Substring($Dir.FullName.Length+1)
        if ($name -notmatch '^(Assets|Packages|ProjectSettings)\\') {continue}
        $relative.Add($name)
        $inputInfo.Add($name+'|'+$entry.Length+'|'+$entry.LastWriteTimeUtc.Ticks)
    }
    foreach ($need in 'Assets\Scenes\Festival.unity','Assets\Editor\FestivalBuild.cs','ProjectSettings\ProjectVersion.txt','Packages\manifest.json') {
        if (!$relative.Contains($need)) {return}
    }
    # Only a real stage generated from this resource set and editor version.
    $version=[IO.File]::ReadAllText((Join-Path $Dir.FullName 'ProjectSettings\ProjectVersion.txt')).Trim()
    $key=Get-FestivalStageGroup $relative.ToArray() $version
    if ($Dir.Name -cnotlike "FestivalCode-$key-*") {return}
    Get-FestivalFileKey $inputInfo.ToArray()
}

# A failed batch compile can leave an empty UnityLockfile, forcing a new
# import cache on every retry. Only the caller that waited for that process
# can release its own marker. Do not sweep locks while selecting a project.
function Reset-FestivalFailedBuild([string]$Stage,[datetime]$StartedUtc,[datetime]$EndedUtc) {
    $root=Join-Path (Split-Path -Parent $PSScriptRoot) 'build'
    $dir=[IO.DirectoryInfo]::new($Stage)
    if ($dir.Parent.FullName -ne $root -or $dir.FullName -ne $Stage -or
        $dir.Name -cnotmatch '^FestivalCode-[A-F0-9]{12}-[1-9]\d*$' -or
        $StartedUtc -ge $EndedUtc -or $EndedUtc -gt [datetime]::UtcNow) {return}
    $temp=Join-Path $Stage 'Temp'
    if (!(Test-FestivalStoragePath $temp) -or (Test-Path -LiteralPath (Join-Path $Stage '.keep'))) {return}
    $path=Join-Path $temp 'UnityLockfile'
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {return}
    $lock=Get-Item -LiteralPath $path -Force
    if ($lock.Length -ne 0 -or $lock.LinkType -or $lock.Attributes -band [IO.FileAttributes]::ReparsePoint -or
        $lock.LastWriteTimeUtc -lt $StartedUtc -or $lock.LastWriteTimeUtc -gt $EndedUtc -or
        $lock.CreationTimeUtc -lt $StartedUtc -or $lock.CreationTimeUtc -gt $EndedUtc) {return}
    try {
        $handle=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
    } catch [IO.IOException] {return}
    try {
        if ($handle.Length -ne 0) {return}
    } finally { $handle.Dispose() }
    $again=Get-Item -LiteralPath $path -Force
    if ($again.LastWriteTimeUtc -ne $lock.LastWriteTimeUtc -or $again.CreationTimeUtc -ne $lock.CreationTimeUtc -or
        $again.Length -ne 0 -or $again.LinkType -or ($again.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        !(Test-FestivalStoragePath $temp) -or (Resolve-Path -LiteralPath $path).Path -ne $path) {return}
    Remove-Item -LiteralPath $path -ErrorAction Stop
    Write-Output "Festival build cache available for retry: $($dir.Name)"
}

function Complete-FestivalBuildCache([string]$Stage) {
    $root=Join-Path (Split-Path -Parent $PSScriptRoot) 'build'
    $current=[IO.DirectoryInfo]::new($Stage)
    if ($current.Parent.FullName -ne $root) {return}
    $key=Get-FestivalStageStamp $current
    if (!$key) {return}
    $marker='.festival-stage.json'
    Set-FestivalManagedRun $current $marker 'build' $key 0
    # The current cache and one prior compatible fallback can be reused.
    $older=Get-FestivalManagedRuns $root '^FestivalCode-[A-F0-9]{12}-[1-9]\d*$' $marker |
        Where-Object {$_.Dir.FullName -ne $current.FullName -and $_.Mode -eq 'build'} |
        Sort-Object Ended -Descending | Select-Object -Skip 1
    foreach ($run in $older) {
        $path=$run.Dir.FullName
        if ((Get-FestivalStageStamp $run.Dir) -cne $run.Key) {continue}
        $real=(Resolve-Path -LiteralPath $path).Path
        if ($real -ne $path -or $real -eq $current.FullName -or [IO.Path]::GetDirectoryName($real) -ne $root -or
            !(Test-FestivalStoragePath $real) -or (Test-Path -LiteralPath (Join-Path $real 'Temp')) -or
            (Test-Path -LiteralPath (Join-Path $real '.keep'))) {continue}
        $run.Marker.Refresh()
        if (!$run.Marker.Exists -or $run.Marker.LastWriteTimeUtc -ne $run.Ended) {continue}
        Remove-Item -LiteralPath $real -Force -Recurse -ErrorAction Stop
        Write-Output "Retired older Festival build cache $($run.Dir.Name)"
    }
}
