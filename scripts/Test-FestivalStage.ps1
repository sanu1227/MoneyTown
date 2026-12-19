# File selection fixtures only. No Unity Library, no player and no project writes.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'FestivalStage.ps1')
$base=Join-Path (Split-Path -Parent $PSScriptRoot) ('build\stage-checks\'+[guid]::NewGuid().ToString('N'))
$editor='m_EditorVersion: 6000.3.26f1'
$inputFiles=@('Assets\Fortune.meta','Assets\Fortune\Actor.cs','Assets\Fortune\Actor.cs.meta',
    'Assets\Fortune\Stage.png','Assets\Fortune\Stage.png.meta','Packages\manifest.json',
    'ProjectSettings\ProjectVersion.txt')
$addition=@('Assets\Fortune\Stage.cs','Assets\Fortune\Stage.cs.meta')
function Add-FestivalFixture([string]$Dir,[string[]]$Files) {
    foreach ($name in $Files) {
        $path=Join-Path $Dir $name
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path))
        $data=if ($name.EndsWith('ProjectVersion.txt')) {$editor} else {'fixture'}
        [IO.File]::WriteAllText($path,$data)
    }
}
$stage=Get-FestivalStage $base $inputFiles $editor
if ($stage -notlike "$base\FestivalCode-*-1") {throw "Unexpected empty cache path $stage"}
Add-FestivalFixture $stage $inputFiles
if ((Get-FestivalStage $base ($inputFiles+$addition) $editor) -cne $stage) {throw 'Code addition duplicated imports'}
Add-FestivalFixture $stage $addition
if ((Get-FestivalStage $base ($inputFiles+$addition) $editor) -cne $stage) {throw 'Identical selection changed'}
$another=Get-FestivalStage $base $inputFiles $editor
if ($another -eq $stage) {throw 'Dropped code was retained'}
Add-FestivalFixture $another $inputFiles
$renamed=@('Assets\Fortune\Plane.cs','Assets\Fortune\Plane.cs.meta')
if ((Get-FestivalStage $base ($inputFiles+$renamed) $editor) -cne $another) {throw 'Renamed files need clean subset'}
if ((Get-FestivalStage $base $inputFiles 'other') -in $stage,$another) {throw 'Version was ignored'}
if ((Get-FestivalStage $base ($inputFiles+'Assets\Fortune\Ship.png') $editor) -in $stage,$another) {throw 'Resource collision'}
Add-FestivalFixture $another @('Temp\UnityLockfile')
if ((Get-FestivalStage $base $inputFiles $editor) -in $stage,$another) {throw 'Live cache was reused'}
$old=Join-Path $base ('FestivalPlayer-'+(Get-FestivalFileKey $inputFiles))
Add-FestivalFixture $old $inputFiles
if ((Get-FestivalStage $base $inputFiles $editor) -cne $old) {throw 'Cannot reuse exact legacy directory'}
if ((Get-FestivalStage $base $inputFiles 'other') -ceq $old) {throw 'Old editor was ignored'}
if ((Get-FestivalStage $base ($inputFiles+$addition) $editor) -ceq $old) {throw 'Legacy cache expanded in place'}
Add-FestivalFixture $old @('Assets\Fortune\Stray.cs')
if ((Get-FestivalStage $base $inputFiles $editor) -ceq $old) {throw 'Unknown file retained'}
if (!(Test-Path -LiteralPath (Join-Path $stage $addition[0]))) {throw 'Unexpected cache modification'}
Write-Output 'Festival stage PASS | add, identical, removal, rename, version, asset, live, legacy and stray files'
