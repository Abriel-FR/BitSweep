namespace HubWarden.Core.Elevation;

/// <summary>
/// The closed list of actions the elevated helper accepts. The helper never runs
/// a command line, a path or a script coming from the UI: it only maps one of
/// these names to code compiled into it. Add a value here (and a handler in the
/// helper) for each new admin action.
/// </summary>
public enum ElevatedCommand
{
    CreateRestorePoint,

    /// <summary>
    /// Creates a restore point, then installs the given Windows Update driver updates (update IDs only,
    /// see <see cref="DriverUpdateArguments"/>). Stops before installing if the restore point fails.
    /// </summary>
    InstallDriverUpdates,

    /// <summary>
    /// Analyses the registry itself, keeps the issues whose fingerprints were given (see <see cref="RegistryFixArguments"/>),
    /// creates a restore point (stop if it fails), saves a .reg backup in an admin-only folder, then removes them.
    /// </summary>
    CleanRegistry,

    /// <summary>
    /// Creates a restore point, then imports one registry backup made by <see cref="CleanRegistry"/>.
    /// The only argument is the backup id (a timestamp); the helper builds the path itself and checks the file is admin-owned.
    /// </summary>
    RestoreRegistryBackup,

    /// <summary>
    /// Creates a restore point (stop if it fails), then puts back the previous driver Windows kept for one device
    /// (like "Roll Back Driver" in Device Manager). The only argument is the device instance ID (see <see cref="DriverRollbackArguments"/>).
    /// </summary>
    RollbackDriver,
}

/// <summary>Exit codes shared by the helper and the app.</summary>
public enum ElevationExitCode
{
    Success = 0,
    InvalidArguments = 2,
    UnknownCommand = 3,
    NotElevated = 4,
    OperationFailed = 5,
    RestoreDisabled = 6,
    RebootRequired = 7,
    PartiallyInstalled = 8,
    NothingToInstall = 9,
    NoPreviousDriver = 10,

    // Not returned by the helper: computed in the app.
    UserCancelled = 100,
    HelperMissing = 101,
}

public sealed record ElevationResult(ElevationExitCode Code, string? Message = null)
{
    public bool Succeeded => Code == ElevationExitCode.Success;
}

public interface IElevationService
{
    /// <summary>Runs one allow-listed command in the elevated helper (UAC prompt).</summary>
    Task<ElevationResult> RunAsync(ElevatedCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
