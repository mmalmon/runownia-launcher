# Application draft — not submitted

Project: Runownia Launcher
Maintainer: https://github.com/mmalmon
License: MIT (launcher source only)
Website/download: https://runownia.master-homelab.pl/download
Repository: fill in the verified public repository URL after publication.

We request review for free signing of our original Windows launcher executable. It verifies RSA-signed release metadata and SHA-256 archives, downloads a separately hosted MU Online client, installs it in local version directories and launches its main.exe. The game client/assets are not included in this repository or in the requested signing artifact. Please confirm whether this downloader use case and its external payload are eligible under your policy. We do not claim that signing the launcher signs the downloaded client.

The project is new and currently has an unsigned beta. Updater integration tests passed in Mono; Windows GUI acceptance is pending due to the maintainer machine's Device Guard policy. We understand that verifiable reputation, source-controlled builds, MFA and manual approval of each signing request are required, and that acceptance is discretionary.

Before submission: publish the reviewed repository, confirm MFA, run a public Windows CI build, provide the release/build links, pin reviewed GitHub Actions revisions for the signing pipeline, and verify any requested external-payload provenance. Do not claim these steps are complete until checked.
