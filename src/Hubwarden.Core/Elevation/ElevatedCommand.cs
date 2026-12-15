namespace Hubwarden.Core.Elevation;

/// <summary>
/// The closed list of actions the elevated helper accepts. The helper never runs
/// a command line, a path or a script coming from the UI: it only maps one of
/// these names to code compiled into it. Add a value here (and a handler in the
/// helper) for each new admin action.
/// </summary>
public enum ElevatedCommand
{
    CreateRestorePoint,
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
