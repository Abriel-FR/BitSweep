using System.Globalization;

namespace HubWarden.Modules.Drivers;

public static class DriverDate
{
    public static string Format(DateOnly? date) =>
        date is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "unknown date";
}
