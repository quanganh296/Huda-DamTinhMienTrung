# Build script for Huda x JoJo: Golden Wind Desktop App (.exe)
# Strictly isolates ALL temp files, NuGet packages, caches, and outputs to Drive D:\Huda (ZERO writes to Drive C:).

$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $RootDir.StartsWith("D:\", [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Project must remain on Drive D:. Current root: $RootDir"
}

$BuildTmp   = Join-Path $RootDir ".build_tmp"
$BuildNuget = Join-Path $RootDir ".build_nuget"
$BuildHome  = Join-Path $RootDir ".build_home"
$PublishDir = Join-Path $BuildTmp "publish"
$ProjectFile = Join-Path $RootDir "src\HudaGoldenWind\HudaGoldenWind.csproj"
$NuGetConfig = Join-Path $RootDir "NuGet.Config"

# Ensure isolated Drive D: directories exist
foreach ($dir in @(
    $BuildTmp,
    (Join-Path $BuildNuget "packages"),
    (Join-Path $BuildNuget "v3-cache"),
    (Join-Path $BuildNuget "plugins-cache"),
    (Join-Path $BuildNuget "scratch"),
    (Join-Path $BuildHome "AppData\Roaming"),
    (Join-Path $BuildHome "AppData\Local"),
    $PublishDir
)) {
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
}

# Redirect ALL build/SDK/NuGet/Temp environment variables strictly to Drive D:
$env:TEMP                      = $BuildTmp
$env:TMP                       = $BuildTmp
$env:TMPDIR                    = $BuildTmp
$env:NUGET_PACKAGES            = Join-Path $BuildNuget "packages"
$env:NUGET_HTTP_CACHE_PATH     = Join-Path $BuildNuget "v3-cache"
$env:NUGET_PLUGINS_CACHE_PATH  = Join-Path $BuildNuget "plugins-cache"
$env:NUGET_SCRATCH             = Join-Path $BuildNuget "scratch"
$env:DOTNET_CLI_HOME           = $BuildHome
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"
$env:DOTNET_NOLOGO             = "1"
$env:USERPROFILE               = $BuildHome
$env:HOME                      = $BuildHome
$env:APPDATA                   = Join-Path $BuildHome "AppData\Roaming"
$env:LOCALAPPDATA              = Join-Path $BuildHome "AppData\Local"
$env:MSBUILDDISABLENODEREUSE   = "1"

Write-Host "=== [1/3] Restoring packages strictly into $BuildNuget ===" -ForegroundColor Green
& dotnet restore $ProjectFile `
    --configfile $NuGetConfig `
    --packages $env:NUGET_PACKAGES `
    -r win-x64 `
    --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }

Write-Host "=== [2/3] Publishing HudaGoldenWind.exe (win-x64) strictly on Drive D: ===" -ForegroundColor Yellow
if (Test-Path $PublishDir) {
    Remove-Item -Recurse -Force $PublishDir
}
New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null

& dotnet publish $ProjectFile `
    -c Release `
    -r win-x64 `
    --no-restore `
    --disable-build-servers `
    -p:UseAppHost=true `
    -p:PublishSingleFile=true `
    -p:SelfContained=false `
    -p:IncludeNativeLibrariesForSelfExtract=false `
    -p:IncludeAllContentForSelfExtract=false `
    -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

Write-Host "=== [3/3] Deploying HudaGoldenWind.exe + WebView2Loader.dll to $RootDir ===" -ForegroundColor Cyan
$exeSrc = Join-Path $PublishDir "HudaGoldenWind.exe"
$dllSrc = Join-Path $PublishDir "WebView2Loader.dll"

if (-not (Test-Path $exeSrc)) { throw "Published executable not found: $exeSrc" }
Copy-Item -Force $exeSrc (Join-Path $RootDir "HudaGoldenWind.exe")
if (Test-Path $dllSrc) {
    Copy-Item -Force $dllSrc (Join-Path $RootDir "WebView2Loader.dll")
}

Write-Host "=== BUILD COMPLETE ===" -ForegroundColor Green
Get-Item (Join-Path $RootDir "HudaGoldenWind.exe"), (Join-Path $RootDir "WebView2Loader.dll") -ErrorAction SilentlyContinue |
    Select-Object Name, Length, LastWriteTime
