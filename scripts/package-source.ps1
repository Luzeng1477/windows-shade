$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
Push-Location $ProjectRoot
try {
    [xml] $properties = Get-Content -LiteralPath 'Directory.Build.props' -Raw
    $version = $properties.Project.PropertyGroup.Version
    $files = & git -c core.quotepath=false ls-files --cached --others --exclude-standard
    if ($LASTEXITCODE -ne 0) { throw 'Source packaging requires a Git working tree.' }
    $stage = Assert-WorkspacePath (Get-WorkspacePath ('build/source-' + [Guid]::NewGuid().ToString('N')))
    try {
        New-Item -ItemType Directory -Path $stage -Force | Out-Null
        foreach ($relative in $files) {
            $source = Assert-WorkspacePath (Get-WorkspacePath $relative)
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { continue }
            if ((Get-Item -LiteralPath $source).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Source archive refuses reparse points: $relative"
            }
            $destination = Join-Path $stage $relative
            New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
            Copy-Item -LiteralPath $source -Destination $destination
        }
        $outputDirectory = Get-WorkspacePath $BuildConfig.InstallerOutput
        New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
        $archive = Join-Path $outputDirectory "WindowShade-$version-source.zip"
        Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -Force
        Write-Output $archive
    } finally {
        if ($stage -and (Test-Path -LiteralPath $stage)) {
            $safeStage = Assert-WorkspacePath $stage
            Remove-Item -LiteralPath $safeStage -Recurse -Force
        }
    }
} finally { Pop-Location }
