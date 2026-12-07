$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Build.Common.ps1')
Initialize-BuildEnvironment
$root = $ProjectRoot
Push-Location $root
try {
    $existingQA = Get-ItemProperty -LiteralPath 'HKCU:/Software/WindowShade-AutomatedQA' -Name InstallPath -ErrorAction SilentlyContinue
    $expectedQA = [IO.Path]::GetFullPath((Join-Path $root 'qa/msi-installed')).TrimEnd('\')
    if ($existingQA -and $existingQA.InstallPath.TrimEnd('\') -ine $expectedQA) { throw 'QA product is installed outside the test workspace. Refusing to replace it.' }
    & './build-installer.ps1' -QaBuild
    $dotnet = Get-DotNetExecutable
    & $dotnet build $BuildConfig.DesktopTestProject -c Release -o $BuildConfig.DesktopTestOutput --nologo --disable-build-servers -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'Desktop test runner build failed.' }
    $runner = Get-WorkspacePath ($BuildConfig.DesktopTestOutput + '/WindowShade.Desktop.Tests.exe')
    if ($LASTEXITCODE -ne 0) { throw 'QA MSI build failed.' }
    New-Item -ItemType Directory -Path 'qa' -Force | Out-Null
    $msi = Join-Path (Join-Path $root $BuildConfig.InstallerOutput) 'WindowShade-QA.msi'
    $msi = [IO.Path]::GetFullPath($msi).Replace('/', '\')
    $msiReader = New-Object -ComObject WindowsInstaller.Installer
    $database = $msiReader.OpenDatabase($msi, 0)
    $view = $database.OpenView('SELECT `Value` FROM `Property` WHERE `Property` = ''ProductCode''')
    $view.Execute()
    $record = $view.Fetch()
    $productCode = $record.GetType().InvokeMember('StringData', [Reflection.BindingFlags]::GetProperty, $null, $record, @(1))
    if ($productCode -notmatch '^\{[0-9A-Fa-f-]{36}\}$') { throw 'MSI ProductCode could not be read.' }
    $view.Close()
    $installDirectory = Join-Path $root 'qa/msi-installed'
    $installLog = Join-Path $root 'qa/msi-install.log'
    $installer = Join-Path $env:WINDIR 'System32/msiexec.exe'
    $installArgs = '/i "' + $msi + '" /qn /norestart INSTALLDIR="' + $installDirectory + '" /L*v "' + $installLog + '"'
    $installed = $false
    $failure = $null
    $cleanupFailure = $null
    $testStatuses = @()
    try {
        $install = Start-Process -FilePath $installer -ArgumentList $installArgs -WindowStyle Hidden -PassThru -Wait
        if ($install.ExitCode -notin @(0,3010)) { throw "MSI install failed: $($install.ExitCode). See $installLog" }
        $installed = $true
        $appPath = Join-Path $installDirectory 'WindowShade.exe'
        if (-not (Test-Path -LiteralPath $appPath)) { throw 'Installed executable is missing.' }
        $marker = Get-ItemProperty -LiteralPath 'HKCU:/Software/WindowShade-AutomatedQA'
        if ($marker.InstallPath.TrimEnd('\') -ine $installDirectory.TrimEnd('\')) { throw 'Per-user install registration mismatch.' }
        $menuPath = Join-Path ([Environment]::GetFolderPath('Programs')) '窗影自动测试/窗影.lnk'
        if (-not (Test-Path -LiteralPath $menuPath)) { throw 'Installed Start Menu shortcut is missing.' }
        $shellLinks = New-Object -ComObject WScript.Shell
        $shortcut = $shellLinks.CreateShortcut($menuPath)
        if ($shortcut.TargetPath -ine $appPath) { throw 'Start Menu shortcut points to the wrong executable.' }
        $productRegistration = $null
        foreach ($registrationRoot in @('HKCU:/Software/Microsoft/Windows/CurrentVersion/Uninstall', 'HKLM:/Software/Microsoft/Windows/CurrentVersion/Uninstall')) {
            $registrationPath = Join-Path $registrationRoot $productCode
            if (Test-Path -LiteralPath $registrationPath) { $productRegistration = Get-ItemProperty -LiteralPath $registrationPath; break }
        }
        if (-not $productRegistration -or $productRegistration.DisplayName -ne '窗影自动测试' -or $productRegistration.SystemComponent -eq 1) { throw 'Visible Installed Apps registration is missing.' }
        if ((Get-ItemProperty -LiteralPath 'HKCU:/Software/Microsoft/Windows/CurrentVersion/Run' -Name 'WindowShade-AutomatedQA' -ErrorAction SilentlyContinue)) { throw 'Autostart must be off by default.' }
        Copy-Item -LiteralPath $appPath -Destination (Join-Path (Split-Path $runner -Parent) 'WindowShade.exe') -Force
        Copy-Item -LiteralPath (Join-Path $installDirectory 'WindowShade.Core.dll') -Destination (Join-Path (Split-Path $runner -Parent) 'WindowShade.Core.dll') -Force
        Wait-PayloadFiles @((Join-Path (Split-Path $runner -Parent) 'WindowShade.exe'), (Join-Path (Split-Path $runner -Parent) 'WindowShade.Core.dll'))
        $testStatuses = @()
        $executionBlocked = $false
        $checks = $BuildConfig.DesktopChecks
        foreach ($check in $checks) {
            $destination = Join-Path 'qa' $check.Destination
            if ($executionBlocked) {
                $status = 'BLOCKED: installed ' + $check.Name + ' checks were not run because application control blocked the isolated desktop test executable.'
                $testStatuses += $status
                Set-Content -LiteralPath $destination -Value $status
                continue
            }
            try {
                $test = Start-Process -FilePath $runner -ArgumentList $check.Flag -WindowStyle Hidden -PassThru -Wait
                Copy-Item -LiteralPath (Join-Path (Split-Path $runner -Parent) $check.Source) -Destination $destination -Force
                if ($test.ExitCode -ne 0) { throw ('Exit code ' + $test.ExitCode) }
                $testStatuses += 'PASS: installed ' + $check.Name + ' checks'
            } catch {
                if ($_.Exception.Message -match '应用程序控制策略|application control|blocked by group policy') { $executionBlocked = $true }
                $status = 'BLOCKED/FAILED: installed ' + $check.Name + ': ' + $_.Exception.Message
                $testStatuses += $status
                Set-Content -LiteralPath $destination -Value $status
                Write-Warning $status
            }
        }
    } catch {
        $failure = $_
    } finally {
        if ($installed) {
            try {
                $uninstallLog = Join-Path $root 'qa/msi-uninstall.log'
                $remove = Start-Process -FilePath $installer -ArgumentList ('/x ' + $productCode + ' /qn /norestart /L*v "' + $uninstallLog + '"') -WindowStyle Hidden -PassThru -Wait
                if ($remove.ExitCode -notin @(0,3010)) { throw "MSI uninstall failed: $($remove.ExitCode). See $uninstallLog" }
                if ((Test-Path -LiteralPath $appPath) -or (Test-Path -LiteralPath (Join-Path $installDirectory 'WindowShade.Core.dll'))) { throw 'Installed payload remained after uninstall.' }
                if (Get-ItemProperty -LiteralPath 'HKCU:/Software/WindowShade-AutomatedQA' -Name 'InstallPath' -ErrorAction SilentlyContinue) { throw 'QA install marker remained after uninstall.' }
                $menuPath = Join-Path ([Environment]::GetFolderPath('Programs')) '窗影自动测试/窗影.lnk'
                if (Test-Path -LiteralPath $menuPath) { throw 'QA Start Menu shortcut remained after uninstall.' }
            } catch { $cleanupFailure = $_ }
        }
    }
    if ($failure) { $testStatuses += 'FAIL: installation or checks: ' + $failure.Exception.Message }
    if ($cleanupFailure) { $testStatuses += 'FAIL: cleanup: ' + $cleanupFailure.Exception.Message }
    $installStatus = if ($failure -or $cleanupFailure) { 'FAIL: MSI installation/check/cleanup did not all complete.' } else { 'PASS: MSI install, registration, shortcut target, default options and uninstall cleanup.' }
    (@($installStatus) + $testStatuses) | Set-Content -LiteralPath 'qa/msi-test-result.txt'
    Get-Content -LiteralPath 'qa/msi-test-result.txt'
    if ($failure -or $cleanupFailure -or @($testStatuses | Where-Object { $_ -notlike 'PASS:*' }).Count -gt 0) { throw 'Installed app checks did not all pass. See qa results.' }
} finally { Pop-Location }
