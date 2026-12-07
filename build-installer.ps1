param([switch]$QaBuild)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'scripts/Build.Common.ps1')
Push-Location $PSScriptRoot
try {
    $appOutput = if ($QaBuild) { $BuildConfig.QaApplicationOutput } else { $BuildConfig.ApplicationOutput }
    & './build.ps1' -OutputDirectory $appOutput
    if ($LASTEXITCODE -ne 0) { throw 'App build failed.' }
    $wixDirectory = Join-Path $PSScriptRoot $BuildConfig.WixDirectory
    if (-not (Test-Path -LiteralPath (Join-Path $wixDirectory 'candle.exe'))) { throw 'WiX 3.14.1 is required. Run scripts/bootstrap-wix.ps1 first.' }
    $appRoot = (Resolve-Path -LiteralPath $appOutput).Path
    Wait-PayloadFiles @((Join-Path $appRoot 'WindowShade.exe'), (Join-Path $appRoot 'WindowShade.Core.dll'))
    $version = (([Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $appRoot 'WindowShade.exe')).FileVersion -split '\.')[0..2]) -join '.'
    $msiBuild = if ($QaBuild) { $BuildConfig.QaMsiBuildOutput } else { $BuildConfig.MsiBuildOutput }
    New-Item -ItemType Directory -Path $msiBuild,$BuildConfig.InstallerOutput -Force | Out-Null
    $candleArgs = @('-nologo','-arch','x64',('-dProductVersion='+$version),('-dProjectRoot='+$PSScriptRoot),('-dAppBuildRoot='+$appRoot),'-out',$msiBuild,'installer/WindowShade.wxs','installer/WindowShadeUI.wxs')
    if ($QaBuild) { $candleArgs += '-dQaBuild=1' }
    & (Join-Path $wixDirectory 'candle.exe') @candleArgs
    if ($LASTEXITCODE -ne 0) { throw 'WiX source compilation failed.' }
    $outputFile = Join-Path $BuildConfig.InstallerOutput $(if ($QaBuild) { 'WindowShade-QA.msi' } else { "WindowShade-$version-x64.msi" })
    & (Join-Path $wixDirectory 'light.exe') '-nologo' '-ext' (Join-Path $wixDirectory 'WixUIExtension.dll') '-cultures:zh-cn' '-out' $outputFile (Join-Path $msiBuild 'WindowShade.wixobj') (Join-Path $msiBuild 'WindowShadeUI.wixobj')
    if ($LASTEXITCODE -ne 0) { throw 'MSI linking or validation failed.' }
    Write-Output ('Installer: ' + (Join-Path $PSScriptRoot $outputFile))
} finally { Pop-Location }
