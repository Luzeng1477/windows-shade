$script:ProjectRoot = Split-Path $PSScriptRoot -Parent
$script:BuildConfig = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'Build.Config.psd1')

function Get-DotNetExecutable {
    $localSdk = Join-Path $script:ProjectRoot 'tools/dotnet/dotnet.exe'
    if (Test-Path -LiteralPath $localSdk) { return $localSdk }
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    throw 'Install the SDK specified in global.json or run scripts/bootstrap-dotnet.ps1.'
}

function Initialize-BuildEnvironment {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
}

function Get-WorkspacePath([string] $RelativePath) {
    return [IO.Path]::GetFullPath((Join-Path $script:ProjectRoot $RelativePath))
}

function Assert-WorkspacePath([string] $Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $rootPrefix = $script:ProjectRoot.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside this project: $resolved"
    }
    return $resolved
}

function Wait-PayloadFiles([string[]] $Paths) {
    # A newly copied EXE can be briefly locked by another process. Never retry other failures.
    $pathsToCheck = @($Paths | ForEach-Object { Assert-WorkspacePath $_ })
    $elapsed = [Diagnostics.Stopwatch]::StartNew()
    $quietSince = $null
    $sharingViolation = 32
    $lockViolation = 33
    while ($elapsed.Elapsed.TotalSeconds -lt $script:BuildConfig.PayloadReadyTimeoutSeconds) {
        $ready = $true
        foreach ($pathToCheck in $pathsToCheck) {
            try {
                $stream = [IO.File]::Open($pathToCheck, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
                $stream.Dispose()
            } catch [IO.IOException] {
                $nativeCode = $_.Exception.GetBaseException().HResult -band 0xffff
                if ($nativeCode -notin @($sharingViolation, $lockViolation)) { throw }
                $ready = $false
                break
            }
        }
        if ($ready) {
            if ($null -eq $quietSince) { $quietSince = $elapsed.ElapsedMilliseconds }
            if (($elapsed.ElapsedMilliseconds - $quietSince) -ge $script:BuildConfig.PayloadReadyQuietMilliseconds) { return }
        } else {
            $quietSince = $null
        }
        Start-Sleep -Milliseconds $script:BuildConfig.PayloadReadyPollMilliseconds
    }
    throw [TimeoutException]::new('Build payload remains in use; no tests were skipped or treated as passed.')
}
