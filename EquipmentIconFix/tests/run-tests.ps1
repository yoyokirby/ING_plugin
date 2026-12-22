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

$pluginDll = Join-Path $pluginsRoot 'dist\EquipmentIconFix\HeavenlyWind.Plugin.EquipmentIconFix.dll'
$baseDll = Join-Path $IngDir 'HeavenlyWind.Base.dll'
$extensibilityDll = Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'
$newtonsoftDll = Join-Path $IngDir 'Newtonsoft.Json.dll'

$testDir = Join-Path $pluginsRoot '_tmp\equipmenticonfix-tests'
$pluginsRootFull = [System.IO.Path]::GetFullPath($pluginsRoot)
$testDirFull = [System.IO.Path]::GetFullPath($testDir)

if (-not $testDirFull.StartsWith($pluginsRootFull, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean a directory outside ING_plugins: $testDirFull"
}

if (Test-Path $testDirFull) {
    Remove-Item -Recurse -Force $testDirFull
}
New-Item -ItemType Directory -Force -Path $testDirFull | Out-Null

Copy-Item $pluginDll $testDirFull -Force
Copy-Item $baseDll $testDirFull -Force
Copy-Item $extensibilityDll $testDirFull -Force
Copy-Item $newtonsoftDll $testDirFull -Force

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpfDir = Join-Path $frameworkDir 'WPF'
$csc = Join-Path $frameworkDir 'csc.exe'
$testExe = Join-Path $testDirFull 'EquipmentIconFixTests.exe'

& $csc /nologo /target:exe ('/out:' + $testExe) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Plugin.EquipmentIconFix.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Base.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Extensibility.dll')) `
    ('/r:' + (Join-Path $testDirFull 'Newtonsoft.Json.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Xml.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Xml.Linq.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Xaml.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll')) `
    ('/r:' + (Join-Path $wpfDir 'PresentationFramework.dll')) `
    ('/r:' + (Join-Path $wpfDir 'PresentationCore.dll')) `
    ('/r:' + (Join-Path $wpfDir 'WindowsBase.dll')) `
    (Join-Path $testsDir 'EquipmentIconFixTests.cs')

if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed."
}

& $testExe
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE."
}
