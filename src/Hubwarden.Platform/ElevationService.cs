using System.ComponentModel;
using System.Diagnostics;
using Hubwarden.Core.Elevation;

namespace Hubwarden.Platform;

/// <summary>
/// Starts Hubwarden.Elevated.exe through UAC for one allow-listed command and
/// returns its exit code. The UI itself always runs without admin rights.
/// </summary>
public sealed class ElevationService : IElevationService
{
    public const string HelperFileName = "Hubwarden.Elevated.exe";
    private const int ErrorCancelled = 1223;

    private readonly string _helperPath;

    public ElevationService()
        : this(Path.Join(AppContext.BaseDirectory, HelperFileName))
    {
    }

    // The helper is only ever looked up next to the app, which the installer puts
    // in Program Files (writable by administrators only). Never from PATH or the
    // current directory.
    internal ElevationService(string helperPath) => _helperPath = helperPath;

    public async Task<ElevationResult> RunAsync(ElevatedCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        if (!File.Exists(_helperPath))
        {
            return new ElevationResult(ElevationExitCode.HelperMissing, $"{HelperFileName} was not found next to the application.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _helperPath,
            Arguments = HelperArguments.Build(command, arguments),
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Path.GetDirectoryName(_helperPath)!,
        };

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new ElevationResult(ElevationExitCode.OperationFailed, "The helper did not start.");
            }

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var code = (ElevationExitCode)process.ExitCode;
            return new ElevationResult(code, ElevationMessages.Describe(code));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return new ElevationResult(ElevationExitCode.UserCancelled, ElevationMessages.Describe(ElevationExitCode.UserCancelled));
        }
    }
}
