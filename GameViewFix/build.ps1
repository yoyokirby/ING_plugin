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
    $OutputDir = Join-Path $pluginsRoot 'dist\GameViewFix'
}

$fiddler = Join-Path $IngDir 'FiddlerCore4.dll'
$extensibility = Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'

if (-not (Test-Path $fiddler) -or -not (Test-Path $extensibility)) {
    throw "Reference assemblies not found under '$IngDir'. Pass -IngDir '<path to your ING folder>'."
}

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $frameworkDir 'csc.exe'

if (-not (Test-Path $csc)) {
    throw "C# compiler not found: $csc"
}

$outputDll = Join-Path $OutputDir 'HeavenlyWind.Plugin.GameViewFix.dll'

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$arguments = @(
    '/nologo'
    '/target:library'
    '/platform:anycpu'
    '/optimize+'
    '/debug-'
    '/define:TRACE'
    ('/out:' + $outputDll)
    ('/r:' + $fiddler)
    ('/r:' + $extensibility)
    ('/r:' + (Join-Path $frameworkDir 'System.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll'))
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll'))
    (Join-Path $projectDir 'AssemblyInfo.cs')
    (Join-Path $projectDir 'GameViewFixPlugin.cs')
    (Join-Path $projectDir 'GameViewFixPatcher.cs')
)

& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

Write-Host "Built: $outputDll"
