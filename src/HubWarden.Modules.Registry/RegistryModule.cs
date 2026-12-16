using HubWarden.Core.Modules;

namespace HubWarden.Modules.Registry;

/// <summary>Find obsolete registry keys left by uninstalled software. Scan logic arrives in sprint 5.</summary>
public sealed class RegistryModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "registry";

    public string Title => "Registry";

    public string Description => "Find obsolete registry keys left by uninstalled software.";

    public string IconGlyph => "\uE943";

    public int Order => 50;

    public bool RequiresElevation => true;

    public Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new ScanProgress(100, "Not implemented yet."));
        return Task.FromResult(ScanResult.Empty(Id, clock));
    }
}
