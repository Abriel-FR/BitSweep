using HubWarden.Core.Modules;

namespace HubWarden.Modules.Cve;

/// <summary>Match installed software against published CVEs, entirely on this PC.</summary>
public sealed class CveModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "cve";

    public string Title => "Vulnerabilities";

    public string Description => "Match installed software against published CVEs.";

    public string IconGlyph => "";

    public int Order => 40;

    public bool RequiresElevation => false;

    /// <summary>Programs installed on this PC (registry only, no network). Empty outside Windows.</summary>
    public static Task<IReadOnlyList<InstalledSoftware>> ListSoftwareAsync(CancellationToken cancellationToken) =>
        Task.Run(() => ReadSoftware(cancellationToken), cancellationToken);

    private static IReadOnlyList<InstalledSoftware> ReadSoftware(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        return SoftwareInventory.Build(SoftwareRegistryReader.ReadAll(cancellationToken));
    }

    public async Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new ScanProgress(0, "Reading installed software..."));
        var software = await ListSoftwareAsync(cancellationToken).ConfigureAwait(false);
        progress?.Report(new ScanProgress(100, $"{software.Count} programs read."));
        return ScanResult.Empty(Id, clock);
    }
}
