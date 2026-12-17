using System.Security.Principal;
using HubWarden.Core.Elevation;

namespace HubWarden.Elevated;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!IsElevated())
        {
            return (int)ElevationExitCode.NotElevated;
        }

        if (!HelperArguments.TryParse(args, out var command, out var arguments))
        {
            return (int)ElevationExitCode.InvalidArguments;
        }

        try
        {
            return (int)(command switch
            {
                ElevatedCommand.CreateRestorePoint => RestorePoint.Create(arguments),
                ElevatedCommand.InstallDriverUpdates => DriverUpdates.Install(arguments),
                ElevatedCommand.CleanRegistry => RegistryCleanup.Clean(arguments),
                ElevatedCommand.RestoreRegistryBackup => RegistryRestore.Restore(arguments),
                ElevatedCommand.RollbackDriver => DriverRollbackCommand.Run(arguments),
                _ => ElevationExitCode.UnknownCommand,
            });
        }
#pragma warning disable CA1031 // The helper must always exit with a known code.
        catch (Exception)
#pragma warning restore CA1031
        {
            return (int)ElevationExitCode.OperationFailed;
        }
    }

    private static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
