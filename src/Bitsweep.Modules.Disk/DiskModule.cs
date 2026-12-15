using Bitsweep.Core.Modules;

namespace Bitsweep.Modules.Disk;

/// <summary>See which folders take up the most space on your drives. Scan logic arrives in sprint 2.</summary>
public sealed class DiskModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "disk";

    public string Title => "Disk usage";

    public string Description => "See which folders take up the most space on your drives.";

    public string IconGlyph => "\uEDA2";

    public int Order => 20;

    public bool RequiresElevation => false;

    public Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new ScanProgress(100, "Not implemented yet."));
        return Task.FromResult(ScanResult.Empty(Id, clock));
    }
}
