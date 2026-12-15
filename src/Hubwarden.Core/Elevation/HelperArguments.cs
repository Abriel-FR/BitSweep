namespace Hubwarden.Core.Elevation;

/// <summary>
/// Builds and parses the helper command line. Kept in Core so both sides use the
/// same rules and so it is unit-tested.
/// </summary>
public static class HelperArguments
{
    public const int MaxArgumentLength = 256;
    public const int MaxArgumentCount = 8;

    public static string Build(ElevatedCommand command, IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        Validate(arguments);
        var parts = new List<string>(arguments.Count + 1) { command.ToString() };
        parts.AddRange(arguments.Select(Quote));
        return string.Join(' ', parts);
    }

    /// <summary>Parses the helper's argv. Returns false on anything unexpected.</summary>
    public static bool TryParse(IReadOnlyList<string> argv, out ElevatedCommand command, out IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(argv);
        command = default;
        arguments = [];
        if (argv.Count == 0 || argv.Count > MaxArgumentCount + 1)
        {
            return false;
        }

        // Enum.TryParse accepts numbers ("0"), so require a defined name.
        if (!Enum.TryParse(argv[0], ignoreCase: false, out command)
            || !Enum.IsDefined(command)
            || char.IsDigit(argv[0][0]))
        {
            return false;
        }

        var rest = argv.Skip(1).ToArray();
        if (!IsValid(rest))
        {
            return false;
        }

        arguments = rest;
        return true;
    }

    private static void Validate(IReadOnlyList<string> arguments)
    {
        if (!IsValid(arguments))
        {
            throw new ArgumentException("Helper arguments must be at most 8 printable strings of 256 characters, without quotes.", nameof(arguments));
        }
    }

    private static bool IsValid(IReadOnlyList<string> arguments) =>
        arguments.Count <= MaxArgumentCount
        && arguments.All(a => a.Length is > 0 and <= MaxArgumentLength
            && !a.Contains('"', StringComparison.Ordinal)
            && !a.EndsWith('\\')
            && !a.Any(char.IsControl));

    private static string Quote(string value) => $"\"{value}\"";
}
