# HubWarden

Free and open-source maintenance tool for **Windows 11**, with a clean, modern interface.

| Tab | What it does | Status |
| --- | --- | --- |
| Registry | Finds obsolete registry keys left by uninstalled software | Sprint 5 |
| Disk usage | Shows which folders take the most space (treemap) | Sprint 2 |
| Drivers | Lists outdated drivers and updates them from official sources (Windows Update) | Sprint 3 |
| Vulnerabilities | Matches installed software against published CVEs (NVD, CVE.org, CISA KEV) | Sprint 4 |

HubWarden never runs in the background: scans are started by you, or scheduled with the Windows Task Scheduler.
A System Restore point is created before any change to your system.

## Install

Download `HubWarden-Setup-x.y.z-x64.exe` from the [Releases](../../releases) page.
Check its SHA-256 against `SHA256SUMS.txt`.
Setup proposes `C:\Program Files\HubWarden` (recommended). You can choose another folder on a local drive; Setup then
restricts its permissions so that only administrators can change the files.

## Build from source

Requirements: Windows 11, [.NET 10 SDK](https://dotnet.microsoft.com/download), Visual Studio 2026 with the
"Windows application development" workload (for the WinUI app and the native helper).

```powershell
dotnet test --project tests/HubWarden.Tests
./build/publish.ps1 -Arch x64      # output: artifacts/publish/x64
```

## Security

The interface always runs with standard user rights. Actions that need administrator rights go through a small
helper (`HubWarden.Elevated.exe`) that accepts only a fixed list of commands. See [SECURITY.md](SECURITY.md) to report a vulnerability.

## Code signing policy

Pre-releases (0.x) are **not code-signed yet**: Windows SmartScreen may warn you. Check the installer against `SHA256SUMS.txt`.
We plan to apply for free code signing from [SignPath Foundation](https://signpath.org/) with version 1.0. Once accepted,
signed releases will follow the policy below.

Only binaries built by the [Release workflow](.github/workflows/release.yml) from this repository's source code are signed.
Every signing request is approved manually by an approver.

Team roles:

- Committers and reviewers: [Abriel-FR](https://github.com/Abriel-FR)
- Approvers: [Abriel-FR](https://github.com/Abriel-FR)

Every change, including AI-assisted ones, goes through a pull request reviewed by a committer before it is merged.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user.
When you start an update of public data (vulnerability lists, driver updates, new HubWarden version), HubWarden only
*downloads* public files: it never sends your installed software, drivers, files, paths or any identifier.
No telemetry, no account, no analytics. Details: [PRIVACY.md](PRIVACY.md).

## License

[GNU GPL v3.0 or later](LICENSE).
