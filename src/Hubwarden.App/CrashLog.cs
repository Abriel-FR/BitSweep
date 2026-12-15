namespace Hubwarden.App;

/// <summary>
/// Writes unhandled exceptions to %LOCALAPPDATA%\Hubwarden\crash.log so a silent
/// start-up failure can be diagnosed. Local file only, nothing is sent anywhere.
/// </summary>
internal static class CrashLog
{
    public static string FilePath { get; } =
        Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hubwarden", "crash.log");

    public static void Write(object? exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.AppendAllText(FilePath, $"[{DateTimeOffset.Now:O}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
#pragma warning disable CA1031 // Logging must never throw while the app is already failing.
        catch
#pragma warning restore CA1031
        {
        }
    }
}
