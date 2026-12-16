namespace HubWarden.Modules.Drivers;

public static class DriverRules
{
    /// <summary>A driver older than this, with no update on Windows Update, gets the "Old" badge.</summary>
    public const int OldAfterYears = 5;

    public static DriverStatus Evaluate(InstalledDriver driver, DriverOffer? offer, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(driver);
        if (driver.HasProblem)
        {
            return DriverStatus.Problem;
        }

        if (offer is not null)
        {
            return DriverStatus.UpdateAvailable;
        }

        // Windows' own drivers follow Windows updates: their date says nothing useful.
        return !driver.IsInbox && driver.Date is { } date && date < today.AddYears(-OldAfterYears)
            ? DriverStatus.Old
            : DriverStatus.UpToDate;
    }
}
