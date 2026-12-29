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

# Bind the player and the two network helpers built in the same run. The
# version file is written by Unity before dotnet publish or Cargo runs.
function Get-FestivalBuildHashes([string]$Folder) {
    $files='Sillyeok_Data\Managed\Assembly-CSharp.dll','Relay\FortuneRelay.dll','Relay\FestivalTransit.exe'
    $lines=foreach($file in $files) {
        $hash=Get-FileHash -LiteralPath (Join-Path $Folder $file) -Algorithm SHA256 -ErrorAction Stop
        $hash.Hash+'  '+$file
    }
    return $lines -join [Environment]::NewLine
}

function Assert-FestivalBuildHashes([string]$Folder) {
    $record=Join-Path $Folder 'festival.build.sha256'
    if(!(Test-Path -LiteralPath $record -PathType Leaf) -or
       [IO.File]::ReadAllText($record) -cne (Get-FestivalBuildHashes $Folder)) {
        throw "게임과 Relay 빌드가 일치하지 않습니다. Build-Unity.ps1 -Target $(Split-Path -Leaf $Folder) 명령으로 다시 빌드하세요."
    }
}
