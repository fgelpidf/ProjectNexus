[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot

Write-Host 'PROJECT NEXUS - Environment check' -ForegroundColor Cyan
Write-Host "Project: $ProjectRoot"

$unity = $env:UNITY_EDITOR
if ([string]::IsNullOrWhiteSpace($unity)) {
    Write-Warning 'UNITY_EDITOR is not set. Set it to the full path of Unity.exe.'
} elseif (Test-Path -LiteralPath $unity) {
    Write-Host "Unity Editor: $unity" -ForegroundColor Green
} else {
    Write-Warning "UNITY_EDITOR points to a missing file: $unity"
}

foreach ($tool in @('git', 'claude')) {
    $command = Get-Command $tool -ErrorAction SilentlyContinue
    if ($command) { Write-Host "$tool: $($command.Source)" -ForegroundColor Green }
    else { Write-Warning "$tool not found on PATH." }
}

$versionFile = Join-Path $ProjectRoot 'ProjectSettings/ProjectVersion.txt'
if (Test-Path $versionFile) {
    Write-Host 'Expected Editor version:'
    Get-Content $versionFile | Write-Host
} else {
    Write-Warning 'ProjectSettings/ProjectVersion.txt not found.'
}

$manifest = Join-Path $ProjectRoot 'Packages/manifest.json'
if (Test-Path $manifest) {
    try { Get-Content $manifest -Raw | ConvertFrom-Json | Out-Null; Write-Host 'Package manifest: valid JSON' -ForegroundColor Green }
    catch { throw "Invalid Packages/manifest.json: $($_.Exception.Message)" }
} else {
    Write-Warning 'Packages/manifest.json not found.'
}
