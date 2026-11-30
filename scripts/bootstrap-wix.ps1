$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$archive = Join-Path $root 'tools/wix314-binaries.zip'
New-Item -ItemType Directory -Path (Join-Path $root 'tools') -Force | Out-Null
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip' -OutFile $archive
}
$expected = '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) { throw 'WiX toolchain hash mismatch.' }
Expand-Archive -LiteralPath $archive -DestinationPath (Join-Path $root 'tools/wix') -Force
Write-Output (Join-Path $root 'tools/wix/candle.exe')
