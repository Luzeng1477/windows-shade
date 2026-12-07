param([switch]$Check)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
Initialize-BuildEnvironment
Push-Location $ProjectRoot
try {
    $dotnet = Get-DotNetExecutable
    $formatArgs = @('format', 'whitespace', $BuildConfig.Solution, '--no-restore')
    if ($Check) { $formatArgs += '--verify-no-changes' }
    & $dotnet @formatArgs
    if ($LASTEXITCODE -ne 0) { throw 'Source formatting check failed.' }
} finally { Pop-Location }
