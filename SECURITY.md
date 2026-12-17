# Security policy

## Reporting a vulnerability

Please **do not open a public issue**. Use GitHub's private reporting instead:
**Security** tab → **Report a vulnerability**.
We aim to answer within 7 days.

## Supported versions

Only the latest release receives security fixes.

## Design rules

- The UI never runs elevated. Admin work goes through `HubWarden.Elevated.exe`, which only accepts the commands listed in `src/HubWarden.Core/Elevation/ElevatedCommand.cs`, validates every argument, and loads system DLLs from System32 only.
- The app is installed per machine, in Program Files by default, so only administrators can replace its files. If another folder is chosen, Setup refuses network/removable drives, drive roots, user profiles, Windows and ProgramData, refuses non-empty folders, and locks the folder (owner Administrators, inheritance removed, standard users read and execute only) before copying any file.
- Everything stays on the PC: no telemetry, no crash reporting, no data about the PC is sent anywhere. Public feeds (CVE lists) are downloaded whole and matched locally.
- No plugin loading, no background process.
- Data sources are official only (Windows Update, NVD, CVE.org, CISA KEV), over HTTPS.
- Releases are built by GitHub Actions from a tag of this repository and published with SHA-256 checksums.
  They are not code-signed yet: see the [code signing policy](README.md#code-signing-policy).

Every promise and where it is enforced in the code: [docs/TRANSPARENCY.md](docs/TRANSPARENCY.md).
