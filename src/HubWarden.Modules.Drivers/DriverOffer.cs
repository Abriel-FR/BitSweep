using System.Text.RegularExpressions;

namespace HubWarden.Modules.Drivers;

/// <summary>A driver update that Windows Update offers for this PC (found by Windows itself, signed by Microsoft).</summary>
public sealed record DriverOffer(
    string UpdateId,
    string Title,
    string HardwareId,
    string Provider,
    string Model,
    DateOnly? Date)
{
    /// <summary>WUA gives no version field; driver update titles end with it ("Realtek - Audio - 6.0.9733.1").</summary>
    public string Version => DriverOfferMatcher.VersionFromTitle(Title);
}

/// <summary>Links Windows Update offers to the devices found on the PC. Pure code, unit-tested.</summary>
public static partial class DriverOfferMatcher
{
    /// <summary>
    /// Best offer per device instance id. An offer counts only when it is newer than what is installed:
    /// HubWarden never proposes a downgrade, even when Windows Update ranks an older driver higher.
    /// </summary>
    public static IReadOnlyDictionary<string, DriverOffer> Match(IEnumerable<InstalledDriver> drivers, IReadOnlyList<DriverOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(drivers);
        ArgumentNullException.ThrowIfNull(offers);
        var byHardwareId = offers
            .Where(o => o.HardwareId.Length > 0)
            .GroupBy(o => o.HardwareId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.Date).First(), StringComparer.OrdinalIgnoreCase);

        var matches = new Dictionary<string, DriverOffer>(StringComparer.OrdinalIgnoreCase);
        foreach (var driver in drivers)
        {
            var offer = driver.HardwareIds
                .Select(id => byHardwareId.GetValueOrDefault(id))
                .FirstOrDefault(o => o is not null);
            if (offer is not null && IsNewer(offer, driver))
            {
                matches[driver.InstanceId] = offer;
            }
        }

        return matches;
    }

    public static bool IsNewer(DriverOffer offer, InstalledDriver driver)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(driver);
        if (driver.Version.Length == 0 || driver.Date is null)
        {
            return true;
        }

        if (offer.Date is null || offer.Date < driver.Date)
        {
            return false;
        }

        if (offer.Date > driver.Date)
        {
            return true;
        }

        return System.Version.TryParse(offer.Version, out var offered)
            && System.Version.TryParse(driver.Version, out var installed)
            && offered > installed;
    }

    public static string VersionFromTitle(string title)
    {
        var match = VersionPattern().Match(title ?? string.Empty);
        return match.Success ? match.Value : string.Empty;
    }

    [GeneratedRegex(@"\d+(\.\d+){1,3}(?=\s*\)?\s*$)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex VersionPattern();
}
