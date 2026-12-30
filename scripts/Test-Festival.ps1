param(
    [ValidateRange(800,2560)][int]$Width=1440,
    [ValidateRange(450,1600)][int]$Height=810,
    [ValidateSet('All','Solo','Network','Clip','Court','Combat','TurnClip','RivalClip','ImpactClip','FallClip','EntryClip','FootworkClip','ComebackClip','CrewClip','PaceClip','ReviewClip','GestureClip','ReturnClip','RulingClip','SplashClip','Story','Profile','TurnProfile','Marathon','TurnMarathon','Sound','Crowd','Press','Night','NightClip','Streets','Detours','Booths','Parades','Gauges','Sight','Decks','Pictures','Hands','Recipes','Masks','Ribbons','Transfers','Highlights','Finishes','Tandems','Bonuses','Rescues','Drinks','Charms','Dodges','Kicks','Tunes','Signatures','Turns','Stamps','GoldClip','StuntClip','Broadcast','SignalClip','ClauseClip','Waiver','Bands','Entrance','Actions','Reveals','Simple','Tutorial','Walkthrough','Brief','EndCard','Search','Sparks','SparkClip','Duets','DuetClip')][string]$Mode='All',
    [ValidateRange(2,4)][int]$Players=2,
    [ValidateRange(1,360)][int]$Minutes=30,
    [ValidateRange(1,24)][int]$CrowdSets=1,
    [switch]$Internet,
    [switch]$RelayGap,
    [switch]$ResultGap,
    [switch]$LateReturn,
    [switch]$Regroup,
    [switch]$Chorus,
    [switch]$FullMatch,
    [switch]$Expedition,
    [ValidateRange(0,2)][int]$Pace=0,
    [switch]$Special,
    [switch]$Waiver,
    [string]$PreviousQA,
    [switch]$PreviousHost,
    [switch]$KeepCaptures,
    [ValidatePattern('^[A-Za-z0-9_-]+(,[A-Za-z0-9_-]+)*$')][string]$SavePrefixes,
    [ValidateRange(1,10)][int]$GaugeSets=1,
    [string[]]$GuestSizes,
    [string]$MovieName,
    [ValidateRange(1,6)][int]$ProbeTimeoutMultiplier=1
)
$ErrorActionPreference='Stop'
if($ResultGap -and (!$Internet -or !$FullMatch -or $Mode -ne 'Network' -or $PreviousQA -or $Regroup)) {
    throw 'ResultGap requires current Network, Internet, FullMatch and rematch'
}
if($RelayGap -and (!$Internet -or !$Expedition -or !$FullMatch -or $Mode -ne 'Network' -or $PreviousQA)) {
    throw 'RelayGap requires current Network, Internet, Expedition and FullMatch'
}
if($LateReturn -and (!$FullMatch -or $Mode -notin 'All','Network')) {
    throw 'LateReturn requires Network or All with FullMatch'
}
if($Regroup -and (!$FullMatch -or $Mode -notin 'All','Network')) {
    throw 'Regroup requires Network or All with FullMatch'
}
if ($Expedition -and ($Mode -ne 'Network' -or $Regroup -or $LateReturn -or $Chorus -or ($PreviousQA -and ($Special -or $Waiver)))) {
    throw 'Use Expedition with Network. The optional Special needs current clients.'
}
if($Pace -and ($Mode -ne 'Network' -or $PreviousQA)) {throw 'Use Pace with current Network players'}
if($Special -and !$Expedition) {throw 'Use Special with Expedition'}
if($Waiver -and (!$Expedition -or $Special)){throw 'Use Waiver with Expedition and without Special'}
# Verify the binary against the same version Unity writes into the player.
. (Join-Path $PSScriptRoot 'FestivalVersion.ps1')
$currentBuild=Get-FestivalVersion
# Keep the compatibility list at 0.12 and 0.14 onward.
# Derive the upper bound so the last build is not skipped on version bumps.
$priorBuilds=@('0.12.0')
for($minor=14;$minor -lt ([version]$currentBuild).Minor;$minor++) {
    $priorBuilds+="0.$minor.0"
}
$priorNightBuilds=@($priorBuilds | Where-Object { [version]$_ -ge [version]'0.22.0' })
$screens=@{}
if ($PSBoundParameters.ContainsKey('GuestSizes')) {
    if ($Mode -ne 'Network') { throw 'GuestSizes requires Network mode' }
    $count=$Players-1
    if ($Regroup -and $Players -lt 4) { $count++ }
    if ($GuestSizes.Count -ne $count) { throw "GuestSizes expects $count entries including any late joiner" }
    $screens['host']=@($Width,$Height)
    for ($i=1; $i -le $count; $i++) {
        if ($GuestSizes[$i-1] -notmatch '^([1-9][0-9]{2,3})x([1-9][0-9]{2,3})$') {
            throw 'Use guest dimensions such as 1024x768'
        }
        $w=[int]$Matches[1]
        $h=[int]$Matches[2]
        if ($w -lt 800 -or $w -gt 2560 -or $h -lt 450 -or $h -gt 1600) {
            throw 'Guest sizes need a width of 800..2560 and a height of 450..1600'
        }
        $screenKey=if ($i -eq $Players) { 'latejoin' } elseif ($i -eq 1) { 'guest' } else { "guest$i" }
        $screens[$screenKey]=@($w,$h)
    }
}
$base=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\FestivalQA'
$exe=Join-Path $base 'Sillyeok.exe'
$hub=Join-Path $base 'Relay\FortuneRelay.exe'
if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $hub)) {
    throw 'Build the isolated player with Build-Unity.ps1 -Target FestivalQA'
}
if($PreviousHost -and (!$PreviousQA -or $Mode -ne 'Network')) {
    throw 'PreviousHost requires Network and a separate PreviousQA folder'
}
if($PreviousQA) {
    if($Mode -notin 'Solo','Network'){throw 'Use PreviousQA with Solo or Network'}
    $PreviousQA=[IO.Path]::TrimEndingDirectorySeparator((Resolve-Path -LiteralPath $PreviousQA).Path)
    $info=Join-Path $PreviousQA 'Sillyeok_Data\app.info'
    if($PreviousQA -eq $base -or !(Test-Path -LiteralPath (Join-Path $PreviousQA 'Sillyeok.exe') -PathType Leaf) -or
        !(Test-Path -LiteralPath $info) -or
        (Get-Content -LiteralPath $info -Raw).Trim() -notmatch '^Bokjak\r?\nFestivalChecks$') {
        throw 'Supply a separate FestivalQA build, never the ordinary game folder'
    }
}
if ($PreviousHost) {
    $hub=Join-Path $PreviousQA 'Relay\FortuneRelay.exe'
    if (-not (Test-Path -LiteralPath $hub -PathType Leaf)) {
        throw 'The older host must include its own Relay\FortuneRelay.exe. Use the complete FestivalQA build for that version.'
    }
}
# Fail before creating a Checks directory or running a long match. Keep
# the in-player version check for older builds without a marker.
Assert-FestivalPlayerVersion $base $currentBuild
Assert-FestivalBuildHashes $base
if($PreviousQA) {
    $prior=if($Expedition){$priorNightBuilds}else{$priorBuilds}
    Assert-FestivalPlayerVersion $PreviousQA $prior
}
$peerJunction=$null
if ($MovieName) {
    if ($Mode -notmatch '^([a-z]*Clip|Story|Court|Combat)$') {throw 'MovieName needs a video capture mode'}
    . (Join-Path $PSScriptRoot 'FestivalStorage.ps1')
    . (Join-Path $PSScriptRoot 'FestivalMovie.ps1')
    $movie=Get-FestivalMovieTarget $MovieName $Width $Height
}
$tag=[Guid]::NewGuid().ToString('N').Substring(0,10)
$out=Join-Path $base "Checks\$tag"
New-Item -ItemType Directory -Path $out -ErrorAction Stop | Out-Null
$verifiedMix=$false
$movieKey=''
Write-Output "QA $out"
$join=$null
$owned=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Test-FestivalPrevious([string]$Kind) {
    if (!$PreviousQA) {return $false}
    if ($Mode -eq 'Solo') {return $Kind -eq 'solo'}
    if ($PreviousHost) {return $Kind -eq 'host'}
    return $Kind -match '^(guest[0-9]*|latejoin)$'
}
function Remove-FestivalEmptyCutField($Turn,[string]$Field,[string]$Kind) {
    foreach($cut in $Turn.Cuts) {
        if($cut[$Field] -isnot [long] -or $cut[$Field] -ne 0){throw "Unexpected $Field in $Kind outtake"}
        [void]$cut.Remove($Field)
    }
}
function Remove-FestivalUnusedMasks($Turn,[string]$Kind) {
    foreach($key in 'MaskCount','MaskPower') {
        if($Turn[$key] -isnot [long] -or $Turn[$key] -ne 0) {throw "Unexpected $key in $Kind"}
        [void]$Turn.Remove($key)
    }
    if($Turn.MaskLog -isnot [array] -or $Turn.MaskLog.Length) {throw "Unexpected MaskLog in $Kind"}
    [void]$Turn.Remove('MaskLog')
}
# All probes from this command run on the same PC. Compare timestamps
# of the first frame at a stop; do not estimate delay from log file dates.
function Measure-FestivalArrival($Finishes) {
    $times=@{}
    $logs=Get-ChildItem -LiteralPath $out -Filter '*.log' | Where-Object BaseName -Match '^(host|guest[0-9]*)$'
    if($logs.Count -ne $Players){throw 'Missing room timeline'}
    foreach($log in $logs) {
        $records=Select-String -LiteralPath $log.FullName -Pattern '^FESTIVAL_ROOM_STEP key=(\d+) turn=\d+ ms=(\d+)$'
        $times[$log.BaseName]=@{}
        foreach($line in $records) {
            $groups=$line.Matches[0].Groups
            $times[$log.BaseName][[int]$groups[1].Value]=[long]$groups[2].Value
        }
        if(!(Select-String -LiteralPath $log.FullName -Pattern "^FESTIVAL_RANKED_OK saved=$($Finishes.Length) " -Quiet)){
            throw "Incomplete route estimates on $($log.BaseName)"
        }
    }
    $values=@(foreach($f in $Finishes) {
        $key=[int]$f.Hit.Key
        if($key -eq 0){continue}
        foreach($seat in $times.Keys) {
            if(!$times[$seat].ContainsKey($key)){throw "Missing arrival at stop $key on $seat"}
            if($seat -eq 'host'){continue}
            $gap=[Math]::Abs($times[$seat][$key]-$times.host[$key])
            if($RelayGap -and $key -eq 21){ continue }
            $gap
        }
    }) | Sort-Object
    if(!$values){throw 'No common arrivals'}
    $p95=$values[[int][Math]::Ceiling(.95*$values.Count)-1]
    Write-Output "Room arrivals (excluding forced returns) n=$($values.Count), p95=$p95 ms, max=$($values[-1]) ms"
    if($values[-1] -gt 2000){Write-Warning 'At least one guest took over 2s to see an opening'}
}
function Confirm-FestivalFinishes($Frame) {
    $run=$Frame.Expeditions[0]
    $stops=$run.Finishes
    if($stops -isnot [array]) {throw 'No stage finishes'}
    $index=$rounds=$last=0
    foreach($key in 0..23) {
        if(!($run.Visited -band (1 -shl $key))) {continue}
        $stop=$stops[$index++]
        if($null -eq $stop -or $stop.Hit.Key -ne $key -or $stop.Hit.Turn -lt 1 -or
           $stop.Hit.At -le $last -or $stop.Hit.Delta -eq 0 -or
           ($stop.Team -gt 0) -ne [bool]($run.Victories -band (1 -shl $key))) {
            throw "Wrong last contact at stop $key"
        }
        if($run.Parades) {
            $indexMark=if(($key -band 3) -eq 0){($run.Floats -shr (3*($key -shr 2))) -band 7}else{0}
            if($indexMark) {
                $pool=if($stop.Hit.To -lt 0){$stop.Left}else{$stop.Team}
                if($stop.PoolBefore -le 0 -or $stop.PoolBefore+$stop.Hit.Delta -ne $pool) {throw "Wrong health before parade at $key"}
            } elseif($stop.PoolBefore -ne 0) {throw "Unexpected parade health at $key"}
        }
        $last=$stop.Hit.At
        $rounds+=$stop.Hit.Turn
    }
    if($index -ne $stops.Length -or $index -lt 12 -or $rounds -ne $Frame.Turns[0].Id) {
        throw "Wrong route length $index or turn count $rounds"
    }
}
function Assert-FestivalDeal($Night,[string]$Kind,[bool]$Previous,[int]$CommonMinor,[bool]$OlderHost) {
    if($Previous -and $CommonMinor -lt 66) {
        if($Night.Contains('SpreadRewards')) {throw "Unexpected reward flag in $Kind"}
        return
    }
    # The relay decides the deal. From 0.66 it varies rewards only when
    # all clients support scratch tickets (0.60 onward).
    $spread=$CommonMinor -ge 60 -and (!$OlderHost -or $CommonMinor -ge 66)
    if($Night.SpreadRewards -isnot [bool] -or $Night.SpreadRewards -ne $spread) {
        throw "Wrong reward flag in $Kind"
    }
}
function Get-FestivalLegacyNightResult([IO.FileInfo]$File) {
    $frame=ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($File.FullName)) -AsHashtable
    $kind=$File.BaseName -creplace '-final$',''
    if($frame.Expeditions.Length -ne 1 -or $frame.Turns.Length -ne 1){throw "Missing expedition in $kind"}
    $previous=Test-FestivalPrevious $kind
    $night=$frame.Expeditions[0]
    # A previous guest may receive the new server's finished rewards,
    # but its Unity serializer cannot write the new forecast flag.
    Assert-FestivalDeal $night $kind $previous $commonMinor $PreviousHost
    if(!$previous) {
        [void]$night.Remove('SpreadRewards')
        if($hasScratches) { return ConvertTo-Json -InputObject $frame -Depth 40 -Compress }
        $turn=$frame.Turns[0]
        $priorLog=if($PreviousHost){'host.log'}else{'guest.log'}
        if($night.Scratches -isnot [bool] -or $night.Scratches -or
           $night.ScratchLog -isnot [array] -or $night.ScratchLog.Length) { throw "Unexpected ticket in $kind" }
        foreach($key in 'ScratchRoll','ScratchOwner','ScratchMate') {
            if($night[$key] -isnot [long] -or $night[$key] -ne 0) { throw "Unsettled ticket in $kind" }
            [void]$night.Remove($key)
        }
        foreach($key in 'Scratches','ScratchLog') { [void]$night.Remove($key) }
        if($hasTunes) { return ConvertTo-Json -InputObject $frame -Depth 40 -Compress }
        if($night.Tunes -isnot [bool] -or $night.Tunes -or $night.TuneRoll -isnot [long] -or
           $night.TuneRoll -ne 0 -or $night.TuneLog -isnot [array] -or $night.TuneLog.Length) {
            throw "Unexpected machine repair in $kind"
        }
        foreach($key in 'Tunes','TuneRoll','TuneLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.57\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Kicks -isnot [bool] -or $night.Kicks -or $night.KickRoll -isnot [long] -or
           $night.KickRoll -ne 0 -or $night.KickLog -isnot [array] -or $night.KickLog.Length) {
            throw "Unexpected shoe in $kind"
        }
        foreach($key in 'Kicks','KickRoll','KickLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(55|56)\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Dodges -isnot [bool] -or $night.Dodges -or $night.DodgeRoll -isnot [long] -or
           $night.DodgeRoll -ne 0 -or $night.DodgeLog -isnot [array] -or $night.DodgeLog.Length) {
            throw "Unexpected dodgeball in $kind"
        }
        foreach($key in 'Dodges','DodgeRoll','DodgeLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.54\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Charms -isnot [bool] -or $night.Charms -or $night.CharmRoll -isnot [long] -or
           $night.CharmRoll -ne 0 -or $night.CharmLog -isnot [array] -or $night.CharmLog.Length) {
            throw "Unexpected keyring in $kind"
        }
        foreach($key in 'Charms','CharmRoll','CharmLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.53\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Drinks -isnot [bool] -or $night.Drinks -or $night.FizzRoll -isnot [long] -or
           $night.FizzRoll -ne 0 -or $night.FizzLog -isnot [array] -or $night.FizzLog.Length) {
            throw "Unexpected refill in $kind"
        }
        foreach($key in 'Drinks','FizzRoll','FizzLog') { [void]$night.Remove($key) }
        # 0.51 and 0.52 share the same pre-refill rules.
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(51|52)\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Rescues -isnot [bool] -or $night.Rescues -or $night.RescueRoll -isnot [long] -or
           $night.RescueRoll -ne 0 -or $night.RescueLog -isnot [array] -or $night.RescueLog.Length) {
            throw "Unexpected rescue in $kind"
        }
        foreach($key in 'Rescues','RescueRoll','RescueLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.50\.0\s*$' -Quiet) {
            if(!$night.Parades -or $night.Floats -isnot [long]) {throw "Lost parades in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Parades -isnot [bool] -or $night.Parades -or $night.Floats -isnot [long] -or $night.Floats -ne 0) {
            throw "Unexpected opening parade in $kind"
        }
        [void]$night.Remove('Parades')
        [void]$night.Remove('Floats')
        foreach($stop in $night.Finishes) {
            if($stop.PoolBefore -isnot [long] -or $stop.PoolBefore -ne 0) {throw "Unexpected parade health in $kind"}
            [void]$stop.Remove('PoolBefore')
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.49\.0\s*$' -Quiet) {
            if(!$night.Bonuses -or $night.BonusLog -isnot [array]) {throw "Lost boss gifts in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Bonuses -isnot [bool] -or $night.Bonuses -or $night.BonusRoll -isnot [long] -or
           $night.BonusRoll -ne 0 -or $night.BonusLog -isnot [array] -or $night.BonusLog.Length) {
            throw "Unexpected 2+1 receipts in $kind"
        }
        foreach($key in 'Bonuses','BonusRoll','BonusLog') { [void]$night.Remove($key) }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(47|48)\.0\s*$' -Quiet) {
            if(!$night.Tandems -or $night.PairLog -isnot [array]) {throw "Lost street duets in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Tandems -isnot [bool] -or $night.Tandems -or $night.PairLog -isnot [array] -or $night.PairLog.Length) {
            throw "Unexpected tandem agreement in $kind"
        }
        [void]$night.Remove('Tandems')
        [void]$night.Remove('PairLog')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.46\.0\s*$' -Quiet) {
            Confirm-FestivalFinishes $frame
            if(!$night.Transfers -or $night.Highlights.Length -ne 4*$Players) {throw "Lost highlights in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if(!$PreviousHost) { Confirm-FestivalFinishes $frame }
        elseif($null -ne $night.Finishes -and ($night.Finishes -isnot [array] -or $night.Finishes.Length)) {
            throw "Unexpected route history in $kind"
        }
        [void]$night.Remove('Finishes')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.45\.0\s*$' -Quiet) {
            if(!$night.Transfers -or $night.Highlights.Length -ne 4*$Players) {throw "Lost highlights in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        # The host builds a compact end-of-run summary from public hits.
        # Older hosts never send it. The four totals themselves must match.
        $expectedPeaks=if($PreviousHost){0}else{4*$Players}
        if(($null -eq $night.Highlights -and !$PreviousHost) -or
           ($null -ne $night.Highlights -and ($night.Highlights -isnot [array] -or $night.Highlights.Length -ne $expectedPeaks))) {
            throw "Unexpected result summaries in $kind"
        }
        [void]$night.Remove('Highlights')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.44\.0\s*$' -Quiet) {
            if(!$night.Transfers -or $night.Changes.Length -ne $Players) {throw "Lost transfers in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Transfers -isnot [bool] -or $night.Transfers -or $night.Changes -isnot [array] -or $night.Changes.Count) {
            throw "Unexpected transfer rules in $kind"
        }
        [void]$night.Remove('Transfers')
        [void]$night.Remove('Changes')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(42|43)\.0\s*$' -Quiet) {
            if(!$night.Booths -or $night.Stalls -isnot [long] -or !$night.Ribbons) { throw "Lost booth rules in $kind" }
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Booths -isnot [bool] -or $night.Booths -or $night.Stalls -isnot [long] -or $night.Stalls -ne 0) {
            throw "Unexpected booth rules in $kind"
        }
        [void]$night.Remove('Booths')
        [void]$night.Remove('Stalls')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.41\.0\s*$' -Quiet) {
            if(!$night.Ribbons -or $night.Ties.Length -ne $Players) {throw "Lost ribbon rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        # The live costume log still matches. Only 0.41 and newer can
        # export a settled receipt. An older host cannot send one.
        if($PreviousHost) {
            if($night.PaidMasks.Count) {throw "Unexpected settled masks from old host in $kind"}
        } elseif(($night.PaidMasks -isnot [array]) -or ($night.PaidMasks -join ',') -ne ($turn.MaskLog -join ',')) {
            throw "Lost settled mask log in $kind"
        }
        [void]$night.Remove('PaidMasks')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.40\.0\s*$' -Quiet) {
            if(!$night.Ribbons -or $night.Ties.Length -ne $Players) {throw "Lost ribbon rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Ribbons -isnot [bool] -or $night.Ribbons -or $night.Ties -isnot [array] -or $night.Ties.Count) {
            throw "Unexpected ribbon rules in $kind"
        }
        [void]$night.Remove('Ties')
        [void]$night.Remove('Ribbons')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.39\.0\s*$' -Quiet) {
            $pages=if($turn.MaskCount -eq 0){0}else{5}
            if(!$night.Masks -or $turn.MaskLog -isnot [array] -or $turn.MaskLog.Length -ne $pages) {throw "Lost costume rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Masks -isnot [bool] -or $night.Masks) {throw "Unexpected masks in $kind"}
        [void]$night.Remove('Masks')
        Remove-FestivalUnusedMasks $turn $kind
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(36|37|38)\.0\s*$' -Quiet) {
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        $expectedMenus=0
        if(!$PreviousHost) {
            for($i=0;$i -lt $night.Kits.Length;$i++){
                if($night.Kits[$i].Fired -band 65536){$expectedMenus=$expectedMenus -bor (1 -shl $i)}
            }
        }
        if($night.PaidMenus -isnot [long] -or $night.PaidMenus -ne $expectedMenus){throw "Invalid menu receipt in $kind"}
        [void]$night.Remove('PaidMenus')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.35\.0\s*$' -Quiet) {
            if(!$night.Recipes){throw "Missing recipes in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Recipes -isnot [bool] -or $night.Recipes){throw "Unexpected recipes in $kind"}
        [void]$night.Remove('Recipes')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.34\.0\s*$' -Quiet) {
            if(!$night.Detours){throw "Missing detours in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        foreach($hit in $frame.Hits) {
            if($hit.Drawn -isnot [long] -or $hit.Drawn -lt 0 -or $hit.Drawn -gt 256 -or
                ($hit.Drawn -ne 0 -and ($PreviousHost -or $hit.Order -ne 0 -or $hit.From -lt 0 -or
                    $hit.Partner -ge 0 -or $hit.Source -ne 0))){throw "Unexpected card in $kind"}
            [void]$hit.Remove('Drawn')
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.33\.0\s*$' -Quiet) {
            if(!$night.Detours){throw "Missing detour rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Detours -isnot [bool] -or $night.Detours){throw "Unexpected detours in $kind"}
        [void]$night.Remove('Detours')
        foreach($field in 'Signs','SignScore','SignBefore') {
            if($night[$field] -isnot [long] -or $night[$field] -ne 0){throw "Unexpected $field in $kind"}
            [void]$night.Remove($field)
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.(31|32)\.0\s*$' -Quiet) {
            if(!$night.Habits -or !$night.Visitors -or $night.PaidVisitors -isnot [long] -or $night.PaidVisitors -ne $turn.VisitorMask) {
                throw "Invalid 0.31/0.32 rules or guest list in $kind"
            }
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        $accepted=if($PreviousHost){0}else{$turn.VisitorMask}
        if($night.PaidVisitors -isnot [long] -or $night.PaidVisitors -ne $accepted) {
            throw "Invalid signed guest list in $kind"
        }
        [void]$night.Remove('PaidVisitors')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.30\.0\s*$' -Quiet) {
            if(!$night.Habits -or !$night.Visitors) {throw "Missing 0.30 rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Habits -isnot [bool] -or $night.Habits -or $night.HabitRoll -ne 0 -or $night.HabitTurn -ne 0) {
            throw "Unexpected first impression in $kind"
        }
        foreach($field in 'Habits','HabitRoll','HabitTurn') { [void]$night.Remove($field) }
        foreach($kit in $night.Kits) {
            if($kit.Habit -isnot [Collections.IDictionary] -or $kit.Habit.Keys.Count -ne 13 -or
                @($kit.Habit.Values | Where-Object {$_ -isnot [long] -or $_ -ne 0}).Count) {throw "Unexpected habit memory in $kind"}
            [void]$kit.Remove('Habit')
        }
        Remove-FestivalEmptyCutField $turn 'Habit' $kind
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.29\.0\s*$' -Quiet) {
            if(!$night.Visitors -or !$night.Taped) {throw "Missing 0.29 rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Visitors -isnot [bool] -or $night.Visitors){throw "Unexpected visitors in $kind"}
        [void]$night.Remove('Visitors')
        foreach($field in 'VisitorCount','VisitorMask','PhotoSide') {
            if($turn[$field] -isnot [long] -or $turn[$field] -ne 0){throw "Unexpected $field in $kind"}
            [void]$turn.Remove($field)
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.28\.0\s*$' -Quiet) {
            if(!$night.Taped -or !$night.Armbands -or !$night.Clauses){throw "Missing 0.28 rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        if($night.Taped -isnot [bool] -or $night.Taped){throw "Unexpected tape agreement in $kind"}
        [void]$night.Remove('Taped')
        foreach($kit in $night.Kits) {
            if($kit.TapeLog -isnot [long] -or $kit.TapeLog -ne 0){throw "Unexpected tape log in $kind"}
            [void]$kit.Remove('TapeLog')
        }
        foreach($hit in $frame.Hits) {
            if($hit.Tape -isnot [long] -or $hit.Tape -ne 0){throw "Unexpected tape hit in $kind"}
            [void]$hit.Remove('Tape')
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.27\.0\s*$' -Quiet) {
            if(!$night.Armbands -or !$night.Clauses -or !$night.Traffic -or !$night.Carries){throw "Missing 0.27 rules in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        Remove-FestivalEmptyCutField $turn 'Band' $kind
        if($night.Armbands -isnot [bool] -or $night.Armbands -or $night.Bands -isnot [array] -or $night.Bands.Count -ne 0) {
            throw "Unexpected foreman in mixed room $kind"
        }
        [void]$night.Remove('Armbands')
        [void]$night.Remove('Bands')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.26\.0\s*$' -Quiet) {
            if(!$night.Clauses -or !$night.Traffic -or !$night.Carries) {throw "Shared contract rules missing in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        foreach($k in 'ClauseCount','ClauseMask','Proof') {
            if($turn[$k] -isnot [long] -or $turn[$k] -ne 0){throw "Unexpected $k in $kind"}
            [void]$turn.Remove($k)
        }
        foreach($k in 'PaidClauses','Signed') {
            if($night[$k] -isnot [long] -or $night[$k] -ne 0){throw "Unexpected $k in $kind"}
            [void]$night.Remove($k)
        }
        foreach($k in 'Clauses','Waiver') {
            if($night[$k] -isnot [bool] -or $night[$k]){throw "Unexpected $k in $kind"}
            [void]$night.Remove($k)
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.25\.0\s*$' -Quiet) {
            if(!$night.Traffic -or $night.Passes.Count -ne 3 -or !$night.Carries -or $night.Cases.Count -ne 5) {
                throw "Shared traffic missing in $kind"
            }
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        Remove-FestivalEmptyCutField $turn 'Vehicle' $kind
        if($night.Traffic -isnot [bool] -or $night.Traffic -or
            $night.Passes -isnot [array] -or $night.Passes.Count -ne 0) {throw "Unexpected vehicle in $kind"}
        [void]$night.Remove('Traffic')
        [void]$night.Remove('Passes')
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.24\.0\s*$' -Quiet) {
            if(!$night.Signals -or $night.Party -or !$night.Carries -or $night.Cases.Count -ne 5) {
                throw "Shared parcel rules missing in $kind"
            }
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        Remove-FestivalEmptyCutField $turn 'Parcel' $kind
        if($night.Carries -isnot [bool] -or $night.Carries -or
            $night.Cases -isnot [array] -or $night.Cases.Count -ne 0) {throw "Unexpected parcel in $kind"}
        [void]$night.Remove('Carries')
        [void]$night.Remove('Cases')
        foreach($key in 'CaseAt','CaseBy','CaseRoll') {
            if($night[$key] -isnot [long] -or $night[$key] -ne 0){throw "Unexpected $key in $kind"}
            [void]$night.Remove($key)
        }
        if(Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.23\.0\s*$' -Quiet) {
            if(!$night.Signals -or $night.Party) {throw "Shared broadcast rules missing in $kind"}
            return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
        }
        foreach($key in 'Party','Signals') {
            if($night[$key] -isnot [bool] -or $night[$key]){throw "Unexpected $key in $kind"}
            [void]$night.Remove($key)
        }
        foreach($key in 'PaidSignals','StreetShows','BossShows','SignalCount','SignalMask') {
            $target=if($key -in 'SignalCount','SignalMask'){$turn}else{$night}
            if($target[$key] -isnot [long] -or $target[$key] -ne 0){throw "Unexpected $key in $kind"}
            [void]$target.Remove($key)
        }
    }
    return ConvertTo-Json -InputObject $frame -Depth 40 -Compress
}
function Get-FestivalQuickResult([IO.FileInfo]$File) {
    # Mixed quick rooms only. Older clients have no expedition fields.
    # Accept exact empty defaults on the newer side, then compare all other data.
    $frame=ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($File.FullName)) -AsHashtable
    $kind=$File.BaseName -creplace '-final$',''
    if ($frame.Contains('Turns') -or !(Test-FestivalPrevious $kind)) {
        if ($frame.Turns -isnot [array]) { throw "Missing turns in $kind" }
        if ($frame.Turns.Length -eq 1) {
            # A 0.18 host or guest negotiates the older turn table. Check and
            # strip only the new defaults before comparing the actual results.
            $turn=$frame.Turns[0]
            if($turn.Contains('MaskLog') -or !(Test-FestivalPrevious $kind)) {Remove-FestivalUnusedMasks $turn $kind}
            foreach($key in 'SignalCount','SignalMask','ClauseCount','ClauseMask','Proof','VisitorCount','VisitorMask','PhotoSide') {
                if(!$turn.Contains($key) -and (Test-FestivalPrevious $kind)){continue}
                if($turn[$key] -isnot [long] -or $turn[$key] -ne 0){throw "Unexpected $key in $kind"}
                [void]$turn.Remove($key)
            }
            $priorLog=if($PreviousHost){'host.log'}else{'guest.log'}
            # Confirm-FestivalProbe has already checked the previous build.
            $peer=Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=(0\.\d+\.0)\s*$' | Select-Object -First 1
            if(!$peer){throw "Missing previous player version in $priorLog"}
            $hasGold=[version]$peer.Matches[0].Groups[1].Value -ge [version]'0.20.0'
            $hasBlack=$hasGold -or (Select-String -LiteralPath (Join-Path $out $priorLog) -Pattern '^SILLYEOK_READY .*version=0\.19\.0\s*$' -Quiet)
            if ($hasGold) {
                if ($turn.Gold -ne $true) { throw "Missing shared gold tickets on $kind" }
            } elseif ($turn.Contains('Gold')) {
                if ($turn.Gold -isnot [bool] -or $turn.Gold) { throw "Gold in a mixed room on $kind" }
                foreach($key in 'GoldCount','GoldMask','Gilded','StandIn') {
                    if ($turn[$key] -isnot [long] -or $turn[$key] -ne 0) { throw "Unexpected $key in $kind" }
                    [void]$turn.Remove($key)
                }
                [void]$turn.Remove('Gold')
            }
            if ($hasBlack -and $turn.Cuts.Count -gt 0 -and $turn.Cuts[0].Contains('Habit')) { Remove-FestivalEmptyCutField $turn 'Habit' $kind }
            if ($hasBlack -and $turn.Cuts.Count -gt 0 -and $turn.Cuts[0].Contains('Band')) { Remove-FestivalEmptyCutField $turn 'Band' $kind }
            if ($hasBlack -and $turn.Cuts.Count -gt 0 -and $turn.Cuts[0].Contains('Vehicle')) { Remove-FestivalEmptyCutField $turn 'Vehicle' $kind }
            if ($hasBlack) {
                if ($turn.Expanded -ne $true) { throw "Missing shared black tickets on $kind" }
                foreach($cut in $turn.Cuts) {
                    if ($cut.Contains('Parcel')) { Remove-FestivalEmptyCutField @{Cuts=@($cut)} 'Parcel' $kind }
                    if ($cut.Contains('Ride')) {
                        if ($cut.Ride -isnot [long] -or $cut.Ride -ne 0) { throw "Unexpected boarding in $kind" }
                        [void]$cut.Remove('Ride')
                    }
                }
            } elseif ($turn.Contains('Expanded')) {
                if ($turn.Expanded -ne $false -or $turn.Cuts.Length -ne 0) {
                    throw "Mixed room used new turn effects in $kind"
                }
                foreach ($key in 'BlackCount','BlackMask','Level','FunnyCount') {
                    if ($turn[$key] -isnot [long] -or $turn[$key] -ne 0) { throw "Unexpected $key in $kind" }
                    [void]$turn.Remove($key)
                }
                [void]$turn.Remove('Cuts')
                [void]$turn.Remove('Expanded')
            }
        } elseif ($frame.Turns.Length -ne 0) {
            throw "Unexpected turn state in $kind mixed quick match"
        }
        if (!$frame.Turns.Length) { [void]$frame.Remove('Turns') }
    }
    if ($frame.Contains('Expeditions') -or !(Test-FestivalPrevious $kind)) {
        if ($frame.Expeditions -isnot [array] -or $frame.Expeditions.Length -ne 0) {
            throw "Unexpected expedition in $kind quick match"
        }
        [void]$frame.Remove('Expeditions')
        foreach ($record in @($frame)+@($frame.Moments)+@($frame.Incidents)) {
            foreach ($hit in $record.Hits) {
                if ($hit.Contains('Drawn')) {
                    if ($hit.Drawn -isnot [long] -or $hit.Drawn -ne 0) { throw "Unexpected card in $kind" }
                    [void]$hit.Remove('Drawn')
                }
                if ($hit.Contains('Tape')) {
                    if ($hit.Tape -isnot [long] -or $hit.Tape -ne 0) { throw "Unexpected tape in $kind" }
                    [void]$hit.Remove('Tape')
                }
                if ($hit.Contains('Combo')) {
                    if ($hit.Combo -isnot [long] -or $hit.Combo -ne 0) { throw "Unexpected combo in $kind" }
                    [void]$hit.Remove('Combo')
                }
                foreach ($field in 'Source','Blocked','Overflow','Original','Raw','Aid') {
                    if ($hit[$field] -isnot [long] -or $hit[$field] -ne 0) {
                        throw "Unexpected $field in $kind quick match"
                    }
                    [void]$hit.Remove($field)
                }
            }
        }
    }
    return ConvertTo-Json -InputObject $frame -Depth 64 -Compress
}
function Start-FestivalProbe([string]$Kind,[string[]]$Extra) {
    $log=Join-Path $out "$Kind.log"
    $view=if ($screens.Count) { $screens[$Kind] } else { @($Width,$Height) }
    $options=@('-screen-width',$view[0],'-screen-height',$view[1],'-screen-fullscreen','0',
        '-force-d3d11','-logFile',('"'+$log+'"'),'--festival-probe',$Kind,'--festival-session',$tag)
    # Legacy strip, hand and receipt suites deliberately inspect the full view.
    # Short-view probes and the three-speed film use the shipping defaults.
    if($Mode -notin 'Simple','Tutorial','Walkthrough','Brief','EndCard','PaceClip','ReviewClip','Sparks','SparkClip','Duets','DuetClip' -and $Kind -in 'turns','night','crowd','marathon','profile','clip') {
        $options+=@('--festival-details','yes')
    }
    # Solo and room probes also validate every shot in the player. Save only
    # requested PNGs without filtering replays, final states or session logs.
    $canFilter=$Kind -in 'turns','night','crowd' -or $Mode -in 'Solo','Network','All'
    if($SavePrefixes -and $canFilter -and !(Test-FestivalPrevious $Kind)) {
        # The motion assertion reopens these frames for a pixel comparison.
        $prefixes=if($Kind -eq 'turns'){"tray,park,still,$SavePrefixes"}elseif($Mode -eq 'Streets'){
            "street,boss,ride,$SavePrefixes"
        }else{$SavePrefixes}
        $options+=@('--festival-save-prefixes',$prefixes)
    }
    $work=if(Test-FestivalPrevious $Kind){$PreviousQA}else{$base}
    $player=Join-Path $work 'Sillyeok.exe'
    $child=Start-Process -FilePath $player -WindowStyle Hidden -WorkingDirectory $work -ArgumentList ($options+$Extra) -PassThru
    $owned.Add($child)
    return $child
}
function Confirm-FestivalProbe($Child,[string]$Kind,[int]$Seconds) {
    $log=Join-Path $out "$Kind.log"
    # A CPU-limited run may take longer. Do not stretch gameplay, network
    # deadlines, expected frame counts or the conditions for passing a test.
    $wait=$Seconds*$ProbeTimeoutMultiplier
    if (-not $Child.WaitForExit(1000*$wait)) { throw "Timeout in $Kind after $wait seconds. See $log" }
    $finished=Select-String -LiteralPath $log -Pattern "^FESTIVAL_PROBE_OK $Kind ([0-9]+x[0-9]+)$" | Select-Object -Last 1
    if ($Child.ExitCode -ne 0 -or !$finished -or
        (Select-String -LiteralPath $log -Pattern 'FESTIVAL_PROBE_FAIL|\w+Exception\:' -Quiet)) {
        Get-Content -LiteralPath $log -Encoding UTF8 -Tail 26 | Write-Output
        throw "Failed $Kind. See $log"
    }
    # Unity can clamp a window to the Windows desktop. A valid run at a
    # different size does not verify the requested layout or frame budget.
    $actual=$finished.Matches[0].Groups[1].Value
    $expected=if ($screens.Count) { $screens[$Kind] -join 'x' } else { "${Width}x${Height}" }
    if ($actual -cne $expected) {
        throw "Screen size mismatch for $Kind. Requested $expected, measured $actual. See $log"
    }
    if ($screens.Count) { Write-Output "Screen $Kind $actual" }
    $version=(Select-String -LiteralPath $log -Pattern '^SILLYEOK_READY .*version=([0-9.]+)\s*$' | Select-Object -First 1)
    $allowed=if (!(Test-FestivalPrevious $Kind)) { $currentBuild } elseif ($Expedition) { $priorNightBuilds } else { $priorBuilds }
    if (!$version -or $version.Matches[0].Groups[1].Value -notin $allowed) {
        throw "Unexpected player version in $Kind. Expected $($allowed -join ', '). See $log"
    }
    if (!(Test-FestivalPrevious $Kind) -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_IMAGES_OK count=[1-9][0-9]* padded=[1-9][0-9]* format=BC7$' -Quiet)) {
        throw "Missing image format and source dimensions in $Kind"
    }
    if ($PreviousQA -and $Mode -eq 'Network') {
        Write-Output "Mixed $Kind $($version.Matches[0].Groups[1].Value)"
    }
    if (($Kind -eq 'solo' -or (!$Expedition -and $FullMatch -and $Kind -match '^(host|guest[0-9]*)$')) -and
        !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_RECEIPT_OK ' -Quiet)) {
        throw "Missing receipt confirmations for $Kind"
    }
    if ($Pace -and $Kind -match '^(host|guest[0-9]*)$' -and
        !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_PACE_OK pace=$Pace " -Quiet)) {
        throw "Missing room speed confirmation in $Kind"
    }
    if($Pace -and !$Expedition -and $Kind -match '^(host|guest[0-9]*)$' -and
        !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_LIVE_CARDS_OK players=$Players seat=[0-3]$" -Quiet)) {
        throw "Missing default ticket view in $Kind"
    }
    if ($Expedition -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_NIGHT_ROOM_OK ' -Quiet)) {
        throw "Missing expedition room confirmation in $Kind"
    }
    if ($Expedition -and !$PreviousQA -and
        !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_LIVE_CANDIDATE_OK players=$Players client=[0-3] friend=[0-3]$" -Quiet)) {
        throw "Missing online gear forecast on $Kind"
    }
    if($Expedition -and !$PreviousQA) {
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_LIVE_GEAR_OK seat=[0-3] own=1 votes=0$' -Quiet)) {
            throw "Missing compact equipment check in $Kind"
        }
        if($FullMatch -and !$Special -and !$Waiver -and
            !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_LIVE_PEAK_OK seat=[0-3] return=1$' -Quiet)) {
            throw "Missing personal result check in $Kind"
        }
    }
    if($Expedition -and !$PreviousQA -and $Kind -eq 'host' -and
        !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_PREVIEW_LIVE_OK players=$Players ready=$($Players-1)$" -Quiet)) {
        throw 'Missing online preview time and ready vote check'
    }
    if ($Kind -eq 'solo' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_LANDINGS_OK ' -Quiet)) {
        throw 'Missing finisher landing check'
    }
    if ($Kind -eq 'solo' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_PAYBACK_OK ' -Quiet)) {
        throw 'Missing payback source, flight and recipient checks'
    }
    if ($Kind -eq 'solo' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_CHAIN_OK ' -Quiet)) {
        throw 'Missing causal chain and replay checks'
    }
    if ($Kind -eq 'solo' -and !$PreviousQA -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_CREW_OK picks=4 ' -Quiet)) {
        throw 'Missing closing crew roster and preview checks'
    }
    if ($Kind -eq 'solo' -and !$PreviousQA -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_DUOS_OK pairs=6 ' -Quiet)) {
        throw 'Missing paired technique coverage'
    }
    if ($Kind -eq 'solo' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_BUFFER_OK released' -Quiet)) {
        throw 'Missing released tap and priority test'
    }
    if ($Kind -eq 'solo' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_READING_OK ' -Quiet)) {
        throw 'Missing practice draw pause test'
    }
    if ($Kind -match '^(host|guest[0-9]*)$' -and !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_READY_OK ' -Quiet)) {
        throw "Missing shared draw check for $Kind"
    }
    if(($Kind -eq 'solo' -or ($Chorus -and $Kind -match '^(host|guest[0-9]*)$')) -and
       !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_CHORUS_OK ' -Quiet)) {
        throw "Missing same-phrase cheer for $Kind"
    }
    if($ResultGap -and $Kind -match '^(host|guest[0-9]*)$' -and
       !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_RESULT_GAP_OK seats=$Players host=$($Kind -eq 'host')$" -Quiet)) {
        throw "Missing reconnect at result for $Kind"
    }
    if($ResultGap -and $Kind -eq 'guest') {
        $longName=Select-String -LiteralPath $log -Pattern '^FESTIVAL_LONG_RETURN chars=6 bytes=([1-9]\d*)$'
        if(!$longName -or @($longName | Where-Object {[int]$_.Matches[0].Groups[1].Value -gt 1024}).Count) {
            throw 'Missing or oversized long-name resume'
        }
        Write-Output ($longName | Select-Object -Last 1 -ExpandProperty Line)
    }
    if($Regroup -and $Kind -match '^(host|guest[0-9]*|latejoin)$' -and
       !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_REGROUP_OK ' -Quiet)) {
        throw "Missing regroup confirmation for $Kind"
    }
    if($Expedition -and $FullMatch -and !(Test-FestivalPrevious $Kind) -and $Kind -match '^(host|guest[0-9]*)$') {
        $impact=Select-String -LiteralPath $log -Pattern '^FESTIVAL_ROOM_IMPACTS count=[1-9][0-9]* ' | Select-Object -Last 1
        if(!$impact){ throw "No visible hits recorded during the expedition for $Kind" }
        Write-Output $impact.Line
        $gaps=if($RelayGap -and $Kind -ne 'host'){1}else{0}
        $actual=Select-String -LiteralPath $log -Pattern '^FESTIVAL_GAP_TOTAL expected=([01]) observed=([0-9]+)$'
        if(!$actual -or $actual.Matches[0].Groups[1].Value -ne "$gaps" -or [int]$actual.Matches[0].Groups[2].Value -lt $gaps) {
            throw "Missing in-run recovery check for $Kind"
        }
        Write-Output $actual.Line
        if($RelayGap -and $Kind -eq 'host' -and
           !(Select-String -LiteralPath $log -Pattern '^FESTIVAL_GAP_EXTEND key=2[1-3]$' -Quiet)) {
            throw 'Host did not request extra time for returning guests'
        }
        if([int]$actual.Matches[0].Groups[2].Value -gt $gaps) {
            Write-Warning "$Kind needed an unscheduled reconnect during the match"
        }
        if($gaps -and !(Select-String -LiteralPath $log -Pattern "^FESTIVAL_LATE_GIFT_OK seats=$Players from=20 to=2[0-3] auto=True$" -Quiet)) {
            throw "Missing gift recovery check for $Kind"
        }
    }
    if($Kind -eq 'guest') {
        $witness=if($LateReturn){'auto=False dial=0'}else{'auto=True dial=1'}
        if(!(Select-String -LiteralPath $log -SimpleMatch "FESTIVAL_REJOIN_OK $witness" -Quiet)){
            throw "Missing recovery witness in $Kind"
        }
    }
    Write-Output (Select-String -LiteralPath $log -Pattern 'FESTIVAL_(PROBE_OK|MATCHES|BUFFER_OK|STRIKE_OK|MIX_OK|ATTEMPT_OK|LANDINGS_OK|KEYS_OK|BIND_LOAD_OK|READING_OK|RECEIPT_OK|READY_OK|REGROUP_OK|COURT_OK|CHEER_OK|CHORUS_OK|FILM_OK|ALBUM_OK|GUIDE_OK|FRIENDS_OK|INTERNET_OK|TECHNIQUE_OK|MARKET_OK|COMBAT_OK|ODDS_OK|BINGO_OK|STAMPS_OK|SCREEN_OK|REJOIN_OK|COACH_OK)').Line
}
try {
    if ($Mode -eq 'Search') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-search','yes')) 'turns' 150
        $find=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SEARCH_OK cards=[1-9]\d* pages=[1-9]\d* initial=1 sample=2 resume=1 posters=[1-9]\d*'
        if(!$find) { throw 'Missing search preview and practice checks' }
        $frequency=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_FREQUENCY_OK posters=116 pairs=2 suffix=0$'
        if(!$frequency) { throw 'Missing exact probability lookup and conditional labels' }
        Write-Output $find.Line
        return
    }
    if ($Mode -eq 'EndCard') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-endcard','yes')) 'turns' 120
        $layout=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ENDCARD_OK results=5 replays=2 rematch=1 votes=4$'
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_GEAR_RECEIPT_OK filled=[1-9]\d* slots=[1-9]\d* slot=\d+ item=\d+ column=-?\d+ amount=\d+$' -Quiet)) { throw 'Missing link to an item used in the expedition' }
        if(!$layout) { throw 'Missing short results checks' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ENDCARD_PHASES_OK live=5 recap=4 flights=[1-9]\d*$')) { throw 'Missing last exchange' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKET_BOUNDS_OK frames=65 tilt=9 ')) { throw 'Missing rotated ticket bounds' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_LAST_BITE_OK enemy=1 team=1 views=2$')) { throw 'Missing match-ending bite checks' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PUNCH_OK hit=1 tear=1 settings=3$')) { throw 'Missing hit-stop ticket' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PERSONAL_PEAK_OK good=[03]/[1-9]\d* bad=[12]/[1-9]\d* return=1$')) { throw 'Missing expedition personal highlight' }
        Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_(ENDCARD|LAST_BITE|PUNCH|TICKET_BOUNDS|PERSONAL_PEAK)_' | ForEach-Object { $_.Line }
        return
    }
    if ($Mode -eq 'Walkthrough') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-walk','yes')) 'turns' (60*$Minutes)
        $walk=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_WALK_OK frames=[1-9]\d*$'
        if(!$walk) { throw 'Incomplete walkthrough' }
        Write-Output $walk.Line
        return
    }
    if ($Mode -eq 'Tutorial') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-tutorial','yes')) 'turns' 90
        $lesson=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TUTORIAL_OK picks=4 stops=2 history=1 skip=1 replay=3 levelDraws=1$'
        if(!$lesson) { throw 'Missing first solo tutorial or clean exit' }
        Write-Output $lesson.Line
        return
    }
    if ($Mode -eq 'Brief') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-brief','yes')) 'turns' 120
        $layout=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_OK scenes=4 difficulty=4 health=4 predictions=0 starts=4$'
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_FIRST_MOVE_OK verb=5 doubled=1$' -Quiet)) { throw 'Missing first doubled gesture' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_FIRST_CARD_OK index=\d+ hits=[1-9]\d* line=' -Quiet)) { throw 'Missing first manual card result' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_GEAR_RECEIPT_OK filled=[1-9]\d* slots=[1-9]\d* slot=\d+ item=\d+ column=-?\d+ amount=\d+$' -Quiet)) { throw 'Missing link to an item used in the expedition' }
        if(!$layout) { throw 'Missing prebattle summary checks' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_LESSON_OK picks=3 tabs=2 restart=1$')) { throw 'Missing guided selections' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CLINIC_OK heals=4 unchanged=2 views=2$')) { throw 'Missing doubled seal healing' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_PATH_OK stages=\d+ choices=\d+ exit=home$')) { throw 'Missing first game path' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_ROUTE_OK stops=24 gifts=4 exit=home$')) { throw 'Missing expedition path' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BOSS_GOALS_OK ticket=5 bus=1$' -Quiet)) { throw 'Missing ticket and last boss goals' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BOSS_REPLAY_OK compared=5 unseen=1$' -Quiet)) { throw 'Missing boss replay forecasts' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PERSONAL_PEAK_OK good=[03]/[1-9]\d* bad=[12]/[1-9]\d* return=1$')) { throw 'Missing second route highlights' }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_GEAR_OK cards=2 keyboard=2 sameDraw=1$')) { throw 'Missing first equipment check' }
        foreach ($total in 112,256) {
            if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern "^FESTIVAL_BRIEF_TEXT_OK cards=$total min=(1[89]|2[0-9])$")) { throw "Missing $total short card labels" }
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_DROPS_OK slots=[1-9]\d*$')) { throw 'Missing gear inspection check' }
        Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BRIEF_' | ForEach-Object { $_.Line }
        return
    }
    if ($Mode -eq 'Duets') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-duets','yes')) 'turns' 210
        if(Test-Path -LiteralPath (Join-Path $out 'last-bus-v1.json')) {throw 'Unplayed legs were settled in duet QA'}
        $coverage=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUETS_OK scenes=36 streets=8 bosses=3 heals=2 wins=6 loss=1 hits=6 misses=6 peak=(\d+)$'
        if(!$coverage -or [int]$coverage.Matches[0].Groups[1].Value -ge 24000) {throw 'Missing duet hit, misfire, ending or rival coverage'}
        $ink=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUET_INK_OK shapes=33 lit=1 fallback=1 seek=1 peak=[1-9]\d*$'
        if(!$ink) {throw 'Missing comparisons of animated and repeatable outlines'}
        $weight=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_WEIGHT_OK drive=4 smash=4 crumple=4 release=4 catch=4$'
        if(!$weight) {throw 'Missing four-hero windup, contact, compression or release'}
        $faces=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_HOLD_FACES_OK crew=4 bosses=3 covered=0 prints=[1-9]\d*$'
        if(!$faces) {throw 'Missing checks for contact flashes covering expressions'}
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SURF_OK win=1 loss=1 fallback=1 early=0 rewind=1$' -Quiet)) {
            throw 'Missing checks for landing time or rewind'
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUET_SETTINGS_OK off=1 low=1 full=1 sounds=1$' -Quiet)) {
            throw 'Changing duet effects must preserve damage and play the sound once'
        }
        Write-Output $weight.Line
        Write-Output $faces.Line
        Write-Output $ink.Line
        Write-Output $coverage.Line
        return
    }
    if ($Mode -eq 'Sparks') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-sparks','yes')) 'turns' 150
        $proof=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SPARKS_OK frames=1680 heroes=4 gear=1 win=1 loss=1 pairs=[1-9]\d* heals=[1-9]\d* replay=[1-9]\d* maxVertices=(\d+)$'
        if(!$proof -or [int]$proof.Matches[0].Groups[1].Value -ge 24000) { throw 'Missing spark coverage or excessive geometry' }
        $cast=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SPARK_CAST_OK wins=4 falls=4 uncredited=1$'
        if(!$cast) { throw 'Both reaction sheets and the rival misfire must play' }
        $moves=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SPARK_MOVES_OK heroes=4 verbs=4 contacts=16 peak=[1-9]\d*$'
        if(!$moves) {throw 'Missing the sixteen hero and gesture combinations'}
        Write-Output $moves.Line
        Write-Output $cast.Line
        Write-Output $proof.Line
        return
    }
    if ($Mode -eq 'Simple') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-simple','yes')) 'turns' 120
        $log=Join-Path $out 'turns.log'
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_OK scenes=3 rooms=3 cards=12 history=3 hits=3 firstContacts=[1-3]$')) { throw 'Missing simplified battle checks' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_DRAWS_OK outcomes=4 redundant=0$')) { throw 'Missing action headline checks' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_REPLIES_OK counter=1 heal=1 mine=1$')) { throw 'Missing counter and healing reactions' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_REPLY_OK links=[1-9]\d* changed=\d+$' -Quiet)) { throw 'Missing consecutive hits on the same turn' }
        foreach($count in 2,3,4) {
            $fresh="^FESTIVAL_FRESH_PREVIEW_OK seats=$count short=True wins=\d+ wait=\S+ task=\S* ready=readReady study=False$"
            if(!(Select-String -LiteralPath $log -Pattern $fresh -Quiet)) { throw "Missing fresh forecast for $count players" }
        }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_RETURN_MIX_OK ages=1,3,6 repeated=0$' -Quiet)) { throw 'Missing recent contacts on rejoin' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_ROOM_OPENINGS_OK ordinary=1 win=1 loss=2 missing=1$' -Quiet)) { throw 'Missing early room knockout checks' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_LATE_TOUCH_OK age=6 visible=1 rejoin=0 repeat=0$' -Quiet)) { throw 'Missing room landing and rejoin comparison' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_REPLY_NAMES_OK long=1 shared=1 alias=1$' -Quiet)) { throw 'Missing long or shared name checks' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_COUNTER_CUE_OK styles=3 width=\d+$' -Quiet)) { throw 'Missing reaction effects check' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_HEAL_CURVES_OK arcs=12 directions=2 heights=3 sameSide=1$' -Quiet)) { throw 'Missing ally heal curve checks' }
        foreach($ms in 150,423,428) {
            $gap=if($ms -eq 150){6}else{8}
            if(!(Select-String -LiteralPath $log -Pattern "^FESTIVAL_SIMPLE_FLIGHT_OK gap=$gap age=1 draws=2 guards=6 milliseconds=$ms$" -Quiet)) {
                throw "Missing first flight for $gap ticks at $ms ms"
            }
        }
        foreach($street in 'False','True') {
            if(!(Select-String -LiteralPath $log -Pattern "^FESTIVAL_ROOM_LAST_OK street=$street seed=" -Quiet)) {
                throw "Missing final live shot for street=$street"
            }
        }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_ORDER_OK reveals=[1-3] seats=1[2-5] contacts=[1-9][0-9]*$')) { throw 'Missing live ticket order' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_MOMENT_KEYS_OK shortcut=1 custom=1 all=1$')) { throw 'Missing previous moment shortcuts' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_LAST_MOMENT_OK opened=[1-9][0-9]*$')) { throw 'Missing previous turn highlight' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_PAUSE_CARD_OK speed=3 settings=1 auto=2$')) { throw 'Missing compact pause checks' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_NAV_OK row=1 chain=1 return=1 votes=0$')) { throw 'Missing keyboard review' }
        foreach($evidence in '^FESTIVAL_PHOTO_BAR_OK filter=1 hits=1 rows=1 submitted=0$',
                             '^FESTIVAL_PHOTO_INDEX_OK number=(?:[2-9]|[1-9]\d+) label=합동기 오발',
                             '^FESTIVAL_PHOTO_PLAY_OK chains=[1-9]\d* contacts=[1-9]\d* longest=[2-4] replays=[1-9]\d*$',
                             '^FESTIVAL_PHOTO_VOTE_OK selected=7 duplicate=0$',
                             '^FESTIVAL_PHOTO_EXPIRE_OK extraStamps=0$') {
            if(!(Select-String -LiteralPath $log -Pattern $evidence -Quiet)) { throw "Missing review proof $evidence" }
        }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_READERS_OK rooms=3 extensions=3 ready=6 undo=3$')) { throw 'Missing online forecast' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_TIMEOUT_OK auto=1 incident=1 extraStamps=0$')) { throw 'Missing auto pick and previous incident' }
        if(!(Select-String -LiteralPath $log -Pattern '^FESTIVAL_SIMPLE_STATUS_OK rejoin=1 slow=1$')) { throw 'Missing connection badge checks' }
        Select-String -LiteralPath $log -Pattern '^FESTIVAL_(SIMPLE|PAUSE_CARD|ORDER|LAST_MOMENT|MOMENT_KEYS)_' | ForEach-Object { $_.Line }
        return
    }
    if ($Mode -eq 'Reveals') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-reveals','yes')) 'turns' 120
        $timing=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_REVEAL_TIMES faces=16 early=0 late=0 health=[1-9]\d* roles=3 still=16$'
        if(!$timing) { throw 'Missing special ticket timing checks' }
        Write-Output $timing.Line
        return
    }
    if ($Mode -eq 'Actions') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-actions','yes')) 'turns' 90
        $parts=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PART_HITS_OK follow=[1-9]\d*'
        if(!$parts) { throw 'Missing actual equipment credit' }
        Write-Output $parts.Line
        $proved=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ACTIONS_OK scenes=3 '
        if(!$proved) { throw 'Missing action visibility checks' }
        $tickets=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKETS_OK scene=[012] hover=4 arrows=4 stamped=1 players=[234]$'
        if((@($tickets.Line | Sort-Object -Unique)).Count -ne 3) { throw 'Missing hover, stamp or pose reveal' }
        Write-Output $tickets.Line
        $feet=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PREVIEW_FEET_OK samples=3136 planted=[1-9]\d*$'
        if(!$feet) { throw 'Missing grounded gesture previews' }
        Write-Output $feet.Line
        $reveal=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CREW_REVEAL_OK samples=1856 poses=4 crew=4$'
        if(!$reveal){throw 'Missing crew gesture release and recovery'}
        Write-Output $reveal.Line
        $footprint=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKET_FOOT_OK stamped=4 sealed=24 quiet=2$'
        if(!$footprint){throw 'Missing gesture marks at the local player'}
        Write-Output $footprint.Line
        $revealNames=@(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_REVEAL_TAGS scene=([0-2]) samples=8 flips=0 peak=')
        if((($revealNames | ForEach-Object {$_.Matches[0].Groups[1].Value} | Sort-Object -Unique) -join ',') -ne '0,1,2'){throw 'Missing steady names at ticket reveal'}
        Write-Output $revealNames.Line
        $prompts=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKET_PROMPT_OK scene=[012] hover=4 keys=4 pending=4 retry=1 auto=1$'
        if((@($prompts.Line | Sort-Object -Unique)).Count -ne 3) { throw 'Missing action prompt, automatic pick or pending ticket' }
        $tips=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TURN_TIPS_OK manual=3 auto=1 replay=1 cues=2$'
        if(!$tips) { throw 'Missing first manual turns and guide replay' }
        Write-Output $tips.Line
        $logTips=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_LOG_TIPS_OK quick=3 night=3 shift=1 resume=1$'
        if(!$logTips) { throw 'Missing shortcut for hidden or temporarily replaced results' }
        Write-Output $logTips.Line
        $totals=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_FIRST_TOTALS_OK both=3 capped=1 cancelled=1 incomplete=1$'
        if(!$totals) { throw 'Missing first turn totals, cancelled hits or incomplete history' }
        Write-Output $totals.Line
        $draws=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DRAW_LABELS_OK tables=3 outcomes=12 hidden=3 full=2 pairs=3 flights=12$'
        if(!$draws) { throw 'Missing action odds reveal checks' }
        Write-Output $draws.Line
        $props=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_READY_INK_OK frames=200 peak=[1-9]\d*$'
        $handoff=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_HANDOFF_OK levels=3 seen=15 gestures=65535 .* flipped=0 shifted=0 '
        $loose=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_LOOSE_INK_OK frames=200 peak=[1-9]\d*$'
        if(!$props -or !$loose -or !$handoff) { throw 'Missing wind-up, recoil or continuous pose checks' }
        Write-Output $props.Line,$loose.Line,$handoff.Line
        $response=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BODY_MOTION_OK quick=3 materials=8 single=11 flight=11 streets=[1-9]\d*$'
        if(!$response) {throw 'Missing recoil and live body sound synchronization'}
        Write-Output $response.Line
        $medicine=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RIVAL_HEAL_OK quick=3 street=2 boss=1 levels=3 sounds=6 samples=1595$'
        if(!$medicine) {throw 'Missing enemy healing and accessibility checks'}
        Write-Output $medicine.Line
        $rivalReturn=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RIVAL_RETURN_OK damage=6 heal=1 full=1 levels=3 samples=984 cues=6$'
        if(!$rivalReturn) {throw 'Missing rival self-hit and no-early-loop checks'}
        $rivalMix=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RIVAL_MIX_OK first=(\d+) hz=24000 peak=\S+ change=\S+$'
        if(!$rivalMix) {throw 'Missing rival impact comparison'}
        if(($SavePrefixes -split ',') -ccontains 'rival-return-audio') {
            if((Get-Item -LiteralPath (Join-Path $out 'sound.wav')).Length -ne 192044) {throw 'Missing two-second comparison'}
            $verifiedMix=$true
        }
        Write-Output $rivalReturn.Line,$rivalMix.Line
        $reaction=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_REACTIONS_OK mistakes=3 quiet=6 still=[1-9]\d* turns=8 held=[1-9]\d*$'
        if(!$reaction) {throw 'Missing reactions or feet moving during regroup'}
        Write-Output $reaction.Line
        $duetMiss=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUET_MISS_OK roles=4 states=12 early=0 stagger=1$'
        if(!$duetMiss) {throw 'Missing duet reactions or impact order'}
        Write-Output $duetMiss.Line
        $rebound=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUET_RETURN_OK roles=2 quiet=4 through=6 early=0 repeated=0$'
        if(!$rebound){throw 'Missing return arcs for a performer hit by their duet'}
        Write-Output $rebound.Line
        $duetPan=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DUET_PAN_OK roles=4 early=0 repeat=0 spread=\S+$'
        if(!$duetPan) {throw 'Missing duet stereo placement'}
        Write-Output $duetPan.Line
        $cordPath=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CORD_PATH_OK pairs=[1-9]\d* samples=[1-9]\d* error=\S+$'
        $cordRelease=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CORD_RELEASE_OK start=1 middle=1 contact=1 quiet=2 early=0$'
        if(!$cordPath -or !$cordRelease) {throw 'Missing paired launch or cord motion checks'}
        Write-Output $cordPath.Line,$cordRelease.Line
        $settings=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SETTINGS_OK effects=3 cycle=1 stay=1 quit=1 shifts=0 camera=2$'
        if(!$settings) {throw 'Missing presentation or leave checks'}
        Write-Output $settings.Line
        $clock=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_MENU_CLOCK_OK seconds=8,3,2 keys=3 auto=1 pending=1 locked=1 reveal=1$'
        if(!$clock) {throw 'Missing live turn clock in settings and keyboard editor'}
        Write-Output $clock.Line
        $leaving=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ROOM_EXIT_OK host=1 guest=1 lan=1 resume=3 confirm=3$'
        if(!$leaving) {throw 'Missing deliberate room exit and cancellation checks'}
        Write-Output $leaving.Line
        $locked=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CAMERA_OK locked=4 bursts=2 slams=2$'
        if(!$locked) {throw 'Missing locked steps during final hit and landing'}
        Write-Output $locked.Line
        $clicks=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ARENA_CLICKS_OK margins=112 cards=8 ignoredFloor=16$'
        if(!$clicks) {throw 'Missing card, ground or UI gap clicks'}
        Write-Output $clicks.Line
        foreach($line in @('FESTIVAL_TURN_NAMES_OK views=27','FESTIVAL_ORDER_FACES_OK views=27','FESTIVAL_TURN_ORDER_OK waiting=1 active=1 done=1','FESTIVAL_FOOTING_OK poses=528','FESTIVAL_CREW_MOTION_OK heroes=4 poses=12','FESTIVAL_COUNTER_POSE_OK heroes=4 settings=3','FESTIVAL_SEAL_HITS_OK seals=6 sounds=6 settings=12','FESTIVAL_METERS_OK cases=10 reduced=20 notes=3','FESTIVAL_DUET_METER_OK pairs=6 speeds=3 lead=54 landed=18 queued=1 overlap=1','FESTIVAL_CREW_FACES_OK flubs=4 heals=4 braced=4',
            'FESTIVAL_EXTRA_CHARGE_OK quick=5 expedition=3 settings=3 early=0 capped=1',
            'FESTIVAL_COVERED_AUTO_OK panels=4 early=0 manual=0 offline=0 duplicates=0 accepted=1',
            'FESTIVAL_COMIC_CLOCK_OK states=5 sent=1 timeout=0 early=1',
            'FESTIVAL_MIX_DRAG_OK rows=2 levels=11 samples=1 muted=1','FESTIVAL_CLAW_LABELS_OK cuts=8 flashes=6 frames=13')){
            if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern ('^'+$line+'$') -Quiet)) { throw "Missing pose check $line" }
            Write-Output $line
        }
        $longNames=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ORDER_LONG_OK views=18 min=(1[89]|2[01])$'
        if(!$longNames){throw 'Missing full nicknames in the turn order'}
        Write-Output $longNames.Line
        $footwork=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TURN_STEPS_OK heroes=4 tickets=4 levels=3 duos=[1-9]\d*$'
        if(!$footwork) { throw 'Missing turn steps at crew and partner contact' }
        Write-Output $footwork.Line
        $breath=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TURN_AIR_OK heroes=4 tickets=4 speeds=3 launches=48$'
        if(!$breath) { throw 'Missing per-ticket sound across action speeds' }
        Write-Output $breath.Line
        $recorded=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RECAP_AIR_OK gestures=16 finishes=16 highlights=16$'
        if(!$recorded) { throw 'Missing finish and solo replay gesture audio checks' }
        Write-Output $recorded.Line
        $bumper=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BUMPER_OK guards=4 splits=4 settings=3$'
        if(!$bumper) { throw 'Missing blocked and partial hit checks' }
        Write-Output $bumper.Line
        $deflect=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DEFLECT_OK guards=4 pivots=48 splits=4 settings=3$'
        if(!$deflect) { throw 'Missing full guard pose and rebound checks' }
        Write-Output $deflect.Line
        $skid=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SKID_OK crew=4 levels=3 early=0 repeats=0$'
        if(!$skid) { throw 'Missing shoe contact and skid timing checks' }
        Write-Output $skid.Line
        $candy=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CANDY_OK recipients=4 rival=1 rivalSelf=1 self=1 full=3 settings=3 flights=[1-9]\d*$'
        if(!$candy) { throw 'Missing active healing and three full-health cases' }
        Write-Output $candy.Line
        $opening=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_FIRST_TICKETS_OK layouts=2 keys=8 previews=8$'
        if(!$opening) { throw 'Missing first gesture card preview checks' }
        Write-Output $opening.Line
        $trail=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TRAIL_OK points=26136 worst='
        if(!$trail) { throw 'Missing curved flight and recoil checks' }
        Write-Output $trail.Line
        $repeat=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CHAIN_TICKETS_OK sizes=2,3,4$'
        if(!$repeat){throw 'Missing landed single-actor chain counts'}
        Write-Output $repeat.Line
        $chain=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CHAINS_OK total=[1-9]\d* different=[1-9]\d* max=4 pairs=[1-9]\d* flight=[1-9]\d* merged=[1-9]\d*$'
        if(!$chain) { throw 'Missing live chain and handoff checks' }
        $portraits=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_QUICK_FACES_OK rivals=3 directions=2$'
        if(!$portraits) { throw 'Missing quick rival sprite checks' }
        $names=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_NAMES_OK rivals=120 minimum='
        if(!$names) { throw 'Missing portrait caption bounds' }
        Write-Output $names.Line
        $light=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_LIGHT_OK contacts=[1-9][0-9]* neutral=[1-9][0-9]* cues=4$'
        if(!$light) { throw 'Missing stage, effect or dry contact checks' }
        Write-Output $light.Line
        $signs=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SIGN_OK frames=312 peak=([7-9]|[1-9][0-9]+)$'
        if(!$signs) {throw 'Missing simultaneous street sign check'}
        Write-Output $signs.Line
        $desk=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SHEET_OK tabs=10 counts=7 hold=1 toggle=1 clock=2$'
        if(!$desk) {throw 'Missing sheet navigation / countdown checks'}
        Write-Output $desk.Line
        $tapes=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TAPE_OK contacts=5 flip=3 cancelled=1 jackpot=2 emergency=1$'
        if(!$tapes) {throw 'Missing tape display checks'}
        Write-Output $tapes.Line
        $stubs=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_SCRATCH_OK sealed=6 revealed=6 reduced=6$'
        if(!$stubs) {throw 'Missing first boss ticket checks'}
        Write-Output $stubs.Line
        $press=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_PUNCH_STRIP_OK taps=6 samples=700 peak=[1-9]\d*$'
        if(!$press) {throw 'Missing six ticket punches at the sound onsets'}
        $paper=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKET_INK_OK sealed=24 views=72 quiet=48 vertices=\d+$'
        if(!$paper) { throw 'Missing ticket art checks' }
        Write-Output $paper.Line
        foreach($checkGuide in 'False emptyStats=0 destinations=3','True emptyStats=0 destinations=8') {
            $summary=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern "^FESTIVAL_SUMMARY_OK night=$checkGuide$"
            if(!$summary) { throw "Missing odds summary $checkGuide" }
            Write-Output $summary.Line
        }
        foreach($expectedInk in 'FESTIVAL_RECOIL_OK hits=15 landings=15','FESTIVAL_IMPRINTS_OK weapons=7 recovery=2',
            'FESTIVAL_CARD_SOURCE_OK overrides=3 boundaries=10 regular=2',
            'FESTIVAL_SPLASH_OK stubs=72 fans=24 flights=48 meshes=34',
            'FESTIVAL_STUB_HITS_OK full=[1-8] other=[0-7] settings=3',
            'FESTIVAL_STUB_CASES_OK counts=1,2,3 fall=1',
            'FESTIVAL_DIRECT_PLATE_OK guards=24 others=16 early=56',
            'FESTIVAL_GUARD_OK frames=264 maxShift=[0-9.]+ jump=[0-9.]+',
            'FESTIVAL_SPLIT_MESH frames=1680 peak=\d+','FESTIVAL_DOUBLE_PRINT_OK damage=3 heal=1 reduced=8',
            'FESTIVAL_PACED_HITS_OK speeds=3 normal=3 heavy=3 quiet=6 catchup=6',
            'FESTIVAL_PACED_PARK_OK speeds=3 poses=6 quiet=6 catchup=6',
            'FESTIVAL_GESTURE_HITS_OK hits=32 quiet=64 returns=16','FESTIVAL_GESTURE_INK_OK samples=4352 peak=[1-9]\d*',
            'FESTIVAL_SPRING_OK crew=4 pairs=[1-9]\d* feet=[1-9]\d* quiet=[1-9]\d* cues=[1-9]\d*',
            'FESTIVAL_PINBALL_OK cases=6 quiet=24 mesh=201 peak=\d+',
            'FESTIVAL_FINAL_PRINT_OK wins=1 losses=1 reduced=4','FESTIVAL_CREW_END_OK live=6 recap=2') {
            $ink=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern "^$expectedInk$"
            if(!$ink) { throw "Incomplete impact check $expectedInk" }
            Write-Output $ink.Line
        }
        Write-Output $proved.Line
        return
    }
    if ($Mode -eq 'Entrance') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-entrance','yes')) 'turns' 90
        $proved=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ENTRANCE_OK shortcuts=6 passes=4 lobbies=8 staffKeys=9 wraps=4$'
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TITLE_PASTE_OK modes=2 invalid=2 reads=4 requests=0$' -Quiet)) { throw 'Missing deliberate title paste and confirmation' }
        if(!$proved) { throw 'Missing home or staff selection checks' }
        foreach($expect in @(
            'HOME_MENU_OK primary=2 visits=2','HOME_EXTRAS_OK fixed=6 folded=4',
            'DRAFT_MENU_OK mode=normal fixed=9 folded=2','DRAFT_MENU_OK mode=adventure fixed=9 folded=3',
            'LOBBY_MODES_OK fixed=2 random=1 guest=2 stale=10',
            'CONNECTION_EDITS_OK retry=4 lan=6 ime=3','DRAWN_LEVELS_OK modes=2 draws=14 repeat=2 samples=384'
        )) {
            $marker=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern "^FESTIVAL_$expect$"
            if(!$marker) {throw "Missing entrance check $expect"}
            Write-Output $marker.Line
        }
        $roomCheck=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_ROOM_CODE_OK views=14 chord=2 protected=3 roundtrip=1 poses=3$'
        if(!$roomCheck) {throw 'Missing lobby readiness and invitation checks'}
        Write-Output $roomCheck.Line
        $direct=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DIRECT_INVITE_OK first=1 resume=1 pasteErrors=2 requests=0$'
        if(!$direct) {throw 'Missing direct room code entry'}
        Write-Output $direct.Line
        $inviteButton=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_INVITE_BUTTON_OK missing=12 typos=12 typed=1 corrected=1$'
        if(!$inviteButton) {throw 'Missing invitation button and correction focus checks'}
        Write-Output $inviteButton.Line
        $ticket=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TICKET_OK modes=3 fixed=6 folded=3$'
        if(!$ticket) {throw 'Missing adventure menu checks'}
        Write-Output $ticket.Line
        Write-Output $proved.Line
        return
    }
    if ($Mode -in 'Bands','All') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-bands','yes')) 'turns' 200
        $proved=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BANDS_OK scenes=12 cues=7'
        if(!$proved) { throw 'Missing second street armbands' }
        $guard=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_GUARD_CUTS_OK samples=16 maxShift='
        if(!$guard) { throw 'Missing foreman stamp positions' }
        Write-Output $guard.Line
        Write-Output $proved.Line
        if($Mode -eq 'Bands') { return }
    }
    if ($Mode -in 'Waiver','All') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-waiver','yes')) 'turns' 200
        $proved=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_WAIVER_OK signs=6 recording=0'
        if(!$proved) { throw 'Missing six boss signatures' }
        Write-Output $proved.Line
        if($Mode -eq 'Waiver') { return }
    }
    if ($Mode -in 'Broadcast','All') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @('--festival-broadcast','yes')) 'turns' 200
        $proved=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BROADCAST_OK street=6 boss=6 recording=0'
        if(!$proved) { throw 'Missing active special check' }
        Write-Output $proved.Line
        if($Mode -eq 'Broadcast') { return }
    }
    if ($Mode -in 'Turns','All') {
        Confirm-FestivalProbe (Start-FestivalProbe 'turns' @()) 'turns' 760
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TUNE_OK devices=5 previews=344 hits=344 receipts=344 sounds=8 finishers=[1-9]\d*$' -Quiet)){
            throw 'Incomplete repair reel in full turn test'
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_BONUSES_OK sets=48 faces=5 previews=56 hits=56 receipts=56 sounds=5$' -Quiet)){
            throw 'Missing 2+1 rehearsals in full run'
        }
        $marker=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TURNS_OK quick=1 rare=12 rides=12 reels=1413 boardings=24 gear=64 broadcasts=12 parcels=25 roads=90 tapes=40 guests=24 habits=24$'
        if (!$marker) { throw 'Missing turn and wheel checks' }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_MASK_OK pages=6 suits=30 scenes=150 hits=150 ' -Quiet)) {
            throw 'Missing costume trials from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_TRANSFER_OK scenes=6 arrivals=6 rare=2 ' -Quiet)) {
            throw 'Missing transfer trials from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_DRINKS_OK recipes=64 previews=24 hits=24 receipts=24 sounds=5$' -Quiet)) {
            throw 'Missing drink scenes from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_CHARMS_OK bosses=25 clasps=16 previews=32 hits=32 receipts=32 sounds=6$' -Quiet)) {
            throw 'Missing pendant scenes from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RESCUES_OK suits=16 weapons=4 previews=24 hits=24 receipts=24 sounds=5$' -Quiet)) {
            throw 'Missing rescue scenes from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RIBBON_OK pages=17 scenes=68 hits=68 ' -Quiet)) {
            throw 'Missing gift ribbon trials from full turn test'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_RACK_OK groups=5 reels=27 shuffle=2 deck=1413$' -Quiet)) {
            throw 'Missing cinema navigation and shuffle checks'
        }
        $strips=Join-Path $out 'strips'
        for ($i=0;$i -lt 24;$i++) {
            if (!(Test-Path -LiteralPath (Join-Path $strips ("{0:D2}.jpg" -f $i)))) { throw "Missing boarding strip $i" }
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_GOLD_OK four=4 motion=3' -Quiet)) {
            throw 'Missing gold reels'
        }
        $motion=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_LIVING_PARK_OK districts=6 frozenHands=6$'
        if (!$motion) { throw 'Missing park motion checks' }
        $strip=Select-String -LiteralPath (Join-Path $out 'turns.log') -Pattern '^FESTIVAL_STRIP_OK quick=1 endings=4 medic=1 print=1600x900$'
        if (!$strip) { throw 'Missing black box replay checks' }
        Write-Output $strip.Line
        Write-Output $motion.Line
        Write-Output $marker.Line
        if ($Mode -eq 'Turns') {return}
    }
    if ($Mode -eq 'Stamps') {
        $fixture=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v1.json'
        $journal=Join-Path $out 'last-bus-v1.json'
        if(Test-Path -LiteralPath $journal) {throw 'The isolated probe folder is not empty'}
        Copy-Item -LiteralPath $fixture -Destination $journal
        $fixture2=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v2.json'
        $fixture3=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v3.json'
        $fixture4=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v4.json'
        $fixture5=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v5.json'
        $fixture6=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v6.json'
        $fixture7=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v7.json'
        $fixture8=Join-Path $PSScriptRoot '../tests/fortune-night/fixtures/last-bus-v8.json'
        foreach($part in 'upgrade','reopen','recover','legacy2','legacy3','legacy5','legacy6','legacy7','legacy8','legacy4') {
            if($part -eq 'legacy8') {
                Copy-Item -LiteralPath $fixture8 -Destination $journal -Force
            }
            if($part -eq 'legacy7') {
                Copy-Item -LiteralPath $fixture7 -Destination $journal -Force
            }
            if($part -eq 'legacy6') {
                Copy-Item -LiteralPath $fixture6 -Destination $journal -Force
            }
            if($part -eq 'legacy5') {
                Copy-Item -LiteralPath $fixture5 -Destination $journal -Force
            }
            if($part -eq 'legacy4') {
                Copy-Item -LiteralPath $fixture4 -Destination $journal -Force
            }
            if($part -eq 'legacy3') {
                Copy-Item -LiteralPath $fixture3 -Destination $journal -Force
            }
            if($part -eq 'legacy2') {
                Copy-Item -LiteralPath $journal -Destination ($journal+'.repaired')
                Copy-Item -LiteralPath $fixture2 -Destination $journal -Force
            }
            if($part -eq 'recover') {
                # Interrupt an isolated QA rewrite after only half a JSON object.
                # Confirm that a real player can rebuild the book from .bak.
                if(!(Test-Path -LiteralPath ($journal+'.bak'))) {throw 'No independent backup'}
                [IO.File]::WriteAllText($journal,'{"Version":9,"Shifts":')
                [IO.File]::WriteAllText($journal+'.tmp','{"Version":9,"Shifts":0')
            }
            Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-stamps',$part)) 'night' 145
            $log=Join-Path $out 'night.log'
            $marker=Select-String -LiteralPath $log -Pattern ("^FESTIVAL_PASS_OK "+$part+" ")
            if(!$marker) {throw "Missing journal upgrade check $part"}
            if($part -eq 'upgrade') {
                $found=Select-String -LiteralPath $log -Pattern '^FESTIVAL_FIND_OK entries=607 stamps=[1-9][0-9]* titles=84$'
                if(!$found) {throw 'Missing discovery checks'}
                Write-Output $found.Line
            }
            Write-Output $marker.Line
            Copy-Item -LiteralPath $log -Destination (Join-Path $out ("pass-"+$part+".log"))
        }
        $result=Get-Content -LiteralPath $journal -Raw | ConvertFrom-Json
        if((Get-FileHash -LiteralPath $fixture3).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v3.bak')).Hash) {
            throw 'Lost original v3 journal'
        }
        if((Get-FileHash -LiteralPath $fixture4).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v4.bak')).Hash) {
            throw 'Lost original v4 journal'
        }
        if((Get-FileHash -LiteralPath $fixture5).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v5.bak')).Hash) {
            throw 'Lost original v5 journal'
        }
        if((Get-FileHash -LiteralPath $fixture6).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v6.bak')).Hash) {
            throw 'Lost original v6 journal'
        }
        if((Get-FileHash -LiteralPath $fixture7).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v7.bak')).Hash) {
            throw 'Lost original v7 journal'
        }
        if((Get-FileHash -LiteralPath $fixture8).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v8.bak')).Hash) {
            throw 'Lost original v8 journal'
        }
        if($result.Version -ne 9 -or $result.Stamps.Discoveries.Visitors -ne 1065297 -or $result.Shifts -ne 108 -or $result.Stamps.Title -ne 6 -or
            (Test-Path -LiteralPath ($journal+'.tmp'))) {throw 'Incomplete journal after repair'}
        if((Get-FileHash -LiteralPath $fixture).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v1.bak')).Hash) {
            throw 'Lost original v1 journal'
        }
        if((Get-FileHash -LiteralPath $fixture2).Hash -ne (Get-FileHash -LiteralPath ($journal+'.v2.bak')).Hash) {
            throw 'Lost original v2 journal'
        }
        $cards=Get-ChildItem -LiteralPath (Join-Path $out 'night-prints') -Filter '*.png'
        if($cards.Count -ne 25 -or @($cards | Where-Object Name -like '파도랜드_사고첩_*.png').Count -ne 10) {
            throw 'Expected fifteen staff passes and ten unique journal comics'
        }
        return
    }
    if ($Mode -eq 'Signatures') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-signatures','yes')) 'night' 200
        $art=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_MOVE_ART_OK shapes=120 draws=720 vertices=\d+$'
        if(!$art) {throw 'Missing signature artwork'}
        $material=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_MATERIAL_OK kinds=8 actors=120 fare=1$'
        if(!$material) {throw 'Missing material hits or surcharge'}
        $fragments=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TOY_MESH styles=8 frames=608 peak='
        $toys=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TOYS_OK materials=8 .* groups=[1-9]\d* side=[1-9]\d* sounds=[1-9]\d* reduced=[1-9]'
        $pacedBreak=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PACED_BREAK_OK speeds=3 scenes=2 holds=4 sockets=9 caught=3$'
        if(!$fragments -or !$toys -or !$pacedBreak) {throw 'Missing single, multi-target or paced defeat effects'}
        Write-Output $fragments.Line
        Write-Output $toys.Line
        Write-Output $pacedBreak.Line
        $parts=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PARTS_OK families=16 kinds=6 .* mixed=[1-9]\d* healed=[1-9]\d* draws=[1-9]'
        $partArt=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PART_MESH variants=336 frames=3024 peak='
        if(!$parts -or !$partArt) {throw 'Missing equipment trails or combination effects'}
        Write-Output $partArt.Line
        $partCues=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PART_CUES_OK families=16 scenes=[1-9]\d*$'
        if(!$partCues) {throw 'Missing one or more equipment contact sounds'}
        $gearAir=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GEAR_AIR_OK basics=6 types=3 fired=[1-9]\d* tape=1$'
        if(!$gearAir) {throw 'Missing checks for draws, fired gear or tape'}
        Write-Output $gearAir.Line
        Write-Output $partCues.Line
        Write-Output $parts.Line
        Write-Output $material.Line
        Write-Output $art.Line
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SIGNATURES_OK unique=120 named=1\d\d launches=\d+ contacts=\d+ scenes=9 linked=[1-9]\d*$'
        if(!$marker) {throw 'Missing signature rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Tunes') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-tunes','yes')) 'night' 420
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TUNE_OK devices=5 previews=344 hits=344 receipts=344 sounds=8 finishers=[1-9]\d*$'
        if(!$marker) {throw 'Missing machine rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Kicks') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-kicks','yes')) 'night' 235
        $art=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_KICK_ART_OK shapes=64 draws=256 vertices=\d+$'
        if(!$art) {throw 'Missing footwear artwork'}
        Write-Output $art.Line
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_KICK_OK shoes=16 departments=4 previews=80 hits=80 receipts=80 sounds=7$'
        if(!$marker) {throw 'Missing kick rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Dodges') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-dodges','yes')) 'night' 230
        $art=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_COURT_ART_OK shapes=64 draws=256 vertices=\d+$'
        if(!$art) {throw 'Missing dodgeball artwork'}
        Write-Output $art.Line
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DODGE_OK balls=16 jerseys=4 previews=72 hits=72 receipts=72 sounds=6$'
        if(!$marker) {throw 'Missing dodgeball rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Charms') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-charms','yes')) 'night' 200
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CHARMS_OK bosses=25 clasps=16 previews=32 hits=32 receipts=32 sounds=6$'
        if(!$marker) {throw 'Missing pendant rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Drinks') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-drinks','yes')) 'night' 200
        $art=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CUP_ART_OK shapes=64 draws=384 vertices=\d+$'
        if(!$art) {throw 'Missing drink artwork'}
        Write-Output $art.Line
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DRINKS_OK recipes=64 previews=24 hits=24 receipts=24 sounds=5$'
        if(!$marker) {throw 'Missing drink rehearsals'}
        $orders=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CUPS_OK exact=64 pages=8 loop=1$'
        if(!$orders) {throw 'Missing every cup and flavor pair'}
        Write-Output $orders.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Rescues') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-rescues','yes')) 'night' 200
        $art=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RESCUE_ART_OK shapes=80 draws=480 vertices=\d+$'
        if(!$art) {throw 'Missing rescue outfit checks'}
        Write-Output $art.Line
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RESCUES_OK suits=16 weapons=4 previews=24 hits=24 receipts=24 sounds=5$'
        if(!$marker) {throw 'Missing uniform rehearsals'}
        if(!(Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RESCUE_ROUTE_OK ready=1 manual=1 follow=1 replay=1$' -Quiet)) {
            throw 'Missing live uniform shortcuts'
        }
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Bonuses') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-bonuses','yes')) 'night' 250
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BONUSES_OK sets=48 faces=5 previews=56 hits=56 receipts=56 sounds=5$'
        if(!$marker) {throw 'Missing 2+1 rehearsals'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Tandems') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-tandems','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TANDEMS_OK combos=16 outcomes=6 legacy=1 '
        if(!$marker) {throw 'Missing tandem coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Finishes') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-finishes','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_FINISHES_OK joined=1 legacy=1 tug=1 skipped=1 splash=1 '
        if(!$marker) {throw 'Missing route finish coverage'}
        $arcs=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_ARC_CHECK games=192 .* overlaps=0 deep=0 .* steps=[1-9]'
        if(!$arcs) {throw 'Missing flight and spectator clearance checks'}
        $crewFalls=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CREW_FALL_OK live=4 replay=4 reduced=16$'
        if(!$crewFalls) {throw 'Missing four crew launch and landing checks'}
        Write-Output $crewFalls.Line
        $crewCues=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SHOE_CUES_OK live=4 replay=4 muted=4 repeat=0$'
        if(!$crewCues) {throw 'Missing crew landing audio timing checks'}
        Write-Output $crewCues.Line
        Write-Output $arcs.Line
        $mesh=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LANDING_MESH styles=15 frames=360 peak='
        $ink=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LANDING_INK quick=7 materials=[1-8] replay=[1-9]\d* reduced=[1-9]'
        if(!$mesh -or !$ink) {throw 'Missing landing mesh, replay or reduced effects'}
        Write-Output $mesh.Line
        $skidMesh=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SKID_MESH frames=576 peak=[1-9]\d*$'
        if(!$skidMesh) {throw 'Missing skid geometry and bounds checks'}
        Write-Output $skidMesh.Line
        Write-Output $ink.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Highlights') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-highlights','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HIGHLIGHTS_OK groups=3 people=9 columns=36 legacy=1 prints=4 gold=1 .* shoe=1 repair=1 goldSets=3$'
        if(!$marker) {throw 'Missing end-of-shift highlight coverage'}
        $verdict=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_VERDICT_OK cases=15 rooms=4 instant=2 gold=4 distinct=[1-9][0-9]*$'
        if (!$verdict) {throw 'Missing quick match final hits, tickets and room labels'}
        Write-Output $verdict.Line
        $replay=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LAST_PLAY_OK cases=15 room=2 rewind=1 shelf=1$'
        if(!$replay) {throw 'Missing last chain replay checks'}
        Write-Output $replay.Line
        $score=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SCORE_OK modes=2 sizes=3 states=36 stats=5'
        if(!$score) {throw 'Missing votes and result stats'}
        $links=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SCORE_LINKS_OK tools=5 focus=5 overlap=0$'
        if(!$links) {throw 'Missing result shortcut and overlap checks'}
        Write-Output $links.Line
        $returns=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SCORE_RETURN_OK rows=36 tools=12$'
        if(!$returns) {throw 'Missing result row or keyboard return coverage'}
        Write-Output $returns.Line
        $nightScore=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_NIGHT_SCORE_OK levels=3 arrivals=3 wins=1 losses=2 overlap=0$'
        if(!$nightScore) {throw 'Missing last boss outcomes, returning players or result button checks'}
        Write-Output $nightScore.Line
        foreach($outcome in 'seats=2 tickets=5 won=False','seats=3 tickets=\d+ won=False','seats=4 tickets=[0-4] won=True') {
            $compact=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern "^FESTIVAL_BUS_RESULT $outcome$"
            if(!$compact) {throw "Missing compact last boss result $outcome"}
            Write-Output $compact.Line
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BUS_LIMITS_OK small=1 perfect=1 restored=1$' -Quiet)) { throw 'Missing compact forecast extremes' }
        foreach($count in 2..4) {
            $forecast=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern "^FESTIVAL_BUS_SUMMARY seats=$count forecasts=0$"
            if(!$forecast) {throw "Missing result with hidden forecast for $count players"}
            Write-Output $forecast.Line
        }
        $chances=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SCORE_ROUNDS_OK films=7$'
        if(!$chances) {throw 'Missing replay round and rule checks'}
        Write-Output $chances.Line
        Write-Output $score.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Transfers') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-transfers','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TRANSFER_OK scenes=6 arrivals=6 rare=2 '
        if(!$marker) {throw 'Missing last-card transfer coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Ribbons') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-ribbons','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RIBBON_OK pages=17 scenes=68 hits=68 '
        if(!$marker) {throw 'Missing gift ribbon coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Masks') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-masks','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_MASK_OK pages=6 suits=30 scenes=150 hits=150 '
        if(!$marker) {throw 'Missing costume coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Recipes') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-recipes','yes')) 'night' 210
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RECIPE_OK pages=9 orders=54 bonus=6 '
        if(!$marker) {throw 'Missing recipe coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Decks') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-decks','yes')) 'night' 180
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DECKS_OK scenes=30 distinct=30 hits=30 restored=30 quiet=30 vertices=[1-9]\d*'
        if(!$marker) {throw 'Missing live boss platform coverage'}
        $backdrop=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BACKDROP_OPEN scenes=30 frames=7230 crew=0 boss=0$'
        if(!$backdrop) {throw 'Missing opening attraction clearance in the three effects settings'}
        Write-Output $backdrop.Line
        $floors=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_FLOORS_OK places=30 goals=5 .*keys=True special=[1-9]\d* vertices=[1-9]\d*$'
        if(!$floors) {throw 'Missing ordinary street mechanism coverage'}
        Write-Output $floors.Line
        $belt=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BELTS_OK checks=[1-9]\d* landings=[1-9]\d* levels=3 stills=5$'
        if(!$belt){throw 'Missing belt landing cases'}
        Write-Output $belt.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Pictures') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-pictures','yes')) 'night' 180
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PICTURES_OK quick=1 night=1 longest=20 joined=12 '
        if(!$marker) {throw 'Missing previous-turn photo checks'}
        if(!(Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_DOUBLE_OK gestures=4 hits=[1-9]\d* preserved=[1-9]\d*$' -Quiet)) { throw 'Missing gestures on doubled attacks' }
        $cardOdds=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_CARDS_OK sizes=3 gaps=8$'
        if(!$cardOdds){throw 'Missing card draw chances on turn photos'}
        Write-Output $cardOdds.Line
        $moments=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_GOALS_OK types=2 hits=[1-9]\d* events=[1-9]\d* rejoined=[1-9]\d* '
        if(!$moments){throw 'Missing street goal photo checks'}
        Write-Output $moments.Line
        $darts=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DART_PHOTOS_OK turns=3 photos=5 rejoined=2 font=2\d$'
        if(!$darts){throw 'Missing current and rejoined dart photos'}
        Write-Output $darts.Line
        $units=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_UNITS_OK hits=[1-9]\d* rejoined=[1-9]\d* absent=[1-9]\d* later=[1-9]\d* '
        if(!$units){throw 'Missing individual enemy health on turn photos'}
        Write-Output $units.Line
        $power=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_CHARGE_OK gains=[1-9]\d* spent=[1-9]\d* combined=\d+$'
        if(!$power) {throw 'Missing shared charge in turn photos'}
        Write-Output $power.Line
        $totals=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_TOTALS_OK frames=[1-9]\d* group=[1-9]\d* distinct=[1-9]\d*$'
        if(!$totals){throw 'Missing turn total and single strike values'}
        Write-Output $totals.Line
        $odds=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_ODDS_OK columns=4 rules=10 seats=2,3,4 '
        if(!$odds){throw 'Missing previous-turn action and individual odds checks'}
        Write-Output $odds.Line
        $ink=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_INK_OK gestures=16 reduced=32 self=1 full=1'
        if(!$ink){throw 'Missing pictured gestures and simplified effects'}
        $photoDuet=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_DUET_OK victims=2 roles=1 min=\d+$'
        if(!$photoDuet){throw 'Missing duet victim name or position checks'}
        Write-Output $photoDuet.Line
        $sameName=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SAME_NAME_OK seats=[34] pair=1 target=1 list=1 field=1 restored=1$'
        if(!($sameName.Line -match 'seats=3') -or !($sameName.Line -match 'seats=4')) {throw 'Missing same-name duo or restored names'}
        Write-Output $sameName.Line
        $individual=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PERSONAL_CHANCE_OK seats=2,3,4 tables=3 popular=1$'
        if(!$individual){throw 'Missing personal chances in the quick match F2 guide'}
        Write-Output $individual.Line
        $partNames=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_PARTS_OK recipes=560 ignored=544$'
        $mixedPhotos=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_MIX_OK types=4 frames=[1-9]\d* min=\d+$'
        if(!$partNames -or !$mixedPhotos){throw 'Missing combination ingredients in a replay'}
        Write-Output $partNames.Line,$mixedPhotos.Line
        $border=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PHOTO_BORDER_OK layers=672 '
        if(!$border){throw 'Missing pictured gesture border check'}
        Write-Output $border.Line
        Write-Output $ink.Line
        $gaps=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LEDGER_GAPS_OK lengths=8'
        if(!$gaps){throw 'Missing end-to-end HP checks on rejoin'}
        Write-Output $gaps.Line
        $banter=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BANTER_OK hands=15 lines=45 groups=12 answers=12 quiet=[1-9]\d* speakers=[1-9]\d* rivals=[1-9]\d*'
        if(!$banter) { throw 'Missing group claims and replies' }
        Write-Output $banter.Line
        $shares=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SHARE_OK turns=[1-9]\d* extra=[1-9]\d* owners=[1-9]\d* links=[1-9]\d* late=1'
        if(!$shares) { throw 'Missing before and after health by turn owner' }
        Write-Output $shares.Line
        $seatReview=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SEAT_REVIEW_OK links=[1-9]\d* portraits=[1-9]\d* past=[1-9]\d* hidden=1 late=1$'
        if(!$seatReview) { throw 'Missing seat result clicks and portrait inspection' }
        Write-Output $seatReview.Line
        $links=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CHAIN_PICTURES_OK chains=[1-9]\d* frames=[1-9]\d* full=4 late=1'
        if(!$links) { throw 'Missing bounded chain navigation' }
        Write-Output $links.Line
        $balance=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BALANCE_OK labels=6 pairs=2 late=1 flight=1'
        if(!$balance) { throw 'Missing visible zero-total causes' }
        Write-Output $balance.Line
        $ruling=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LAST_CALL_OK stop=1 pending=1 follow=1 tickets=2 wins=[1-9]\d* losses=[1-9]\d*'
        if(!$ruling) { throw 'Missing timed and guaranteed verdicts' }
        Write-Output $ruling.Line
        foreach($scene in 'pair','three','quick','road','full','late') {
            $friends=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern "^FESTIVAL_FRIEND_PICTURES_OK $scene people="
            if(!$friends) {throw "Missing friend photo checks for $scene"}
            Write-Output $friends.Line
            $wheel=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern "^FESTIVAL_PICTURE_WHEEL_OK $scene first=[1-9]\d* saved=[1-9]\d*$"
            if(!$wheel -or ($scene -eq 'late' -and $wheel.Line -notmatch 'first=9 saved=12$')) {
                throw "Missing photo wheel checks for $scene"
            }
            Write-Output $wheel.Line
            $rows=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern "^FESTIVAL_LEDGER_OK $scene contacts=([1-9]\d*) repeats=\d+ changed=\d+"
            if(!$rows -or ($scene -eq 'full' -and $rows.Matches[0].Groups[1].Value -ne '20') -or
                ($scene -eq 'late' -and $rows.Matches[0].Groups[1].Value -ne '12')) { throw "Missing receipt rows for $scene" }
            Write-Output $rows.Line
        }
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Hands') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-hands','yes')) 'night' 210
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HANDS_OK shapes=3 form=True opener=True'
        if(!$marker) {throw 'Missing hand coverage'}
        $ingredients=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HAND_SOURCES_OK combinations=288 minimum=(18|19|20)$'
        if(!$ingredients) {throw 'Missing hand ingredient readability checks'}
        Write-Output $ingredients.Line
        $history=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HAND_HISTORY_OK empty=1 friend=1 double=1 enemy=1 older=1 pair=1 recalled=1$'
        if(!$history) {throw 'Missing hand history checks'}
        $held=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HAND_AUTO_OK held=[1-9]\d* early=0$'
        if(!$held) {throw 'Missing solo hand preview auto-pause checks'}
        $rates=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DRAW_SEAT_OK rates=3 friend=1 ultimate=1 early=0$'
        $tags=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DRAW_LABELS_OK combinations=528 min=1[78]$'
        if(!$rates -or !$tags){throw 'Missing card odds or clipped labels on the live strip'}
        Write-Output $rates.Line,$tags.Line
        Write-Output $held.Line
        Write-Output $history.Line
        $tape=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HAND_TAPE recipes=16 dual=[1-9]\d* shared=[1-9]\d*$'
        $spent=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HAND_TAPED previous=[1-9]\d*$'
        if(!$tape -or !$spent) {throw 'Missing conditional skill previews or previous tape result'}
        Write-Output $tape.Line
        Write-Output $spent.Line
        $gear=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GEAR_GRID_OK slots=12 hands=3 opener=1$'
        if(!$gear) {throw 'Missing gear slots, draw percentages or opener'}
        $choices=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GEAR_CHOICES_OK forms=[1-9]\d* recipes=[1-9]'
        if(!$choices) {throw 'Missing transformations and menu previews in gear'}
        $dual=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_LINKED_SKILL_OK seed='
        if(!$dual) {throw 'Missing combined transfer and transformation view'}
        Write-Output $dual.Line
        Write-Output $choices.Line
        Write-Output $gear.Line
        $seats=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SEATS_OK rates=14 seats=\d+ hands=[1-9]\d* totals=[1-9]\d* split=[1-9]\d*'
        if(!$seats){throw 'Missing turn HUD coverage'}
        Write-Output $seats.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Sight') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-sight','yes')) 'night' 210
        $heals=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_HEAL_SIGNS samples=[1-9]\d* .* overlaps=0$'
        if(!$heals) {throw 'Missing healing cross visibility'}
        Write-Output $heals.Line
        $amounts=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_ARENA_AMOUNTS games=10 .* crew=0 foe=0 faces=0 above=0 far=0 .* leaps=0 '
        if(!$amounts) {throw 'Check damage labels and reaction clearance during boss and quick fights'}
        Write-Output $amounts.Line
        $travel=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_STREET_TRAVEL contacts=[1-9]\d* frames=[1-9]\d* extra=[1-9]\d* jumps=0 .* crossing=[1-9]\d* .* ambiguous=0 overlaps=0$'
        if(!$travel) {throw 'Check floating numbers during a moving attack or launch'}
        Write-Output $travel.Line
        $lines=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SIGHT_OK '
        if(!$lines) {throw 'Missing contact placement checks'}
        $goals=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_STEADY_GOALS pick=21 spin=21 strike=21 floors=6 min='
        if(!$goals) {throw 'Missing street goals during draws or strikes, or floor rules in F2'}
        Write-Output $goals.Line
        $crew=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CREW_SIGHT frames=[1-9]\d* faces=[1-9]\d* '
        $moving=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_CREW_TWEEN frames=[1-9]\d* faces=[1-9]\d* hidden=0 lead=0 target=0 watching=0$'
        if(!$crew -or $crew.Line -notmatch ' hidden=0 ' -or !$moving) {throw 'Check overlapping faces at contact or between ticks'}
        Write-Output $moving.Line
        $paths=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PATHS frames=[1-9]\d* faces=[1-9]\d* .* target=0 .* lead=0 regressed=0 improved=[1-9]\d*$'
        if(!$paths) {throw 'Missing return path and face overlap checks'}
        Write-Output $paths.Line
        Write-Output $crew.Line
        $walk=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_WALK_STATS matches=48 '
        if(!$walk -or $walk.Line -notmatch ' crowded=0 direct=0 deep=0 .* blocked=[1-9]\d* shifted=[1-9]\d* ') {
            throw "Check impacts with moving solo players. $($walk.Line)"
        }
        Write-Output $walk.Line
        Write-Output $lines.Line
        return
    }
    if ($Mode -eq 'Gauges') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-gauges','yes','--festival-gauge-sets',"$GaugeSets")) 'night' (270*$GaugeSets)
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GAUGE_MOTION_OK stages=.* goals=21 .* writes=0'
        if(!$marker -or $marker.Line -notmatch " sets=$GaugeSets ") {throw 'Missing movement coverage'}
        $owner=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GAUGE_TARGET .* scenes=14$'
        if(!$owner) {throw 'Missing street number checks'}
        $keys=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_STREET_KEYS_OK frames=[1-9]\d* pairs=6 states=7 feedback=7 flying=[1-9]\d* contacts=[1-9]\d* both=[1-9]\d*$'
        if(!$keys) {throw 'Missing street key collection on impact'}
        Write-Output $keys.Line
        $waves=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_WAVE_CALLS_OK before=[1-9]\d* contacts=[1-9]\d* sides=3 levels=7 .* proofs=3$'
        if(!$waves) {throw 'Missing wave directions and hit headlines'}
        Write-Output $waves.Line
        $handoff=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_WAVE_FOLLOWUP results=22 previews=17 signed=39$'
        if(!$handoff) {throw 'Missing wave damage during parcel, equipment and dispatch previews'}
        Write-Output $handoff.Line
        $tight=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_TIGHT_NUMBERS samples=[1-9]\d* overlaps=0 wrong=0 step='
        if(!$tight) {throw 'Missing crowded movement checks'}
        Write-Output $tight.Line
        $digits=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_COMPACT_DIGITS_OK measured=[1-9]\d* half='
        if(!$digits) {throw 'Missing compact number size measurements'}
        Write-Output $digits.Line
        $foot=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_FOOT_BARS tested=[1-9]\d* near=0$'
        $focusBars=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_SHOES_FOCUS frames=108 near=0 push=3$'
        if(!$foot -or !$focusBars){throw 'Missing shoe and enemy bar checks'}
        Write-Output $foot.Line
        Write-Output $focusBars.Line
        $landing=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_WAVE_STEP frames=129 before=21 settled=51 blocked=0 '
        $pair=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_WAVE_SPACE views=[1-9]\d* covered=0$'
        if(!$landing -or !$pair){throw 'Missing clearance for the next wave'}
        Write-Output $landing.Line
        Write-Output $pair.Line
        $arrival=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_ENTRY_OK arrivals=[1-9]\d* before=[1-9]\d* target=[1-9]\d* headline=[1-9]\d* font=\d+ covered=0 leftover=0$'
        if(!$arrival){throw 'Missing incoming enemy turn checks'}
        Write-Output $arrival.Line
        Write-Output $owner.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Parades') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-parades','yes')) 'night' 300
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PARADES_OK zones=30 variants=6 battles=180 writes=0 levels=63 '
        if(!$marker) {throw 'Missing first street parade coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Booths') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-booths','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BOOTHS_OK zones=30 variants=5 battles=150 writes=0 '
        $motion=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_BOOTH_MOTION_OK speeds=3 scenes=3 samples=81 reduced=9 quiet=9 peak='
        $darts=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DART_PATH_OK single=[1-9]\d* zero=[1-9]\d* double=[1-9]\d* exact=[1-9]\d* font=2\d$'
        if(!$marker -or !$motion -or !$darts) {throw 'Missing booth movement or dart scoring'}
        Write-Output $darts.Line
        Write-Output $motion.Line
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Detours') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-detours','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_DETOURS_OK zones=30 variants=5 battles=150 writes=0 '
        if(!$marker) {throw 'Missing detour coverage'}
        Write-Output $marker.Line
        return
    }
    if ($Mode -eq 'Streets') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @('--festival-streets','yes')) 'night' 240
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_STREETS_OK streets=90 bosses=30 goals=5 surfaces=6'
        $ink=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_INK_OK samples=[124] '
        if (!$ink) { throw 'Missing camera and print contour test' }
        Write-Output $ink.Line
        $gauge=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_GAUGES_OK openings=\d+ twins=[1-9]\d*'
        if (!$gauge) { throw 'Missing HP visibility check' }
        Write-Output $gauge.Line
        $props=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PROPS_OK motion=30 blunders=[1-9]'
        if (!$props) { throw 'Missing venue response coverage' }
        Write-Output $props.Line
        $rides=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RIDES_OK props=6 '
        if(!$rides -or (Get-ChildItem -LiteralPath $out -Filter 'night-ride*.png').Count -ne 18) { throw 'Incomplete rides' }
        Write-Output $rides.Line
        if (!$marker -or (Get-ChildItem -LiteralPath $out -Filter 'night-street*.png').Count -ne 90 -or
            (Get-ChildItem -LiteralPath $out -Filter 'night-boss*.png').Count -ne 30 -or
            (Get-ChildItem -LiteralPath (Join-Path $out 'guide') -Filter '*.jpg').Count -ne 120) {
            throw 'Missing street or boss coverage'
        }
        Write-Output $marker.Line
        return
    }
    if ($Mode -in 'Night','All') {
        Confirm-FestivalProbe (Start-FestivalProbe 'night' @()) 'night' 150
        $marker=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_NIGHT_OK '
        $trial=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_ROADTRIAL_OK zone=5 streets=3 writes=0'
        if (!$trial) { throw 'Missing street practice confirmation' }
        $receipt=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RECEIPTS_OK labels=48 stars=[1-9]\d*$'
        if (!$receipt) {throw 'Missing item probabilities and player cards'}
        Write-Output $receipt.Line
        foreach($expected in '^FESTIVAL_PREVIEW_NAV_OK links=4 held=6 resumed=1$','^FESTIVAL_FIRST_GEAR_LABELS_OK items=112 min=\d+$','^FESTIVAL_FIRST_GEAR_OK seats=4 slots=8$',
            '^FESTIVAL_NEXT_GEAR_OK slots=8 actual=32 views=[1-9]\d* all=1008 min=\d+$',
            '^FESTIVAL_OPENING_LINKS_OK hands=1536 forms=192 min=\d+$',
            '^FESTIVAL_GEAR_TIPS_OK lines=224 min=\d+$','^FESTIVAL_GEAR_FOCUS_OK hover=8 keyboard=8$','^FESTIVAL_DROP_LINKS_OK cases=176$') {
            $match=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern $expected
            if(!$match) { throw "Missing opening equipment or combinations $expected" }
            Write-Output $match.Line
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_JOURNAL_RETURN_OK links=2 draft=1 payouts=0$' -Quiet)) {throw 'Missing return from journal to the completed run'}
        $recent=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_RECENT_OK entries=[1-9][0-9]* titles=[1-9][0-9]*$'
        if(!$recent) {throw 'Missing recent discovery cycle'}
        Write-Output $recent.Line
        $crew=Select-String -LiteralPath (Join-Path $out 'night.log') -Pattern '^FESTIVAL_PREVIEWS_OK players=2,3,4 small=8 off=2$'
        if(!$crew) {throw 'Missing encounter previews for 2/3/4 players and the previous rules'}
        Write-Output $crew.Line
        Write-Output $trial.Line
        if (!$marker -or $marker.Line -notmatch 'shifts=72 postcards=12 bosses=30') {
            throw 'Missing expedition or long-term collection confirmation'
        }
        Write-Output $marker.Line
        if ($Mode -eq 'Night') { return }
    }
    if ($Mode -eq 'Press') {
        $run=Start-FestivalProbe 'press' @()
        Confirm-FestivalProbe $run 'press' 240
        $summary=Select-String -LiteralPath (Join-Path $out 'press.log') -Pattern '^FESTIVAL_PRESS_OK '
        if (!$summary -or $summary.Count -ne 1) { throw 'Missing newspaper check' }
        $photos=Select-String -LiteralPath (Join-Path $out 'press.log') -Pattern '^FESTIVAL_PHOTOS_OK '
        if (!$photos -or $photos.Count -ne 1) {throw 'Missing souvenir check'}
        Write-Output $summary.Line
        Write-Output $photos.Line
        return
    }
    if ($Mode -eq 'Crowd') {
        $run=Start-FestivalProbe 'crowd' @('--festival-crowds',$CrowdSets)
        Confirm-FestivalProbe $run 'crowd' ($CrowdSets*240+180)
        $turns=Select-String -LiteralPath (Join-Path $out 'crowd.log') -Pattern '^FESTIVAL_TURN_CROWD_OK .* pick=[1-9]\d* road=[1-9]\d* quick=[1-9]\d* tickets=[1-9]\d* hud=0 '
        if (!$turns -or $turns.Count -ne 1) { throw 'Missing turn, ticket and street label measurements' }
        Write-Output $turns.Line
        $reply=Select-String -LiteralPath (Join-Path $out 'crowd.log') -Pattern '^FESTIVAL_APOLOGY frames=294 blocked=0 jumps=0 '
        if(!$reply){throw 'Return carried the reply across its speaker'}
        Write-Output $reply.Line
        $runSpeech=Select-String -LiteralPath (Join-Path $out 'crowd.log') -Pattern '^FESTIVAL_RUNNING_SPEECH_OK side=1 .* pairs=[1-9]\d* crossings=\d+$'
        if(!$runSpeech){throw 'Missing speaker movement across the toy soldier'}
        Write-Output $runSpeech.Line
        $marks=Select-String -LiteralPath (Join-Path $out 'crowd.log') -Pattern '^FESTIVAL_CREW_MARKS_OK count=[1-9]\d* covered=0$'
        if (!$marks) { throw 'Missing crew floor marker measurements' }
        Write-Output $marks.Line
        $summary=Select-String -LiteralPath (Join-Path $out 'crowd.log') -Pattern '^FESTIVAL_CROWD_OK '
        if (!$summary -or $summary.Count -ne 1) { throw 'Missing label overlap measurements' }
        Write-Output $summary.Line
        return
    }
    if ($Mode -eq 'Sound') {
        $run=Start-FestivalProbe 'sound' @()
        Confirm-FestivalProbe $run 'sound' 480
        $falls=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_FLOOR_AUDIO_OK shoes=1 quick=3 materials=8$'
        if(!$falls) { throw 'Missing landing sound tests' }
        $accents=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_FLOOR_CREW_OK voices=4 start=18ms min='
        if(!$accents) {throw 'Missing crew heel and prop measurements'}
        Write-Output $accents.Line
        Write-Output $falls.Line
        $hits=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_CONTACT_AUDIO_OK weapons=7 body=2 delay=8ms materials=8$'
        if(!$hits) {throw 'Missing weapon, body or material sound checks'}
        if(!(Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_DUET_AUDIO_OK cues=6 delay=50ms$' -Quiet)) {
            throw 'Missing duet response audio or contact separation checks'
        }
        if(!(Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_SPARK_AUDIO_OK cues=2 delay=56ms$' -Quiet)) {
            throw 'Missing fireworks and blown fuse delay checks'
        }
        $bodies=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_BODY_AUDIO_OK quick=3 materials=8 delay=8ms '
        $rivals=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_BODY_LIVE_OK rivals=[23] hits=[1-9]\d*$'
        if(!$bodies -or !$rivals) {throw 'Missing heavy strike resonance or quick match coverage'}
        Write-Output $bodies.Line,$rivals.Line
        $tears=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_TEAR_AUDIO_OK delay=35ms next=97ms duration=180ms$'
        $paperLive=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_TEAR_LIVE_OK count=[1-9]\d*$'
        if(!$tears -or !$paperLive) {throw 'Missing double hit sound envelope or live ticket'}
        $verdict=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_RULING_AUDIO_OK approved=988 fired=262 bounces=3 unknown=1 muted=8$'
        if(!$verdict) {throw 'Missing instant ruling, coin or silent sound tests'}
        Write-Output $verdict.Line
        $stubs=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_STUB_AUDIO_OK counts=1,2,3 delay=45ms step=52ms muted=6$'
        if(!$stubs) { throw 'Missing paper punch counts, timing and mute' }
        Write-Output $stubs.Line
        $loopCue=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_LOOP_AUDIO_OK delay=66ms duration=370ms muted=2$'
        if (!$loopCue) {throw 'Missing return stroke audio checks'}
        Write-Output $loopCue.Line
        $duetAudio=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_DUET_AUDIO_OK lead=77ms reply=179ms muted=4 error=\S+$'
        if(!$duetAudio) {throw 'Missing duet tap waveform check'}
        Write-Output $duetAudio.Line
        $spring=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_SPRING_AUDIO_OK ticks=3 duration=220ms$'
        if(!$spring) {throw 'Missing spring cue timing and energy'}
        Write-Output $spring.Line
        Write-Output $tears.Line,$paperLive.Line
        $motions=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_GESTURE_AUDIO_OK motions=12 minPower='
        if(!$motions) {throw 'Missing motion sound envelope checks'}
        Write-Output $motions.Line
        $partPower=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_PART_AUDIO_OK families=16 minPower='
        if(!$partPower) {throw 'Missing attack, decay or distinct equipment sound checks'}
        Write-Output $partPower.Line
        $candy=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_CANDY_AUDIO_OK up=1175 down=294$'
        if(!$candy) {throw 'Missing friendly and rival healing chimes'}
        Write-Output $candy.Line
        Write-Output $hits.Line
        $report=Select-String -LiteralPath (Join-Path $out 'sound.log') -Pattern '^FESTIVAL_SOUND_OK samples=(\d+) hz=24000 '
        if (!$report -or $report.Count -ne 1 -or
            (Get-Item -LiteralPath (Join-Path $out 'sound.wav')).Length -ne (44+2*[int]$report.Matches[0].Groups[1].Value)) {
            throw 'Missing sound samples'
        }
        $verifiedMix=$true
        Write-Output $report.Line
        return
    }
    if ($Mode -in 'Marathon','TurnMarathon') {
        $marathonArgs=@('--festival-minutes',$Minutes)
        if ($Mode -eq 'TurnMarathon') { $marathonArgs+=@('--festival-turnmarathon','yes') }
        $run=Start-FestivalProbe 'marathon' $marathonArgs
        Confirm-FestivalProbe $run 'marathon' ($Minutes*60+510)
        $log=Join-Path $out 'marathon.log'
        if (!(Select-String -LiteralPath $log -SimpleMatch 'FESTIVAL_MARATHON_OK ' -Quiet)) {
            throw "Missing match comparison. See $log"
        }
        if ($Mode -eq 'TurnMarathon' -and !(Select-String -LiteralPath $log -SimpleMatch 'FESTIVAL_TURN_MARATHON_OK ' -Quiet)) {
            throw "Missing turn-by-turn comparison. See $log"
        }
        Write-Output (Select-String -LiteralPath $log -Pattern '^FESTIVAL_(?:TURN_)?MARATHON').Line
        return
    }
    if ($Mode -in 'Profile','TurnProfile') {
        $profileArgs=@()
        if ($Mode -eq 'TurnProfile') { $profileArgs=@('--festival-turnprofile','yes') }
        $run=Start-FestivalProbe 'profile' $profileArgs
        Confirm-FestivalProbe $run 'profile' 420
        $profileLog=Join-Path $out 'profile.log'
        $frames=@(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_FRAME ')
        if ($frames.Count -ne 18 -or !(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_PROFILE_OK ' -Quiet)) {
            throw "Missing profile passes. See $profileLog"
        }
        if ($Mode -eq 'TurnProfile') {
            if (!(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_PROFILE_OK turns passes=3 scenes=6 contacts=80 deepest=4 frames=17820$' -Quiet)) {
                throw "Missing turn workload. See $profileLog"
            }
            if (!(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_POOL_READY graphics=[1-9][0-9]* ms=[0-9.]+ visible=0 cues=0$' -Quiet)) {
                throw "Strike preparation was not verified. See $profileLog"
            }
            $contacts=@(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_FIRST_IMPACT ')
            $tails=@(Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_TAIL ')
            foreach ($pass in 1..3) {
                foreach ($scene in 'choose','guide','gear','quick','street','boss') {
                    $count=if ($scene -in 'choose','guide','gear') {360} else {1620}
                    $sample=@($frames.Line -match "^FESTIVAL_FRAME pass=$pass scene=$scene frames=$count ")
                    if ($sample.Count -ne 1) { throw "Missing turn sample $pass $scene" }
                    if ($scene -in 'quick','street','boss') {
                        $at=" pass=$pass scene=$scene frame=[0-9]+ wall=([0-9.]+) "
                        if (@($contacts.Line -match $at).Count -ne 1 -or @($tails.Line -match $at).Count -ne 1) {
                            throw "Missing first impact or slowest frame for $pass $scene"
                        }
                        $first=($contacts.Line -match $at)[0]
                        if ($first -match $at -and [double]$Matches[1] -gt 16.67) {
                            Write-Warning "$pass $scene first impact above 60 fps budget"
                        }
                    }
                    if ($sample[0] -match ' p95=([0-9.]+) ' -and [double]$Matches[1] -gt 16.67) {
                        Write-Warning "$pass $scene above 60 fps budget at p95"
                    }
                }
            }
        }
        Write-Output (Select-String -LiteralPath $profileLog -Pattern '^FESTIVAL_(PROFILE|FRAME|FIRST_IMPACT|TAIL|POOL_READY)').Line
        return
    }
    if ($Mode -in 'Clip','Court','Combat','TurnClip','RivalClip','ImpactClip','FallClip','EntryClip','FootworkClip','ComebackClip','CrewClip','PaceClip','ReviewClip','GestureClip','ReturnClip','RulingClip','SplashClip','Story','NightClip','GoldClip','StuntClip','SignalClip','ClauseClip','SparkClip','DuetClip') {
        $expected=if ($Mode -eq 'DuetClip') {3210} elseif ($Mode -eq 'FallClip') {840} elseif ($Mode -in 'RulingClip','EntryClip','FootworkClip') {900} elseif ($Mode -in 'Court','SplashClip') {720} elseif ($Mode -eq 'Combat') {1500} elseif ($Mode -eq 'CrewClip') {2340} elseif ($Mode -eq 'PaceClip') {780} elseif ($Mode -eq 'GestureClip') {1440} elseif ($Mode -in 'RivalClip','ReturnClip') {1080} elseif ($Mode -eq 'Story') {2520} elseif ($Mode -in 'NightClip','TurnClip') {2580} else {1680}
        $clipArgs=if ($Mode -eq 'Clip') {@()} else {@(('--festival-'+$Mode.ToLowerInvariant()),'yes')}
        $preview=Start-FestivalProbe 'clip' $clipArgs
        $timeout=if ($Mode -eq 'DuetClip') {660} else {360}
        Confirm-FestivalProbe $preview 'clip' $timeout
        $frames=(Get-ChildItem -LiteralPath (Join-Path $out 'frames') -Filter '*.jpg').Count
        if ($Mode -eq 'ClauseClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_CLAUSECLIP_OK frames=(\d+) episodes=3 hits='
            if(!$evidence){throw 'Incomplete contract showcase'}
            $expected=[int]$evidence.Matches[0].Groups[1].Value
            if($expected -lt 1500 -or $expected -gt 6000){throw "Unexpected contract clip $expected"}
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'SignalClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_SIGNALCLIP_OK frames=(\d+) episodes=3 hits='
            if(!$evidence){throw 'Incomplete broadcast showcase'}
            $expected=[int]$evidence.Matches[0].Groups[1].Value
            if($expected -lt 1500 -or $expected -gt 6000){throw "Unexpected broadcast clip $expected"}
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'StuntClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_STUNTCLIP_OK frames=(\d+) rides=6 comics=6 sounds=6 '
            if(!$evidence){throw 'Incomplete boarding clip'}
            $expected=[int]$evidence.Matches[0].Groups[1].Value
            if($expected -lt 1500 -or $expected -gt 3600){throw "Unexpected boarding clip $expected"}
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'GoldClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_GOLDCLIP_OK frames=(\d+) gold=2 strips=1 '
            if (!$evidence) { throw 'Incomplete gold showcase' }
            $expected=[int]$evidence.Matches[0].Groups[1].Value
            if($expected -lt 1200 -or $expected -ge 6000) {throw "Unexpected film length $expected"}
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'ReviewClip') {
            $logPath=Join-Path $out 'clip.log'
            $evidence=Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_REVIEWCLIP_OK frames=(\d+) live=3 slow=3 extra=0 picks=2 peak='
            if(!$evidence){throw 'Incomplete live and slow review'}
            $expected=[int]$evidence.Matches[0].Groups[1].Value
            if($expected -lt 600 -or $expected -gt 2700){throw "Unexpected length of review $expected"}
            $live=@(Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_REVIEW_LIVE frame=(\d+) (.*)$')
            $slow=@(Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_REVIEW_SLOW frame=(\d+) (.*)$')
            if($live.Count -ne 3 -or $slow.Count -ne 3){throw 'Missing interactions in the review'}
            $passed=@(Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_LIVE_HEAL_CLEAR frame=(\d+) y=\d+$')
            if($passed.Count -ne 2){throw 'Missing the two ally passes'}
            foreach($i in 1,2) {
                if($passed[$i-1].Matches[0].Groups[1].Value -ne $live[$i].Matches[0].Groups[1].Value) {
                    throw 'Ally pass and contact belong to different frames'
                }
            }
            for($i=0;$i -lt 3;$i++) {
                $a=$live[$i].Matches[0].Groups
                $b=$slow[$i].Matches[0].Groups
                if($a[2].Value -cne $b[2].Value -or [int]$b[1].Value -le [int]$a[1].Value){throw "Review mismatch $i"}
                Write-Output $live[$i].Line
                Write-Output $slow[$i].Line
            }
            Write-Output $evidence.Line
        }
        if ($frames -ne $expected -or -not (Test-Path -LiteralPath (Join-Path $out 'sound.wav'))) { throw 'Incomplete preview' }
        if ($Mode -eq 'ComebackClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_COMEBACK_OK frames=$expected hits=21 candy=1 wrong=1 hp=1 counter=1 skids=[1-9]\d* peak="
            if (!$evidence) { throw 'Missing two-turn counter, recovery or shoe cue' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'SplashClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_SPLASHCLIP_OK frames=$expected hits=4 guards=2 peak="
            $hits=@(Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_SPLASHCLIP_HIT ')
            if(!$evidence -or $hits.Count -ne 4) {throw 'Missing secondary loss samples'}
            for($i=0;$i -lt 4;$i++) {
                $at=180*$i+108
                $direct=@(-3,-3,-7,-4)[$i]
                $extra=@(1,2,3,3)[$i]
                $line="FESTIVAL_SPLASHCLIP_HIT frame=$at main=$direct extra=$extra total=$($direct-$extra)"
                if($hits[$i].Line -ne $line){throw "Mismatched splash $i"}
            }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'RulingClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_RULINGCLIP_OK frames=$expected verdicts=3 contacts=6 peak="
            $hits=@(Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_RULINGCLIP_HIT ')
            if(!$evidence -or $hits.Count -ne 6) {throw 'Missing recorded ticket verdicts'}
            for($i=0;$i -lt 6;$i++) {
                $take=[int][Math]::Floor($i/2)
                $at=$take*300+102+($i%2)*72
                $line="FESTIVAL_RULINGCLIP_HIT frame=$at code=$(@(211,212,-1)[$take]) delta=$(@(-32,-80,-14)[$take]) replay=$($i%2 -eq 1)"
                if($hits[$i].Line -ne $line){throw "Mismatched ruling $i"}
            }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'ReturnClip') {
            $check=Join-Path $out 'clip.log'
            $evidence=Select-String -LiteralPath $check -Pattern "^FESTIVAL_RETURNCLIP_OK frames=$expected hits=12 crew=4 enemy=4 ally=4 self=4 peak="
            $hits=@(Select-String -LiteralPath $check -Pattern '^FESTIVAL_RETURNCLIP_HIT ')
            if (!$evidence -or $hits.Count -ne 12) { throw 'Missing return contact samples' }
            $targets=@(-1,3,0,-1,0,1,-1,1,2,-1,0,3)
            for($i=0;$i -lt $hits.Count;$i++) {
                $hero=[int][math]::Floor($i/3)
                $line="FESTIVAL_RETURNCLIP_HIT frame=$($i*90+60) hero=$hero verb=$(5+$hero) target=$($targets[$i]) change=-4"
                if($hits[$i].Line -ne $line) { throw "Unexpected return #$i" }
            }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'GestureClip') {
            $check=Join-Path $out 'clip.log'
            $evidence=Select-String -LiteralPath $check -Pattern "^FESTIVAL_GESTURECLIP_OK frames=$expected hits=16 crew=4 verbs=4 hp=80/24 peak="
            $hits=@(Select-String -LiteralPath $check -Pattern '^FESTIVAL_GESTURECLIP_HIT ')
            if (!$evidence -or $hits.Count -ne 16) { throw 'Missing gesture contact samples' }
            for($i=0;$i -lt 16;$i++) {
                $line="FESTIVAL_GESTURECLIP_HIT frame=$($i*90+60) hero=$([math]::Floor($i/4)) verb=$(5+$i%4) change=-4"
                if($hits[$i].Line -ne $line){ throw "Unexpected contact #$i" }
            }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'PaceClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_PACECLIP_OK frames=$expected speeds=3 hits=18 duet=3 hp=66/4 peak="
            if (!$evidence) { throw 'Missing matched contact and sound at three speeds' }
            $tickets=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_PACE_TICKETS_OK speed=[0-2] order=6 stubs=[1-6] replies=2$'
            if (@($tickets).Count -ne 3) { throw 'Missing order and punched damage in the three-speed film' }
            $tickets | ForEach-Object { $_.Line }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'CrewClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_CREWCLIP_OK frames=$expected hits=26 picks=3 employees=4 hearts=2 doubles=1 jackpot=1 hp=13 peak="
            if (!$evidence) { throw 'Missing crew poses, capped hearts, torn ticket or final draw' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'FootworkClip') {
            $logPath=Join-Path $out 'clip.log'
            $evidence=Select-String -LiteralPath $logPath -Pattern "^FESTIVAL_FOOTWORK_OK frames=$expected hits=5 pictures=2 hidden=0 "
            $hits=@(Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_FOOTWORK_HIT frame=\d+ tick=(1301|1311|8305|8512|8532) ')
            $pictures=@(Select-String -LiteralPath $logPath -Pattern '^FESTIVAL_FOOTWORK_PHOTO frame=\d+ hit=(8510|8530) change=-[37] total=-6$')
            if (!$evidence -or $hits.Count -ne 5 -or $pictures.Count -ne 2) { throw 'Missing or obstructed street contacts and photos' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'EntryClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_ENTRYCLIP_OK frames=$expected cuts=5 peak="
            $cuts=@(Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_ENTRY_CUT id=[0-4] frame=')
            if (!$evidence -or $cuts.Count -ne 5) { throw 'Missing street capture checks' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'FallClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_FALLCLIP_OK frames=$expected duets=2 shoes=4 peak="
            $falls=@(Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_FALL_CUT id=[0-5] seed=')
            if (!$evidence -or $falls.Count -ne 6) { throw 'Missing duet and crew landing recordings' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'DuetClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_DUETCLIP_OK frames=$expected scenes=24 peak="
            if (!$evidence) { throw 'Missing duo showcase or audio checks' }
            if(Test-Path -LiteralPath (Join-Path $out 'last-bus-v1.json')) {throw 'A movie must not settle skipped legs'}
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'SparkClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_SPARKCLIP_OK frames=$expected scenes=10 peak="
            if (!$evidence) { throw 'Missing spark and sound checks' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'ImpactClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_IMPACTCLIP_OK frames=$expected gear=6 defeats=2 finishes=3 synced=11 peak="
            if (!$evidence) { throw 'Missing equipment, group clears or boss landings' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'RivalClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_RIVALCLIP_OK frames=$expected materials=8 fare=1 synced=9 peak="
            if (!$evidence) { throw 'Missing rival hit audio or motion' }
            Write-Output $evidence.Line
        }
        if ($Mode -eq 'TurnClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_TURNCLIP_OK frames=$expected hands=4 crew=4 black=1 shots="
            if (!$evidence) { throw 'Missing uninterrupted turn battle' }
            Write-Output $evidence.Line
            $mix=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_TURN_MIX_OK motions=3 cues=[1-9]\d* peak='
            if (!$mix) { throw 'Missing live turn gestures and stereo mix' }
            $punches=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern '^FESTIVAL_PRESS_CLIP_OK spins=4 frames=84 punches=24$'
            if (!$punches) { throw 'Missing ticket roll, timing or punch order' }
            Write-Output $punches.Line
            Write-Output $mix.Line
        }
        if ($Mode -eq 'NightClip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_NIGHTCLIP_OK frames=$expected scenes=6 results=2 shifts=0 contacts="
            if (!$evidence) { throw 'Incomplete turn showcase' }
            Write-Output $evidence.Line
        }
        if ($Mode -in 'Story','Clip') {
            $evidence=Select-String -LiteralPath (Join-Path $out 'clip.log') -Pattern "^FESTIVAL_PREVIEW_OK frames=$expected "
            if (!$evidence) { throw 'Missing preview coverage' }
            Write-Output $evidence.Line
        }
        $verifiedMix=$true
        Write-Output "Recorded $frames live camera frames"
        if ($MovieName) {
            $movieKey=Save-FestivalMovie $movie $tag $Width $Height $frames
            Write-Output "Verified $frames frames and stereo audio in $movie"
        }
        return
    }
    if ($Mode -ne 'Network') {
        $solo=Start-FestivalProbe 'solo' @()
        Confirm-FestivalProbe $solo 'solo' 185
        $restart=@()
        if($PreviousQA) {
            $prior=Join-Path $PreviousQA "Checks\$tag"
            $oldLog=Join-Path $out 'solo.log'
            $priorBuild=Select-String -LiteralPath $oldLog -Pattern '^SILLYEOK_READY .*version=([0-9.]+)$' | Select-Object -First 1
            if(!$priorBuild -or $priorBuild.Matches[0].Groups[1].Value -notin $priorBuilds) {
                throw "The previous QA player must be one of $($priorBuilds -join ', ')"
            }
            New-Item -ItemType Directory -Path "$out\solo\Replays" | Out-Null
            $copies=@('album.txt','first-clip.json','solo\Replays\plays.json','solo\Replays\plays.json.bak')
            foreach($item in $copies) {
                $source=Join-Path $prior $item
                $dest=Join-Path $out $item
                Copy-Item -LiteralPath $source -Destination $dest
                if((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $dest).Hash) {
                    throw "Copy mismatch in $item"
                }
            }
            $restart=@('--festival-previous',$priorBuild.Matches[0].Groups[1].Value)
        }
        $album=Start-FestivalProbe 'album' $restart
        Confirm-FestivalProbe $album 'album' 60
        $albumLog=Join-Path $out 'album.log'
        if($PreviousQA -and !(Select-String -LiteralPath $albumLog -Pattern '^FESTIVAL_UPGRADE_OK ' -Quiet)) {
            throw 'Missing opening check after game update'
        }
        if(!(Select-String -LiteralPath $albumLog -Pattern '^FESTIVAL_ALL_CUTS_OK clips=12 ' -Quiet)) {
            throw 'Missing inspection of all saved scenes'
        }
        Select-String -LiteralPath $albumLog -Pattern '^FESTIVAL_(UPGRADE|ALL_CUTS)_OK ' | ForEach-Object { $_.Line }
        if (!(Select-String -LiteralPath (Join-Path $out 'album.log') -Pattern '^FESTIVAL_SHELF_OK ' -Quiet)) {
            throw 'Missing replay recovery after relaunch'
        }
        if (!(Select-String -LiteralPath (Join-Path $out 'solo.log') -Pattern '^FESTIVAL_KEYS_OK ' -Quiet) -or
            !(Select-String -LiteralPath (Join-Path $out 'album.log') -Pattern '^FESTIVAL_BIND_LOAD_OK ' -Quiet)) {
            throw 'Missing control remap or reload check'
        }
    }
    if ($Mode -ne 'Solo') {
        if ($PreviousQA) {
            # Both QA players exchange short-lived files relative to their own executable.
            # Share only this random capture directory and load each game's own runtime.
            $priorChecks=Join-Path $PreviousQA 'Checks'
            if (!(Test-Path -LiteralPath $priorChecks)) {New-Item -ItemType Directory -Path $priorChecks | Out-Null}
            $peerJunction=New-Item -ItemType Junction -Path (Join-Path $priorChecks $tag) -Target $out
        }
        if ($Internet) {
            $common=@('--festival-internet','yes','--festival-people',$Players)
        } else {
            $listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
            try { $listener.Start(); $port=$listener.LocalEndpoint.Port } finally { $listener.Stop() }
            $endpoint="http://127.0.0.1:$port"
            $relay=Start-Process -FilePath $hub -ArgumentList @('--urls',$endpoint,'--temporary') -WindowStyle Hidden -WorkingDirectory (Split-Path -Parent $hub) -PassThru
            $owned.Add($relay)
            $timer=[Diagnostics.Stopwatch]::StartNew()
            while ($true) {
                if ($relay.HasExited -or $timer.Elapsed.TotalSeconds -gt (15*$ProbeTimeoutMultiplier)) { throw 'Local relay unavailable' }
                try {
                    $check=Invoke-RestMethod -Uri "$endpoint/health" -TimeoutSec 2
                    if ($check -eq 'silryeok-room-v6') { break }
                } catch { Start-Sleep -Milliseconds 100 }
            }
            $common=@('--festival-port',$port,'--festival-people',$Players)
        }
        if ($Expedition) { $common+=@('--festival-night','yes') }
        if ($Pace) { $common+=@('--festival-pace',$Pace) }
        if ($Waiver) { $common+=@('--festival-waiver','yes') }
        if ($Special) { $common+=@('--festival-broadcast','yes') }
        if ($FullMatch) { $common+=@('--festival-full','yes') }
        if ($RelayGap) { $common+=@('--festival-relay-gap','yes') }
        if ($ResultGap) { $common+=@('--festival-result-gap','yes') }
        if ($LateReturn) { $common+=@('--festival-late','yes') }
        if ($Regroup) { $common+=@('--festival-regroup','yes') }
        if ($Chorus) { $common+=@('--festival-chorus','yes') }
        # Start timing the join after all local clients finish loading their assets.
        # Mixed builds use the old handshake and never wait for marker files.
        $bootWait=$ProbeTimeoutMultiplier -gt 1 -and !$PreviousQA
        if ($bootWait) { $common+=@('--festival-boot-wait',(55*$ProbeTimeoutMultiplier)) }
        $creator=Start-FestivalProbe 'host' $common
        $join=Join-Path $out 'join.txt'
        $timer=[Diagnostics.Stopwatch]::StartNew()
        while (-not (Test-Path -LiteralPath $join) -or (Get-Item -LiteralPath $join).Length -lt 6) {
            if ($creator.HasExited -or $timer.Elapsed.TotalSeconds -gt (55*$ProbeTimeoutMultiplier)) { throw "Host did not create room. See $out\host.log" }
            Start-Sleep -Milliseconds 150
        }
        $code=[IO.File]::ReadAllText($join)
        $format=if ($Internet) { '^[2-9A-HJ-NP-Z]{12}$' } else { '^[2-9A-HJ-NP-Z]{6}$' }
        if ($code -cnotmatch $format) { throw 'Invalid invitation' }
        $others=[ordered]@{}
        foreach ($number in 1..($Players-1)) {
            $key=if ($number -eq 1) { 'guest' } else { "guest$number" }
            $others[$key]=Start-FestivalProbe $key $common
        }
        $seconds=if ($FullMatch -and $Expedition) { 3250 } elseif ($FullMatch) { 525 } else { 135 }
        if ($Regroup -and $Players -lt 4) {
            $reopened=Join-Path $out 'reopened.ok'
            while (-not (Test-Path -LiteralPath $reopened)) {
                if ($creator.HasExited -or $timer.Elapsed.TotalSeconds -gt ($seconds*$ProbeTimeoutMultiplier) -or
                    ($others.Values | Where-Object HasExited)) { throw "Reopened lobby unavailable. See $out" }
                Start-Sleep -Milliseconds 150
            }
            $others['latejoin']=Start-FestivalProbe 'latejoin' $common
        }
        foreach ($key in $others.Keys) { Confirm-FestivalProbe $others[$key] $key $seconds }
        Confirm-FestivalProbe $creator 'host' 20
        if($bootWait) {
            foreach($key in @('host')+@($others.Keys)) {
                if($key -eq 'latejoin'){continue}
                if(!(Select-String -LiteralPath (Join-Path $out "$key.log") -Pattern "^FESTIVAL_WINDOWS_READY count=$Players waited=\d+$" -Quiet)) {
                    throw "Missing local startup confirmation for $key"
                }
            }
        }
        if($Internet -and !(Test-FestivalPrevious 'guest') -and
            !(Select-String -LiteralPath (Join-Path $out 'guest.log') -Pattern '^FESTIVAL_LIVE_PASTE_OK reads=1 submitted=0$' -Quiet)) {
            throw 'No confirmation step for the current guest'
        }
        $forecasts=@(Get-ChildItem -LiteralPath $out -Filter '*-odds.txt')
        $predictions=@($forecasts | Get-Content | Select-Object -Unique)
        if ($forecasts.Count -ne $Players -or $predictions.Count -ne 1) {
            foreach($file in $forecasts) {
                $trace=([IO.File]::ReadAllText($file.FullName) -split ' next=')[0]
                $keys=[regex]::Matches($trace,'\b(\d+)=\d+/\d+') | ForEach-Object { $_.Groups[1].Value }
                Write-Warning ("{0} reported openings 0,{1}" -f $file.BaseName,($keys -join ','))
            }
            throw 'Inconsistent opening estimates'
        }
        Write-Output "Matched opening estimates on $Players players. Trial wins by stage $predictions"
        if ($Expedition -and $FullMatch) {
            $results=@(Get-ChildItem -LiteralPath $out -Filter '*-final.json')
            # Preserve the receipts supported by both clients. The newer
            # client must leave any unsupported features completely empty.
            # Both peers must understand an interaction. A journal-only
            # update (0.59) shares all on-wire events with 0.58.
            $commonMinor=([version]$currentBuild).Minor
            if ($PreviousQA) {
                $peerLog=if($PreviousHost){'host.log'}else{'guest.log'}
                $oldReady=Select-String -LiteralPath (Join-Path $out $peerLog) -Pattern '^SILLYEOK_READY .*version=(0\.\d+\.0)\s*$' | Select-Object -First 1
                if(!$oldReady -or $oldReady.Matches[0].Groups[1].Value -notin $priorNightBuilds){throw 'Missing previous expedition version'}
                $commonMinor=([version]$oldReady.Matches[0].Groups[1].Value).Minor
            }
            $hasScratches=$commonMinor -ge 60
            $hasTunes=$commonMinor -ge 58
            $hasKicks=$commonMinor -ge 57
            $hasDodges=$commonMinor -ge 55
            $hasCharms=$commonMinor -ge 54
            $hasDrinks=$commonMinor -ge 53
            $hasRescues=$commonMinor -ge 51
            $hasParades=$commonMinor -ge 50
            $hasBills=$commonMinor -ge 49
            $fullHistory=$commonMinor -ge 47
            $hashes=if ($commonMinor -lt 66) {
                $results | ForEach-Object {Get-FestivalLegacyNightResult $_} | Select-Object -Unique
            } else { $results | Get-FileHash | Select-Object -ExpandProperty Hash -Unique }
            if ($results.Count -ne $Players -or @($hashes).Count -ne 1) { throw 'Inconsistent expedition results' }
            if($fullHistory) {
                $finalFrame=Get-Content -LiteralPath $results[0].FullName -Raw | ConvertFrom-Json -Depth 40
                $expeditionState=$finalFrame.Expeditions[0]
                if($commonMinor -ge 66) {
                    Assert-FestivalDeal $expeditionState 'all players' $false $commonMinor $PreviousHost
                }
                if($hasScratches) {
                    $slip=$expeditionState.ScratchLog
                    if(!$expeditionState.Scratches -or $expeditionState.ScratchRoll -ne 0 -or
                        $expeditionState.ScratchOwner -ne 0 -or $expeditionState.ScratchMate -ne 0 -or
                        $slip -isnot [array] -or $slip.Length -gt 1) { throw 'Missing first boss agreement' }
                    if($slip.Length -gt 0 -and ($slip[0].Owner -eq $slip[0].Mate -or
                        $slip[0].Owner -notin 0..($Players-1) -or $slip[0].Mate -notin 0..($Players-1) -or
                        $slip[0].Id -notin 0..63 -or $slip[0].Result -notin 0..7)) { throw 'Invalid first boss ticket' }
                    Write-Output "Matched $($slip.Length) first boss ticket(s) across $Players clients."
                }
                if($hasTunes) {
                    $tunes=$expeditionState.TuneLog
                    if(!$expeditionState.Tunes -or $expeditionState.TuneRoll -ne 0 -or $tunes -isnot [array] -or $tunes.Length -gt 3) {
                        throw 'Missing repair agreement'
                    }
                    $lastTune=2
                    $departments=@(0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1)
                    foreach($repair in $tunes) {
                        if($repair.Leg -le $lastTune -or $repair.Leg -gt 5 -or
                            $repair.Owner -lt 0 -or $repair.Owner -ge $Players -or
                            $repair.Mate -lt 0 -or $repair.Mate -ge $Players -or $repair.Mate -eq $repair.Owner -or
                            $repair.Result -notin (0..7) -or $repair.Power -notin (-4,-2,2,4) -or
                            $repair.To -lt -1 -or $repair.To -ge $Players -or $repair.Raw -eq 0 -or
                            $repair.At -le 0 -or $repair.Root -le 0 -or $repair.Turn -le 0 -or
                            $repair.Left -lt 0 -or $repair.Left-$repair.Delta -le $repair.Aid) {
                            throw 'Invalid machine repair'
                        }
                        $hat=[math]::Floor($expeditionState.Kits[$repair.Owner].Items[7]/14)
                        $trait=[math]::Floor($expeditionState.Kits[$repair.Mate].Items[5]/14)
                        if($repair.Id -ne 64*$expeditionState.Machine+4*$hat+$departments[$trait]){throw 'Wrong repair pair'}
                        $lastTune=$repair.Leg
                    }
                    Write-Output "Matched $($tunes.Length) machine repairs on $Players clients."
                }
                if($hasKicks) {
                    $kicks=$expeditionState.KickLog
                    if(!$expeditionState.Kicks -or $expeditionState.KickRoll -ne 0 -or $kicks -isnot [array] -or $kicks.Length -gt 2) {
                        throw 'Missing kick agreement'
                    }
                    $lastKick=3
                    $departments=@(0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1)
                    foreach($kick in $kicks) {
                        $leg=[math]::Floor($kick.Key/4)
                        if($leg -le $lastKick -or $leg -gt 5 -or ($kick.Key%4) -eq 3 -or
                            $kick.Owner -lt 0 -or $kick.Owner -ge $Players -or $kick.Result -notin (0..6) -or
                            $kick.Fallen -notin (1..6) -or $kick.Hit -le 0 -or $kick.Hit -gt 80 -or
                            $kick.Original -lt -1 -or $kick.Original -ge $Players -or
                            $kick.To -lt -1 -or $kick.To -ge $Players -or $kick.Raw -eq 0 -or
                            $kick.Left -lt 0 -or $kick.Left-$kick.Delta-$kick.Spill -le $kick.Aid -or
                            $kick.At -le 0 -or $kick.Root -le 0 -or $kick.Turn -le 0 -or
                            ($kick.To -lt 0 -and ($kick.Unit -notin (1..6) -or $kick.Unit -eq $kick.Fallen)) -or
                            ($kick.To -ge 0 -and ($kick.Unit -ne 0 -or $kick.Spill -ne 0))) {
                            throw "Invalid kick in district $leg"
                        }
                        $items=$expeditionState.Kits[$kick.Owner].Items
                        $shoe=[math]::Floor($items[9]/14)
                        $trait=[math]::Floor($items[6]/14)
                        if($kick.Id -ne 4*$shoe+$departments[$trait]){throw 'Wrong shoe or department'}
                        $lastKick=$leg
                    }
                    Write-Output "Matched $($kicks.Length) kicks on $Players clients."
                }
                if($hasDodges) {
                    $dodgeLog=$expeditionState.DodgeLog
                    if(!$expeditionState.Dodges -or $expeditionState.DodgeRoll -ne 0 -or $dodgeLog -isnot [array] -or $dodgeLog.Length -gt 2) {
                        throw 'Missing dodgeball agreement'
                    }
                    $lastCourt=1
                    $departments=@(0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1)
                    foreach($throw in $dodgeLog) {
                        $leg=[math]::Floor($throw.Key/4)
                        if($leg -le $lastCourt -or $leg -gt 3 -or ($throw.Key%4) -eq 3 -or
                            $throw.Owner -lt 0 -or $throw.Owner -ge $Players -or $throw.Pitcher -lt 0 -or
                            $throw.Pitcher -ge $Players -or $throw.Pitcher -eq $throw.Owner -or
                            $throw.Result -notin (0..5) -or $throw.ShieldGain -lt 0 -or $throw.ShieldGain -gt 4*$Players -or
                            $throw.To -lt -1 -or $throw.To -ge $Players -or $throw.Raw -eq 0 -or
                            $throw.Left -lt 0 -or $throw.At -le 0 -or $throw.Turn -le 0) {
                            throw "Invalid dodgeball in district $leg"
                        }
                        $ball=[math]::Floor($expeditionState.Kits[$throw.Pitcher].Items[3]/14)
                        $coat=[math]::Floor($expeditionState.Kits[$throw.Owner].Items[8]/14)
                        if($throw.Id -ne 4*$ball+$departments[$coat]){throw 'Wrong catcher or jersey'}
                        $lastCourt=$leg
                    }
                    Write-Output "Matched $($dodgeLog.Length) dodgeballs on $Players clients."
                }
                if($hasCharms) {
                    $charms=$expeditionState.CharmLog
                    if(!$expeditionState.Charms -or $expeditionState.CharmRoll -ne 0 -or $charms -isnot [array] -or $charms.Length -gt 5) {
                        throw 'Missing keyring agreement'
                    }
                    $prior=0
                    foreach($charm in $charms) {
                        $leg=$charm.Leg
                        if($leg -le $prior -or $leg -gt 5 -or $charm.Zone -ne $expeditionState.Zones[$leg-1] -or
                            $charm.Owner -lt 0 -or $charm.Owner -ge $Players -or $charm.Result -notin (0..5) -or
                            $charm.Ring -ne [math]::Floor($expeditionState.Kits[$charm.Owner].Items[4]/14) -or
                            $charm.Fee -le 0 -or $charm.Fee -ge 20*$Players -or $charm.Order -notin (2,3) -or
                            $charm.To -lt -1 -or $charm.To -ge $Players -or $charm.Raw -eq 0 -or
                            $charm.Left -lt 0 -or $charm.Left -le $charm.Delta -or $charm.At -le 0 -or $charm.Turn -le 0) {
                            throw "Invalid keyring in district $leg"
                        }
                        $prior=$leg
                    }
                    Write-Output "Matched $($charms.Length) keyrings on $Players clients."
                }
                if($hasDrinks) {
                    $cups=$expeditionState.FizzLog
                    if(!$expeditionState.Drinks -or $expeditionState.FizzRoll -ne 0 -or $cups -isnot [array] -or $cups.Length -gt 2) {
                        throw 'Missing refill agreement'
                    }
                    $prior=-1
                    foreach($cup in $cups) {
                        $leg=$cup.Key -shr 2
                        if($leg -le $prior -or $leg -ge 2 -or ($cup.Key -band 3) -eq 3 -or !($expeditionState.Visited -band (1 -shl $cup.Key)) -or
                           $cup.Owner -lt 0 -or $cup.Owner -ge $Players -or $cup.Id -notin (0..63) -or $cup.Result -notin (0..4) -or
                           $cup.Anchor -lt -1 -or $cup.Anchor -ge $Players -or $cup.Waste -le 0 -or $cup.Waste -gt 512 -or
                           $cup.Energy -notin (0..($Players+1)) -or ($cup.Energy+$cup.Gain) -notin (0..($Players+1)) -or
                           $cup.To -lt -1 -or $cup.To -ge $Players -or ($cup.To -lt 0) -ne ($cup.Unit -gt 0) -or $cup.Spill -notin (0..5) -or
                           $cup.Left -lt 0 -or $cup.Left -le ($cup.Delta+$cup.Spill) -or $cup.Aid -notin (0..3) -or $cup.Raw -eq 0 -or
                           $cup.Blocked -notin (0..6) -or $cup.Overflow -lt 0 -or $cup.At -le 0 -or $cup.Turn -le 0) {
                            throw "Invalid refill in district $leg"
                        }
                        $prior=$leg
                    }
                    Write-Output "Matched $($cups.Length) refill receipts on $Players clients."
                }
                if($hasRescues) {
                    $calls=$expeditionState.RescueLog
                    if(!$expeditionState.Rescues -or $expeditionState.RescueRoll -ne 0 -or $calls -isnot [array] -or $calls.Length -gt 2) {
                        throw 'Missing rescue agreement'
                    }
                    $prior=3
                    foreach($call in $calls) {
                        $leg=$call.Key -shr 2
                        if($leg -le $prior -or $leg -gt 5 -or ($call.Key -band 3) -eq 3 -or !($expeditionState.Visited -band (1 -shl $call.Key)) -or
                           $call.Owner -lt 0 -or $call.Owner -ge $Players -or $call.Starter -lt 0 -or $call.Starter -ge $Players -or
                           $call.Owner -eq $call.Starter -or $call.Id -notin (0..63) -or $call.Result -notin (0..4) -or $call.Raw -eq 0 -or
                           $call.Anchor -lt -1 -or $call.Anchor -ge $Players -or $call.Change -eq 0 -or ($call.Anchor -lt 0) -ne ($call.Change -gt 0) -or
                           $call.To -lt -1 -or $call.To -ge $Players -or ($call.To -lt 0) -ne ($call.Unit -gt 0) -or $call.Spill -notin (0..5) -or
                           $call.Left -lt 0 -or $call.Left -le ($call.Delta+$call.Spill) -or $call.Aid -notin (0..3) -or
                           $call.Blocked -notin (0..6) -or $call.Overflow -lt 0 -or $call.At -le 0 -or $call.Turn -le 0) {
                            throw "Invalid rescue in district $leg"
                        }
                        $prior=$leg
                    }
                    Write-Output "Matched $($calls.Length) rescue receipts on $Players clients."
                }
                if($hasParades) {
                    if(!$expeditionState.Parades -or $expeditionState.Floats -lt 0 -or $expeditionState.Floats -ge (1 -shl 18)) { throw 'Missing parade rules' }
                    $floats=foreach($index in 0..5) {
                        $float=($expeditionState.Floats -shr (3*$index)) -band 7
                        if($float -gt 6 -or ($float -and !($expeditionState.Visited -band (1 -shl (4*$index))))){throw "Impossible parade $index"}
                        $float
                    }
                    Write-Output "Matched all six first streets on $Players clients ($($floats -join ','))."
                }
                if($hasBills) {
                    $bills=$expeditionState.BonusLog
                    if(!$expeditionState.Bonuses -or $expeditionState.BonusRoll -ne 0 -or $bills -isnot [array] -or $bills.Length -gt 3) {
                        throw 'Missing 2+1 agreement'
                    }
                    $lastBill=2
                    foreach($bill in $bills) {
                        $key=$bill.Leg*4+3
                        if($bill.Leg -le $lastBill -or $bill.Leg -gt 5 -or !($expeditionState.Visited -band (1 -shl $key)) -or
                           $bill.Owner -lt 0 -or $bill.Owner -ge $Players -or $bill.Id -notin (0..47) -or $bill.Result -notin (0..4) -or
                           $bill.Change -eq 0 -or $bill.Raw -eq 0 -or $bill.Left -lt 0 -or $bill.Left -le $bill.Delta -or
                           $bill.Original -lt -1 -or $bill.Original -ge $Players -or $bill.To -lt -1 -or $bill.To -ge $Players -or
                           $bill.Blocked -notin (0..6) -or $bill.Aid -notin (0..3) -or $bill.Overflow -lt 0 -or
                           ($bill.Result -ge 3 -and ($bill.Original -ne -1 -or $bill.Raw -ne (200*$bill.Result-700)))) {
                            throw "Unexpected 2+1 receipt at $key"
                        }
                        $lastBill=$bill.Leg
                    }
                    Write-Output "Matched $($bills.Length) boss gift receipts across $Players clients."
                }
                if(!$expeditionState.Tandems -or $expeditionState.PairLog -isnot [array] -or $expeditionState.PairLog.Length -gt 5) {
                    throw 'Missing tandem agreement'
                }
                $lastLeg=0
                foreach($act in $expeditionState.PairLog) {
                    $leg=$act.Key -shr 2
                    if($leg -le $lastLeg -or $leg -gt 5 -or ($act.Key -band 3) -eq 3 -or
                       !($expeditionState.Visited -band (1 -shl $act.Key)) -or $act.Lead -eq $act.Mate -or
                       $act.Id -notin (0..15) -or $act.Result -notin (0..5) -or $act.Raw -eq 0 -or
                       $act.Left -lt 0 -or $act.Left -gt 20*$Players -or $act.Left -le ($act.Delta+$act.Spill) -or
                       $act.Blocked -notin (0..6) -or $act.Overflow -lt 0 -or $act.Overflow -gt 512) {
                        throw "Impossible tandem at $($act.Key)"
                    }
                    $lastLeg=$leg
                }
                Write-Output "Matched $($expeditionState.PairLog.Length) street duets across $Players clients."
                Confirm-FestivalFinishes $finalFrame
                if(!$PreviousQA){ Measure-FestivalArrival $expeditionState.Finishes }
                Write-Output "Matched $($expeditionState.Finishes.Length) final contacts on $Players clients."
                $peaks=$expeditionState.Highlights
                if($peaks.Length -ne 4*$Players) {throw 'Missing highlight summaries'}
                $scored=0
                foreach($i in 0..($Players-1)){
                    $p=$finalFrame.Players[$i]
                    $numbers=@($p.Dealt,$p.EnemyHeal,$p.Friendly,$p.Saved)
                    foreach($col in 0..3){
                        $h=$peaks[4*$i+$col]
                        if(($h.Count -gt 0) -ne ($numbers[$col] -gt 0) -or [Math]::Abs($h.Delta) -gt $numbers[$col]) {
                            throw "Wrong highlight for seat $i column $col"
                        }
                        if($h.Count -gt 0){ $scored++ }
                    }
                }
                Write-Output "Matched $scored highlights in $($peaks.Length) result columns across $Players clients."
                if(!$expeditionState.Booths){throw 'Missing booth rules'}
                $stalls=foreach($index in 0..5){
                    $stall=($expeditionState.Stalls -shr (3*$index)) -band 7
                    if($stall -gt 5 -or ($stall -and !($expeditionState.Visited -band (2 -shl (4*$index))))){throw "Impossible stall $index"}
                    $stall
                }
                Write-Output "Matched all six second streets on $Players clients ($($stalls -join ','))."
                if(!$expeditionState.Transfers -or $expeditionState.Changes.Length -ne $Players) {throw 'Missing transfer agreement'}
                $rides=@($expeditionState.Changes | Where-Object { $_.Root -gt 0 }).Count
                Write-Output "Matched $rides final transfers across $Players clients."
                if(!$expeditionState.Recipes) {throw 'Missing menu agreement'}
                if(!$expeditionState.Masks) {throw 'Missing costume agreement'}
                if(!$expeditionState.Ribbons -or $expeditionState.Ties.Length -ne $Players) {throw 'Missing ribbon agreement'}
                $tied=@($expeditionState.Ties | Where-Object { $_.Root -gt 0 }).Count
                Write-Output "Matched $tied ribbon receipts across $Players clients."
                $mask=0
                if(!$Special -and !$Waiver) {
                    for($i=0;$i -lt $Players;$i++) {
                        if($expeditionState.Kits[$i].Fired -band 65536){ $mask=$mask -bor (1 -shl $i) }
                    }
                }
                if($expeditionState.PaidMenus -ne $mask) {throw 'Result and menu receipts diverged'}
                $menus=@(foreach($file in $results) {
                    $report=Join-Path $out ($file.BaseName.Replace('-final','')+'.log')
                    $mark=Select-String -LiteralPath $report -Pattern '^FESTIVAL_ONLINE_MENU_OK eligible=True logged=[0-4]$'
                    if(!$mark) {throw 'Missing menu checks'}
                    $mark.Line
                })
                if(@($menus | Select-Object -Unique).Count -ne 1) {throw 'Different menu collections'}
                Write-Output "Matched restaurant receipts on $Players clients. $($menus[0])"
                if(!$expeditionState.Habits) {throw 'Missing habit agreement'}
                $notes=@($expeditionState.Kits | Where-Object { $_.Habit.Log -gt 0 }).Count
                Write-Output "Matched first impressions on $Players clients ($notes employees repeated)."
                if(!$expeditionState.Visitors) {throw 'Missing visitor agreement'}
                $arrivals=$finalFrame.Turns[0].VisitorCount
                if($arrivals -lt 0 -or $arrivals -gt $finalFrame.Turns[0].Id){throw 'Invalid visitor count'}
                Write-Output "Matched $arrivals visitor turns on $Players clients."
                if(!$expeditionState.Taped) {throw 'Missing tape agreement'}
                $taped=@($expeditionState.Kits | Where-Object TapeLog -GT 0).Count
                Write-Output "Matched tape records on $Players clients ($taped employees used tape)."
                if(!$expeditionState.Armbands) {throw 'Missing foreman agreement'}
                if($finalFrame.Turns[0].Level -eq 0) {
                    if($expeditionState.Bands.Count -ne 0) { throw 'Foreman on normal difficulty' }
                } else {
                    if($expeditionState.Bands.Count -ne 6) {throw 'No foreman records'}
                    foreach($leg in 0..5) {
                        $visited=($expeditionState.Visited -band (2 -shl (4*$leg))) -ne 0
                        if(($expeditionState.Bands[$leg].Pin -gt 0) -ne $visited) {throw "Wrong foreman for segment $leg"}
                    }
                    $used=@($expeditionState.Bands | Where-Object At -GT 0).Count
                    Write-Output "Matched all 6 foreman records ($used triggered) on $Players clients."
                }
                if(!$expeditionState.Carries -or $expeditionState.Cases.Count -ne 5) {throw 'Missing luggage'}
                if(!$expeditionState.Clauses -or $expeditionState.Waiver -ne [bool]$Waiver) {throw 'Missing contract agreement'}
                if($Waiver) {
                    if($expeditionState.Party -or $expeditionState.Signed -ne 63 -or $expeditionState.PaidClauses -ne 0) {
                        throw 'Invalid signing history'
                    }
                    Write-Output "Matched six signatures without archival records on $Players clients."
                }
                if(!$expeditionState.Traffic -or $expeditionState.Passes.Count -ne 3) {throw 'Missing vehicle lanes'}
                $driven=@($expeditionState.Passes | Where-Object At -GT 0).Count
                Write-Output "Matched 3 final district vehicle logs ($driven crossed) on $Players clients."
                $opened=@($expeditionState.Cases | Where-Object At -GT 0).Count
                Write-Output "Matched 5 parcel slips ($opened opened) on $Players clients."
            }
            if($Special) {
                $v=Get-Content -LiteralPath $results[0].FullName -Raw | ConvertFrom-Json
                if(!$v.Expeditions[0].Party -or $v.Expeditions[0].StreetShows -ne 63 -or $v.Expeditions[0].BossShows -ne 63) {
                    throw 'Missing shows in special'
                }
                Write-Output "Matched all 12 show slots, gifts, final frames and rematch on $Players clients."
            } else { Write-Output "Matched final frames, six shifts, gifts and rematch on $Players clients." }
        } elseif ($FullMatch) {
            $films=@(Get-ChildItem -LiteralPath $out -Filter '*-screen.txt')
            $group=@($films | Get-Content | Select-Object -Unique)
            if ($films.Count -ne $Players -or $group.Count -ne 1) { throw 'Inconsistent screening markers' }
            Write-Output "Matched screening time, contact and audience across $Players clients."
            if ($Players -eq 4 -and !$PreviousQA) {
                $last=@(Select-String -Path (Join-Path $out '*.log') -Pattern '^FESTIVAL_SHARED_FINISH hits=[1-4] at=\d+$')
                if ($last.Count -ne $Players -or @($last.Line | Select-Object -Unique).Count -ne 1) {
                    throw 'Not all clients reached the same deciding contact'
                }
                Write-Output $last[0].Line
            }
            $results=@(Get-ChildItem -LiteralPath $out -Filter '*-final.json')
            $states=if ($PreviousQA) {
                $results | ForEach-Object { Get-FestivalQuickResult $_ }
            } else {
                $results | Get-FileHash | Select-Object -ExpandProperty Hash
            }
            if ($results.Count -ne $Players -or @($states | Select-Object -Unique).Count -ne 1) {
                throw 'Inconsistent match result between players'
            }
            if ($Regroup) {
                $size=[Math]::Min(4,$Players+1)
                $votes=@(Get-ChildItem -LiteralPath $out -Filter '*-vote.ok')
                $second=@(Get-ChildItem -LiteralPath $out -Filter '*-second.txt')
                $values=@($second | Get-Content | Select-Object -Unique)
                if($votes.Count -ne $Players -or $second.Count -ne $size -or $values.Count -ne 1) {
                    throw 'Inconsistent votes or second match'
                }
                Write-Output "Matched $Players final frames, split vote, trade, regroup, same code and $size new forecasts."
            } else { Write-Output "Matched $Players final frames. Rejoin and rematch passed." }
            if($LateReturn) {
                $return=Select-String -Path "$out/guest.log" -Pattern '^FESTIVAL_LATE_OK '
                if(!$return){ throw 'Missing late return witness' }
                Write-Output $return.Line
            }
        }
    }
    Write-Output ("Captured {0} Unity frames" -f (Get-ChildItem -LiteralPath $out -Filter '*.png').Count)
} finally {
    foreach ($child in $owned) {
        if (-not $child.HasExited) { $child.Kill(); $child.WaitForExit(5000) | Out-Null }
        $child.Dispose()
    }
    if ($join -and (Test-Path -LiteralPath $join)) { Remove-Item -LiteralPath $join -Force }
    foreach($file in 'guest.boot','guest2.boot','guest3.boot') {
        $marker=Join-Path $out $file
        if(Test-Path -LiteralPath $marker -PathType Leaf){ Remove-Item -LiteralPath $marker -Force }
    }
    if ($peerJunction) {
        $link=Get-Item -LiteralPath $peerJunction.FullName -Force
        if ($link.LinkType -ne 'Junction' -or $link.Target -ne $out -or $link.Name -ne $tag) {
            throw 'QA link changed, left untouched'
        }
        Remove-Item -LiteralPath $link.FullName -Force
    }
    # Only a successful recording in this new directory owns sound.wav.
    try {
        . (Join-Path $PSScriptRoot 'FestivalStorage.ps1')
        Complete-FestivalCaptures $tag $Mode -KeepCaptures:$KeepCaptures -VerifiedMix:$verifiedMix -MovieKey $movieKey
    } catch {
        Write-Warning "QA capture retention skipped: $($_.Exception.Message)"
    }
}
