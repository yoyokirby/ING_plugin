param(
    [string]$IngDir = ''
)

$ErrorActionPreference = 'Stop'

$testsDir = $PSScriptRoot
$projectDir = Split-Path $testsDir -Parent
$pluginsRoot = Split-Path $projectDir -Parent

if (-not $IngDir) {
    $IngDir = Join-Path $pluginsRoot '_reference\ing-1.17-refs'
}

$windowsPowerShell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
& $windowsPowerShell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $projectDir 'build.ps1') -IngDir $IngDir
if ($LASTEXITCODE -ne 0) {
    throw "Plugin build failed."
}

$pluginDll = Join-Path $pluginsRoot 'dist\UseItemCheck\HeavenlyWind.Plugin.UseItemCheck.dll'
$assemblies = @(
    (Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Base.dll'),
    (Join-Path $IngDir 'HeavenlyWind.Game.dll'),
    (Join-Path $IngDir 'Sakuno.Base.dll'),
    (Join-Path $IngDir 'Newtonsoft.Json.dll')
)
foreach ($assembly in @($pluginDll) + $assemblies) {
    if (-not (Test-Path $assembly)) {
        throw "Required assembly not found: $assembly"
    }
}

$testDir = Join-Path $pluginsRoot '_tmp\useitemcheck-tests'
$pluginsRootFull = [System.IO.Path]::GetFullPath($pluginsRoot)
$testDirFull = [System.IO.Path]::GetFullPath($testDir)
if (-not $testDirFull.StartsWith($pluginsRootFull, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean a directory outside ING_plugins: $testDirFull"
}

if (Test-Path $testDirFull) {
    Remove-Item -Recurse -Force $testDirFull
}
New-Item -ItemType Directory -Force -Path $testDirFull | Out-Null

foreach ($assembly in @($pluginDll) + $assemblies) {
    Copy-Item $assembly $testDirFull -Force
}
$distDir = Split-Path $pluginDll -Parent
Copy-Item -LiteralPath (Join-Path $distDir 'item_positions.json') -Destination $testDirFull -Force
Copy-Item -LiteralPath (Join-Path $distDir 'icons') -Destination $testDirFull -Recurse -Force

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpfDir = Join-Path $frameworkDir 'WPF'
$csc = Join-Path $frameworkDir 'csc.exe'
$testExe = Join-Path $testDirFull 'UseItemCheckTests.exe'

& $csc /nologo /codepage:65001 /target:exe ('/out:' + $testExe) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Plugin.UseItemCheck.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Extensibility.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Base.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Game.dll')) `
    ('/r:' + (Join-Path $testDirFull 'Sakuno.Base.dll')) `
    ('/r:' + (Join-Path $testDirFull 'Newtonsoft.Json.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Xaml.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll')) `
    ('/r:' + (Join-Path $wpfDir 'PresentationFramework.dll')) `
    ('/r:' + (Join-Path $wpfDir 'PresentationCore.dll')) `
    ('/r:' + (Join-Path $wpfDir 'WindowsBase.dll')) `
    (Join-Path $testsDir 'UseItemCheckTests.cs')

if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed."
}

& $testExe
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE."
}
