namespace HubWarden.Modules.Drivers;

public enum DriverInstallOutcome
{
    Installed,
    InstalledRebootRequired,
    PartlyInstalled,
    NothingToInstall,
    Failed,
}
