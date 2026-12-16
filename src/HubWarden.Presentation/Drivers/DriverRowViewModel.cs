using CommunityToolkit.Mvvm.ComponentModel;
using HubWarden.Modules.Drivers;

namespace HubWarden.Presentation.Drivers;

/// <summary>One device line: name and status on top, category, publisher, version and date below.</summary>
public sealed class DriverRowViewModel(InstalledDriver driver) : ObservableObject
{
    private DriverStatus _status = driver.HasProblem ? DriverStatus.Problem : DriverStatus.UpToDate;

    public InstalledDriver Driver { get; } = driver;

    public string Name => Driver.DeviceName;

    public string Meta => string.Join(" · ", new[] { Driver.Category, Driver.Publisher, Driver.Version, Driver.Date is null ? string.Empty : DriverDate.Format(Driver.Date) }
        .Where(s => s.Length > 0));

    public string InstalledText => Driver.Version.Length == 0
        ? "No driver"
        : $"{Driver.Version} · {DriverDate.Format(Driver.Date)}";

    public string PublisherText => Driver.Publisher.Length > 0 ? Driver.Publisher : "Unknown";

    public string InfText => Driver.InfName.Length > 0 ? Driver.InfName : "None";

    public string HardwareIdText => Driver.HardwareIds.Count > 0 ? Driver.HardwareIds[0] : "None";

    public string ProblemText => DriverText.Problem(Driver.ProblemCode);

    public string SourceText => Driver.IsInbox ? "Included with Windows" : "Installed driver package";

    public DriverStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(StatusKind));
            }
        }
    }

    public string StatusText => DriverText.Status(Status);

    /// <summary>Colour family of the status pill: Good, Warning, Critical or Neutral (see docs/design.md).</summary>
    public string StatusKind => Status switch
    {
        DriverStatus.UpdateAvailable => "Warning",
        DriverStatus.Problem => "Critical",
        DriverStatus.Old => "Neutral",
        _ => "Good",
    };

    public bool Matches(string search) =>
        search.Length == 0
        || Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Driver.Category.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Driver.Publisher.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Driver.Version.Contains(search, StringComparison.OrdinalIgnoreCase);
}
