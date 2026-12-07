param([string]$OutputDirectory = 'build/app')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
    $compiler = Join-Path $frameworkRoot 'csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { throw 'Windows .NET Framework compiler was not found.' }
    New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
    $outputRoot = (Resolve-Path -LiteralPath $OutputDirectory).Path
    $refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Runtime.Serialization.dll','System.Xaml.dll','WPF/WindowsBase.dll','WPF/PresentationCore.dll','WPF/PresentationFramework.dll')
    $arguments = @('/nologo','/target:winexe','/platform:x64','/optimize+','/utf8output',('/out:' + (Join-Path $outputRoot 'WindowShade.exe')),'/win32manifest:app.manifest','/win32icon:assets/window-shade.ico','/resource:src/MainWindow.xaml,MainWindow.xaml','/resource:assets/window-shade.ico,WindowShade.ico','/resource:assets/window-shade.png,WindowShade.png')
    foreach ($reference in $refs) { $arguments += '/reference:' + (Join-Path $frameworkRoot $reference) }
    $arguments += @(Get-ChildItem -LiteralPath 'src' -Filter '*.cs' | ForEach-Object FullName)
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    Copy-Item -LiteralPath 'WindowShade.exe.config' -Destination (Join-Path $outputRoot 'WindowShade.exe.config') -Force
    Write-Output ('Built: ' + (Join-Path $outputRoot 'WindowShade.exe'))
} finally { Pop-Location }
