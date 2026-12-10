# Application text — submitted 2026-12-10, awaiting reply

The maintainer submitted the application; the form displayed its submission confirmation. No approval, sponsorship or trusted signature is claimed.

Project: Runownia Launcher
Maintainer: https://github.com/mmalmon
License: MIT (launcher source only)
Website/download: https://runownia.master-homelab.pl/download
Repository: https://github.com/mmalmon/runownia-launcher
Successful Windows CI build: https://github.com/mmalmon/runownia-launcher/actions/runs/47406030124
Code signing policy: https://github.com/mmalmon/runownia-launcher/blob/main/CODE_SIGNING.md
Privacy: https://github.com/mmalmon/runownia-launcher/blob/main/PRIVACY.md

We request review for free signing of our original Windows launcher executable. It verifies RSA-signed release metadata and SHA-256 archives, downloads a separately hosted MU Online client, installs it in local version directories and launches its main.exe. The game client/assets are not included in this repository or in the requested signing artifact. Please confirm whether this downloader use case and its external payload are eligible under your policy. We do not claim that signing the launcher signs the downloaded client.

The project is new and currently has an unsigned beta. Updater integration tests passed in Mono; Windows GUI acceptance is pending due to the maintainer machine's Device Guard policy. We understand that verifiable reputation, source-controlled builds, MFA and manual approval of each signing request are required, and that acceptance is discretionary.

Completed: public repository, MIT license, unsigned Windows CI build and signature/path-guard tests, GitHub MFA confirmed by the maintainer, build actions pinned to commit SHAs. Interactive Windows GUI acceptance remains pending.

Before signing enrollment: create/configure the SignPath account and MFA, provide any external-payload provenance requested by the Foundation, and configure manually approved signing of CI artifacts after acceptance. This application draft has not been submitted.
