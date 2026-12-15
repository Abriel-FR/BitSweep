using HubWarden.Core.Modules;

namespace HubWarden.Modules.Cve;

/// <summary>Match installed software against published CVEs. Scan logic arrives in sprint 4.</summary>
public sealed class CveModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "cve";

    public string Title => "Vulnerabilities";

    public string Description => "Match installed software against published CVEs.";

    public string IconGlyph => "\uEA18";

    public int Order => 40;

    public bool RequiresElevation => false;

    public Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new ScanProgress(100, "Not implemented yet."));
        return Task.FromResult(ScanResult.Empty(Id, clock));
    }
}
