using System.Globalization;
using System.Text;

namespace HubWarden.Modules.Registry;

/// <summary>
/// Writes a standard .reg file (the format of regedit / reg.exe import) holding everything a fix is about to remove:
/// whole keys with their sub-keys, or single values. Importing it puts the entries back.
/// </summary>
public static class RegFile
{
    public const string Header = "Windows Registry Editor Version 5.00";

    /// <summary>Builds the backup. <paramref name="title"/> goes in a comment line (read back by the backup list).</summary>
    public static string Write(IRegistryView registry, IEnumerable<RegistryTarget> targets, string title)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(targets);
        var text = new StringBuilder();
        text.Append(Header).Append("\r\n\r\n");
        text.Append("; ").Append(title.ReplaceLineEndings(" ")).Append("\r\n\r\n");
        foreach (var target in targets)
        {
            EnsureSafe(target.KeyPath);
            if (target.ValueName is null)
            {
                WriteKey(registry, target.Root, target.KeyPath, text, depth: 0);
            }
            else if (registry.Raw(target.Root, target.KeyPath, target.ValueName) is { } value)
            {
                text.Append('[').Append(Hive(target.Root)).Append('\\').Append(target.KeyPath).Append("]\r\n");
                AppendValue(text, target.ValueName, value.Kind, value.Data);
                text.Append("\r\n");
            }
        }

        return text.ToString();
    }

    /// <summary>The title comment of a backup file, or null.</summary>
    public static string? ReadTitle(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        foreach (var line in content.Split('\n').Take(5))
        {
            if (line.StartsWith("; ", StringComparison.Ordinal))
            {
                return line[2..].TrimEnd('\r');
            }
        }

        return null;
    }

    /// <summary>
    /// A backup is imported as administrator later: a name with a line break or a bracket could add lines of its own.
    /// Such names are refused (the whole clean-up stops before anything is removed).
    /// </summary>
    public static bool IsSafeName(string name) =>
        !name.Any(char.IsControl) && !name.Contains('[', StringComparison.Ordinal) && !name.Contains(']', StringComparison.Ordinal);

    private static void EnsureSafe(string name)
    {
        if (!IsSafeName(name))
        {
            throw new InvalidDataException("A registry name contains characters that cannot be backed up safely.");
        }
    }

    public static string Hive(RegistryRoot root) => root == RegistryRoot.CurrentUser ? "HKEY_CURRENT_USER" : "HKEY_LOCAL_MACHINE";

    private static void WriteKey(IRegistryView registry, RegistryRoot root, string path, StringBuilder text, int depth)
    {
        // Registry depth is limited to 512 levels; stop well before to stay safe.
        if (depth > 64)
        {
            return;
        }

        EnsureSafe(path);
        text.Append('[').Append(Hive(root)).Append('\\').Append(path).Append("]\r\n");
        var values = registry.ValueNames(root, path)
            .Select(name => (Name: name, Value: registry.Raw(root, path, name)))
            .Where(entry => entry.Value.HasValue)
            .Select(entry => (entry.Name, entry.Value.GetValueOrDefault()));
        foreach (var (name, (kind, data)) in values)
        {
            AppendValue(text, name, kind, data);
        }

        text.Append("\r\n");
        foreach (var sub in registry.SubKeyNames(root, path))
        {
            WriteKey(registry, root, $@"{path}\{sub}", text, depth + 1);
        }
    }

    internal static void AppendValue(StringBuilder text, string name, RegKind kind, object data)
    {
        if (name.Any(char.IsControl))
        {
            throw new InvalidDataException("A registry value name contains characters that cannot be backed up safely.");
        }

        if (kind == RegKind.Unknown)
        {
            text.Append("; skipped a value of an unsupported type: ").Append(Escape(name)).Append("\r\n");
            return;
        }

        text.Append(name.Length == 0 ? "@" : $"\"{Escape(name)}\"").Append('=');
        switch (kind)
        {
            case RegKind.Text when data is string s && !s.Any(char.IsControl):
                text.Append('"').Append(Escape(s)).Append('"');
                break;
            case RegKind.Text or RegKind.ExpandText when data is string s:
                text.Append(kind == RegKind.Text ? "hex(1):" : "hex(2):").Append(Hex(Utf16(s, terminate: true)));
                break;
            case RegKind.DWord when data is int i:
                text.Append("dword:").Append(unchecked((uint)i).ToString("x8", CultureInfo.InvariantCulture));
                break;
            case RegKind.QWord when data is long l:
                text.Append("hex(b):").Append(Hex(BitConverter.GetBytes(l)));
                break;
            case RegKind.MultiText when data is string[] lines:
                var bytes = lines.SelectMany(line => Utf16(line, terminate: true)).Concat(new byte[] { 0, 0 }).ToArray();
                text.Append("hex(7):").Append(Hex(bytes));
                break;
            case RegKind.Bytes when data is byte[] b:
                text.Append("hex:").Append(Hex(b));
                break;
            default:
                text.Append("hex(0):").Append(data is byte[] raw ? Hex(raw) : string.Empty);
                break;
        }

        text.Append("\r\n");
    }

    private static byte[] Utf16(string value, bool terminate) =>
        Encoding.Unicode.GetBytes(terminate ? value + "\0" : value);

    private static string Hex(IEnumerable<byte> bytes) =>
        string.Join(',', bytes.Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));

    private static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
