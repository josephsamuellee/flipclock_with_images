param(
    [string] $Configuration = "Release",
    [string] $Runtime = "win-x64",
    [switch] $SkipInstaller
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot "src\FlipClockScreensaver\FlipClockScreensaver.csproj"
$publishDir = Join-Path $repoRoot "publish"
$screensaverExe = Join-Path $publishDir "FlipClockScreensaver.exe"
$screensaverScr = Join-Path $publishDir "FlipClockScreensaver.scr"
$installerScript = Join-Path $repoRoot "installer\FlipClockScreensaver.iss"

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --output $publishDir

Copy-Item $screensaverExe $screensaverScr -Force
Write-Host "Screensaver written to $screensaverScr"

if ($SkipInstaller) {
    return
}

$iscc = (Get-Command "iscc.exe" -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
    $iscc = (Get-Command "ISCC.exe" -ErrorAction SilentlyContinue).Source
}
if (-not $iscc) {
    $innoCandidates = @()
    if (${env:ProgramFiles(x86)}) {
        $innoCandidates += Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"
    }
    if ($env:ProgramFiles) {
        $innoCandidates += Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"
    }

    $iscc = $innoCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if ($iscc) {
    & $iscc $installerScript
    Write-Host "Installer written to installer\Output"
}
else {
    Write-Warning "Inno Setup compiler (ISCC.exe) was not found. Install Inno Setup 6 and rerun this script to create the installer."
}
