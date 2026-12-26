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
    $OutputDir = Join-Path $pluginsRoot 'dist\UseItemCheck'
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

$outputDll = Join-Path $OutputDir 'HeavenlyWind.Plugin.UseItemCheck.dll'
$itemPositions = Join-Path $projectDir 'item_positions.json'
$iconsSource = Join-Path $projectDir 'icons'
if (-not (Test-Path -LiteralPath $itemPositions)) {
    throw "Mapping file not found: $itemPositions"
}
if (-not (Test-Path -LiteralPath $iconsSource)) {
    throw "Item icon directory not found: $iconsSource"
}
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
    ('/resource:' + $itemPositions + ',UseItemCheck.item_positions.json')
)

$files = @(
    'AssemblyInfo.cs'
    'UseItemCheckLog.cs'
    'UseItemCatalog.cs'
    'UseItemLayout.cs'
    'UseItemIconLibrary.cs'
    'UseItemPickupList.cs'
    'UseItemCheckToolPane.cs'
    'UseItemCheckPlugin.cs'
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

foreach ($name in @('README.txt', 'item_positions.json')) {
    $source = Join-Path $projectDir $name
    if (Test-Path -LiteralPath $source) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $OutputDir $name) -Force
    }
}

$iconsTarget = Join-Path $OutputDir 'icons'
if (Test-Path -LiteralPath $iconsTarget) {
    Remove-Item -LiteralPath $iconsTarget -Recurse -Force
}
Copy-Item -LiteralPath $iconsSource -Destination $OutputDir -Recurse -Force

Write-Host "Built: $outputDll"
