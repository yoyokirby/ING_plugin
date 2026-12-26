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
    $OutputDir = Join-Path $pluginsRoot 'dist\RoutePrediction'
}

$references = @(
    (Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Base.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Game.dll'),
    (Join-Path $IngDir 'Sakuno.Base.dll'),
    (Join-Path $IngDir 'Newtonsoft.Json.dll')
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

$outputDll = Join-Path $OutputDir 'HeavenlyWind.Plugin.RoutePrediction.dll'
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
    ('/r:' + $references[0])
    ('/r:' + $references[1])
    ('/r:' + $references[2])
    ('/r:' + $references[3])
    ('/r:' + $references[4])
    ('/r:' + (Join-Path $frameworkDir 'System.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.Xaml.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll'))
    ('/r:' + (Join-Path $wpfDir 'PresentationFramework.dll'))
    ('/r:' + (Join-Path $wpfDir 'PresentationCore.dll'))
    ('/r:' + (Join-Path $wpfDir 'WindowsBase.dll'))
    ('/resource:' + (Join-Path $projectDir 'routes.json') + ',RoutePrediction.routes.json')
)

$iconDir = Join-Path $projectDir 'icons\node'
if (-not (Test-Path $iconDir)) {
    throw "Node icon directory not found: $iconDir"
}
foreach ($icon in Get-ChildItem -LiteralPath $iconDir -Filter '*.png' | Sort-Object Name) {
    $arguments += ('/resource:' + $icon.FullName + ',RoutePrediction.icons.node.' + $icon.Name)
}

$files = @(
    'AssemblyInfo.cs'
    'RouteModels.cs'
    'RouteFleet.cs'
    'RouteDecision.cs'
    'RouteLoS.cs'
    'RouteRulesHome.cs'
    'RouteRulesIslands.cs'
    'RouteRulesNorth.cs'
    'RouteRulesWest.cs'
    'RouteRulesSouth.cs'
    'RouteRulesCentral.cs'
    'RouteRulesSouthwest.cs'
    'RoutePredictor.cs'
    'RouteFleetSnapshot.cs'
    'RoutePredictionLog.cs'
    'RouteDisplay.cs'
    'RouteChartLayout.cs'
    'RouteNodeIconCache.cs'
    'RouteChartControl.cs'
    'RoutePredictionToolPane.cs'
    'RoutePredictionPlugin.cs'
)

foreach ($file in $files) {
    $path = Join-Path $projectDir $file
    if (-not (Test-Path $path)) {
        throw "Source file not found: $path"
    }
    $arguments += $path
}

& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

foreach ($name in @('THIRD_PARTY_LICENSE.txt', 'THIRD_PARTY_NOTICES.txt', 'README.txt')) {
    $source = Join-Path $projectDir $name
    if (Test-Path $source) {
        Copy-Item $source (Join-Path $OutputDir $name) -Force
    }
}

Write-Host "Built: $outputDll"
