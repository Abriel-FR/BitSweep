# Hubwarden: notes for Claude

Windows 11 maintenance app. C# / .NET 10 / WinUI 3 (unpackaged), MVVM, GPL-3.0. UI text in English.
Client and discussions are in French; code, comments and commits in English.

## Layout
- `src/Hubwarden.Core`: contracts only (net10.0). `IFeatureModule`, scan models, elevation and restore point interfaces.
- `src/Hubwarden.Modules.<Tab>`: one project per tab (Registry, Disk, Drivers, Cve). Logic only, implements `IFeatureModule`.
- `src/Hubwarden.Presentation`: view models (CommunityToolkit.Mvvm, manual properties, no WinUI types).
- `src/Hubwarden.Platform`: Windows services used by the UI (`ElevationService`, `RestorePointService`).
- `src/Hubwarden.Elevated`: NativeAOT helper run through UAC. Closed command list (`ElevatedCommand`), exit codes only.
- `src/Hubwarden.App`: WinUI shell (`MainWindow` + `NavigationView`), `Views/`. Generic `ModulePage` until a tab gets its own page.
- `tests/Hubwarden.Tests`: xUnit v3 on Microsoft.Testing.Platform, runs on Linux too.

## Rules
- LOCAL ONLY (client requirement): no telemetry, analytics, crash reporting or any data about the user's PC sent anywhere. Logs stay on disk (`%LOCALAPPDATA%\Hubwarden`).
  Downloads from official sources are allowed, but never send installed software, drivers, paths or IDs in requests:
  fetch whole public feeds (e.g. CVE/NVD/KEV data sets) and match locally. Windows Update driver lookups go through the OS (WUA).
- UI never elevated. New admin action = new `ElevatedCommand` value + handler in the helper + test in `HelperArgumentsTests`.
- Any system change: call `IRestorePointService.CreateAsync` first and stop on failure.
- No background process/service. No reflection/plugin loading: register modules in `App.xaml.cs`.
- Package versions only in `Directory.Packages.props`. Warnings are errors. NuGet audit fails on vulnerable packages.
- Pin GitHub Actions by SHA.

## Commands
- Tests (any OS): `dotnet test --project tests/Hubwarden.Tests`
- Libraries build on Linux (`EnableWindowsTargeting`); the WinUI app and AOT helper build on Windows only (CI).
- Package: `./build/publish.ps1 -Arch x64` then `ISCC installer\hubwarden.iss`.

## Working efficiently
- One sprint per thread, one PR per story. Touch only the module of the current tab plus its view.
- Read this file and the module folder; avoid scanning the whole repo.
