param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [switch]$Check
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$tool=Join-Path $root 'build\festival-rust'
$target=Join-Path $root 'build\festival-transit'
$manifest=Join-Path $root 'server\FestivalTransit\Cargo.toml'
$before=@{}
foreach($key in 'PATH','CARGO_HOME','CARGO_TARGET_DIR','CARGO_BUILD_JOBS','RUSTFLAGS') {
    $before[$key]=[Environment]::GetEnvironmentVariable($key)
}
try {
    if(Test-Path -LiteralPath (Join-Path $tool 'bin\cargo.exe')) {
        $env:PATH=(Join-Path $tool 'bin')+';'+$env:PATH
        $env:CARGO_HOME=Join-Path $tool 'cargo-home'
    }
    if(-not (Get-Command cargo -ErrorAction SilentlyContinue)) {
        throw 'Rust MSVC x64 is required to build FestivalTransit. See docs/fortune-play.md.'
    }
    $env:CARGO_TARGET_DIR=$target
    if(-not $env:CARGO_BUILD_JOBS) { $env:CARGO_BUILD_JOBS='4' }
    $triple='x86_64-pc-windows-msvc'
    $hostPlatform=(& rustc -vV | Select-String -SimpleMatch 'host: ').Line
    if($hostPlatform -ne "host: $triple") { throw 'Use the Windows x64 MSVC Rust toolchain.' }

    # Ship a standalone connection helper, even on PCs without VC Redist.
    # Pass a target explicitly so host-side proc macros still link normally.
    $env:RUSTFLAGS=("$env:RUSTFLAGS -C target-feature=+crt-static").Trim()
    $options=@('--manifest-path',$manifest,'--release','--locked','--target',$triple)
    if($Check) {
        & cargo test @options
        if($LASTEXITCODE -ne 0) { throw 'FestivalTransit tests failed' }
    }
    & cargo build @options
    if($LASTEXITCODE -ne 0) { throw 'FestivalTransit build failed' }
    [void][IO.Directory]::CreateDirectory($OutputDirectory)
    Copy-Item -LiteralPath (Join-Path $target "$triple\release\FestivalTransit.exe") -Destination $OutputDirectory -Force

    # Generate notices from the actual Windows dependency closure, with no local paths.
    $metadata=& cargo metadata --manifest-path $manifest --locked --format-version 1 --filter-platform $triple
    if($LASTEXITCODE -ne 0) { throw 'FestivalTransit dependency metadata unavailable' }
    $packages=($metadata | ConvertFrom-Json).packages | Where-Object source | Sort-Object name,version
    if(-not $packages) { throw 'No third party packages found' }
    $notice=[Text.StringBuilder]::new()
    [void]$notice.AppendLine('FestivalTransit - third-party software and notices')
    [void]$notice.AppendLine("Rust standard library - $(& rustc --version) - Apache-2.0 OR MIT")
    $apache=$false
    foreach($p in $packages) {
        $dir=Split-Path $p.manifest_path -Parent
        [void]$notice.AppendLine("`n== $($p.name) $($p.version) == $($p.license)")
        [void]$notice.AppendLine("https://crates.io/crates/$($p.name)/$($p.version)")
        $texts=@(Get-ChildItem -LiteralPath $dir -File | Where-Object Name -Match '^(un)?licen[sc]e|^copying|^notice|^copyright' | Sort-Object Name)
        if(!$texts.Count) {
            if($p.license -notmatch 'Apache-2\.0') { throw "No license text for $($p.name)" }
            [void]$notice.AppendLine('Apache-2.0 applies. See the Apache License included in this file.')
        }
        foreach($file in $texts) {
            $terms=[IO.File]::ReadAllText($file.FullName)
            if($terms.Contains('Apache License') -and $terms.Contains('TERMS AND CONDITIONS FOR USE')) { $apache=$true }
            [void]$notice.AppendLine($file.Name)
            [void]$notice.AppendLine($terms)
        }
    }
    if(!$apache) { throw 'Apache License not found in crate notices' }
    [IO.File]::WriteAllText((Join-Path $OutputDirectory 'FestivalTransit-NOTICES.txt'),$notice.ToString(),[Text.UTF8Encoding]::new($false))
    Write-Output "FestivalTransit ready. Windows dependencies: $($packages.Count)"
} finally {
    foreach($key in $before.Keys) { [Environment]::SetEnvironmentVariable($key,$before[$key]) }
}
