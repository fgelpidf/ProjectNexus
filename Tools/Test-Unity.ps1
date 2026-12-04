[CmdletBinding()]
param(
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$TestPlatform = 'EditMode'
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Unity = $env:UNITY_EDITOR

if ([string]::IsNullOrWhiteSpace($Unity) -or -not (Test-Path -LiteralPath $Unity)) {
    throw 'Set UNITY_EDITOR to a valid Unity.exe path before running tests.'
}

$resultsDir = Join-Path $ProjectRoot 'Artifacts/TestResults'
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null
$resultsFile = Join-Path $resultsDir "$TestPlatform-results.xml"
$logFile = Join-Path $resultsDir "$TestPlatform-unity.log"

$unityArgs = @(
    '-batchmode',
    '-projectPath', "`"$ProjectRoot`"",
    '-runTests',
    '-testPlatform', $TestPlatform,
    '-testResults', "`"$resultsFile`"",
    '-logFile', "`"$logFile`""
)

Write-Host "Running Unity $TestPlatform tests..." -ForegroundColor Cyan
if (Test-Path -LiteralPath $resultsFile) { Remove-Item -LiteralPath $resultsFile }
# Unity.exe is a GUI-subsystem process: Start-Process -Wait is required to get its real exit code.
$process = Start-Process -FilePath $Unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
$exitCode = $process.ExitCode
if ($exitCode -ne 0) {
    Write-Error "Unity test process failed with exit code $exitCode. See $logFile"
    exit $exitCode
}

if (-not (Test-Path -LiteralPath $resultsFile)) {
    throw "Unity exited successfully but test result XML was not created: $resultsFile"
}

Write-Host "Test results: $resultsFile" -ForegroundColor Green
Write-Host "Unity log: $logFile"
