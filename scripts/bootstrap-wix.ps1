$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
$archive = Get-WorkspacePath $BuildConfig.WixArchive
New-Item -ItemType Directory -Path (Split-Path $archive -Parent) -Force | Out-Null
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri $BuildConfig.WixDownloadUrl -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $BuildConfig.WixSha256) {
    throw 'WiX toolchain hash mismatch.'
}
Expand-Archive -LiteralPath $archive -DestinationPath (Get-WorkspacePath $BuildConfig.WixDirectory) -Force
Write-Output (Join-Path (Get-WorkspacePath $BuildConfig.WixDirectory) 'candle.exe')
