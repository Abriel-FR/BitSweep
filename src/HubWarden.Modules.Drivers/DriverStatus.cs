namespace HubWarden.Modules.Drivers;

public enum DriverStatus
{
    UpToDate,
    UpdateAvailable,
    Old,
    Problem,
}

/// <summary>Plain-English text for device problems and statuses (English UI; localised later).</summary>
public static class DriverText
{
    public static string Status(DriverStatus status) => status switch
    {
        DriverStatus.UpdateAvailable => "Update available",
        DriverStatus.Old => "Old",
        DriverStatus.Problem => "Problem",
        _ => "Up to date",
    };

    /// <summary>Device Manager problem codes (CM_PROB_*) most users meet, in plain words.</summary>
    public static string Problem(int code) => code switch
    {
        0 => "Working properly.",
        1 or 18 => "The driver is not set up correctly. Reinstalling it usually fixes this.",
        3 => "The driver may be damaged, or Windows is low on memory.",
        10 => "The device cannot start.",
        12 => "The device cannot find enough free resources.",
        14 => "The device needs a restart of the PC to work.",
        19 => "Windows cannot start the device: its settings in the registry are damaged.",
        21 => "Windows is removing the device.",
        InstalledDriver.DisabledProblemCode => "The device is turned off (disabled in Device Manager).",
        24 => "The device is not present or not working properly.",
        28 => "No driver is installed for this device.",
        31 => "Windows cannot load the driver for this device.",
        39 => "Windows cannot load the driver: it may be damaged or missing.",
        43 => "Windows stopped the device because it reported problems.",
        45 => "The device is not connected right now.",
        48 => "Windows blocked the driver because it is known to cause problems.",
        52 => "Windows cannot check the driver's digital signature.",
        _ => $"Windows reports a problem with this device (code {code}).",
    };
}
