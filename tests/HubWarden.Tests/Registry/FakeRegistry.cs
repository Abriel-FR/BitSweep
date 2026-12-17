using HubWarden.Modules.Registry;

namespace HubWarden.Tests.Registry;

/// <summary>In-memory registry: keys are "root:path", values by name ("" = default).</summary>
internal sealed class FakeRegistry : IRegistryView
{
    private readonly Dictionary<string, Dictionary<string, object>> _keys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Keys an administrator cannot change (e.g. owned by TrustedInstaller), as "root:path".</summary>
    public HashSet<string> Protected { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool CanAdminChange(RegistryTarget target) => !Protected.Contains(Key(target.Root, target.KeyPath));

    public FakeRegistry Protect(RegistryRoot root, string path)
    {
        Protected.Add(Key(root, path));
        return this;
    }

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

    public (RegKind Kind, object Data)? Raw(RegistryRoot root, string path, string name) => Value(root, path, name) switch
    {
        null => null,
        string text => (RegKind.Text, text),
        int number => (RegKind.DWord, number),
        long number => (RegKind.QWord, number),
        string[] lines => (RegKind.MultiText, lines),
        byte[] bytes => (RegKind.Bytes, bytes),
        var other => (RegKind.Unknown, other),
    };

    public bool Exists(RegistryRoot root, string path) => _keys.ContainsKey(Key(root, path));

    public void Remove(RegistryRoot root, string path)
    {
        var key = Key(root, path);
        foreach (var k in _keys.Keys.Where(k => k.Equals(key, StringComparison.OrdinalIgnoreCase) || k.StartsWith(key + "\\", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            _keys.Remove(k);
        }
    }

    public void RemoveValue(RegistryRoot root, string path, string name)
    {
        if (_keys.TryGetValue(Key(root, path), out var values))
        {
            values.Remove(name);
        }
    }

    private static string Key(RegistryRoot root, string path) => $"{root}:{path}";
}

internal sealed class FakeEditor(FakeRegistry registry) : IRegistryEditor
{
    public List<string> Calls { get; } = [];

    public void DeleteKeyTree(RegistryRoot root, string path)
    {
        Calls.Add($"delete key {path}");
        registry.Remove(root, path);
    }

    public void DeleteValue(RegistryRoot root, string path, string name)
    {
        Calls.Add($"delete value {path} {name}");
        registry.RemoveValue(root, path, name);
    }

    public void SetString(RegistryRoot root, string path, string name, string value)
    {
        Calls.Add($"set {path} {name}={value}");
        registry.Set(root, path, name, value);
    }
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
