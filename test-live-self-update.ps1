# Isolated end-to-end check of the public, signed channel. No game is started.
$ErrorActionPreference = 'Stop'
$target = Join-Path $env:RUNNER_TEMP ('Runownia-live-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $target | Out-Null
foreach ($file in @('Launcher.cs','SelfUpdate.cs','SelfUpdateTests.cs','Tests.cs','public-key.xml','build.cjs','AssemblyInfo.cs')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $target $file)
}
$info = Join-Path $target 'AssemblyInfo.cs'
[IO.File]::WriteAllText($info, ([IO.File]::ReadAllText($info).Replace('1.2.0.0','1.1.99.0')))
& node (Join-Path $target 'build.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Probe build failed' }
$exe = Join-Path $target 'RunowniaLauncher.exe'
$previousHash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
$stateDir = Join-Path $target '.runownia'
New-Item -ItemType Directory -Path $stateDir | Out-Null
$marker = Join-Path $stateDir 'preserve-player-data.txt'
[IO.File]::WriteAllText($marker, 'preserve-this-data')
$envelope = Invoke-RestMethod 'https://runownia.master-homelab.pl/downloads/launcher/self/current.json'
$release = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($envelope.payload)) | ConvertFrom-Json
if ($release.version -ne '1.2.0.0') { throw 'Live test expects release 1.2.0.0; review before changing the test' }
# Real launcher verifies the signature itself, downloads the EXE, starts its helper and exits.
$old = Start-Process -FilePath $exe -WorkingDirectory $target -PassThru
if (!$old.WaitForExit(90000)) { throw 'Original launcher did not hand off to updater' }
$new = $null
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    $liveCandidates = @(Get-Process -Name RunowniaLauncher -ErrorAction SilentlyContinue | Where-Object { !$_.HasExited -and $_.Path -eq $exe })
    if ($liveCandidates.Count -eq 1 -and $liveCandidates[0].Id -ne $old.Id) { $new = $liveCandidates[0]; break }
    Start-Sleep -Milliseconds 500
}
if ($null -eq $new) { throw 'Updated launcher did not restart' }
$failed = Join-Path $stateDir ('launcher-updates\failed-' + $release.sha256 + '.txt')
for ($attempt = 0; $attempt -lt 40 -and (Test-Path -LiteralPath $failed); $attempt++) { Start-Sleep -Milliseconds 250 }
if (Test-Path -LiteralPath $failed) { throw 'Helper did not receive GUI readiness acknowledgement' }
if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne $release.sha256) { throw 'Installed EXE hash mismatch' }
if ((Get-FileHash -LiteralPath (Join-Path $target 'RunowniaLauncher.previous.exe') -Algorithm SHA256).Hash -ne $previousHash) { throw 'Previous EXE not preserved' }
if ([IO.File]::ReadAllText($marker) -ne 'preserve-this-data') { throw 'Player data changed' }
$new.CloseMainWindow() | Out-Null
if (!$new.WaitForExit(10000)) { throw 'Updated GUI did not close cleanly' }
Write-Output 'LIVE SIGNED DOWNLOAD / HELPER HANDOFF / ATOMIC REPLACE / GUI RESTART / DATA PRESERVATION PASS'
