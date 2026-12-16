using System.Diagnostics;
using HubWarden.Core.Elevation;
using HubWarden.Modules.Registry;

namespace HubWarden.Elevated;

/// <summary>
/// Puts back a registry backup. The app sends only the backup id (a timestamp); the path is built here, inside
/// the admin-only backups folder, and the file must be owned by Administrators or SYSTEM (written by this helper).
/// </summary>
internal static class RegistryRestore
{
    private const string RestorePointDescription = "Registry restore";

    public static ElevationExitCode Restore(IReadOnlyList<string> arguments)
    {
        if (arguments.Count != 1 || !RegistryBackups.IsValidId(arguments[0]))
        {
            return ElevationExitCode.InvalidArguments;
        }

        RegistryBackups.EnsureSecureFolder();
        var path = Path.Join(RegistryBackups.Folder, arguments[0] + ".reg");
        if (!File.Exists(path) || !RegistryBackups.IsTrusted(path))
        {
            return ElevationExitCode.NothingToInstall;
        }

        var restore = RestorePoint.Create([RestorePointDescription]);
        if (restore != ElevationExitCode.Success)
        {
            return restore;
        }

        // reg.exe from System32 by full path, arguments as a list (no shell, no command line built by hand).
        var start = new ProcessStartInfo(Path.Join(Environment.SystemDirectory, "reg.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("import");
        start.ArgumentList.Add(path);
        start.ArgumentList.Add("/reg:64");
        using var process = Process.Start(start);
        if (process is null)
        {
            return ElevationExitCode.OperationFailed;
        }

        _ = process.StandardOutput.ReadToEnd();
        _ = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? ElevationExitCode.Success : ElevationExitCode.OperationFailed;
    }
}
