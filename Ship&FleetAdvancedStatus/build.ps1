param(
    [string]$IngDir = '',
    [string]$OutputDir = ''
)

$ErrorActionPreference = 'Stop'

$projectDir = $PSScriptRoot
$pluginsRoot = Split-Path $projectDir -Parent

if (-not $IngDir) {
    $IngDir = Join-Path $pluginsRoot '_reference\ing-1.17-refs'
}

if (-not $OutputDir) {
    $OutputDir = Join-Path $pluginsRoot 'dist\Ship&FleetAdvancedStatus'
}

$references = @(
    (Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Base.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Game.dll'),
    (Join-Path $IngDir 'Sakuno.Base.dll'),
    (Join-Path $IngDir 'Sakuno.UserInterface.dll'),
    (Join-Path $IngDir 'Newtonsoft.Json.dll'),
    (Join-Path $IngDir 'HeavenlyWind.exe')
)

foreach ($reference in $references) {
    if (-not (Test-Path $reference)) {
        throw "Reference assembly not found: $reference. Pass -IngDir '<path to your ING folder>'."
    }
}

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpfDir = Join-Path $frameworkDir 'WPF'
$csc = Join-Path $frameworkDir 'csc.exe'

if (-not (Test-Path $csc)) {
    throw "C# compiler not found: $csc"
}

$shipData = Join-Path $projectDir 'ship_master.json'
$outputDll = Join-Path $OutputDir 'HeavenlyWind.Plugin.Ship&FleetAdvancedStatus.dll'

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$arguments = @(
    '/nologo'
    '/target:library'
    '/platform:anycpu'
    '/optimize+'
    '/debug-'
    '/define:TRACE'
    '/codepage:65001'
    ('/out:' + $outputDll)
    ('/resource:' + $shipData + ',ShipAndFleetAdvancedStatus.ship_master.json')
    ('/r:' + $references[0])
    ('/r:' + $references[1])
    ('/r:' + $references[2])
    ('/r:' + $references[3])
    ('/r:' + $references[4])
    ('/r:' + $references[5])
    ('/r:' + $references[6])
    ('/r:' + (Join-Path $frameworkDir 'System.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.Xaml.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll'))
    ('/r:' + (Join-Path $wpfDir 'PresentationFramework.dll'))
    ('/r:' + (Join-Path $wpfDir 'PresentationCore.dll'))
    ('/r:' + (Join-Path $wpfDir 'WindowsBase.dll'))
    (Join-Path $projectDir 'AssemblyInfo.cs')
    (Join-Path $projectDir 'CapabilityModels.cs')
    (Join-Path $projectDir 'ShipAndFleetAdvancedStatusLog.cs')
    (Join-Path $projectDir 'ShipMasterData.cs')
    (Join-Path $projectDir 'ShipCapabilityAdapter.cs')
    (Join-Path $projectDir 'ShipRangeCalculator.cs')
    (Join-Path $projectDir 'ShipRangeTextConverter.cs')
    (Join-Path $projectDir 'AntiAirCutInDetector.cs')
    (Join-Path $projectDir 'AntiAirCutInDefinitions.cs')
    (Join-Path $projectDir 'ShipCapabilityCalculator.cs')
    (Join-Path $projectDir 'CapabilityTableFactory.cs')
    (Join-Path $projectDir 'FleetInfoModels.cs')
    (Join-Path $projectDir 'FleetInfoCalculator.cs')
    (Join-Path $projectDir 'FleetInfoControls.cs')
    (Join-Path $projectDir 'FleetInfoInjector.cs')
    (Join-Path $projectDir 'CapabilityIconFactory.cs')
    (Join-Path $projectDir 'ShipCapabilityArea.cs')
    (Join-Path $projectDir 'FleetCapabilityController.cs')
    (Join-Path $projectDir 'ShipAndFleetAdvancedStatusSettings.cs')
    (Join-Path $projectDir 'ShipAndFleetAdvancedStatusToolPane.cs')
    (Join-Path $projectDir 'ShipAndFleetAdvancedStatusPlugin.cs')
)

& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

Write-Host "Built: $outputDll"
