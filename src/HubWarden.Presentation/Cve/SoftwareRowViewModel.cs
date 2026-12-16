using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Modules.Cve;
using HubWarden.Modules.Cve.Data;

namespace HubWarden.Presentation.Cve;

/// <summary>One installed program in the "Vulnerabilities" list, with its known flaws if any.</summary>
public sealed class SoftwareRowViewModel(InstalledSoftware software, SoftwareMatch? match = null) : ObservableObject
{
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

    public bool IsVulnerable => Match is not null;

    public bool IsKnownExploited => Match?.IsKnownExploited == true;

    public int CveCount => Match?.Cves.Count ?? 0;

    public string StatusText => Match switch
    {
        null => "No known flaw",
        { IsKnownExploited: true } => "Actively exploited",
        { Cves.Count: 1 } => "1 known flaw",
        _ => $"{CveCount} known flaws",
    };

    /// <summary>Colour family of the status pill (docs/design.md).</summary>
    public string StatusKind => Match switch
    {
        null => "Good",
        { IsKnownExploited: true } => "Critical",
        _ => "Warning",
    };

    public string ConfidenceText => Match?.Confidence switch
    {
        MatchConfidence.High => "High: well-known program, exact product name.",
        MatchConfidence.Medium => "Medium: name and publisher look like the product in the CVE. Check the details.",
        _ => string.Empty,
    };

    /// <summary>Recommended action (C-04).</summary>
    public string FixText => Match?.FixedVersion is { } fixedIn
        ? $"Update to version {fixedIn} or later."
        : "Update to the latest version. If none fixes these flaws yet, check the publisher's advice.";

    public IReadOnlyList<CveItemViewModel> Cves { get; } = match?.Cves.Select(c => new CveItemViewModel(c)).ToList() ?? [];

    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Software.Publisher.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Cves.Any(c => c.Id.Contains(search, StringComparison.OrdinalIgnoreCase));
}

/// <summary>One CVE in the detail panel.</summary>
public sealed class CveItemViewModel(CveSummary cve)
{
    public CveSummary Cve { get; } = cve ?? throw new ArgumentNullException(nameof(cve));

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
