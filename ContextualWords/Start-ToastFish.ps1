$ErrorActionPreference = "Stop"
$projectDir = "c:\deimage\ToastFish"

Write-Host "========================================"
Write-Host "ToastFish Contextual Word Learning"
Write-Host "========================================"
Write-Host ""

# Check if already compiled
$exePath = Join-Path $projectDir "bin\Debug\ToastFish.exe"
if (Test-Path $exePath) {
    Write-Host "Starting ToastFish..."
    Start-Process $exePath
    Write-Host "ToastFish started!"
    Write-Host ""
    Write-Host "Instructions:"
    Write-Host "1. Find the ToastFish icon in system tray"
    Write-Host "2. Right-click and select '情景化学习'"
    Write-Host "3. Browser will open showing the words"
    exit 0
}

Write-Host "Compiling project..."
Write-Host ""

# Download nuget.exe if needed
$nugetPath = Join-Path $projectDir "nuget.exe"
if (-not (Test-Path $nugetPath)) {
    Write-Host "Downloading nuget.exe..."
    $nugetUrl = "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe"
    $wc = New-Object System.Net.WebClient
    $wc.DownloadFile($nugetUrl, $nugetPath)
    Write-Host "nuget.exe downloaded"
}

# Restore packages
Write-Host "Restoring NuGet packages..."
Set-Location $projectDir
& $nugetPath restore "ToastFish.sln" -Verbosity quiet

# Find MSBuild
Write-Host "Finding MSBuild..."
$msbuildPaths = @(
    "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2017\Community\MSBuild\15.0\Bin\MSBuild.exe",
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
)

$msbuildExe = $null
foreach ($path in $msbuildPaths) {
    if (Test-Path $path) {
        $msbuildExe = $path
        break
    }
}

if (-not $msbuildExe) {
    Write-Host "ERROR: Cannot find MSBuild"
    Write-Host ""
    Write-Host "Please install Visual Studio 2017 or later,"
    Write-Host "or install .NET Framework 4.7.2 Developer Pack"
    exit 1
}

Write-Host "Found MSBuild: $msbuildExe"

# Build
Write-Host ""
Write-Host "Building project..."
$buildArgs = @(
    "ToastFish.sln",
    "/p:Configuration=Debug",
    "/p:Platform=Any CPU",
    "/verbosity:minimal",
    "/nologo"
)

& $msbuildExe $buildArgs

# Check result
$exePath = Join-Path $projectDir "bin\Debug\ToastFish.exe"
if (-not (Test-Path $exePath)) {
    Write-Host "ERROR: Build failed"
    exit 1
}

Write-Host ""
Write-Host "Build successful!"
Write-Host "Starting ToastFish..."
Start-Process $exePath

Write-Host ""
Write-Host "========================================"
Write-Host "ToastFish started!"
Write-Host "========================================"
Write-Host ""
Write-Host "Instructions:"
Write-Host "1. Find the ToastFish icon in system tray"
Write-Host "2. Right-click and select '情景化学习'"
Write-Host "3. Browser will open showing the words"
