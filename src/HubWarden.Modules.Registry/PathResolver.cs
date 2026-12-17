using System.Text.RegularExpressions;

namespace HubWarden.Modules.Registry;

/// <summary>
/// Turns a registry command line ("C:\App\app.exe" /min, rundll32 x.dll,Run, \SystemRoot\...\x.sys...) into the file it starts.
/// Returns null whenever the file cannot be known for sure: an unresolved entry is never reported (precision first).
/// </summary>
public sealed partial class PathResolver
{
    private static readonly string[] KnownExtensions =
        [".exe", ".dll", ".sys", ".com", ".bat", ".cmd", ".ocx", ".cpl", ".scr", ".ax", ".drv", ".vbs", ".js", ".msc", ".ps1"];

    private readonly Dictionary<string, string> _environment;
    private readonly IFileProbe _files;
    private readonly string _windows;

    /// <summary>Creates a resolver for the given environment and file system probe.</summary>
    /// <param name="environment">Environment variables (case-insensitive keys). Must contain SystemRoot.</param>
    public PathResolver(IReadOnlyDictionary<string, string> environment, IFileProbe files)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = new Dictionary<string, string>(environment, StringComparer.OrdinalIgnoreCase);
        _files = files;
        _windows = _environment.TryGetValue("SystemRoot", out var root) ? root.TrimEnd('\\') : @"C:\Windows";
    }

    public string WindowsFolder => _windows;

    /// <summary>The file started by <paramref name="command"/>, or null when unsure.</summary>
    /// <param name="wow">The entry comes from the 32-bit view (WOW6432Node): System32 and Program Files mean their x86 folders.</param>
    public string? Resolve(string? command, bool wow = false)
    {
        var text = Expand(command?.Trim(), wow);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        string first;
        string rest;
        if (text[0] == '"')
        {
            var end = text.IndexOf('"', 1);
            if (end < 0)
            {
                return null;
            }

            first = text[1..end];
            rest = text[(end + 1)..];
        }
        else
        {
            (first, rest) = SplitUnquoted(text);
        }

        var path = Qualify(first, wow);
        if (path is null)
        {
            return null;
        }

        // rundll32 only hosts a DLL: the DLL is what matters.
        if (FileName(path).Equals("rundll32.exe", StringComparison.OrdinalIgnoreCase))
        {
            var argument = rest.Trim();
            if (argument.Length == 0)
            {
                return path;
            }

            string dll;
            if (argument[0] == '"')
            {
                var end = argument.IndexOf('"', 1);
                dll = end < 0 ? string.Empty : argument[1..end];
            }
            else
            {
                var comma = argument.IndexOf(',', StringComparison.Ordinal);
                dll = (comma < 0 ? argument : argument[..comma]).Trim();
            }

            return dll.Length == 0 ? null : Qualify(dll, wow);
        }

        return path;
    }

    /// <summary>True for folders a standard user can write to (an attacker could drop a file at the missing path).</summary>
    public bool IsUserWritable(string path)
    {
        foreach (var variable in new[] { "USERPROFILE", "ProgramData", "TEMP", "PUBLIC" })
        {
            if (!_environment.TryGetValue(variable, out var folder) || folder.Length == 0)
            {
                continue;
            }

            // Any profile, not only the current one.
            if (variable == "USERPROFILE")
            {
                folder = Parent(folder.TrimEnd('\\'));
            }

            if (path.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Expands %VARIABLES%. Null if one is unknown (we cannot know the real path).</summary>
    public string? Expand(string? text, bool wow = false)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('%', StringComparison.Ordinal))
        {
            return text;
        }

        var unknown = false;
        var result = VariablePattern().Replace(text, m =>
        {
            var name = m.Groups[1].Value;
            if (wow && (name.Equals("ProgramFiles", StringComparison.OrdinalIgnoreCase)
                || name.Equals("CommonProgramFiles", StringComparison.OrdinalIgnoreCase)))
            {
                name += "(x86)";
            }

            if (_environment.TryGetValue(name, out var value))
            {
                return value;
            }

            unknown = true;
            return m.Value;
        });
        return unknown ? null : result;
    }

    private static (string First, string Remainder) SplitUnquoted(string text)
    {
        // Unquoted paths may contain spaces: take the shortest prefix that ends with a known extension.
        var index = 0;
        while (index < text.Length)
        {
            var space = text.IndexOf(' ', index);
            var candidate = space < 0 ? text : text[..space];
            if (KnownExtensions.Any(e => candidate.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
            {
                return (candidate, space < 0 ? string.Empty : text[space..]);
            }

            if (space < 0)
            {
                break;
            }

            index = space + 1;
        }

        var firstSpace = text.IndexOf(' ', StringComparison.Ordinal);
        return firstSpace < 0 ? (text, string.Empty) : (text[..firstSpace], text[firstSpace..]);
    }

    private string? Qualify(string file, bool wow)
    {
        var path = file.Trim().Replace('/', '\\');
        if (path.StartsWith(@"\??\", StringComparison.Ordinal) || path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            path = path[4..];
        }

        if (path.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
        {
            path = _windows + path[11..];
        }

        if (path.StartsWith(@"System32\", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(@"SysWOW64\", StringComparison.OrdinalIgnoreCase))
        {
            path = _windows + "\\" + path;
        }

        if (IsDriveRooted(path))
        {
            return MapSystemFolder(path, wow);
        }

        // Relative paths and network paths: we cannot be sure where they point.
        if (path.Contains('\\', StringComparison.Ordinal) || path.Contains(':', StringComparison.Ordinal)
            || !KnownExtensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        // A bare name ("ctfmon.exe") is searched like Windows does in the system folders. Not found there: unsure.
        foreach (var folder in new[] { wow ? "SysWOW64" : "System32", string.Empty })
        {
            var candidate = folder.Length == 0 ? $"{_windows}\\{path}" : $"{_windows}\\{folder}\\{path}";
            if (_files.Probe(candidate) == FileState.Exists)
            {
                return candidate;
            }
        }

        return null;
    }

    private string MapSystemFolder(string path, bool wow)
    {
        var sysnative = _windows + @"\Sysnative\";
        if (path.StartsWith(sysnative, StringComparison.OrdinalIgnoreCase))
        {
            return _windows + @"\System32\" + path[sysnative.Length..];
        }

        var system32 = _windows + @"\System32\";
        if (wow && path.StartsWith(system32, StringComparison.OrdinalIgnoreCase))
        {
            return _windows + @"\SysWOW64\" + path[system32.Length..];
        }

        return path;
    }

    /// <summary>File name of a Windows path (backslashes), on any OS.</summary>
    public static string FileName(string path) => path[(path.LastIndexOf('\\') + 1)..];

    private static string Parent(string path)
    {
        var slash = path.LastIndexOf('\\');
        return slash <= 0 ? path : path[..slash];
    }

    private static bool IsDriveRooted(string path) =>
        path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\';

    [GeneratedRegex("%([^%]+)%")]
    private static partial Regex VariablePattern();
}
