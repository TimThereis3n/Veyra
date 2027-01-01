#Requires -Version 7.2
[CmdletBinding()]
param([string]$Feed = $env:LOCAL_FEED)
$ErrorActionPreference='Stop'
function Assert-BuildStep([string] $step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed ($LASTEXITCODE)" }
}
Push-Location $PSScriptRoot
try {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
    $env:NUGET_PACKAGES="$PSScriptRoot/gui/obj/nuget"
    $env:DOTNET_CLI_HOME="$PSScriptRoot/gui/obj/home"
    foreach ($tool in 'python','gcc','windres','dotnet') { Get-Command $tool -CommandType Application | Select-Object -First 1 -ExpandProperty Name }
    if ((gcc -dumpmachine) -notmatch '^x86_64-w64-mingw32') {throw 'Requires MinGW-w64 x64'}
    python -B -c "import sys,tarfile;sys.exit(0 if sys.version_info>=(3,11) and hasattr(tarfile,'data_filter') else 1)"
    Assert-BuildStep 'Python 3.11+ with tar extraction filters'
    dotnet --version
    Assert-BuildStep 'SDK discovery'
    $source = if ($Feed) { @('--source', $Feed) } else { @('--source','https://api.nuget.org/v3/index.json') }
    $version = ([xml](Get-Content -Raw gui/Veyra.csproj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
    $run = Join-Path $PSScriptRoot ("artifacts/Veyra-{0}_{1}" -f $version,(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'))
    if (Test-Path -LiteralPath $run) { throw "Build directory already exists: $run" }
    $out = Join-Path $run 'portable'
    New-Item -ItemType Directory "$run/check" | Out-Null
    python -B tools/preflight.py --archive $run
    Assert-BuildStep 'Source checks and archive'
    python -B tools/dependencies.py
    Assert-BuildStep 'Verify dependencies'
    python -B gui/native.py --clean --test
    Assert-BuildStep 'Native client and tests'
    dotnet build gui/tests/MotionProbe -c Release @source
    Assert-BuildStep 'Motion build'
    & ./gui/tests/MotionProbe/bin/Release/net10.0-windows/Probe.exe
    Assert-BuildStep 'Motion tests'
    dotnet publish gui -c Release -r win-x64 --self-contained true @source -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableSingleFileAnalyzer=false -o $out
    Assert-BuildStep 'WPF publish'
    python -B tools/release.py $out --prepare
    Assert-BuildStep 'Prepare portable folder'
    Push-Location "$run/check"
    try {
        $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR="$run/bundle"
        & "$out/Veyra.exe" --check | Out-Host
        if (Test-Path failed.txt) { Get-Content failed.txt; throw 'GUI checks failed' }
        if (!(Test-Path passed.txt) -or $LASTEXITCODE) { throw 'GUI check did not finish' }
        Get-Content passed.txt
    } finally { Pop-Location }
    python -B tools/release.py $out --archive
    Assert-BuildStep 'Archive verification'
} finally { Pop-Location }
