using HubWarden.Modules.Registry;

namespace HubWarden.Tests.Registry;

/// <summary>In-memory registry: keys are "root:path", values by name ("" = default).</summary>
internal sealed class FakeRegistry : IRegistryView
{
    private readonly Dictionary<string, Dictionary<string, object>> _keys = new(StringComparer.OrdinalIgnoreCase);

    public FakeRegistry Set(RegistryRoot root, string path, string name, object value)
    {
        // Create every parent so SubKeyNames works.
        var parts = path.Split('\\');
        for (var i = 1; i <= parts.Length; i++)
        {
            var key = Key(root, string.Join('\\', parts[..i]));
            if (!_keys.ContainsKey(key))
            {
                _keys[key] = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            }
        }

        _keys[Key(root, path)][name] = value;
        return this;
    }

    public IReadOnlyList<string> SubKeyNames(RegistryRoot root, string path)
    {
        var prefix = Key(root, path) + "\\";
        return _keys.Keys
            .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !k[prefix.Length..].Contains('\\', StringComparison.Ordinal))
            .Select(k => k[prefix.Length..])
            .ToList();
    }

    public IReadOnlyList<string> ValueNames(RegistryRoot root, string path) =>
        _keys.TryGetValue(Key(root, path), out var values) ? values.Keys.ToList() : [];

    public object? Value(RegistryRoot root, string path, string name) =>
        _keys.TryGetValue(Key(root, path), out var values) && values.TryGetValue(name, out var value) ? value : null;

    private static string Key(RegistryRoot root, string path) => $"{root}:{path}";
}

internal sealed class FakeFiles(params string[] existing) : IFileProbe
{
    private readonly HashSet<string> _existing = new(existing, StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Unknown { get; } = new(StringComparer.OrdinalIgnoreCase);

    public FileState Probe(string path) =>
        Unknown.Contains(path) ? FileState.Unknown : _existing.Contains(path) ? FileState.Exists : FileState.Missing;
}

internal static class TestEnvironment
{
    public static Dictionary<string, string> Variables { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SystemRoot"] = @"C:\Windows",
        ["windir"] = @"C:\Windows",
        ["ProgramFiles"] = @"C:\Program Files",
        ["ProgramFiles(x86)"] = @"C:\Program Files (x86)",
        ["CommonProgramFiles"] = @"C:\Program Files\Common Files",
        ["CommonProgramFiles(x86)"] = @"C:\Program Files (x86)\Common Files",
        ["ProgramData"] = @"C:\ProgramData",
        ["USERPROFILE"] = @"C:\Users\abriel",
        ["LOCALAPPDATA"] = @"C:\Users\abriel\AppData\Local",
        ["TEMP"] = @"C:\Users\abriel\AppData\Local\Temp",
    };

    public static PathResolver Resolver(FakeFiles files) => new(Variables, files);
}
