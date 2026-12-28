# Unity includes all Resources in every player. Copy only Festival dependencies, preserving
# source GUIDs, without renaming or temporarily hiding assets while the original project is open.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$unity=Join-Path $repo 'unity'
$items=@(
    'Assets\Editor.meta','Assets\Editor\FestivalBuild.cs','Assets\Editor\FestivalBuild.cs.meta',
    'Assets\Editor\FestivalInkAudit.cs','Assets\Editor\FestivalInkAudit.cs.meta',
    'Assets\Scenes.meta','Assets\Scenes\Festival.unity','Assets\Scenes\Festival.unity.meta',
    'Assets\Resources.meta','Assets\Resources\KoreanFont.otf','Assets\Resources\KoreanFont.otf.meta',
    'Assets\Resources\StreetInk.shader','Assets\Resources\StreetInk.shader.meta',
    'Assets\Resources\PulseFloor.shader','Assets\Resources\PulseFloor.shader.meta',
    'Assets\Resources\NeonPaper.shader','Assets\Resources\NeonPaper.shader.meta',
    'Assets\Resources\FinalCut.shader','Assets\Resources\FinalCut.shader.meta',
    'Assets\Resources\OFL.txt','Assets\Resources\OFL.txt.meta','Assets\Fortune.meta',
    'Packages\manifest.json','Packages\packages-lock.json'
)
# Older casts stay in the project. Stage only the PNGs linked by this scene, plus its Windows icon.
$festival=[IO.File]::ReadAllText((Join-Path $unity 'Assets\Scenes\Festival.unity'))
$items+=Get-ChildItem -LiteralPath (Join-Path $unity 'Assets\Fortune') -File -Recurse |
    ForEach-Object {
        $relative=$_.FullName.Substring($unity.Length+1)
        if ($_.Name -like '*.png.meta') {
            $guid=[regex]::Match([IO.File]::ReadAllText($_.FullName),'(?m)^guid: ([0-9a-f]{32})').Groups[1].Value
            if (!$guid) { throw "Missing image GUID in $relative" }
            if ($festival.Contains($guid) -or $relative -eq 'Assets\Fortune\AfterHours\Bite.png.meta') {
                $relative.Substring(0,$relative.Length-5)
                $relative
            }
        } elseif ($_.Extension -in '.meta','.cs','.ttf','.txt') {
            $relative
        }
    }
$items+=Get-ChildItem -LiteralPath (Join-Path $unity 'ProjectSettings') -File |
    Where-Object { $_.Extension -eq '.asset' -or $_.Name -eq 'ProjectVersion.txt' } |
    ForEach-Object { $_.FullName.Substring($unity.Length+1) }

. (Join-Path $PSScriptRoot 'FestivalStage.ps1')
$version=[IO.File]::ReadAllText((Join-Path $unity 'ProjectSettings\ProjectVersion.txt')).Trim()
$stage=Get-FestivalStage (Join-Path $repo 'build') $items $version
foreach ($relative in $items) {
    $source=Join-Path $unity $relative
    $destination=Join-Path $stage $relative
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $destination))
    if ($relative -eq 'ProjectSettings\EditorBuildSettings.asset') {
        $scene=[IO.File]::ReadAllText((Join-Path $unity 'Assets\Scenes\Festival.unity.meta'))
        $id=[regex]::Match($scene,'(?m)^guid: ([0-9a-f]{32})').Groups[1].Value
        if (!$id) { throw 'Missing Festival scene GUID' }
        $yaml=[IO.File]::ReadAllText($source).Replace('Assets/Scenes/Main.unity','Assets/Scenes/Festival.unity')
        $yaml=$yaml -replace '(?m)(path: Assets/Scenes/Festival.unity\s+guid: )[0-9a-f]{32}',('${1}'+$id)
        [IO.File]::WriteAllText($destination,$yaml,[Text.UTF8Encoding]::new($false))
    } elseif (-not (Test-Path -LiteralPath $destination) -or
        (Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $destination).Hash) {
        Copy-Item -LiteralPath $source -Destination $destination -Force
    }
}
Write-Output $stage
