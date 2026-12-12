# Bitsweep

Free and open-source maintenance tool for **Windows 11**, with a clean, modern interface.

| Tab | What it does | Status |
| --- | --- | --- |
| Registry | Finds obsolete registry keys left by uninstalled software | Sprint 5 |
| Disk usage | Shows which folders take the most space (treemap) | Sprint 2 |
| Drivers | Lists outdated drivers and updates them from official sources (Windows Update) | Sprint 3 |
| Vulnerabilities | Matches installed software against published CVEs (NVD, CVE.org, CISA KEV) | Sprint 4 |

Bitsweep never runs in the background: scans are started by you, or scheduled with the Windows Task Scheduler.
A System Restore point is created before any change to your system.

## Install

Download `Bitsweep-Setup-x.y.z-x64.exe` from the [Releases](../../releases) page.
Check its SHA-256 against `SHA256SUMS.txt`.

## Build from source

Requirements: Windows 11, [.NET 10 SDK](https://dotnet.microsoft.com/download), Visual Studio 2026 with the
"Windows application development" workload (for the WinUI app and the native helper).

```powershell
dotnet test --project tests/Bitsweep.Tests
./build/publish.ps1 -Arch x64      # output: artifacts/publish/x64
```

## Security

The interface always runs with standard user rights. Actions that need administrator rights go through a small
helper (`Bitsweep.Elevated.exe`) that accepts only a fixed list of commands. See [SECURITY.md](SECURITY.md) to report a vulnerability.

## License

[GNU GPL v3.0 or later](LICENSE).
