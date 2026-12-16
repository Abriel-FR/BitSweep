namespace HubWarden.Modules.Cve;

/// <summary>Where a program is registered: for every user of the PC, or for the current user only.</summary>
public enum InstallScope
{
    Machine,
    User,
}

/// <summary>A program installed on this PC, as listed in Settings > Apps.</summary>
public sealed record InstalledSoftware(
    string Name,
    string Publisher,
    string Version,
    DateOnly? InstallDate,
    InstallScope Scope);

/// <summary>One raw "Uninstall" registry entry, before filtering and merging.</summary>
public sealed record UninstallEntry(
    string? DisplayName,
    string? Publisher,
    string? DisplayVersion,
    string? InstallDate,
    bool SystemComponent,
    string? ParentKeyName,
    string? ReleaseType,
    InstallScope Scope);
