param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'scripts/Build.Common.ps1')
Initialize-BuildEnvironment
if (-not $OutputDirectory) { $OutputDirectory = $BuildConfig.ApplicationOutput }
Push-Location $ProjectRoot
try {
    $dotnet = Get-DotNetExecutable
    $output = Assert-WorkspacePath (Get-WorkspacePath $OutputDirectory)
    & $dotnet build $BuildConfig.ApplicationProject -c Release -o $output --nologo --disable-build-servers -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    Write-Output ('Built: ' + (Join-Path $output 'WindowShade.exe'))
} finally { Pop-Location }
