<p align="center">
  <img src="docs/logo/hubwarden-512.png" alt="HubWarden logo" width="128" height="128">
</p>

<h1 align="center">HubWarden</h1>

<p align="center">
  <strong>The health center of your Windows 11 PC. 100% local.</strong><br>
  Disk usage, drivers and known security flaws in one clean app, without sending anything about you anywhere.
</p>

<p align="center">
  <a href="../../releases"><img alt="Latest release" src="https://img.shields.io/github/v/release/Abriel-FR/HubWarden?include_prereleases&label=release"></a>
  <a href="../../actions/workflows/ci.yml"><img alt="CI" src="https://img.shields.io/github/actions/workflow/status/Abriel-FR/HubWarden/ci.yml?branch=main&label=build"></a>
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-blue"></a>
  <img alt="Windows 11" src="https://img.shields.io/badge/Windows-11-0078D4">
  <img alt="No telemetry" src="https://img.shields.io/badge/telemetry-none-3DDC97">
</p>

> **Pre-release (0.x).** HubWarden is under active development. Version 1.0 is planned for spring 2027.

<p align="center">
  <img src="docs/screenshots/vulnerabilities.png" alt="HubWarden Vulnerabilities tab: installed programs with known flaws, severity and the version that fixes them" width="900"><br>
  <sub>Design mockup with sample data.</sub>
</p>

---

## Why HubWarden?

- **Nothing leaves your PC.** No telemetry, no analytics, no account, no online AI. HubWarden only *downloads* public
  data (vulnerability lists, Windows Update offers) and compares it with your PC **locally**.
  It never sends the name of a program, a driver, a file or a path. [Read the privacy policy](PRIVACY.md).
- **Safe by design.** The app always runs with standard user rights. Admin actions go through a tiny helper that only
  knows a fixed list of commands, and a **System Restore point** is created before any change.
- **No background process.** Nothing runs when you don't use it: no service, no tray icon, no "always on" scanner.
- **Precise, not alarming.** Security alerts focus on flaws that really affect programs you have, with the version
  that fixes them. False positives are hunted down: precision over volume.
- **Free and open source** (GPL-3.0). Every line can be read and checked.

## Features

> Images below are **design mockups with sample data**. Screenshots of the real app will replace them before 1.0.

### 💽 Disk usage

See at a glance what takes up space, in the spirit of WizTree / WinDirStat.

<img src="docs/screenshots/disk.png" alt="Disk tab: folder tree and treemap colored by file type" width="800">

- Scan a whole drive or a single folder (a full `C:` of ~300 GB is scanned in about a minute, without admin rights).
- Sortable folder tree that expands on demand, with size, share of the parent, file count and last change.
- **Treemap** colored by file type (videos, images, archives, programs...). Hover to see a path, click to find it in the tree.
- Right-click: open in Explorer, copy the path, send to the **Recycle Bin** (never a permanent delete; system and
  program folders are protected).
- **Duplicate files finder**: compares sizes, then content hashes, and lets you recycle the extra copies.

### 🔌 Drivers

<img src="docs/screenshots/drivers.png" alt="Drivers tab: list of drivers with updates offered by Windows Update" width="800">

- Lists every device and its driver: publisher, version, date, INF file, hardware ID, device status.
- Summary cards: drivers installed, devices with a problem, updates available, old drivers (over 5 years without update).
- **Check for updates through Windows Update**, the official source, exactly like *Settings > Windows Update*.
- Install the updates you choose, after a restore point, with a single UAC prompt.
- For old drivers Windows Update no longer covers: a link to the maker's official site.

### 🛡️ Vulnerabilities (CVE)

HubWarden's signature feature: know whether a program you have installed has a **known security flaw**, and how to fix it.

- Lists installed programs (for all users and the current user).
- Downloads the full public feeds from **NVD** and the list of flaws **actively exploited** in the wild (**CISA KEV**),
  checks their SHA-256, and stores them in a local database. Matching happens on your PC.
- Separates **sure flaws** (your exact version is affected) from **possible matches to check**, and explains *why*
  each program matched.
- Shows the severity, whether the flaw is exploited in the wild, and the **version that fixes it**.
- **Update with winget** in one click (official winget source only, restore point first).
- **"Not relevant for me"**: hide an alert you have reviewed (kept locally, can be undone).

### 🧹 Registry (coming in sprint 5)

A **security clean-up** rather than a cosmetic one: find leftovers that widen the attack surface, such as startup entries,
services, drivers, COM objects or shell extensions pointing to programs that no longer exist. Every change is previewed,
backed up and reversible.

### 🏠 Home dashboard (coming in sprint 5)

A global **health score out of 100**, the state of your drives, and a summary of each tab.

<img src="docs/screenshots/home-light.png" alt="Home dashboard in light theme: health score, PC summary and one card per tab" width="800">

### Also included

- Light and dark themes that follow your Windows setting.
- Local activity journal (`%LOCALAPPDATA%\HubWarden\logs`, 7 days): what ran and how long it took, without file or
  program names.
- Installer that lets you choose the install folder and locks its permissions when you leave *Program Files*.

## Roadmap

| Sprint | Content | Status |
| --- | --- | --- |
| 1 | Foundation: app shell, UAC helper, restore points, installer, CI | ✅ Done |
| 2 | Disk usage tab | ✅ Done |
| 3 | Drivers tab | ✅ Done |
| 4 | Vulnerabilities tab | ✅ Done |
| 5 | Registry tab + home dashboard with health score | 🔜 Next |
| 6 | Polish, settings (offline mode, list of contacted domains), version 1.0 | Planned |

Ideas after 1.0: temporary files clean-up, startup programs, drive health (SMART), exportable health report,
assisted tidying of personal files, French interface.

## Install

1. Download `HubWarden-Setup-x.y.z-x64.exe` from the [Releases](../../releases) page.
2. Check its SHA-256 against `SHA256SUMS.txt` (PowerShell: `Get-FileHash .\HubWarden-Setup-*.exe`).
3. Run the installer. It proposes `C:\Program Files\HubWarden` (recommended). You can choose another folder on a local
   drive; Setup then restricts its permissions so that only administrators can change the files.

Requires Windows 11 (x64).

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user.
When you start an update of public data (vulnerability lists, driver updates, new HubWarden version), HubWarden only
*downloads* public files: it never sends your installed software, drivers, files, paths or any identifier.
No telemetry, no account, no analytics. Details: [PRIVACY.md](PRIVACY.md).

## Security

The interface always runs with standard user rights. Actions that need administrator rights go through a small
NativeAOT helper (`HubWarden.Elevated.exe`) that accepts only a fixed list of commands and returns exit codes only.
The code is checked by CodeQL, dependencies by Dependabot and NuGet audit, and GitHub Actions are pinned by SHA.

Found a vulnerability? Please report it privately: see [SECURITY.md](SECURITY.md).

## Build from source

Requirements: Windows 11, [.NET 10 SDK](https://dotnet.microsoft.com/download), Visual Studio 2026 with the
"Windows application development" workload (for the WinUI app and the native helper).

```powershell
dotnet test --project tests/HubWarden.Tests
./build/publish.ps1 -Arch x64      # output: artifacts/publish/x64
```

Tech stack: C# / .NET 10, WinUI 3, MVVM (CommunityToolkit.Mvvm), SQLite, Inno Setup, GitHub Actions.
One project per tab (`src/HubWarden.Modules.*`), tests with xUnit v3 (they also run on Linux).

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

## License

[GNU GPL v3.0 or later](LICENSE). HubWarden is not affiliated with Microsoft, NIST or CISA.
