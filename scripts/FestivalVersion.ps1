# Use one version for local validation, cross-version tests and packaging.
function Get-FestivalVersion {
    $editorBuild=Join-Path (Split-Path -Parent $PSScriptRoot) 'unity\Assets\Editor\FestivalBuild.cs'
    $versionLine=@(Select-String -LiteralPath $editorBuild -Pattern '^\s*PlayerSettings\.bundleVersion\s*=\s*"([0-9]+\.[0-9]+\.[0-9]+)";')
    if ($versionLine.Count -ne 1) { throw 'Missing or ambiguous player version in FestivalBuild.cs' }
    return $versionLine[0].Matches[0].Groups[1].Value
}

function Assert-FestivalPlayerVersion([string]$Folder,[string[]]$Expected) {
    $marker=Join-Path $Folder 'festival.version'
    if(!(Test-Path -LiteralPath $marker -PathType Leaf)) {return}
    $version=[IO.File]::ReadAllText($marker).Trim()
    if($version -notin $Expected) {
        throw "Unexpected QA version $version in $Folder. Expected $($Expected -join ', '). Check Build-Unity.ps1 -Target FestivalQA."
    }
}
