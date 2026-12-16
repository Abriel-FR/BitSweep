using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Modules.Registry;

namespace HubWarden.Presentation.Registry;

/// <summary>One line of the Registry tab.</summary>
public sealed class RegistryRowViewModel(RegistryIssue issue) : ObservableObject
{
    public RegistryIssue Issue { get; } = issue;

    public string Name => Issue.Name;

    public string CategoryText => CategoryName(Issue.Category);

    public string Meta => $"{CategoryText} · {Issue.Location.DisplayPath}";

    public string StatusText => Issue.Risk == RegistryRisk.SafeToRemove ? "Safe to remove" : "To check";

    /// <summary>Colour family of the status pill (see docs/design.md). "To check" is amber, never red: no alarm.</summary>
    public string StatusKind => Issue.Risk == RegistryRisk.SafeToRemove ? "Neutral" : "Warning";

    public string LocationText => string.Join(Environment.NewLine, Issue.Targets.Select(t => t.DisplayPath));

    public string CommandText => Issue.Command;

    public string MissingText => Issue.MissingPath ?? "Not applicable: the file exists or the entry is a setting.";

    public bool HasMissingFile => Issue.MissingPath is not null;

    public bool IsHijackable => Issue.InUserWritableFolder;

    public bool Matches(string search) =>
        search.Length == 0
        || Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || CategoryText.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Issue.Command.Contains(search, StringComparison.OrdinalIgnoreCase);

    public static string CategoryName(RegistryCategory category) => category switch
    {
        RegistryCategory.Startup => "Startup",
        RegistryCategory.Services => "Service",
        RegistryCategory.Drivers => "Driver",
        RegistryCategory.Com => "Software component",
        RegistryCategory.ShellExtensions => "File Explorer add-on",
        _ => "Startup hook",
    };
}
