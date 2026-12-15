using Hubwarden.Core.Elevation;
using Hubwarden.Core.Restore;

namespace Hubwarden.Platform;

public sealed class RestorePointService(IElevationService elevation) : IRestorePointService
{
    public Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken) =>
        elevation.RunAsync(
            ElevatedCommand.CreateRestorePoint,
            [RestorePointDescription.Normalize(description)],
            cancellationToken);
}
