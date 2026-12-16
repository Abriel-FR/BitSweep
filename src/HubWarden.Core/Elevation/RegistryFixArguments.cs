using System.Text.RegularExpressions;

namespace HubWarden.Core.Elevation;

/// <summary>
/// Packs registry fix fingerprints (12 lowercase hex chars each) into helper arguments.
/// Only fingerprints cross the elevation boundary: the helper analyses the registry itself and fixes
/// only what it found, so the app can never make it touch an arbitrary key.
/// </summary>
public static partial class RegistryFixArguments
{
    private const int IdsPerArgument = 19; // 19 x 12 chars + 18 commas = 246 <= 256.

    public const int MaxFixes = IdsPerArgument * HelperArguments.MaxArgumentCount;

    public static IReadOnlyList<string> Pack(IEnumerable<string> fixIds)
    {
        ArgumentNullException.ThrowIfNull(fixIds);
        var ids = fixIds.Distinct(StringComparer.Ordinal).ToList();
        if (ids.Count is 0 or > MaxFixes || !ids.All(IsValid))
        {
            throw new ArgumentException($"Between 1 and {MaxFixes} valid fix ids are expected.", nameof(fixIds));
        }

        return ids.Chunk(IdsPerArgument).Select(chunk => string.Join(',', chunk)).ToList();
    }

    public static bool TryUnpack(IReadOnlyList<string> arguments, out IReadOnlyList<string> fixIds)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        fixIds = [];
        var ids = arguments.SelectMany(a => a.Split(',')).ToList();
        if (ids.Count is 0 or > MaxFixes || !ids.All(IsValid))
        {
            return false;
        }

        fixIds = ids.Distinct(StringComparer.Ordinal).ToList();
        return true;
    }

    private static bool IsValid(string id) => FixIdPattern().IsMatch(id);

    [GeneratedRegex("^[0-9a-f]{12}$")]
    private static partial Regex FixIdPattern();
}
