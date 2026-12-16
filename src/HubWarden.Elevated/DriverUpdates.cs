using HubWarden.Core.Elevation;
using HubWarden.Modules.Drivers;

namespace HubWarden.Elevated;

/// <summary>
/// Installs driver updates from Windows Update. One UAC prompt for the whole job:
/// restore point first (stop if it fails), then download and install by Windows Update.
/// </summary>
internal static class DriverUpdates
{
    private const string RestorePointDescription = "Driver updates";

    public static ElevationExitCode Install(IReadOnlyList<string> arguments)
    {
        if (!DriverUpdateArguments.TryUnpack(arguments, out var updateIds))
        {
            return ElevationExitCode.InvalidArguments;
        }

        var restore = RestorePoint.Create([RestorePointDescription]);
        if (restore != ElevationExitCode.Success)
        {
            return restore;
        }

        return WindowsUpdateClient.InstallDriversAsync(updateIds).GetAwaiter().GetResult() switch
        {
            DriverInstallOutcome.Installed => ElevationExitCode.Success,
            DriverInstallOutcome.InstalledRebootRequired => ElevationExitCode.RebootRequired,
            DriverInstallOutcome.PartlyInstalled => ElevationExitCode.PartiallyInstalled,
            DriverInstallOutcome.NothingToInstall => ElevationExitCode.NothingToInstall,
            _ => ElevationExitCode.OperationFailed,
        };
    }
}
