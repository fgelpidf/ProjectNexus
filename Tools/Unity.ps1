[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Configure', 'Generate')]
    [string]$Task
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Unity = $env:UNITY_EDITOR

if ([string]::IsNullOrWhiteSpace($Unity) -or -not (Test-Path -LiteralPath $Unity)) {
    throw 'Set UNITY_EDITOR to a valid Unity.exe path.'
}

$method = @{
    Configure = 'ProjectNexus.EditorTools.ProjectSetup.Configure'
    Generate  = 'ProjectNexus.EditorTools.ProjectGenerator.GenerateAll'
}[$Task]

$logDir = Join-Path $ProjectRoot 'Artifacts/BuildLogs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logFile = Join-Path $logDir "$($Task.ToLower()).log"

$unityArgs = @('-batchmode', '-quit', '-projectPath', "`"$ProjectRoot`"", '-executeMethod', $method, '-logFile', "`"$logFile`"")
if ($Task -eq 'Configure' -and -not (Test-Path -LiteralPath (Join-Path $ProjectRoot 'Assets/TextMesh Pro'))) {
    $tmp = Join-Path (Split-Path -Parent $Unity) 'Data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage'
    $import = Start-Process -FilePath $Unity -ArgumentList @('-batchmode', '-quit', '-projectPath', "`"$ProjectRoot`"", '-importPackage', "`"$tmp`"", '-logFile', "`"$(Join-Path $logDir 'tmp-import.log')`"") -Wait -PassThru -NoNewWindow
    if ($import.ExitCode -ne 0) { throw 'TextMesh Pro resource import failed.' }
}

$process = Start-Process -FilePath $Unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
if ($process.ExitCode -ne 0) {
    throw "Unity task '$Task' failed with exit code $($process.ExitCode). See $logFile"
}

Write-Host "Unity task '$Task' completed. Log: $logFile" -ForegroundColor Green
