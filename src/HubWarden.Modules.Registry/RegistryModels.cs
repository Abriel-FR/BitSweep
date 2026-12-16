namespace HubWarden.Modules.Registry;

/// <summary>Registry roots HubWarden reads. Nothing else is ever opened.</summary>
public enum RegistryRoot
{
    CurrentUser,
    LocalMachine,
}

/// <summary>Groups shown in the Registry tab.</summary>
public enum RegistryCategory
{
    Startup,
    Services,
    Drivers,
    Com,
    ShellExtensions,
    Persistence,
}

/// <summary>
/// How sure HubWarden is. <see cref="SafeToRemove"/>: the entry points to a file that no longer exists.
/// <see cref="ToCheck"/>: removing it could matter (services, drivers) or the entry may be legitimate (persistence).
/// </summary>
public enum RegistryRisk
{
    SafeToRemove,
    ToCheck,
}

/// <summary>What a fix does to one registry location.</summary>
public enum RegistryAction
{
    DeleteKey,
    DeleteValue,
    ResetValue,
}

/// <summary>One registry change a fix would make. <paramref name="ValueName"/> is null for a whole key.</summary>
public sealed record RegistryTarget(
    RegistryRoot Root,
    string KeyPath,
    string? ValueName,
    RegistryAction Action,
    string? ResetTo = null)
{
    public string DisplayPath =>
        (Root == RegistryRoot.CurrentUser ? @"HKEY_CURRENT_USER\" : @"HKEY_LOCAL_MACHINE\") + KeyPath
        + (ValueName is null ? string.Empty : $" → {(ValueName.Length == 0 ? "(Default)" : ValueName)}");
}

/// <summary>One thing the registry analysis found.</summary>
public sealed record RegistryIssue(
    RegistryCategory Category,
    RegistryRisk Risk,
    string Name,
    string Explanation,
    string Command,
    string? MissingPath,
    bool InUserWritableFolder,
    IReadOnlyList<RegistryTarget> Targets)
{
    /// <summary>Stable key of the issue (same entry = same id between two analyses).</summary>
    public string Id => string.Join('|', Targets.Select(t => $"{t.Root}:{t.KeyPath}:{t.ValueName}"));

    public RegistryTarget Location => Targets[0];
}

/// <summary>Result of a file check. <see cref="Unknown"/> (no access, disk not present) never counts as missing.</summary>
public enum FileState
{
    Exists,
    Missing,
    Unknown,
}

/// <summary>Read-only access to the registry, so the rules can be tested without Windows.</summary>
public interface IRegistryView
{
    IReadOnlyList<string> SubKeyNames(RegistryRoot root, string path);

    IReadOnlyList<string> ValueNames(RegistryRoot root, string path);

    /// <summary>Raw value (environment variables NOT expanded). Empty name = default value. Null when absent.</summary>
    object? Value(RegistryRoot root, string path, string name);
}

public interface IFileProbe
{
    FileState Probe(string path);
}
