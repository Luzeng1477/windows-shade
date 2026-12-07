@{
    Solution = 'WindowShade.sln'
    ApplicationProject = 'WindowShade.csproj'
    CoreTestProject = 'tests/WindowShade.Core.Tests/WindowShade.Core.Tests.csproj'
    DesktopTestProject = 'tests/WindowShade.Desktop.Tests/WindowShade.Desktop.Tests.csproj'
    ApplicationOutput = 'build/app'
    QaApplicationOutput = 'build/qa-app'
    DesktopTestOutput = 'build/desktop-tests'
    ResultsDirectory = 'qa'
    PayloadReadyTimeoutSeconds = 10
    PayloadReadyQuietMilliseconds = 500
    PayloadReadyPollMilliseconds = 100
    InstallerOutput = 'installer-output'
    WixDirectory = 'tools/wix'
    WixVersion = '3.14.1'
    WixArchive = 'tools/wix314-binaries.zip'
    WixDownloadUrl = 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip'
    WixSha256 = '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'
    MsiBuildOutput = 'build/msi/'
    QaMsiBuildOutput = 'build/msi-qa/'
    DesktopChecks = @(
        @{ Flag = '--self-test'; Source = 'self-test-result.txt'; Destination = 'installed-app-tests.txt'; Name = 'basic' }
        @{ Flag = '--tray-self-test'; Source = 'tray-self-test-result.txt'; Destination = 'installed-tray-tests.txt'; Name = 'tray' }
        @{ Flag = '--follow-self-test'; Source = 'follow-self-test-result.txt'; Destination = 'installed-follow-tests.txt'; Name = 'follow' }
        @{ Flag = '--shortcut-self-test'; Source = 'shortcut-self-test-result.txt'; Destination = 'installed-shortcut-tests.txt'; Name = 'shortcuts' }
    )
}
