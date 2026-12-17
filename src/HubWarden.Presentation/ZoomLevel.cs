using System.Globalization;

namespace HubWarden.Presentation;

/// <summary>
/// Interface zoom (Ctrl + / Ctrl - / Ctrl 0 / Ctrl + wheel), 50 % to 150 % in 10 % steps.
/// Kept in %LOCALAPPDATA%\HubWarden\zoom.txt so the app opens at the size the user chose.
/// </summary>
public static class ZoomLevel
{
    public const double Min = 0.5;
    public const double Max = 1.5;
    public const double Step = 0.1;

    public static string DefaultPath => Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubWarden", "zoom.txt");

    public static double Clamp(double zoom) => double.IsFinite(zoom) ? Math.Round(Math.Clamp(zoom, Min, Max), 1) : 1;

    public static double In(double zoom) => Clamp(zoom + Step);

    public static double Out(double zoom) => Clamp(zoom - Step);

    public static string Label(double zoom) => $"{Math.Round(zoom * 100).ToString(CultureInfo.CurrentCulture)} %";

    public static double Load(string path)
    {
        try
        {
            return File.Exists(path) && double.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var zoom)
                ? Clamp(zoom)
                : 1;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return 1;
        }
    }

    public static void Save(string path, double zoom)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, Clamp(zoom).ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not saved: the app simply opens at 100 % next time.
        }
    }
}
