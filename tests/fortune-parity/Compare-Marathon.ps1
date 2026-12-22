# Compare two runs of the same mode, using matching starting seeds and strides.
# Both Unity's marathon.log and the output of Test-Festival.ps1 are supported.
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position=0)][string[]]$Path,
    [ValidateRange('Positive')][int]$MinimumGames=1
)
$ErrorActionPreference='Stop'

function Read-FestivalMarathon([string]$File) {
    $games=[System.Collections.Generic.List[object]]::new()
    $size=$null
    $complete=$false
    $sawTurn=$turns=$false
    $turnPattern='^FESTIVAL_TURN_MARATHON_OK games=(?<games>\d+) manual=(?<manual>\d+) auto=(?<auto>\d+) ' +
                 'reviewed=(?<reviewed>\d+) duets=\d+ paused=\d+ rematches=(?<rematches>\d+)$'
    $wins=$contacts=$presses=$frames=0
    $pattern='^FESTIVAL_MARATHON(?<end>_OK)? seconds=\d+(?:\.\d+)? games=(?<game>\d+) wins=(?<wins>\d+) ' +
             'contacts=(?<hits>\d+) inputs=(?<press>\d+) frames=(?<frames>\d+)(?: |$)'
    foreach ($line in (Get-Content -LiteralPath $File -Encoding utf8)) {
        if ($line -match '^FESTIVAL_PROBE_FAIL') { throw "Failed probe in $File" }
        if ($line -match '^FESTIVAL_PROBE_OK marathon (\d+x\d+)$') {
            if ($size) { throw "Multiple sessions in $File" }
            $size=$Matches[1]
        }
        if ($line -match '^FESTIVAL_TURN_RUN_') { $sawTurn=$true }
        if ($line -match '^FESTIVAL_TURN_MARATHON') {
            if ($complete -or $turns -or $line -notmatch $turnPattern) {throw "Unexpected turn summary in $File"}
            if ([int]$Matches.games -ne $games.Count -or [int]$Matches.manual+[int]$Matches.auto -ne $presses -or
                [int]$Matches.manual -lt $games.Count -or [int]$Matches.reviewed -gt [int]$Matches.auto -or
                [int]$Matches.rematches -ne [Math]::Ceiling($games.Count/2)) {throw "Incorrect turn totals in $File"}
            $turns=$true
            continue
        }
        if ($line -notmatch '^FESTIVAL_MARATHON') { continue }
        if ($complete -or $line -notmatch $pattern) { throw "Unexpected marathon record in $File" }
        $number=[int]$Matches.game
        $winCount=[int]$Matches.wins
        $hitCount=[int]$Matches.hits
        $inputCount=[int]$Matches.press
        $frameCount=[int]$Matches.frames
        if ($Matches.end) {
            # Time and memory are sampled again, but the counters must not move.
            if ($number -ne $games.Count -or $winCount -ne $wins -or $hitCount -ne $contacts -or
                $inputCount -ne $presses -or $frameCount -ne $frames) {
                throw "Summary disagrees with the last game in $File"
            }
            $complete=$true
            continue
        }
        if ($number -ne ($games.Count+1) -or ($winCount-$wins) -notin 0,1 -or $hitCount -le $contacts -or
            $inputCount -le $presses -or $frameCount -le $frames) {
            throw "Invalid counters at game $number in $File"
        }
        $games.Add([pscustomobject]@{
            Won=$winCount-$wins
            Contacts=$hitCount-$contacts
            Inputs=$inputCount-$presses
        })
        $wins,$contacts,$presses,$frames=$winCount,$hitCount,$inputCount,$frameCount
    }
    if ($sawTurn -and !$turns) {throw "Missing turn summary in $File"}
    if (!$size -or !$complete -or $games.Count -lt $MinimumGames) {
        throw "Need a completed probe with at least $MinimumGames games in $File"
    }
    Write-Verbose "$size $($games.Count) games, $wins wins, $contacts contacts, $presses inputs in $File"
    [pscustomobject]@{File=$File; Size=$size; Games=$games; Turns=$turns}
}

$files=@($Path | ForEach-Object { (Resolve-Path -LiteralPath $_).ProviderPath })
if ($files.Count -lt 2 -or ($files | Sort-Object -Unique | Measure-Object).Count -ne $files.Count) {
    throw 'Specify at least two distinct Marathon logs.'
}
$runs=@($files | ForEach-Object { Read-FestivalMarathon $_ })
if (($runs.Turns | Sort-Object -Unique | Measure-Object).Count -ne 1) {
    throw 'Compare TurnMarathon separately from Marathon.'
}
$common=($runs | ForEach-Object { $_.Games.Count } | Measure-Object -Minimum).Minimum
$different=$largest=$won=$total=0
for ($i=0; $i -lt $common; $i++) {
    $first=$runs[0].Games[$i]
    $won+=$first.Won
    $total+=$first.Contacts
    $low=$high=$first.Inputs
    foreach ($run in $runs) {
        $sample=$run.Games[$i]
        if ($sample.Won -ne $first.Won -or $sample.Contacts -ne $first.Contacts) {
            throw ("Game $($i+1) in $($run.File) differs from $($runs[0].File). " +
                "Wins $($first.Won)/$($sample.Won), contacts $($first.Contacts)/$($sample.Contacts)")
        }
        $low=[Math]::Min($low,$sample.Inputs)
        $high=[Math]::Max($high,$sample.Inputs)
    }
    if ($low -ne $high) {
        if ($runs[0].Turns) {throw "Turn count differs at game $($i+1): $low/$high"}
        $different++
    }
    $largest=[Math]::Max($largest,$high-$low)
}
[pscustomobject]@{
    Mode=if ($runs[0].Turns) {'TurnMarathon'} else {'Marathon'}
    Screens=$runs.Size -join ', '
    GamesPerRun=($runs | ForEach-Object { $_.Games.Count }) -join ', '
    Compared=[int]$common
    Wins=$won
    Contacts=$total
    GamesWithDifferentInputs=$different
    LargestInputDifference=$largest
}
