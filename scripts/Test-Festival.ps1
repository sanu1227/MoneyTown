param(
    [ValidateRange(800,2560)][int]$Width=1440,
    [ValidateRange(450,1600)][int]$Height=810,
    [ValidateSet('All','Solo','Network')][string]$Mode='All'
)
$ErrorActionPreference='Stop'
$base=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\FestivalQA'
$exe=Join-Path $base 'Sillyeok.exe'
$hub=Join-Path $base 'Relay\FortuneRelay.exe'
if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $hub)) {
    throw 'Build the isolated player with Build-Unity.ps1 -Target FestivalQA'
}
$tag=[Guid]::NewGuid().ToString('N').Substring(0,10)
$out=Join-Path $base "Checks\$tag"
New-Item -ItemType Directory -Path $out -Force | Out-Null
Write-Output "QA $out"
$owned=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-FestivalProbe([string]$Kind,[string[]]$Extra) {
    $log=Join-Path $out "$Kind.log"
    $options=@('-screen-width',$Width,'-screen-height',$Height,'-screen-fullscreen','0',
        '-force-d3d11','-logFile',('"'+$log+'"'),'--festival-probe',$Kind,'--festival-session',$tag)
    $child=Start-Process -FilePath $exe -WindowStyle Hidden -WorkingDirectory $base -ArgumentList ($options+$Extra) -PassThru
    $owned.Add($child)
    return $child
}
function Confirm-FestivalProbe($Child,[string]$Kind,[int]$Seconds) {
    $log=Join-Path $out "$Kind.log"
    if (-not $Child.WaitForExit(1000*$Seconds)) { throw "Timeout in $Kind. See $log" }
    if ($Child.ExitCode -ne 0 -or -not (Select-String -LiteralPath $log -SimpleMatch "FESTIVAL_PROBE_OK $Kind" -Quiet) -or
        (Select-String -LiteralPath $log -Pattern 'FESTIVAL_PROBE_FAIL|\w+Exception\:' -Quiet)) {
        Get-Content -LiteralPath $log -Encoding UTF8 -Tail 26 | Write-Output
        throw "Failed $Kind. See $log"
    }
    Write-Output (Select-String -LiteralPath $log -Pattern 'FESTIVAL_(PROBE_OK|MATCHES)').Line
}
try {
    if ($Mode -ne 'Network') {
        $solo=Start-FestivalProbe 'solo' @()
        Confirm-FestivalProbe $solo 'solo' 185
    }
    if ($Mode -ne 'Solo') {
        $listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
        try { $listener.Start(); $port=$listener.LocalEndpoint.Port } finally { $listener.Stop() }
        $endpoint="http://127.0.0.1:$port"
        $relay=Start-Process -FilePath $hub -ArgumentList @('--urls',$endpoint,'--temporary') -WindowStyle Hidden -WorkingDirectory (Split-Path -Parent $hub) -PassThru
        $owned.Add($relay)
        $timer=[Diagnostics.Stopwatch]::StartNew()
        while ($true) {
            if ($relay.HasExited -or $timer.Elapsed.TotalSeconds -gt 15) { throw 'Local relay unavailable' }
            try {
                $check=Invoke-RestMethod -Uri "$endpoint/health" -TimeoutSec 2
                if ($check -eq 'silryeok-room-v1') { break }
            } catch { Start-Sleep -Milliseconds 100 }
        }
        $creator=Start-FestivalProbe 'host' @('--festival-port',$port)
        $join=Join-Path $out 'join.txt'
        $timer.Restart()
        while (-not (Test-Path -LiteralPath $join) -or (Get-Item -LiteralPath $join).Length -lt 6) {
            if ($creator.HasExited -or $timer.Elapsed.TotalSeconds -gt 30) { throw "Host did not create room. See $out\host.log" }
            Start-Sleep -Milliseconds 150
        }
        $code=[IO.File]::ReadAllText($join)
        if ($code -notmatch '^[A-Z0-9]{6}$') { throw 'Invalid invitation' }
        $guest=Start-FestivalProbe 'guest' @('--festival-port',$port,'--festival-code',$code)
        Confirm-FestivalProbe $guest 'guest' 55
        Confirm-FestivalProbe $creator 'host' 20
    }
    Write-Output ("Captured {0} Unity frames" -f (Get-ChildItem -LiteralPath $out -Filter '*.png').Count)
} finally {
    foreach ($child in $owned) {
        if (-not $child.HasExited) { $child.Kill(); $child.WaitForExit(5000) | Out-Null }
        $child.Dispose()
    }
}
