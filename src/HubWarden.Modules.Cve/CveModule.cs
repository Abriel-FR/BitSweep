using HubWarden.Core.Modules;
using HubWarden.Modules.Cve.Data;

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

    // One client for the app's life. Generic user agent: no version, no identifier.
    private static readonly Lazy<HttpClient> Http = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HubWarden");
        return client;
    });

    /// <summary>
    /// Updates the local vulnerability database from the public NVD and CISA feeds (whole files only,
    /// nothing about this PC is sent). Offline, the previous database stays usable.
    /// </summary>
    public Task<SyncResult> UpdateDatabaseAsync(IProgress<(double Percent, string Status)>? progress, CancellationToken cancellationToken) =>
        Task.Run(
            async () =>
            {
                using var store = new VulnerabilityStore(VulnerabilityStore.DefaultPath);
                return await new FeedSync(Http.Value, store, clock).UpdateAsync(progress, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken);

    public async Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new ScanProgress(0, "Reading installed software..."));
        var software = await ListSoftwareAsync(cancellationToken).ConfigureAwait(false);
        progress?.Report(new ScanProgress(100, $"{software.Count} programs read."));
        return ScanResult.Empty(Id, clock);
    }
}
