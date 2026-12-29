param(
    [ValidateSet('Check','Android','Windows','Verification','Editor','Festival','FestivalQA','FestivalArt')][string]$Target = 'Check',
    [string]$UnityPath
)
$ErrorActionPreference = 'Stop'
if (-not $UnityPath) {
    $candidates = @(
        (Join-Path $PSScriptRoot '..\Tools\Unity\6000.3.26f1\Editor\Unity.exe'),
        "$env:ProgramFiles\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe"
    )
    $UnityPath = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (-not $UnityPath -or -not (Test-Path -LiteralPath $UnityPath)) {
    throw 'Unity 6000.3.26f1을 설치하거나 -UnityPath로 Editor\Unity.exe 경로를 지정하세요.'
}
$method = switch ($Target) {
    'Android' { 'MoneyTown.Editor.ProjectSetup.BuildAndroid' }
    'Windows' { 'MoneyTown.Editor.ProjectSetup.BuildWindows' }
    'Verification' { 'MoneyTown.Editor.ProjectSetup.BuildVerification' }
    'Festival' { 'Sillyeok.Editor.FestivalBuild.Build' }
    'FestivalQA' { 'Sillyeok.Editor.FestivalBuild.BuildQA' }
    'FestivalArt' { 'Sillyeok.Editor.FestivalBuild.CheckArtwork' }
    default { 'MoneyTown.Editor.ProjectSetup.Check' }
}
$logs = Join-Path $PSScriptRoot 'unity\Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log = Join-Path $logs "build-$Target.log"
$project = Join-Path $PSScriptRoot 'unity'
if ($Target -in @('Festival','FestivalQA')) {
    $project = & (Join-Path $PSScriptRoot 'scripts\Prepare-FestivalPlayer.ps1')
    $dest = Join-Path $PSScriptRoot "dist\$Target"
    # A failed rebuild must not leave the previous network helpers certified.
    $hashRecord = Join-Path $dest 'festival.build.sha256'
    if (Test-Path -LiteralPath $hashRecord -PathType Leaf) { [IO.File]::WriteAllText($hashRecord,'') }
}
if ($Target -eq 'Editor') {
    Start-Process -FilePath $UnityPath -ArgumentList @('-projectPath',"`"$project`"")
    return
}
$args = @('-batchmode','-quit','-projectPath',"`"$project`"",'-executeMethod',$method,'-logFile',"`"$log`"")
if ($Target -eq 'Android') { $args += @('-buildTarget','Android') }
if ($Target -in @('Windows','Verification','Festival','FestivalQA','FestivalArt')) { $args += @('-buildTarget','Win64') }
if ($Target -in @('Festival','FestivalQA')) { $args += @('-festivalOutput',('"' + $dest + '"')) }
$canRetry = $Target -in @('Festival','FestivalQA') -and !(Test-Path -LiteralPath (Join-Path $project 'Temp\UnityLockfile'))
$startedUtc = [datetime]::UtcNow
$process = Start-Process -FilePath $UnityPath -ArgumentList $args -WindowStyle Hidden -Wait -PassThru
if ($canRetry -and $process.HasExited -and $process.ExitCode -ne 0) {
    try {
        . (Join-Path $PSScriptRoot 'scripts\FestivalStorage.ps1')
        Reset-FestivalFailedBuild $project $startedUtc $process.ExitTime.ToUniversalTime()
    } catch {
        Write-Warning "Festival failed-build cache left untouched: $($_.Exception.Message)"
    }
}
if ($process.ExitCode -eq 198) { throw "Unity 라이선스를 인식하지 못했습니다. Unity Hub를 정상 실행해 기존 라이선스를 갱신한 뒤 다시 빌드하세요. 로그: $log" }
if ($process.ExitCode -ne 0) { throw "Unity 검증 또는 빌드 실패. 로그: $log" }
if ($Target -eq 'FestivalArt') {
    $line = Select-String -LiteralPath $log -Pattern '^FESTIVAL_ART_OK ' | Select-Object -Last 1
    if (!$line) { throw "그림 검증 기록 누락. $log" }
    Write-Output $line.Line
}
if ($Target -in @('Festival','FestivalQA')) {
    if (-not (Select-String -LiteralPath $log -SimpleMatch 'SILLYEOK_BUILD_OK' -Quiet)) { throw "빌드 기록을 확인하세요. $log" }
    dotnet publish (Join-Path $PSScriptRoot 'server\FortuneRelay\FortuneRelay.csproj') -c Release -r win-x64 --self-contained true --nologo -o (Join-Path $dest 'Relay')
    if ($LASTEXITCODE -ne 0) { throw '실력겜 중계소 빌드 실패' }
    & (Join-Path $PSScriptRoot 'scripts\Build-FestivalTransit.ps1') -OutputDirectory (Join-Path $dest 'Relay') -Check:($Target -eq 'FestivalQA')
    foreach ($file in 'Sillyeok.exe','Relay\FortuneRelay.exe','Relay\FestivalTransit.exe','Relay\FestivalTransit-NOTICES.txt','UnityPlayer.dll') {
        if (-not (Test-Path -LiteralPath (Join-Path $dest $file))) { throw "누락된 실행 파일 $file" }
    }
    . (Join-Path $PSScriptRoot 'scripts\FestivalVersion.ps1')
    [IO.File]::WriteAllText($hashRecord,(Get-FestivalBuildHashes $dest))
    try {
        . (Join-Path $PSScriptRoot 'scripts\FestivalStorage.ps1')
        Complete-FestivalBuildCache $project
    } catch {
        Write-Warning "Festival cache retention skipped: $($_.Exception.Message)"
    }
    Write-Output "실력겜 실행 폴더 $dest"
}
Write-Output "Unity $Target 성공. 로그: $log"
