param([switch]$QaBuild)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $appOutput = if ($QaBuild) { 'build/qa-app' } else { 'build/app' }
    & './build.ps1' -OutputDirectory $appOutput
    if ($LASTEXITCODE -ne 0) { throw 'App build failed.' }
    $wixDirectory = Join-Path $PSScriptRoot 'tools/wix'
    if (-not (Test-Path -LiteralPath (Join-Path $wixDirectory 'candle.exe'))) { throw 'WiX 3.14.1 is required. Run scripts/bootstrap-wix.ps1 first.' }
    $appRoot = (Resolve-Path -LiteralPath $appOutput).Path
    $version = (([Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $appRoot 'WindowShade.exe')).FileVersion -split '\.')[0..2]) -join '.'
    New-Item -ItemType Directory -Path 'build/msi','installer-output' -Force | Out-Null
    $candleArgs = @('-nologo','-arch','x64',('-dProductVersion='+$version),('-dProjectRoot='+$PSScriptRoot),('-dAppBuildRoot='+$appRoot),'-out','build/msi/','installer/WindowShade.wxs','installer/WindowShadeUI.wxs')
    if ($QaBuild) { $candleArgs += '-dQaBuild=1' }
    & (Join-Path $wixDirectory 'candle.exe') @candleArgs
    if ($LASTEXITCODE -ne 0) { throw 'WiX source compilation failed.' }
    $outputFile = if ($QaBuild) { 'installer-output/WindowShade-QA.msi' } else { "installer-output/WindowShade-$version-x64.msi" }
    & (Join-Path $wixDirectory 'light.exe') '-nologo' '-ext' (Join-Path $wixDirectory 'WixUIExtension.dll') '-cultures:zh-cn' '-out' $outputFile 'build/msi/WindowShade.wixobj' 'build/msi/WindowShadeUI.wixobj'
    if ($LASTEXITCODE -ne 0) { throw 'MSI linking or validation failed.' }
    Write-Output ('Installer: ' + (Join-Path $PSScriptRoot $outputFile))
} finally { Pop-Location }
