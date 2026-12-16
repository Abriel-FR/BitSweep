namespace HubWarden.Core.Elevation;

/// <summary>
/// Packs Windows Update update IDs (GUIDs) into helper arguments and checks them on the helper side.
/// Only GUIDs cross the elevation boundary: never a path, a URL or a command.
/// </summary>
public static class DriverUpdateArguments
{
    private const int IdsPerArgument = 6; // 6 x 36 chars + 5 commas = 221 <= 256.

    public const int MaxUpdates = IdsPerArgument * HelperArguments.MaxArgumentCount;

    public static IReadOnlyList<string> Pack(IEnumerable<string> updateIds)
    {
        ArgumentNullException.ThrowIfNull(updateIds);
        var ids = updateIds
            .Select(id => Guid.TryParse(id, out var guid) ? guid : throw new ArgumentException($"Not an update ID: {id}", nameof(updateIds)))
            .Distinct()
            .Select(g => g.ToString("D"))
            .ToList();
        if (ids.Count is 0 or > MaxUpdates)
        {
            throw new ArgumentException($"Between 1 and {MaxUpdates} updates can be installed at once.", nameof(updateIds));
        }

        return ids.Chunk(IdsPerArgument).Select(chunk => string.Join(',', chunk)).ToList();
    }

    public static bool TryUnpack(IReadOnlyList<string> arguments, out IReadOnlyList<string> updateIds)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        updateIds = [];
        var ids = new List<string>();
        foreach (var part in arguments.SelectMany(a => a.Split(',')))
        {
            if (!Guid.TryParseExact(part, "D", out var guid))
            {
                return false;
            }

            ids.Add(guid.ToString("D"));
        }

        if (ids.Count is 0 or > MaxUpdates)
        {
            return false;
        }

        updateIds = ids.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return true;
    }
}
