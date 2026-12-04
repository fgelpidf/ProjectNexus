[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Unity = $env:UNITY_EDITOR

if ([string]::IsNullOrWhiteSpace($Unity) -or -not (Test-Path -LiteralPath $Unity)) {
    throw 'Set UNITY_EDITOR to a valid Unity.exe path before building.'
}

$artifactDir = Join-Path $ProjectRoot 'Artifacts/BuildLogs'
New-Item -ItemType Directory -Force -Path $artifactDir | Out-Null
$logFile = Join-Path $artifactDir "windows-$Configuration.log"

$buildOptions = @(
    '-batchmode',
    '-quit',
    '-projectPath', "`"$ProjectRoot`"",
    '-buildTarget', 'StandaloneWindows64',
    '-executeMethod', 'ProjectNexus.EditorTools.BuildCommand.BuildWindows64',
    '-logFile', "`"$logFile`""
)
if ($Configuration -eq 'Debug') { $buildOptions += '-development' }

Write-Host "Building PROJECT NEXUS for Windows x64 ($Configuration)..." -ForegroundColor Cyan
$expectedExe = Join-Path $ProjectRoot 'Builds/Windows/PROJECT-NEXUS.exe'
$buildStart = Get-Date
# Unity.exe is a GUI-subsystem process: Start-Process -Wait is required to get its real exit code.
$process = Start-Process -FilePath $Unity -ArgumentList $buildOptions -Wait -PassThru -NoNewWindow
$exitCode = $process.ExitCode
if ($exitCode -ne 0) {
    Write-Error "Unity build failed with exit code $exitCode. See $logFile"
    exit $exitCode
}

if (-not (Test-Path -LiteralPath $expectedExe)) {
    throw "Unity exited successfully but the expected executable is missing: $expectedExe. Check BuildCommand and build log: $logFile"
}

Write-Host "Build created: $expectedExe" -ForegroundColor Green
