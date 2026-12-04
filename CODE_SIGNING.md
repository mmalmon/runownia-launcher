# Code signing policy

Status: preparation for an application to SignPath Foundation. Not accepted, not configured and no SignPath-signed release yet.

Requested scope: only RunowniaLauncher.exe, built from this repository's launcher source. Game binaries and assets are excluded from the requested signing scope. The launcher does download and execute a separately hosted client; this must be disclosed for review and may affect eligibility.

Project maintainer, committer, reviewer and intended signing approver: [mmalmon](https://github.com/mmalmon). This is currently a single-maintainer project; there is no claim of independent two-person review.

- All maintainers must enable MFA on GitHub and SignPath before enrollment. The maintainer confirmed GitHub MFA on 2026-12-04; SignPath account/MFA remains to be configured.
- Release artifacts must be built from an identified source commit by an auditable build, with fixed product name and version metadata.
- Signing must require manual approval for every release. No automatic production signing is configured.
- Review code, build scripts, dependency changes and update-verification public-key changes before approving a release.
- Never upload the private update-signing key or reuse it as an Authenticode certificate.
- A signature verifies publisher/build provenance; it does not guarantee SmartScreen reputation or override enterprise Device Guard policies.

If the project is accepted, add the required attribution “Free code signing provided by SignPath.io, certificate by SignPath Foundation” with links to https://signpath.io and https://signpath.org and update this status. It is intentionally not presented as an existing sponsorship.

[Privacy policy](PRIVACY.md) · [SignPath conditions](https://signpath.org/terms)
