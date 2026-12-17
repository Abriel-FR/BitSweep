namespace HubWarden.Core.Elevation;

/// <summary>User-facing text for each exit code (English; localised later).</summary>
public static class ElevationMessages
{
    public static string Describe(ElevationExitCode code) => code switch
    {
        ElevationExitCode.Success => "Done.",
        ElevationExitCode.UserCancelled => "Administrator permission was declined.",
        ElevationExitCode.RestoreDisabled => "System Restore is turned off on this PC. Turn it on in System Properties > System Protection.",
        ElevationExitCode.RebootRequired => "Done. Restart the PC to finish installing.",
        ElevationExitCode.PartiallyInstalled => "Some updates were installed, others failed. Check again to see which ones are left.",
        ElevationExitCode.NothingToInstall => "Windows Update no longer offers these updates. Check for updates again.",
        ElevationExitCode.NoPreviousDriver => "Windows kept no previous driver for this device, so nothing was changed.",
        ElevationExitCode.NotElevated => "The helper did not get administrator rights.",
        ElevationExitCode.HelperMissing => "HubWarden.Elevated.exe is missing. Please reinstall HubWarden.",
        ElevationExitCode.InvalidArguments or ElevationExitCode.UnknownCommand => "Internal error: the request was rejected by the helper.",
        _ => "The operation failed.",
    };
}
