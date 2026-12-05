[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [int]$TimeoutSeconds = 240
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Player = Join-Path $ProjectRoot 'Builds/Demo/NEXUS-DEMO.exe'

if (-not $SkipBuild) {
    $Unity = $env:UNITY_EDITOR
    if ([string]::IsNullOrWhiteSpace($Unity) -or -not (Test-Path -LiteralPath $Unity)) {
        throw 'Set UNITY_EDITOR to a valid Unity.exe path.'
    }

    $logDir = Join-Path $ProjectRoot 'Artifacts/BuildLogs'
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    $buildLog = Join-Path $logDir 'demo-build.log'
    $build = Start-Process -FilePath $Unity -ArgumentList @('-batchmode', '-quit', '-projectPath', "`"$ProjectRoot`"",
        '-executeMethod', 'ProjectNexus.EditorTools.BuildCommand.BuildDemo', '-logFile', "`"$buildLog`"") -Wait -PassThru -NoNewWindow
    if ($build.ExitCode -ne 0) { throw "Demo build failed with exit code $($build.ExitCode). See $buildLog" }
}

if (-not (Test-Path -LiteralPath $Player)) { throw "Demo player not found: $Player" }

$output = Join-Path $ProjectRoot 'Artifacts/DemoCapture'
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
New-Item -ItemType Directory -Force -Path $output | Out-Null
$playerLog = Join-Path $output 'player.log'

Write-Host 'Demo capture: a window opens and closes by itself.' -ForegroundColor Cyan
$process = Start-Process -FilePath $Player -ArgumentList @('-screen-fullscreen', '0', '-screen-width', '1920',
    '-screen-height', '1080', '-nexusCapture', "`"$output`"", '-logFile', "`"$playerLog`"") -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    $process.Kill()
    throw "Demo capture timed out after $TimeoutSeconds s. See $output"
}

Get-Content (Join-Path $output 'report.txt')
if ($process.ExitCode -ne 0) { throw "Demo capture failed with exit code $($process.ExitCode). See $output" }
if (Select-String -LiteralPath $playerLog -Pattern 'Exception' -Quiet) { throw "The player log contains exceptions. See $playerLog" }
Write-Host "Demo capture passed. Screenshots in $output" -ForegroundColor Green
