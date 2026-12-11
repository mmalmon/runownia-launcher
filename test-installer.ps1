$ErrorActionPreference = 'Stop'
$setup = Join-Path $PSScriptRoot 'artifacts\RunowniaSetup-1.2.0-beta.exe'
$target = Join-Path $env:RUNNER_TEMP ('Runownia-installer-test-' + [guid]::NewGuid().ToString('N'))
function Install-Launcher {
    $args = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', ('/DIR="' + $target + '"'))
    $p = Start-Process -FilePath $setup -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
    if ($p.ExitCode -ne 0) { throw "Installer exit $($p.ExitCode)" }
    if (!(Test-Path -LiteralPath (Join-Path $target 'RunowniaLauncher.exe'))) { throw 'Launcher missing' }
}
Install-Launcher
$data = Join-Path $target '.runownia'
New-Item -ItemType Directory -Path $data | Out-Null
$config = Join-Path $data 'keep-settings.txt'
[IO.File]::WriteAllText($config, 'player-owned-test-data')
Install-Launcher
if ([IO.File]::ReadAllText($config) -ne 'player-owned-test-data') { throw 'Upgrade changed user data' }
$p = Start-Process -FilePath (Join-Path $target 'unins000.exe') -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru -WindowStyle Hidden
if ($p.ExitCode -ne 0) { throw "Uninstaller exit $($p.ExitCode)" }
if (Test-Path -LiteralPath (Join-Path $target 'RunowniaLauncher.exe')) { throw 'Launcher not removed' }
if ([IO.File]::ReadAllText($config) -ne 'player-owned-test-data') { throw 'Uninstall removed user data' }
Write-Output 'INSTALL / REINSTALL / UNINSTALL / PRESERVE DATA PASS'
