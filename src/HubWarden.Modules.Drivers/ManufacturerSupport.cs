namespace HubWarden.Modules.Drivers;

/// <summary>Official driver download page of a hardware maker.</summary>
public sealed record ManufacturerLink(string Name, Uri Url);

/// <summary>
/// Fixed list of official support pages, compiled into the app. Generic pages only: the URL never
/// contains a model, a hardware ID or anything else about this PC, and nothing is downloaded
/// automatically. Opening the page is the user's choice.
/// </summary>
public static class ManufacturerSupport
{
    // Matched against the driver publisher and the device maker, in this order (first match wins).
    private static readonly (string[] Keys, ManufacturerLink Link)[] Links =
    [
        (["NVIDIA"], new("NVIDIA", new Uri("https://www.nvidia.com/en-us/drivers/"))),
        (["Advanced Micro Devices", "AMD"], new("AMD", new Uri("https://www.amd.com/en/support/download/drivers.html"))),
        (["Intel"], new("Intel", new Uri("https://www.intel.com/content/www/us/en/download-center/home.html"))),
        (["Realtek"], new("Realtek", new Uri("https://www.realtek.com/"))),
        (["Logitech"], new("Logitech", new Uri("https://support.logi.com/"))),
        (["Hewlett-Packard", "HP Inc", "HP"], new("HP", new Uri("https://support.hp.com/drivers"))),
        (["Dell"], new("Dell", new Uri("https://www.dell.com/support/home"))),
        (["Lenovo"], new("Lenovo", new Uri("https://support.lenovo.com/"))),
        (["ASUSTeK", "ASUS"], new("ASUS", new Uri("https://www.asus.com/support/download-center/"))),
        (["Micro-Star", "MSI"], new("MSI", new Uri("https://www.msi.com/support"))),
        (["Gigabyte"], new("Gigabyte", new Uri("https://www.gigabyte.com/Support"))),
        (["Acer"], new("Acer", new Uri("https://www.acer.com/support"))),
        (["Samsung"], new("Samsung", new Uri("https://www.samsung.com/support/"))),
        (["Canon"], new("Canon", new Uri("https://global.canon/en/support/"))),
        (["Epson"], new("Epson", new Uri("https://epson.com/support"))),
        (["Brother"], new("Brother", new Uri("https://support.brother.com/"))),
        (["Creative"], new("Creative", new Uri("https://support.creative.com/"))),
    ];

    public static IEnumerable<ManufacturerLink> All => Links.Select(l => l.Link);

    public static ManufacturerLink? Find(InstalledDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        return Find(driver.Provider) ?? Find(driver.Manufacturer);
    }

    private static ManufacturerLink? Find(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var words = name.Split([' ', ',', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var (keys, link) in Links)
        {
            foreach (var key in keys)
            {
                // Multi-word or hyphenated keys match as text; short keys ("HP", "AMD") only as a whole word.
                var hit = key.Contains(' ', StringComparison.Ordinal) || key.Contains('-', StringComparison.Ordinal) || key.Length > 4
                    ? name.Contains(key, StringComparison.OrdinalIgnoreCase)
                    : words.Contains(key, StringComparer.OrdinalIgnoreCase);
                if (hit)
                {
                    return link;
                }
            }
        }

        return null;
    }
}
