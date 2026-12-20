# Cache groups keep the resource set and Unity version fixed. Code can be added
# without duplicating imported images. A missing source always gets a clean tree.
function Get-FestivalFileKey([string[]]$Names) {
    $sha=[Security.Cryptography.SHA256]::Create()
    try {
        $bytes=[Text.Encoding]::UTF8.GetBytes((($Names | Sort-Object) -join '|'))
        [BitConverter]::ToString($sha.ComputeHash($bytes),0,6).Replace('-','')
    } finally { $sha.Dispose() }
}

function Test-FestivalStageTree([string]$Stage,[Collections.Generic.HashSet[string]]$Included) {
    if (!(Test-Path -LiteralPath $Stage -PathType Container) -or
        (Get-Item -LiteralPath $Stage -Force).Attributes -band [IO.FileAttributes]::ReparsePoint -or
        (Test-Path -LiteralPath (Join-Path $Stage 'Temp\UnityLockfile'))) {return $false}
    foreach ($root in 'Assets','Packages','ProjectSettings') {
        $dir=Join-Path $Stage $root
        if (!(Test-Path -LiteralPath $dir -PathType Container) -or
            (Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {return $false}
        foreach ($item in Get-ChildItem -LiteralPath $dir -Recurse -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {return $false}
            $relative=$item.FullName.Substring($Stage.Length+1)
            if ($item.PSIsContainer) {
                # Even an empty Assets directory can generate an imported .meta.
                if ($root -eq 'Assets' -and !$Included.Contains($relative+'.meta')) {return $false}
            } elseif (!$Included.Contains($relative)) {return $false}
        }
    }
    return $true
}

function Get-FestivalStageGroup([string[]]$Files,[string]$EditorVersion) {
    $fixed=@($Files | Where-Object {$_ -notmatch '^Assets\\Fortune\\.+\.cs(\.meta)?$'})
    Get-FestivalFileKey ($fixed+@($EditorVersion))
}

function Get-FestivalStage([string]$BuildRoot,[string[]]$Files,[string]$EditorVersion) {
    $included=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($file in $Files) { [void]$included.Add($file) }
    # Only the identical set may use an old-style directory. Old checkouts
    # derive its name from the full list and don't check for orphaned scripts.
    $old=Join-Path $BuildRoot ('FestivalPlayer-'+(Get-FestivalFileKey $Files))
    $priorVersion=Join-Path $old 'ProjectSettings\ProjectVersion.txt'
    if ((Test-FestivalStageTree $old $included) -and (Test-Path -LiteralPath $priorVersion -PathType Leaf) -and
        [IO.File]::ReadAllText($priorVersion).Trim() -ceq $EditorVersion) {return $old}

    $group=Get-FestivalStageGroup $Files $EditorVersion
    $prefix="FestivalCode-$group-"
    if (Test-Path -LiteralPath $BuildRoot -PathType Container) {
        foreach ($candidate in Get-ChildItem -LiteralPath $BuildRoot -Filter "$prefix*" -Directory |
            Where-Object {$_.Name -match ('^'+$prefix+'[0-9]+$')} | Sort-Object LastWriteTimeUtc -Descending) {
            if (Test-FestivalStageTree $candidate.FullName $included) {return $candidate.FullName}
        }
    }
    $i=0
    do { $slot=Join-Path $BuildRoot ($prefix+(++$i)) } while (Test-Path -LiteralPath $slot)
    return $slot
}
