# Only the current FestivalQA recording is eligible. Use a name inside dist,
# never a caller-supplied output path. No existing movie can be overwritten.
function Get-FestivalMovieTarget([string]$Name,[int]$Width,[int]$Height) {
    if ($Name -cnotmatch '^[A-Za-z0-9][A-Za-z0-9_.-]{0,90}$' -or $Name -match '\.\.|\.$|\.mp4$|^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)') {
        throw 'Supply a simple movie name without a path or extension'
    }
    if ($Width%2 -or $Height%2) {throw 'Use even dimensions for 4:2:0 video'}
    $root=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist'
    if (!(Test-FestivalStoragePath $root)) {throw 'Unexpected distribution path'}
    $file=Join-Path $root ($Name+'.mp4')
    if (Test-Path -LiteralPath $file) {throw 'Movie already exists'}
    foreach($tool in 'ffmpeg','ffprobe') {
        if (!(Get-Command $tool -CommandType Application -ErrorAction SilentlyContinue)) {throw "Missing $tool"}
    }
    $file
}

function Save-FestivalMovie([string]$File,[string]$Id,[int]$Width,[int]$Height,[int]$Count) {
    $name=[IO.Path]::GetFileNameWithoutExtension($File)
    if ($File -cne (Get-FestivalMovieTarget $name $Width $Height) -or
        $Id -cnotmatch '^[0-9a-f]{10}$' -or $Count -lt 1 -or $Count -gt 6000) {throw 'Invalid clip request'}
    $folder=Join-Path (Split-Path -Parent $File) "FestivalQA\Checks\$Id"
    $frames=Join-Path $folder 'frames'
    if (!(Test-FestivalStoragePath $frames)) {throw 'Unexpected frame path'}
    $run=[IO.DirectoryInfo]::new($folder)
    $wave=Get-FestivalTestMix $run
    $pictures=@(Get-FestivalCameraFiles $run | Sort-Object Name)
    if (!$wave -or $wave.Length -ne 44+$Count*1600 -or $pictures.Count -ne $Count) {throw 'Audio or frame count mismatch'}
    for ($i=0;$i -lt $Count;$i++) {
        $p=$pictures[$i]
        if ($p.DirectoryName -cne $frames -or $p.Name -cne ('shot{0:D4}.jpg' -f $i) -or
            $p.LinkType -or !$p.Length) {throw "Unexpected clip frame $i"}
    }
    $key=(Get-FestivalOutputKey ($pictures+@($wave)))+'-'+(Get-FileHash -LiteralPath $wave.FullName -Algorithm SHA256).Hash
    $source=Join-Path $frames 'shot%04d.jpg'
    $stage=Join-Path $folder 'encode.mp4'
    $ffmpeg=(Get-Command ffmpeg -CommandType Application | Select-Object -First 1).Source
    $ffprobe=(Get-Command ffprobe -CommandType Application | Select-Object -First 1).Source
    $encode=@('-hide_banner','-nostdin','-loglevel','error','-xerror','-n','-framerate','60','-start_number','0',
        '-i',$source,'-i',$wave.FullName,'-map','0:v:0','-map','1:a:0','-vf','scale=in_range=full:out_range=tv:out_color_matrix=bt709',
        '-c:v','libx264','-threads','4','-preset','fast','-crf','16','-pix_fmt','yuv420p','-colorspace','bt709',
        '-color_primaries','bt709','-color_trc','bt709','-c:a','aac','-b:a','192k','-ar','48000','-movflags','+faststart',$stage)
    & $ffmpeg @encode
    if ($LASTEXITCODE) {throw 'Movie encode failed. Retaining captures.'}
    $summary=& $ffprobe -v error -count_frames -show_streams -of json $stage
    if ($LASTEXITCODE) {throw 'Movie readback failed. Retaining captures.'}
    $tracks=($summary | ConvertFrom-Json).streams
    $video=$tracks[0]
    $audio=$tracks[1]
    if ($tracks.Count -ne 2 -or $video.codec_name -ne 'h264' -or $video.pix_fmt -ne 'yuv420p' -or
        $video.width -ne $Width -or $video.height -ne $Height -or $video.avg_frame_rate -ne '60/1' -or
        [int]$video.nb_read_frames -ne $Count -or $audio.codec_name -ne 'aac' -or $audio.channels -ne 2 -or
        $audio.sample_rate -ne '48000' -or [int]$audio.nb_read_frames -lt 1 -or
        [math]::Abs([double]$audio.duration-$Count/60.0) -gt .025 -or
        [math]::Abs([double]$video.duration-$Count/60.0) -gt .001) {throw 'Unexpected movie streams. Retaining captures.'}
    if (!(Test-FestivalStoragePath $folder) -or (Get-Item -LiteralPath $stage -Force).LinkType -or
        $File -cne (Get-FestivalMovieTarget $name $Width $Height)) {throw 'Movie path changed'}
    [IO.File]::Move($stage,$File)
    $key
}
