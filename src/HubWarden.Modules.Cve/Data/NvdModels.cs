using System.Text.Json.Serialization;

namespace HubWarden.Modules.Cve.Data;

// Subset of the NVD CVE API 2.0 / JSON 2.0 feed schema. Unknown fields are ignored.
internal sealed record NvdItem(NvdCve? Cve);

internal sealed record NvdCve(
    string? Id,
    DateTime? Published,
    DateTime? LastModified,
    string? VulnStatus,
    IReadOnlyList<NvdText>? Descriptions,
    NvdMetrics? Metrics,
    IReadOnlyList<NvdConfiguration>? Configurations);

internal sealed record NvdText(string? Lang, string? Value);

internal sealed record NvdMetrics(
    IReadOnlyList<NvdMetric>? CvssMetricV40,
    IReadOnlyList<NvdMetric>? CvssMetricV31,
    IReadOnlyList<NvdMetric>? CvssMetricV30,
    IReadOnlyList<NvdMetric>? CvssMetricV2);

internal sealed record NvdMetric(string? Type, NvdCvssData? CvssData);

internal sealed record NvdCvssData(double? BaseScore);

internal sealed record NvdConfiguration(string? Operator, bool? Negate, IReadOnlyList<NvdNode>? Nodes);

internal sealed record NvdNode(string? Operator, bool? Negate, IReadOnlyList<NvdCpeMatch>? CpeMatch);

internal sealed record NvdCpeMatch(
    bool Vulnerable,
    string? Criteria,
    string? VersionStartIncluding,
    string? VersionStartExcluding,
    string? VersionEndIncluding,
    string? VersionEndExcluding);

internal sealed record KevCatalog(IReadOnlyList<KevEntry>? Vulnerabilities);

internal sealed record KevEntry(string? CveID, string? DateAdded, string? KnownRansomwareCampaignUse);

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(NvdItem))]
[JsonSerializable(typeof(KevCatalog))]
internal sealed partial class NvdJsonContext : JsonSerializerContext;
