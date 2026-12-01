$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $existingQA = Get-ItemProperty -LiteralPath 'HKCU:/Software/WindowShade-AutomatedQA' -Name InstallPath -ErrorAction SilentlyContinue
    $expectedQA = [IO.Path]::GetFullPath((Join-Path $root 'qa/msi-installed')).TrimEnd('\')
    if ($existingQA -and $existingQA.InstallPath.TrimEnd('\') -ine $expectedQA) { throw 'QA product is installed outside the test workspace. Refusing to replace it.' }
    & './build-installer.ps1' -QaBuild
    if ($LASTEXITCODE -ne 0) { throw 'QA MSI build failed.' }
    New-Item -ItemType Directory -Path 'qa' -Force | Out-Null
    $msi = Join-Path $root 'installer-output/WindowShade-QA.msi'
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
    $install = Start-Process -FilePath $installer -ArgumentList $installArgs -WindowStyle Hidden -PassThru -Wait
    if ($install.ExitCode -notin @(0,3010)) { throw "MSI install failed: $($install.ExitCode). See $installLog" }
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
    $launchStatus = 'NOT TESTED'
    try {
        $test = Start-Process -FilePath $appPath -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
        if ($test.ExitCode -ne 0) { throw 'Installed app self-test failed.' }
        Copy-Item -LiteralPath (Join-Path $installDirectory 'self-test-result.txt') -Destination 'qa/installed-app-tests.txt' -Force
        $launchStatus = 'PASS: 16 installed-app checks'
    } catch {
        $launchStatus = 'BLOCKED/FAILED: installed app could not be tested: ' + $_.Exception.Message
        Write-Warning $launchStatus
    }
    $trayTest = Start-Process -FilePath $appPath -ArgumentList '--tray-self-test' -WindowStyle Hidden -PassThru -Wait
    if ($trayTest.ExitCode -ne 0) { throw 'Installed native tray lifecycle check failed.' }
    Copy-Item -LiteralPath (Join-Path $installDirectory 'tray-self-test-result.txt') -Destination 'qa/installed-tray-tests.txt' -Force
    $followStatus = 'NOT TESTED'
    try {
        $followTest = Start-Process -FilePath $appPath -ArgumentList '--follow-self-test' -WindowStyle Hidden -PassThru -Wait
        Copy-Item -LiteralPath (Join-Path $installDirectory 'follow-self-test-result.txt') -Destination 'qa/installed-follow-tests.txt' -Force
        if ($followTest.ExitCode -ne 0) { throw 'Installed event-driven follow checks failed.' }
        $followStatus = 'PASS: installed native event-driven follow checks'
    } catch {
        $followStatus = 'BLOCKED/FAILED: ' + $_.Exception.Message
        Write-Warning $followStatus
    }
    $uninstallLog = Join-Path $root 'qa/msi-uninstall.log'
    $remove = Start-Process -FilePath $installer -ArgumentList ('/x ' + $productCode + ' /qn /norestart /L*v "' + $uninstallLog + '"') -WindowStyle Hidden -PassThru -Wait
    if ($remove.ExitCode -notin @(0,3010)) { throw "MSI uninstall failed: $($remove.ExitCode). See $uninstallLog" }
    if (Test-Path -LiteralPath $appPath) { throw 'Executable remained after uninstall.' }
    if (Get-ItemProperty -LiteralPath 'HKCU:/Software/WindowShade-AutomatedQA' -Name 'InstallPath' -ErrorAction SilentlyContinue) { throw 'QA install marker remained after uninstall.' }
    $menuPath = Join-Path ([Environment]::GetFolderPath('Programs')) '窗影自动测试/窗影.lnk'
    if (Test-Path -LiteralPath $menuPath) { throw 'QA Start Menu shortcut remained after uninstall.' }
    @('PASS: MSI current-user install, registration, default autostart disabled, native Windows Installer uninstallation and shortcut cleanup.', $launchStatus, 'PASS: 6 installed native tray lifecycle checks', $followStatus) | Set-Content -LiteralPath 'qa/msi-test-result.txt'
    Get-Content -LiteralPath 'qa/msi-test-result.txt'
    if ($launchStatus -notlike 'PASS:*' -or $followStatus -notlike 'PASS:*') { throw 'Installed app checks did not all pass. See qa results.' }
} finally { Pop-Location }
