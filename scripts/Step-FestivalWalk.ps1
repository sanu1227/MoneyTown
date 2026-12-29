# Drive only the isolated Windows QA walk whose id was printed by Test-Festival.
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{10}$')][string]$Session,
    [string]$Move='view',
    [ValidateRange(0,30000)][int]$Milliseconds=0
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'FestivalStorage.ps1')
$folder=Join-Path (Split-Path -Parent $PSScriptRoot) "dist\FestivalQA\Checks\$Session"
if(!(Test-FestivalStoragePath $folder)) { throw 'Unknown QA folder' }
$ready=Get-ChildItem -LiteralPath $folder -Filter 'walk???.ready' |
    Where-Object { $_.BaseName -cmatch '^walk[0-9]{3}$' } | Sort-Object Name -Descending | Select-Object -First 1
if(!$ready) { throw 'No walkthrough frame yet' }
$step=$ready.BaseName
if($Move -ceq 'view') { return Join-Path $folder "turns-$step.png" }
if($Move -cnotmatch '^(?:(?:key|hold) [A-Za-z][A-Za-z0-9]*|(?:click|hover) [0-9]{1,4} [0-9]{1,4}|wait|end)$') {
    throw 'Use key Return, click X Y, hover X Y, hold Tab, wait, end or view'
}
$file=Join-Path $folder "$step.txt"
if(Test-Path -LiteralPath $file) { throw 'This frame was already answered' }
$temp=Join-Path $folder ([guid]::NewGuid().ToString('N')+'.pending')
[IO.File]::WriteAllText($temp,"$Move $Milliseconds")
[IO.File]::Move($temp,$file)
if($Move -ceq 'end') { return }
$next='walk{0:000}' -f (1+[int]$step.Substring(4))
$timer=[Diagnostics.Stopwatch]::StartNew()
while(!(Test-Path -LiteralPath (Join-Path $folder "$next.ready"))) {
    if($timer.Elapsed.TotalSeconds -gt 48) { throw "No response for $next. See turns.log" }
    Start-Sleep -Milliseconds 70
}
Join-Path $folder "turns-$next.png"
