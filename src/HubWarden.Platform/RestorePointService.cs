using HubWarden.Core.Elevation;
using HubWarden.Core.Restore;

namespace HubWarden.Platform;

public sealed class RestorePointService(IElevationService elevation) : IRestorePointService
{
    public Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken) =>
        elevation.RunAsync(
            ElevatedCommand.CreateRestorePoint,
            [RestorePointDescription.Normalize(description)],
            cancellationToken);
}
