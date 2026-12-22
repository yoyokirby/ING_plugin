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

$pluginDll = Join-Path $pluginsRoot 'dist\GameViewFix\HeavenlyWind.Plugin.GameViewFix.dll'
$fiddlerDll = Join-Path $IngDir 'FiddlerCore4.dll'
$extensibilityDll = Join-Path $IngDir 'HeavenlyWind.Extensibility.dll'

$testDir = Join-Path $pluginsRoot '_tmp\gameviewfix-tests'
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
Copy-Item $fiddlerDll $testDirFull -Force
Copy-Item $extensibilityDll $testDirFull -Force

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $frameworkDir 'csc.exe'
$testExe = Join-Path $testDirFull 'GameViewFixTests.exe'

& $csc /nologo /target:exe ('/out:' + $testExe) `
    ('/r:' + (Join-Path $testDirFull 'FiddlerCore4.dll')) `
    ('/r:' + (Join-Path $testDirFull 'HeavenlyWind.Extensibility.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.Core.dll')) `
    ('/r:' + (Join-Path $frameworkDir 'System.ComponentModel.Composition.dll')) `
    (Join-Path $testsDir 'GameViewFixTests.cs')

if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed."
}

& $testExe (Join-Path $testDirFull 'HeavenlyWind.Plugin.GameViewFix.dll')
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE."
}
