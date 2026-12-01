$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
Initialize-BuildEnvironment
$sdkVersion = (Get-Content -LiteralPath (Get-WorkspacePath 'global.json') -Raw | ConvertFrom-Json).sdk.version
$installerScript = Get-WorkspacePath 'tools/dotnet-install.ps1'
New-Item -ItemType Directory -Path (Get-WorkspacePath 'tools') -Force | Out-Null
Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installerScript
& $installerScript -Version $sdkVersion -InstallDir (Get-WorkspacePath 'tools/dotnet') -NoPath
if ($LASTEXITCODE -ne 0) { throw 'Local SDK installation failed.' }
Write-Output 'Local SDK installed. System PATH and the end-user runtime are unchanged.'
