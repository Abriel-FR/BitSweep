using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Modules.Cve;
using HubWarden.Modules.Cve.Data;

namespace HubWarden.Presentation.Cve;

/// <summary>One installed program in the "Vulnerabilities" list, with its known flaws if any.</summary>
public sealed class SoftwareRowViewModel(InstalledSoftware software, SoftwareMatch? match = null, int dismissedCount = 0) : ObservableObject
{
    /// <summary>Flaws the user marked "Not relevant for me" (C-07); not in <see cref="Match"/>.</summary>
    public int DismissedCount { get; } = dismissedCount;

    public bool HasDismissed => DismissedCount > 0;

    public string DismissedText => DismissedCount == 1
        ? "You marked 1 flaw as not relevant for this program."
        : $"You marked {DismissedCount} flaws as not relevant for this program.";

    public InstalledSoftware Software { get; } = software ?? throw new ArgumentNullException(nameof(software));

    public SoftwareMatch? Match { get; } = match;

    public string Name => Software.Name;

    public string Publisher => Software.Publisher.Length > 0 ? Software.Publisher : "Unknown publisher";

    public string Version => Software.Version.Length > 0 ? Software.Version : "Unknown version";

    public string InstalledOn => Software.InstallDate?.ToString("d", CultureInfo.CurrentCulture) ?? "Unknown";

    public string ScopeText => Software.Scope == InstallScope.Machine ? "All users" : "Current user only";

    /// <summary>Second line of the row: publisher · version · install date.</summary>
    public string Meta => string.Join(
        " · ",
        new[] { Software.Publisher, Software.Version, Software.InstallDate?.ToString("d", CultureInfo.CurrentCulture) }
            .Where(s => !string.IsNullOrEmpty(s)));

    /// <summary>Any match, sure or to check: the detail panel and winget apply.</summary>
    public bool IsVulnerable => Match is not null;

    /// <summary>Well-known program (High confidence): counted as a flaw.</summary>
    public bool IsConfirmed => Match is { Confidence: MatchConfidence.High };

    /// <summary>Name-based guess (Medium confidence): shown as "to check", never counted as a flaw.</summary>
    public bool NeedsCheck => Match is { Confidence: MatchConfidence.Medium };

    /// <summary>Only sure matches raise the "actively exploited" alarm.</summary>
    public bool IsKnownExploited => IsConfirmed && Match!.IsKnownExploited;

    public int CveCount => Match?.Cves.Count ?? 0;

    public string StatusText => Match switch
    {
        null when DismissedCount > 0 => "Dismissed by you",
        null => "No known flaw",
        { Confidence: MatchConfidence.Medium } => CveCount == 1 ? "To check: 1 possible flaw" : $"To check: {CveCount} possible flaws",
        { IsKnownExploited: true } => "Actively exploited",
        { Cves.Count: 1 } => "1 known flaw",
        _ => $"{CveCount} known flaws",
    };

    /// <summary>Colour family of the status pill (docs/design.md).</summary>
    public string StatusKind => Match switch
    {
        null when DismissedCount > 0 => "Neutral",
        null => "Good",
        { Confidence: MatchConfidence.Medium } => "Neutral",
        { IsKnownExploited: true } => "Critical",
        _ => "Warning",
    };

    public string ConfidenceText => Match?.Confidence switch
    {
        MatchConfidence.High => "High: well-known program, exact product name.",
        MatchConfidence.Medium => "To check: the name and publisher look like the product in these flaws, but HubWarden cannot be sure it is the same program. Compare your version with each flaw below before acting.",
        _ => string.Empty,
    };

    /// <summary>Recommended action (C-04).</summary>
    public string FixText => Match?.FixedVersion is { } fixedIn
        ? $"Update to version {fixedIn} or later."
        : "Update to the latest version. If none fixes these flaws yet, check the publisher's advice.";

    public IReadOnlyList<CveItemViewModel> Cves { get; } = match?.Cves.Select(c => new CveItemViewModel(c, match.RangeOf(c.Id), software.Version)).ToList() ?? [];

    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Software.Publisher.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Cves.Any(c => c.Id.Contains(search, StringComparison.OrdinalIgnoreCase));
}

/// <summary>One CVE in the detail panel.</summary>
public sealed class CveItemViewModel(CveSummary cve, AffectedRange? range = null, string installedVersion = "")
{
    public CveSummary Cve { get; } = cve ?? throw new ArgumentNullException(nameof(cve));

    /// <summary>Why it matched: "Affects versions before 1.145.3 · yours: 1.143.0".</summary>
    public string WhyText => range is null
        ? string.Empty
        : $"Affects {VulnerabilityMatcher.Describe(range)} · yours: {(installedVersion.Length > 0 ? installedVersion : "unknown")}";

    public bool HasWhy => WhyText.Length > 0;

    public string Id => Cve.Id;

    public string ScoreText => Cve.Score is { } score
        ? string.Create(CultureInfo.CurrentCulture, $"{score:0.0} {Cve.Severity}")
        : "Not scored yet";

    public string Summary => Cve.Summary;

    public string PublishedText => $"Published {Cve.Published.ToString("d", CultureInfo.CurrentCulture)}";

    public bool IsKnownExploited => Cve.IsKnownExploited;

    public string ExploitedText => Cve.IsRansomware ? "Actively exploited, used by ransomware" : "Actively exploited";

    /// <summary>Public NVD page, opened only when the user clicks it.</summary>
    public Uri Url => new($"https://nvd.nist.gov/vuln/detail/{Uri.EscapeDataString(Cve.Id)}");
}
