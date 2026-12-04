# Runownia Launcher

Open-source Windows x64 launcher and package updater for Runownia. MIT-licensed launcher source only; this repository does not include or license the MU Online game client, server, artwork or third-party game assets.

Features: RSA/SHA-256 verification of release manifests, SHA-256 package verification, resumable downloads, side-by-side installation, repair, rollback, preservation of Config.ini, game startup and login-server reachability indicator. Updates currently download the complete client archive.

Website and existing unsigned beta: https://runownia.master-homelab.pl/download

Public source: https://github.com/mmalmon/runownia-launcher

Windows build and signature/path-guard tests passed in [GitHub Actions](https://github.com/mmalmon/runownia-launcher/actions/runs/47406030124). This validates the console tests on Windows, not the interactive GUI or game startup.

## Build and tests

On Windows x64 with .NET Framework 4.8 and Node.js:

```text
node build.cjs
LauncherTests.exe
LauncherTests.exe --install smoke
```

The integration test downloads the live client package and creates disposable installations inside `smoke`; allow several GB of disk space. It does not launch the game. It requires network access. The initial beta passed updater integration tests under Mono; Windows execution on the maintainer's machine was blocked by Device Guard. Native Windows GUI and game-start acceptance remain pending. A code-signing application has not yet been accepted.

The public update-verification key is intentionally included. No private signing keys, credentials, player data or infrastructure backups belong in this repository. Build output is unsigned until a signing provider approves and signs it. Assembly metadata alone does not establish a trusted publisher.

## Install and uninstall

Extract the launcher to a writable folder and run RunowniaLauncher.exe. The launcher writes client versions and cached downloads into `.runownia` next to itself. For first-install settings import, place your Config.ini next to the launcher. Close the game before installing updates.

To uninstall: close the game and launcher, save Config.ini if wanted, then delete the launcher folder and its `.runownia` subfolder. No service, registry installation or system certificate is installed by the launcher. Delete any shortcuts you created separately.

## Signing and privacy

Read the [Code signing policy](CODE_SIGNING.md) and [Privacy policy](PRIVACY.md). SignPath Foundation sponsorship is being investigated; no sponsorship or trusted signature is claimed. A signature on the launcher would not sign or endorse the separate client executable downloaded later.

The game distribution is external to this repository. Its provenance, licenses and eligibility must be evaluated separately by the signing provider; making this launcher open source does not establish eligibility of everything it downloads.
