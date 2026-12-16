using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Modules.Cve;

namespace HubWarden.Presentation.Cve;

/// <summary>One installed program in the "Vulnerabilities" list.</summary>
public sealed class SoftwareRowViewModel(InstalledSoftware software) : ObservableObject
{
    public InstalledSoftware Software { get; } = software ?? throw new ArgumentNullException(nameof(software));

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

    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Software.Publisher.Contains(search, StringComparison.CurrentCultureIgnoreCase);
}
