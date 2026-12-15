using HubWarden.Core.Modules;

namespace HubWarden.Modules.Drivers;

/// <summary>Check installed drivers and update them from official sources. Scan logic arrives in sprint 3.</summary>
public sealed class DriversModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "drivers";

    public string Title => "Drivers";

    public string Description => "Check installed drivers and update them from official sources.";

    public string IconGlyph => "\uE772";

    public int Order => 30;

    public bool RequiresElevation => true;

    public Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new ScanProgress(100, "Not implemented yet."));
        return Task.FromResult(ScanResult.Empty(Id, clock));
    }
}
