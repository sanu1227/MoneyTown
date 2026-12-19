# Only use trusted local revisions. This compiles and runs their gameplay code.
[CmdletBinding()]
param(
    [string]$Baseline = 'v0.12.0',
    [string]$Candidate = 'HEAD',
    [ValidateRange(1,100)]
    [int]$Samples = 1
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$work = Join-Path $root "build/FestivalParity/$([guid]::NewGuid().ToString('N'))"

function Export-FestivalLogic([string]$Revision, [string]$Side) {
    $sha = git -C $root rev-parse --verify --end-of-options "$Revision^{commit}"
    if ($LASTEXITCODE -ne 0) { throw "Unresolved revision $Revision" }
    $dir = Join-Path $work $Side
    $null = New-Item -ItemType Directory -Path $dir -Force
    $archive = Join-Path $dir 'logic.zip'
    git -C $root archive --format=zip "--output=$archive" $sha -- unity/Assets/Fortune/Logic
    if ($LASTEXITCODE -ne 0) { throw "Unable to export $sha" }
    [System.IO.Compression.ZipFile]::ExtractToDirectory($archive, $dir)
    Write-Host "$Side $sha"
}

Export-FestivalLogic $Baseline 'Before'
Export-FestivalLogic $Candidate 'After'
# Keep project output and implicit source globs in sibling directories. Both
# revisions use the same compiler without checking out either working tree.
Set-Content -LiteralPath "$work/Before/Before.csproj" -Encoding utf8 -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
'@
Set-Content -LiteralPath "$work/After/After.csproj" -Encoding utf8 -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Before/Before.csproj" Aliases="before" />
  </ItemGroup>
</Project>
'@
Copy-Item -LiteralPath "$PSScriptRoot/Program.cs" -Destination "$work/After/Program.cs"
dotnet run --project "$work/After/After.csproj" --configuration Release -- $Samples
if ($LASTEXITCODE -ne 0) { throw 'Gameplay comparison failed' }
