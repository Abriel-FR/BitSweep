using HubWarden.Core.Elevation;
using HubWarden.Modules.Drivers;

namespace HubWarden.Elevated;

/// <summary>
/// Rolls back one device to the previous driver Windows kept. One UAC prompt:
/// restore point first (stop if it fails), then DiRollbackDriver without UI.
/// </summary>
internal static class DriverRollbackCommand
{
    private const string RestorePointDescription = "Driver rollback";

    public static ElevationExitCode Run(IReadOnlyList<string> arguments)
    {
        if (!DriverRollbackArguments.TryUnpack(arguments, out var instanceId))
        {
            return ElevationExitCode.InvalidArguments;
        }

        var restore = RestorePoint.Create([RestorePointDescription]);
        if (restore != ElevationExitCode.Success)
        {
            return restore;
        }

        return DriverRollback.Run(instanceId) switch
        {
            DriverRollbackOutcome.RolledBack => ElevationExitCode.Success,
            DriverRollbackOutcome.RolledBackRebootRequired => ElevationExitCode.RebootRequired,
            DriverRollbackOutcome.NoPreviousDriver => ElevationExitCode.NoPreviousDriver,
            DriverRollbackOutcome.DeviceNotFound => ElevationExitCode.InvalidArguments,
            _ => ElevationExitCode.OperationFailed,
        };
    }
}
