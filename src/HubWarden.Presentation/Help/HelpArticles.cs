using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Presentation.Updates;

namespace HubWarden.Presentation.Help;

/// <summary>A highlighted box in an article. Good = what HubWarden does, otherwise what it never does.</summary>
public sealed record HelpCallout(string Title, string Text, bool IsGood);

/// <summary>One built-in help article. Shipped inside the app: Help works offline and loads nothing.</summary>
public sealed record HelpArticle(string Title, IReadOnlyList<string> Paragraphs, IReadOnlyList<HelpCallout> Callouts)
{
    public bool HasCallouts => Callouts.Count > 0;
}

/// <summary>The Help page (ST-04): article list on the left, the chosen article on the right.</summary>
public sealed class HelpViewModel : ObservableObject
{
    private HelpArticle _selected;

    public HelpViewModel()
    {
        _selected = Articles[0];
    }

    public static IReadOnlyList<HelpArticle> Articles { get; } =
    [
        new(
            "Getting started",
            [
                "HubWarden checks the health of this PC in four places: Disk (what takes up space), Drivers (updates offered by Windows Update), Vulnerabilities (known flaws in your programs) and Registry (leftover references that could be abused).",
                "Home sums it up with a health score and the three most useful actions. Open a tab and choose Scan or Check to look again. Nothing runs in the background: HubWarden only works while it is open and when you ask.",
                "Every change to Windows (driver, registry, program update) starts with a restore point, and HubWarden asks for administrator permission only for that change.",
            ],
            []),
        new(
            "What the health score means",
            [
                "The score out of 100 starts full and loses points only for findings HubWarden is sure about. Items marked \"To check\" never cost points.",
                "Windows security weighs the most: no active antivirus costs 20 points, firewall off 10, User Account Control off 10, Windows Update off 5, Secure Boot off 4. A warning costs half.",
                "Each area has a ceiling, so one problem cannot hide all the others. Results older than 14 days are marked \"to refresh\" instead of being counted, and no vulnerability database means nothing is assumed. Choose the score on Home to see the detail of the calculation.",
            ],
            []),
        new(
            "Is it safe to clean?",
            [
                "Files you delete from the Disk tab go to the Recycle Bin, never straight to deletion. Drives without a Recycle Bin are refused, and Windows asks before any permanent deletion.",
                "In the Registry tab, only safe orphans are ticked by default. Services, drivers and persistence entries are never ticked for you: read \"Why it matters\" first. Before anything is removed, HubWarden creates a restore point, then saves the entries in a .reg backup.",
                "If a restore point cannot be created, HubWarden stops and changes nothing.",
            ],
            []),
        new(
            "What goes on the network?",
            [
                "Nothing about you or your PC. HubWarden downloads whole public lists and compares them with your programs on this PC. Your list of programs, drivers and files never leaves it.",
                "HubWarden refuses any site outside its list (Settings > Privacy and network), and writes every download in a log you can open there.",
            ],
            [
                new("Downloaded", "NVD and CISA flaw lists · new HubWarden version and its installer, only when you choose Check now · driver updates through Windows Update", true),
                new("Never sent", "Installed programs · drivers · file names · PC name or ID · usage statistics", false),
                new("Want zero traffic?", "Turn on Offline mode in Settings. Scans still work with the last data downloaded.", true),
            ]),
        new(
            "Restore points and backups",
            [
                "A restore point is a snapshot of Windows system files and settings. HubWarden creates one before every change. Windows keeps at most one automatic point per 24 hours, so a recent one may be reused.",
                "If System Protection is off for drive C:, no restore point can be made and HubWarden refuses to change anything. Turn it on in Windows: Start > \"Create a restore point\" > Configure.",
                "Registry clean-ups are also saved as .reg backups, readable only by administrators. Restore one from the Registry tab. To undo everything, use Windows System Restore and pick the point named after HubWarden.",
            ],
            []),
        new(
            "Drivers and Windows Update",
            [
                "A driver is listed as outdated only when Windows Update offers a newer one for your hardware. The lookup is done by Windows itself: HubWarden sends nothing.",
                "Old drivers with no update from Windows are marked \"Old\" with a link to the maker's support site. HubWarden never downloads drivers from other sources.",
                "Installing creates a restore point first. If a new driver misbehaves, choose Roll back to return to the previous one.",
            ],
            []),
        new(
            "Vulnerabilities (CVE) explained",
            [
                "A CVE is a publicly known security flaw. HubWarden downloads the public lists (NVD, and CISA for flaws actively exploited) and matches them with the programs and versions installed here.",
                "\"Exploited\" means attackers are using the flaw right now: update those programs first. Matches HubWarden is not sure about are shown as \"To check\" rather than as alerts, because a false alarm is worse than useless.",
                "Update runs winget, the Windows package manager, which downloads the new version from the publisher. If a flaw does not apply to you, mark it \"Not relevant for me\": it stays hidden on this PC only.",
            ],
            []),
        new(
            "Registry: why orphans matter",
            [
                "When a program is removed badly, it can leave entries that still point to files that no longer exist: at startup, in services, in Explorer menus or in COM.",
                "This is not about speed. An orphan entry pointing to a folder anyone can write to can be hijacked: another program drops a file there and Windows runs it. These are shown as \"Hijackable\" and come first.",
                "Entries Windows protects are never shown, because HubWarden could not remove them anyway.",
            ],
            []),
        new(
            "Troubleshooting",
            [
                "Nothing happens after an action that needs administrator rights: the Windows permission prompt may be behind the window, or was declined. Try again and choose Yes.",
                "The vulnerability check fails: check your connection, turn Offline mode off, or reset the databases in Settings. The last database stays usable meanwhile.",
                "Something else is wrong: logs are in Settings > About > Logs, on this PC only. You can attach the relevant lines when you report a problem on GitHub, after reading them.",
            ],
            []),
    ];

    public HelpArticle Selected
    {
        get => _selected;
        set => SetProperty(ref _selected, value ?? Articles[0]);
    }

    public static Uri ProjectPage => SettingsViewModel.ProjectPage;

    public static Uri ReleaseNotesPage => SettingsViewModel.ReleaseNotesPage;

    /// <summary>Opens GitHub's form in the browser. Nothing is filled in or sent by HubWarden.</summary>
    public static Uri ReportProblemPage => new($"https://github.com/{AppUpdate.Repository}/issues/new");
}
