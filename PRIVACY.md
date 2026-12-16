# Privacy policy

HubWarden works **entirely on your computer**. It has no telemetry, no analytics, no crash reporting, no account and no online AI.

## What HubWarden sends over the network

Nothing about you or your PC. This program will not transfer any information to other networked systems unless
specifically requested by the user.

Network access happens only when you ask for it (button or scheduled task that you created), and only to
**download public data**, which is then compared with your PC locally:

| Purpose | Source | What is downloaded |
| --- | --- | --- |
| Vulnerabilities (planned, sprint 4) | NVD, CVE.org, CISA KEV | Full public data sets, never a query about a product you have |
| Driver updates ("Check for updates" in the Drivers tab) | Windows Update, through Windows itself | Driver offers. The request is made by the Windows Update Agent built into Windows, exactly as in Settings > Windows Update (Windows sends the hardware IDs it needs to find matching drivers). HubWarden adds nothing to it. |
| New HubWarden version (planned) | GitHub Releases of this repository | Public release information |

Like any download, these servers see a standard web request (your IP address and a generic user agent).
Their own privacy policies apply to that request. HubWarden adds no identifier, no list of software, drivers, files or paths.

An offline mode and the full list of contacted domains will be available in Settings.

## What stays on your computer

Scan results, settings and logs are stored only in `%LOCALAPPDATA%\HubWarden`. Uninstalling HubWarden removes the program;
you can delete that folder to remove all its data.

## Changes to your system

HubWarden only changes your system when you confirm an action, and creates a System Restore point first.
