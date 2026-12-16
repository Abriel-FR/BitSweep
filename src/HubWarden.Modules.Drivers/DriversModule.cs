using HubWarden.Core.Modules;

namespace HubWarden.Modules.Drivers;

/// <summary>Check installed drivers and update them from official sources (Windows Update only).</summary>
public sealed class DriversModule(TimeProvider clock) : IFeatureModule
{
    public string Id => "drivers";

    public string Title => "Drivers";

    public string Description => "Check installed drivers and update them from official sources.";

    public string IconGlyph => "";

    public int Order => 30;

    /// <summary>Reading drivers needs no admin rights; only installing an update goes through the elevated helper.</summary>
    public bool RequiresElevation => false;

    /// <summary>Reads every present device and its driver (a few hundred ms). Empty outside Windows.</summary>
    public static Task<IReadOnlyList<InstalledDriver>> ListDriversAsync(CancellationToken cancellationToken) =>
        Task.Run(() => ReadDrivers(cancellationToken), cancellationToken);

    private static IReadOnlyList<InstalledDriver> ReadDrivers(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        return DeviceInventory.ReadAll(cancellationToken);
    }

    public async Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new ScanProgress(0, "Reading installed drivers..."));
        var drivers = await ListDriversAsync(cancellationToken).ConfigureAwait(false);
        var findings = drivers
            .Where(d => d.HasProblem)
            .Select(d => new ScanFinding(d.DeviceName, DriverText.Problem(d.ProblemCode), Severity.Medium))
            .ToList();
        progress?.Report(new ScanProgress(100, $"{drivers.Count} drivers read."));
        return new ScanResult(Id, clock.GetUtcNow(), findings);
    }
}
