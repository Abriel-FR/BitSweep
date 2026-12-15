using HubWarden.Core.Elevation;

namespace HubWarden.Core.Restore;

/// <summary>
/// Creates a System Restore point before any change to the system. Every module
/// that modifies the registry, drivers or software must call this first and stop
/// if it fails, unless the user explicitly chose to continue.
/// </summary>
public interface IRestorePointService
{
    Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken);
}

public static class RestorePointDescription
{
    /// <summary>Windows truncates descriptions at 256 chars; keep ours short and prefixed.</summary>
    public const int MaxLength = 64;

    public static string Normalize(string description)
    {
        var text = string.IsNullOrWhiteSpace(description) ? "Maintenance" : description.Trim();
        text = new string(text.Where(c => !char.IsControl(c) && c != '"' && c != '\\').ToArray());
        var full = $"HubWarden: {text}";
        return full.Length <= MaxLength ? full : full[..MaxLength];
    }
}
