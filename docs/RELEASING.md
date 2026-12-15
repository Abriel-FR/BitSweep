# Releasing

1. Update `VersionPrefix` in `Directory.Build.props`.
2. Tag and push: `git tag v0.2.0 && git push origin v0.2.0`.
3. The **Release** workflow builds, signs and creates a **draft** release. Review it, then publish.

## Code signing (SignPath Foundation)

Signing is skipped until these exist in the repository settings:

- Variable `SIGNPATH_ORGANIZATION_ID` (Settings → Secrets and variables → Actions → Variables)
- Secret `SIGNPATH_API_TOKEN`

SignPath project: slug `bitsweep`, signing policy `release-signing`, two artifact configurations:

- `binaries`: zip of the publish folder, sign `Bitsweep.exe`, `Bitsweep.Elevated.exe` and `Bitsweep*.dll` (Authenticode).
- `installer`: zip containing `Bitsweep-Setup-*.exe` (Authenticode).

Apply at https://signpath.org/apply once the repository is public and has a first release.
