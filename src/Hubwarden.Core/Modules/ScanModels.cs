namespace Hubwarden.Core.Modules;

public enum Severity
{
    Info,
    Low,
    Medium,
    High,
    Critical,
}

/// <summary>Progress of a running scan, from 0 to 100, with a short status line.</summary>
public sealed record ScanProgress(double Percent, string Status);

/// <summary>A single thing a module found (obsolete key, big folder, old driver, CVE...).</summary>
public sealed record ScanFinding(
    string Title,
    string Detail,
    Severity Severity,
    IReadOnlyDictionary<string, string>? Properties = null)
{
    public string SeverityLabel => Severity.ToString();
}

public sealed record ScanResult(
    string ModuleId,
    DateTimeOffset CompletedAt,
    IReadOnlyList<ScanFinding> Findings)
{
    public static ScanResult Empty(string moduleId, TimeProvider? clock = null) =>
        new(moduleId, (clock ?? TimeProvider.System).GetUtcNow(), []);
}
