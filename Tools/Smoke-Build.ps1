[CmdletBinding()]
param(
    [ValidateSet('God', 'Normal', 'Idle', 'Tour')]
    [string]$Mode = 'God',
    [ValidateSet('Low', 'Medium', 'High', 'Ultra')]
    [string]$Quality,
    [int]$TimeoutSeconds = 480,
    [int]$Width = 1920,
    [int]$Height = 1080,
    [ValidateRange(0.8, 1.3)]
    [double]$UiScale = 1
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Player = Join-Path $ProjectRoot 'Builds/Windows/PROJECT-NEXUS.exe'
if (-not (Test-Path -LiteralPath $Player)) { throw 'Build the player first: .\Tools\Build-Windows.ps1' }

$scale = $UiScale.ToString([System.Globalization.CultureInfo]::InvariantCulture)
$folder = if ($Mode -eq 'Tour') { "Tour_${Width}x${Height}_$scale" } else { "$Mode$Quality" }
$output = Join-Path $ProjectRoot "Artifacts/Smoke/$folder"
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
New-Item -ItemType Directory -Force -Path $output | Out-Null

$playerArgs = @('-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height",
    '-nexusSmoke', "`"$output`"", '-logFile', "`"$(Join-Path $output 'player.log')`"")
if ($Quality) { $playerArgs += @('-nexusQuality', [array]::IndexOf(@('Low', 'Medium', 'High', 'Ultra'), $Quality)) }
if ($Mode -eq 'God') { $playerArgs += '-nexusGod' }
if ($Mode -eq 'Idle') { $playerArgs += '-nexusIdle' }
if ($Mode -eq 'Tour') { $playerArgs += '-nexusTour' }
if ($UiScale -ne 1) { $playerArgs += @('-nexusUiScale', $scale) }

Write-Host "Smoke run ($Mode): a game window opens and closes by itself." -ForegroundColor Cyan
$process = Start-Process -FilePath $Player -ArgumentList $playerArgs -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    $process.Kill()
    throw "Smoke run timed out after $TimeoutSeconds s. See $output"
}

Get-Content (Join-Path $output 'report.txt')
if ($process.ExitCode -ne 0) { throw "Smoke run failed with exit code $($process.ExitCode). See $output" }
Write-Host "Smoke run passed. Screenshots in $output" -ForegroundColor Green
