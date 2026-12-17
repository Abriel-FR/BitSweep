# Releasing

1. Update `VersionPrefix` in `Directory.Build.props`.
2. Tag and push: `git tag v0.2.0 && git push origin v0.2.0`.
3. The **Release** workflow builds, signs and creates a **draft** release. Review it, then publish.

## Code signing (SignPath Foundation)

Signing is skipped until these exist in the repository settings:

- Variable `SIGNPATH_ORGANIZATION_ID` (Settings → Secrets and variables → Actions → Variables)
- Secret `SIGNPATH_API_TOKEN`

SignPath project: slug `hubwarden`, signing policy `release-signing`, two artifact configurations:

- `binaries`: zip of the publish folder, sign `HubWarden.exe`, `HubWarden.Elevated.exe` and `HubWarden*.dll` (Authenticode).
- `installer`: zip containing `HubWarden-Setup-*.exe` (Authenticode).

Signing policy `release-signing`: manual approval by an approver, origin verification on (GitHub repository, `refs/tags/v*`),
and metadata restrictions: product name `HubWarden`, product version equal to the tag version.

SignPath Foundation conditions (https://signpath.org/terms), checked before applying:

- Public repository, OSI license (GPL-3.0), no proprietary component, already released (unsigned v0.1.0 is enough).
- Multi-factor authentication on GitHub and SignPath for every team member.
- "Code signing policy" and privacy statement in README (home page) and linked from every release.
- Installer has an uninstaller; system changes are confirmed and preceded by a restore point.

Apply at https://signpath.org/apply. Besides the conditions above, SignPath judges the project's reputation: independent
evidence of use (reviews, articles, community discussions, WinGet listing, downloads, stars). Stars alone are not enough.

After acceptance:

1. Create the SignPath project and policy described above; import the artifact configurations.
2. Add the variable and the secret listed at the top of this section.
3. Update the "Code signing policy" section of the README (status: signed) and the release body.
4. Next tag: the Release workflow submits both signing requests; the approver approves them in SignPath.

## WinGet

After the release is published, see [winget.md](winget.md).
