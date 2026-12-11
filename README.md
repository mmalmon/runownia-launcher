# Runownia Launcher

Open-source Windows x64 launcher and package updater for Runownia. MIT-licensed launcher source only; this repository does not include or license the MU Online game client, server, artwork or third-party game assets.

Features: RSA/SHA-256 verification of release manifests and per-file indexes, SHA-256 verification of every managed file, resumable downloads, side-by-side installation, repair, rollback, preservation of Config.ini, game startup and login-server reachability indicator. First installation uses the complete ZIP; subsequent updates reuse verified local files and download only changed or missing files. Config.ini is user-owned and excluded from integrity repair.

Website and existing unsigned beta: https://runownia.master-homelab.pl/download

Version 1.2 adds automatic launcher EXE updates on startup and a manual retry button. A helper copied from the installed launcher waits for it to exit, verifies the signed release again, atomically replaces the EXE while keeping `RunowniaLauncher.previous.exe`, then waits for the new window's readiness acknowledgement. Failed startup restores and restarts the previous EXE; an unresponsive running process is not killed. The original 1.0/1.1 launcher must be upgraded manually once. See [self-update protocol](SELF-UPDATE.md).

Public source: https://github.com/mmalmon/runownia-launcher

Windows build and signature/path-guard tests passed in [GitHub Actions](https://github.com/mmalmon/runownia-launcher/actions/runs/47406030124). This validates the console tests on Windows, not the interactive GUI or game startup.

## Build and tests

On Windows x64 with .NET Framework 4.8 and Node.js:

```text
node build.cjs
LauncherTests.exe
LauncherTests.exe --install smoke
SelfUpdateTests.exe
```

The integration test downloads the live client package and creates disposable installations inside `smoke`; allow several GB of disk space. It does not launch the game. It requires network access. The initial beta passed updater integration tests under Mono; Windows execution on the maintainer's machine was blocked by Device Guard. Native Windows GUI and game-start acceptance remain pending. A code-signing application has not yet been accepted.

The public update-verification key is intentionally included. No private signing keys, credentials, player data or infrastructure backups belong in this repository. Build output is unsigned until a signing provider approves and signs it. Assembly metadata alone does not establish a trusted publisher.

## Install and uninstall

Extract the launcher to a writable folder and run RunowniaLauncher.exe. The launcher writes client versions and cached downloads into `.runownia` next to itself. For first-install settings import, place your Config.ini next to the launcher. Close the game before installing updates.

To upgrade from launcher 1.0, close both launcher and game and replace the launcher EXE in the same folder, keeping `.runownia`. Version 1.1 requires a signed `releases/{sequence}/files.json` and `files.sig` for each published client release. The index binds to the signed archive SHA-256 and sequence and lists each relative path, byte length and SHA-256. Changed files are served at `blobs/{sha256}`. Publish immutable blobs and index before advancing the release manifest. Old launchers still use the unchanged ZIP format. This is per-file updating, not binary patching or automatic self-update of the launcher.

To uninstall: close the game and launcher, save Config.ini if wanted, then delete the launcher folder and its `.runownia` subfolder. No service, registry installation or system certificate is installed by the launcher. Delete any shortcuts you created separately.

## Signing and privacy

Read the [Code signing policy](CODE_SIGNING.md) and [Privacy policy](PRIVACY.md). SignPath Foundation sponsorship is being investigated; no sponsorship or trusted signature is claimed. A signature on the launcher would not sign or endorse the separate client executable downloaded later.

The game distribution is external to this repository. Its provenance, licenses and eligibility must be evaluated separately by the signing provider; making this launcher open source does not establish eligibility of everything it downloads.
