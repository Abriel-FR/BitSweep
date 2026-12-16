namespace HubWarden.Modules.Cve;

/// <summary>
/// Compares software versions the way NVD ranges expect: "24.08" = "24.8.0.0" &lt; "24.10",
/// numbers compared as numbers, other parts as text ("3.0.0-beta" &lt; "3.0.0-rc").
/// </summary>
public sealed class VersionComparer : IComparer<string>
{
    public static VersionComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        var a = Split(x);
        var b = Split(y);
        for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            var left = i < a.Length ? a[i] : "0";
            var right = i < b.Length ? b[i] : "0";
            var result = ComparePart(left, right);
            if (result != 0)
            {
                return result;
            }
        }

        return 0;
    }

    private static int ComparePart(string left, string right)
    {
        var leftIsNumber = ulong.TryParse(left, out var l);
        var rightIsNumber = ulong.TryParse(right, out var r);
        if (leftIsNumber && rightIsNumber)
        {
            return l.CompareTo(r);
        }

        // A number beats a label: "1.0" > "1.0-beta" (the missing part counts as 0).
        if (leftIsNumber != rightIsNumber)
        {
            return leftIsNumber ? 1 : -1;
        }

        return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static string[] Split(string? version) =>
        (version ?? string.Empty).Trim().Split(['.', '-', '_', '+', ' '], StringSplitOptions.RemoveEmptyEntries);
}
