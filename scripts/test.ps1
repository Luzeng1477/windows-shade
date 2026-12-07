param([switch]$Desktop)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
Initialize-BuildEnvironment
Push-Location $ProjectRoot
try {
    $dotnet = Get-DotNetExecutable
    $resultFile = Assert-WorkspacePath (Get-WorkspacePath 'qa/core/core-tests.trx')
    if (Test-Path -LiteralPath $resultFile) { Remove-Item -LiteralPath $resultFile -Force }
    & $dotnet test $BuildConfig.CoreTestProject -c Release --nologo --disable-build-servers -p:UseSharedCompilation=false --logger 'trx;LogFileName=core-tests.trx' --results-directory 'qa/core'
    if ($LASTEXITCODE -ne 0) { throw 'Core tests failed.' }
    [xml] $report = Get-Content -LiteralPath $resultFile -Raw
    if ([int] $report.TestRun.ResultSummary.Counters.total -eq 0) { throw 'No core tests were executed.' }
    if ($Desktop) {
        & $dotnet build $BuildConfig.DesktopTestProject -c Release -o $BuildConfig.DesktopTestOutput --nologo --disable-build-servers -p:UseSharedCompilation=false
        if ($LASTEXITCODE -ne 0) { throw 'Desktop test build failed.' }
        $runner = Get-WorkspacePath ($BuildConfig.DesktopTestOutput + '/WindowShade.Desktop.Tests.exe')
        foreach ($check in $BuildConfig.DesktopChecks) {
            $process = Start-Process -FilePath $runner -ArgumentList $check.Flag -WindowStyle Hidden -PassThru -Wait
            if ($process.ExitCode -ne 0) { throw ("Desktop check failed: " + $check.Flag) }
        }
    }
} finally { Pop-Location }
