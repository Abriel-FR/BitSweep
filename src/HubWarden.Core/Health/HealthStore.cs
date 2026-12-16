using System.Text.Json;
using System.Text.Json.Serialization;

namespace HubWarden.Core.Health;

/// <summary>Saves and loads the home page cache. A missing or damaged file just means "no results yet".</summary>
public static class HealthStore
{
    public static string DefaultPath => Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubWarden", "health.json");

    public static HealthSnapshot Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new HealthSnapshot();
            }

            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize(stream, HealthJsonContext.Default.HealthSnapshot) ?? new HealthSnapshot();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return new HealthSnapshot();
        }
    }

    public static void Save(string path, HealthSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(snapshot, HealthJsonContext.Default.HealthSnapshot));
        File.Move(temp, path, overwrite: true);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(HealthSnapshot))]
internal sealed partial class HealthJsonContext : JsonSerializerContext;
