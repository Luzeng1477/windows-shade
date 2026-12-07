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
