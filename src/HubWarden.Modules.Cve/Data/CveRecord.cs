namespace HubWarden.Modules.Cve.Data;

/// <summary>A range of versions of one product hit by a CVE (NVD "cpeMatch"). Empty bounds are open.</summary>
public sealed record AffectedRange(
    string Vendor,
    string Product,
    string Version,
    string StartIncluding,
    string StartExcluding,
    string EndIncluding,
    string EndExcluding);

/// <summary>What HubWarden keeps of a CVE: enough to match it locally and explain it to the user.</summary>
public sealed record CveRecord(
    string Id,
    DateTimeOffset Published,
    DateTimeOffset LastModified,
    double? Score,
    string Severity,
    string Summary,
    bool IsRejected,
    IReadOnlyList<AffectedRange> Affected);
