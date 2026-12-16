namespace HubWarden.Modules.Cve.Data;

/// <summary>The parts of a CPE 2.3 name that matter for matching: cpe:2.3:part:vendor:product:version:...</summary>
public sealed record CpeName(char Part, string Vendor, string Product, string Version, string TargetSoftware = "*")
{
    /// <summary>
    /// False when the CPE names another platform as target software ("linux", "html5", "android"...).
    /// Empty, "*" and "-" mean any platform; Windows targets are kept.
    /// </summary>
    public bool CanRunOnWindows =>
        TargetSoftware is "" or "*" or "-" || TargetSoftware.StartsWith("windows", StringComparison.OrdinalIgnoreCase);

    /// <summary>Parses "cpe:2.3:a:vendor:product:version:..." (backslash escapes kept out of the values). Null if malformed.</summary>
    public static CpeName? Parse(string? value)
    {
        if (value is null || !value.StartsWith("cpe:2.3:", StringComparison.Ordinal))
        {
            return null;
        }

        var fields = Split(value.AsSpan(8), 9);
        if (fields.Count < 4 || fields[0].Length != 1)
        {
            return null;
        }

        return new CpeName(fields[0][0], fields[1], fields[2], fields[3], fields.Count > 8 ? fields[8] : "*");
    }

    // Splits on ':' not preceded by a backslash and removes the escapes ("adobe\:reader" stays one field).
    private static List<string> Split(ReadOnlySpan<char> text, int max)
    {
        var fields = new List<string>(max);
        var current = new System.Text.StringBuilder();
        for (var i = 0; i < text.Length && fields.Count < max; i++)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
            {
                current.Append(text[++i]);
            }
            else if (c == ':')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        if (fields.Count < max)
        {
            fields.Add(current.ToString());
        }

        return fields;
    }
}
