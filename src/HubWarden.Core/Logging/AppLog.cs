using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace HubWarden.Core.Logging;

/// <summary>
/// Local activity journal: what ran, how long it took, how many items, what failed.
/// Written only to %LOCALAPPDATA%\HubWarden\logs (one file per day, kept 7 days) and never sent anywhere.
/// Callers log durations, counts and outcomes only: no file names, paths, program names or other personal data.
/// Exceptions are reduced to their type, HRESULT and stack trace (their message can hold a path).
/// </summary>
public sealed class AppLog
{
    public const int KeepDays = 7;
    private readonly object _gate = new();
    private readonly string? _folder;
    private readonly TimeProvider _clock;

    private AppLog(string? folder, TimeProvider clock)
    {
        _folder = folder;
        _clock = clock;
    }

    /// <summary>The app's journal. Writes nothing until <see cref="Start"/> is called (tests, Linux).</summary>
    public static AppLog Current { get; private set; } = new(null, TimeProvider.System);

    public static string DefaultFolder => Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubWarden", "logs");

    /// <summary>Turns the journal on, deletes days older than <see cref="KeepDays"/> and writes a start line.</summary>
    public static AppLog Start(string folder, TimeProvider clock, string version)
    {
        var log = new AppLog(folder, clock);
        log.DeleteOldDays();
        log.Info("app", string.Create(CultureInfo.InvariantCulture, $"start version={version} os={Environment.OSVersion.Version} arch={System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}"));
        Current = log;
        return log;
    }

    /// <summary>A journal writing to <paramref name="folder"/> without becoming <see cref="Current"/> (tests).</summary>
    public static AppLog Create(string folder, TimeProvider clock) => new(folder, clock);

    public string? CurrentFile => _folder is null ? null : Path.Join(_folder, $"hubwarden-{_clock.GetLocalNow():yyyyMMdd}.log");

    public void Info(string area, string message) => Write("INFO ", area, message);

    public void Warn(string area, string message) => Write("WARN ", area, message);

    public void Error(string area, string message, Exception? error = null) =>
        Write("ERROR", area, error is null ? message : $"{message} {Describe(error)}");

    /// <summary>Times an action; dispose to log "area action done in N ms" plus the given details.</summary>
    public Timing Time(string area, string action) => new(this, area, action);

    /// <summary>Type, HRESULT and stack trace only: an exception message can contain a path or a name.</summary>
    public static string Describe(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var text = new StringBuilder();
        for (var e = error; e is not null; e = e.InnerException)
        {
            text.Append(CultureInfo.InvariantCulture, $"{e.GetType().FullName} 0x{e.HResult:X8}");
            if (e.StackTrace is { } stack)
            {
                text.Append(Environment.NewLine).Append(stack);
            }

            if (e.InnerException is not null)
            {
                text.Append(Environment.NewLine).Append("--> ");
            }
        }

        return text.ToString();
    }

    private void Write(string level, string area, string message)
    {
        if (CurrentFile is not { } file)
        {
            return;
        }

        var line = string.Create(CultureInfo.InvariantCulture, $"{_clock.GetLocalNow():yyyy-MM-ddTHH:mm:ss.fffzzz} {level} [{area}] {message}{Environment.NewLine}");
        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(_folder!);
                File.AppendAllText(file, line);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Disk full, locked file or no access: the journal is best effort and must never break the app.
            _ = e;
        }
    }

    /// <summary>Deletes the files of days older than <see cref="KeepDays"/>.</summary>
    public void DeleteOldDays()
    {
        try
        {
            if (!Directory.Exists(_folder))
            {
                return;
            }

            var oldest = _clock.GetLocalNow().Date.AddDays(-KeepDays + 1);
            foreach (var file in Directory.EnumerateFiles(_folder, "hubwarden-*.log")
                .Where(f => DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f)[10..], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < oldest))
            {
                File.Delete(file);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // An old file in use is deleted at the next start instead.
            _ = e;
        }
    }

    /// <summary>Measures one action. Add details (counts, outcome) before disposing.</summary>
    public sealed class Timing : IDisposable
    {
        private readonly AppLog _log;
        private readonly string _area;
        private readonly string _action;
        private readonly Stopwatch _watch = Stopwatch.StartNew();
        private bool _done;

        internal Timing(AppLog log, string area, string action)
        {
            _log = log;
            _area = area;
            _action = action;
        }

        /// <summary>Short "key=value" details, e.g. "drivers=212 offers=3".</summary>
        public string Details { get; set; } = string.Empty;

        public bool Failed { get; set; }

        public void Dispose()
        {
            if (_done)
            {
                return;
            }

            _done = true;
            var text = string.Create(CultureInfo.InvariantCulture, $"{_action} {(Failed ? "failed" : "done")} in {_watch.ElapsedMilliseconds} ms {Details}").TrimEnd();
            if (Failed)
            {
                _log.Warn(_area, text);
            }
            else
            {
                _log.Info(_area, text);
            }
        }
    }
}
