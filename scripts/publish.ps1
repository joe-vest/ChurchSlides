#requires -Version 7
# Publishes the app for other PCs (C9.3a decisions 2-4, C9.3b, C9.6): self-contained win-x64, precompiled for x86-64-v1
# (the csproj's Release group), into publish/ChurchSlides-<version>/, then from that one folder makes
#   publish/ChurchSlides-<version>.zip        "Read me first.txt" (docs/install) and a "ChurchSlides" folder with no
#                                             version in its name, so an update unpacks into the same place;
#   publish/ChurchSlides-<version>-setup.exe  the per-user installer (installer/ChurchSlides.iss), which needs
#                                             Inno Setup 6 on this PC: winget install JRSoftware.InnoSetup;
#   publish/Read me first.txt                 to send beside the setup file.
#   -Check   then starts the published app twice, on this CPU and imitating x86-64-v1 (the church PC's E5400),
#            prints each run's "Startup" line from app.log and closes it. Uses this PC's settings and Library.
# Refuses to run with uncommitted changes, so a zip or setup file always matches a commit.
param([switch]$Check)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

if (git status --porcelain) { throw 'Uncommitted changes: commit first, so the zip matches a commit.' }
if ($Check -and (Get-Process 'ChurchSlides.App' -ErrorAction SilentlyContinue)) { throw 'ChurchSlides is running: close it first.' }
$iscc = @(
    (Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue).Source
    Join-Path $env:LOCALAPPDATA 'Programs/Inno Setup 6/ISCC.exe'
    Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe'
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found: winget install JRSoftware.InnoSetup' }

$version = ([xml](Get-Content 'Directory.Build.props')).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$name = "ChurchSlides-$version"
$staging = Join-Path $root "publish/$name"
$folder = Join-Path $staging 'ChurchSlides'
$zip = "$staging.zip"
$setup = Join-Path $root "publish/$name-setup.exe"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
foreach ($file in $zip, $setup) { if (Test-Path $file) { Remove-Item $file -Force } }

dotnet publish src/ChurchSlides.App -c Release -r win-x64 --self-contained -warnaserror --nologo -p:DebugType=none -o $folder
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item (Join-Path $root 'docs/install/Read me first.txt') $staging

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip, 'Optimal', $false)
$folderMb = (Get-ChildItem $folder -Recurse -File | Measure-Object Length -Sum).Sum / 1MB

& $iscc /Q "/DAppVersion=$version" "/DSourceDir=$folder" "/O$(Join-Path $root 'publish')" "/F$name-setup" (Join-Path $root 'installer/ChurchSlides.iss')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Copy-Item (Join-Path $root 'docs/install/Read me first.txt') (Join-Path $root 'publish')

$zipMb = (Get-Item $zip).Length / 1MB
$setupMb = (Get-Item $setup).Length / 1MB
'{0}: folder {1:N1} MB, zip {2:N1} MB, setup {3:N1} MB' -f $name, $folderMb, $zipMb, $setupMb

if (-not $Check) { exit 0 }

# C9.3a decision 4: DOTNET_EnableSSE42=0 turns off every instruction set above x86-64-v1 in runtime 10
# (SSE3 to AVX2 sit under it; checked with Sse41.IsSupported). The E5400 has SSSE3 but not SSE4.1, so the runtime
# there sees the same.
$log = Join-Path $env:LOCALAPPDATA 'ChurchSlides/logs/app.log'
function Get-StartupLine([string]$label, [hashtable]$environment) {
    $since = Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff'
    $info = [System.Diagnostics.ProcessStartInfo]::new((Join-Path $folder 'ChurchSlides.App.exe'))
    $info.UseShellExecute = $false
    foreach ($key in $environment.Keys) { $info.Environment[$key] = $environment[$key] }
    $process = [System.Diagnostics.Process]::Start($info)
    try {
        $line = $null
        $deadline = (Get-Date).AddSeconds(60)
        while (-not $line -and (Get-Date) -lt $deadline -and -not $process.HasExited) {
            Start-Sleep -Milliseconds 500
            $line = Get-Content $log -Tail 200 -ErrorAction SilentlyContinue |
                Where-Object { $_ -match '^\S+ \S+ Startup \d' -and $_.Substring(0, 23) -ge $since } |
                Select-Object -Last 1
        }
        "${label}: $(if ($line) { $line.Substring(24) } else { 'no Startup line within 60 s' })"
    }
    finally {
        if (-not $process.HasExited) {
            $process.CloseMainWindow() | Out-Null # Home closes normally, so last-session.json is cleared
            if (-not $process.WaitForExit(15000)) { $process.Kill() }
        }
    }
}
Get-StartupLine 'This CPU' @{}
Get-StartupLine 'As x86-64-v1' @{ DOTNET_EnableSSE42 = '0' }
