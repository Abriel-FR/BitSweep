using System.Text;

namespace HubWarden.Modules.Cve;

/// <summary>
/// Flaws the user marked "Not relevant for me", per program. Kept only on this PC, in a plain text file
/// (one "CVE id TAB program name" per line). A new CVE for the same program shows again.
/// </summary>
public sealed class DismissedFlaws
{
    private readonly string? _path;
    private readonly HashSet<(string Cve, string Program)> _items = new(KeyComparer.Instance);

    private DismissedFlaws(string? path) => _path = path;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HubWarden", "dismissed-flaws.txt");

    /// <summary>Not saved anywhere (tests, or when the file cannot be read).</summary>
    public static DismissedFlaws InMemory() => new(null);

    public static DismissedFlaws Load(string path)
    {
        var result = new DismissedFlaws(path);
        try
        {
            foreach (var line in File.Exists(path) ? File.ReadAllLines(path, Encoding.UTF8) : [])
            {
                var tab = line.IndexOf('\t', StringComparison.Ordinal);
                if (tab > 0 && tab < line.Length - 1)
                {
                    result._items.Add((line[..tab], line[(tab + 1)..]));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Unreadable file: start empty, alerts show again rather than stay hidden by mistake.
            _ = e;
        }

        return result;
    }

    public int Count => _items.Count;

    public bool IsDismissed(string program, string cveId) => _items.Contains((cveId, Clean(program)));

    public void Dismiss(string program, IEnumerable<string> cveIds)
    {
        ArgumentNullException.ThrowIfNull(cveIds);
        foreach (var id in cveIds)
        {
            _items.Add((id, Clean(program)));
        }

        Save();
    }

    /// <summary>Shows every flaw of this program again.</summary>
    public void Restore(string program)
    {
        _items.RemoveWhere(i => KeyComparer.Text.Equals(i.Program, Clean(program)));
        Save();
    }

    private static string Clean(string program) => program.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');

    private void Save()
    {
        if (_path is null)
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllLines(_path, _items.Select(i => $"{i.Cve}\t{i.Program}").Order(StringComparer.Ordinal), Encoding.UTF8);
    }

    private sealed class KeyComparer : IEqualityComparer<(string Cve, string Program)>
    {
        public static readonly KeyComparer Instance = new();

        public static StringComparer Text => StringComparer.OrdinalIgnoreCase;

        public bool Equals((string Cve, string Program) x, (string Cve, string Program) y) =>
            Text.Equals(x.Cve, y.Cve) && Text.Equals(x.Program, y.Program);

        public int GetHashCode((string Cve, string Program) obj) =>
            HashCode.Combine(Text.GetHashCode(obj.Cve), Text.GetHashCode(obj.Program));
    }
}
