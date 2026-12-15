# Security policy

## Reporting a vulnerability

Please **do not open a public issue**. Use GitHub's private reporting instead:
**Security** tab → **Report a vulnerability**.
We aim to answer within 7 days.

## Supported versions

Only the latest release receives security fixes.

## Design rules

- The UI never runs elevated. Admin work goes through `Hubwarden.Elevated.exe`, which only accepts the commands listed in `src/Hubwarden.Core/Elevation/ElevatedCommand.cs`, validates every argument, and loads system DLLs from System32 only.
- The app is installed in Program Files, so only administrators can replace its files.
- Everything stays on the PC: no telemetry, no crash reporting, no data about the PC is sent anywhere. Public feeds (CVE lists) are downloaded whole and matched locally.
- No plugin loading, no background process.
- Data sources are official only (Windows Update, NVD, CVE.org, CISA KEV), over HTTPS.
- Releases are built by GitHub Actions and signed through the SignPath Foundation.
