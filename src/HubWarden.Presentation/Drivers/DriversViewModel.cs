using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubWarden.Modules.Drivers;

namespace HubWarden.Presentation.Drivers;

public enum DriverFilter
{
    All,
    Updates,
    Old,
    Problems,
    System,
}

/// <summary>"Drivers" tab: lists devices and their drivers, with filters, search and a detail panel.</summary>
public sealed class DriversViewModel : ObservableObject
{
    private readonly Func<CancellationToken, Task<IReadOnlyList<InstalledDriver>>> _listDrivers;
    private readonly Func<CancellationToken, Task<IReadOnlyList<DriverOffer>>> _searchUpdates;
    private readonly Func<Exception, string> _describeUpdateError;
    private DateTimeOffset? _readAt;
    private DateTimeOffset? _checkedAt;
    private string _updateError = string.Empty;
    private bool _isCheckingUpdates;
    private readonly TimeProvider _clock;
    private readonly List<DriverRowViewModel> _all = [];
    private DriverFilter _filter = DriverFilter.All;
    private string _searchText = string.Empty;
    private DriverRowViewModel? _selectedRow;
    private string _summary = "Reading drivers...";
    private string _error = string.Empty;
    private bool _isBusy;
    private bool _isLoaded;

    public DriversViewModel(DriversModule module, TimeProvider clock)
        : this(DriversModule.ListDriversAsync, DriversModule.SearchUpdatesAsync, DriversModule.DescribeUpdateError, clock)
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
    }

    public DriversViewModel(
        Func<CancellationToken, Task<IReadOnlyList<InstalledDriver>>> listDrivers,
        Func<CancellationToken, Task<IReadOnlyList<DriverOffer>>> searchUpdates,
        Func<Exception, string> describeUpdateError,
        TimeProvider clock)
    {
        _listDrivers = listDrivers;
        _searchUpdates = searchUpdates;
        _describeUpdateError = describeUpdateError;
        _clock = clock;
        RefreshCommand = new AsyncRelayCommand(ct => RefreshAsync(checkUpdates: false, ct));
        CheckUpdatesCommand = new AsyncRelayCommand(ct => RefreshAsync(checkUpdates: true, ct), () => IsIdle);
        FilterCommand = new RelayCommand<string>(f =>
        {
            if (Enum.TryParse<DriverFilter>(f, out var filter))
            {
                Filter = filter;
            }
        });
    }

    public string Title { get; } = "Drivers";

    /// <summary>Lines shown with the current filter and search.</summary>
    public ObservableCollection<DriverRowViewModel> Rows { get; } = [];

    /// <summary>Reads the drivers on this PC only (no network). Runs when the tab opens.</summary>
    public IAsyncRelayCommand RefreshCommand { get; }

    /// <summary>Reads the drivers again, then lets Windows ask Windows Update. Only on the user's click.</summary>
    public IAsyncRelayCommand CheckUpdatesCommand { get; }

    /// <summary>Takes a <see cref="DriverFilter"/> name.</summary>
    public IRelayCommand<string> FilterCommand { get; }

    public bool IsLoaded
    {
        get => _isLoaded;
        private set => SetProperty(ref _isLoaded, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                CheckUpdatesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsIdle => !IsBusy;

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string Error
    {
        get => _error;
        private set
        {
            if (SetProperty(ref _error, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error.Length > 0;

    /// <summary>Why Windows Update could not be checked; the local list stays usable.</summary>
    public string UpdateError
    {
        get => _updateError;
        private set
        {
            if (SetProperty(ref _updateError, value))
            {
                OnPropertyChanged(nameof(HasUpdateError));
            }
        }
    }

    public bool HasUpdateError => UpdateError.Length > 0;

    public bool IsCheckingUpdates
    {
        get => _isCheckingUpdates;
        private set => SetProperty(ref _isCheckingUpdates, value);
    }

    public DriverFilter Filter
    {
        get => _filter;
        set
        {
            if (SetProperty(ref _filter, value))
            {
                OnPropertyChanged(nameof(IsAllFilter));
                OnPropertyChanged(nameof(IsUpdatesFilter));
                OnPropertyChanged(nameof(IsOldFilter));
                OnPropertyChanged(nameof(IsProblemsFilter));
                OnPropertyChanged(nameof(IsSystemFilter));
                OnPropertyChanged(nameof(IsSystemNoteVisible));
                ApplyFilter();
            }
        }
    }

    public bool IsAllFilter => Filter == DriverFilter.All;

    public bool IsUpdatesFilter => Filter == DriverFilter.Updates;

    public bool IsOldFilter => Filter == DriverFilter.Old;

    public bool IsProblemsFilter => Filter == DriverFilter.Problems;

    public bool IsSystemFilter => Filter == DriverFilter.System;

    /// <summary>Explains why Windows' own drivers are folded away.</summary>
    public bool IsSystemNoteVisible => IsSystemFilter;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    public DriverRowViewModel? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (SetProperty(ref _selectedRow, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(HasNoSelection));
            }
        }
    }

    public bool HasSelection => SelectedRow is not null;

    public bool HasNoSelection => SelectedRow is null;

    // Counters: "your" drivers exclude the ones shipped inside Windows.
    public int DriverCount => Mine.Count();

    public int UpToDateCount => Mine.Count(r => r.Status == DriverStatus.UpToDate);

    public int UpdateCount => Mine.Count(r => r.Status == DriverStatus.UpdateAvailable);

    public int OldCount => Mine.Count(r => r.Status == DriverStatus.Old);

    public int ProblemCount => _all.Count(r => r.Status == DriverStatus.Problem);

    public int SystemCount => _all.Count(r => r.Driver.IsSystem);

    public string AllLabel => Label("All", DriverCount);

    public string UpdatesLabel => Label("Updates", UpdateCount);

    public string OldLabel => Label("Old", OldCount);

    public string ProblemsLabel => Label("Problems", ProblemCount);

    public string SystemLabel => Label("Windows drivers", SystemCount);

    public bool IsEmpty => IsLoaded && Rows.Count == 0;

    private IEnumerable<DriverRowViewModel> Mine => _all.Where(r => !r.Driver.IsSystem);

    /// <summary>First local read when the tab opens. Windows Update is only asked on the user's click.</summary>
    public Task EnsureLoadedAsync() => IsLoaded || IsBusy ? Task.CompletedTask : RefreshCommand.ExecuteAsync(null);

    private async Task RefreshAsync(bool checkUpdates, CancellationToken cancellationToken)
    {
        IsBusy = true;
        Error = string.Empty;
        UpdateError = string.Empty;
        try
        {
            Summary = "Reading drivers...";
            var drivers = await _listDrivers(cancellationToken).ConfigureAwait(true);
            var previousOffers = _all.Where(r => r.Offer is not null).ToDictionary(r => r.Driver.InstanceId, r => r.Offer!, StringComparer.OrdinalIgnoreCase);
            var selectedId = SelectedRow?.Driver.InstanceId;
            _all.Clear();
            _all.AddRange(drivers
                .Select(d => new DriverRowViewModel(d))
                .OrderByDescending(r => r.Status == DriverStatus.Problem)
                .ThenBy(r => r.Driver.Category, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase));
            _readAt = _clock.GetLocalNow();

            // A plain re-read keeps what Windows Update said last time, if the driver did not change since.
            var kept = _all
                .Select(r => (Row: r, Offer: previousOffers.GetValueOrDefault(r.Driver.InstanceId)))
                .Where(p => p.Offer is not null && DriverOfferMatcher.IsNewer(p.Offer, p.Row.Driver));
            foreach (var (row, offer) in kept)
            {
                row.Offer = offer;
            }

            IsLoaded = true;
            Refreshed(selectedId);

            if (checkUpdates)
            {
                await CheckUpdatesAsync(cancellationToken).ConfigureAwait(true);
                Refreshed(selectedId);
            }
        }
        catch (OperationCanceledException)
        {
            Summary = "Cancelled.";
        }
#pragma warning disable CA1031 // Shown to the user instead of crashing the app.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Error = ex.Message;
            Summary = "The drivers could not be read.";
        }
        finally
        {
            IsBusy = false;
            IsCheckingUpdates = false;
        }
    }

    // Windows Update is asked by Windows itself; a failure there keeps the local list usable.
    private async Task CheckUpdatesAsync(CancellationToken cancellationToken)
    {
        IsCheckingUpdates = true;
        Summary = $"{DriverCount} drivers · checking Windows Update (this can take a minute)...";
        try
        {
            var offers = await _searchUpdates(cancellationToken).ConfigureAwait(true);
            var matches = DriverOfferMatcher.Match(_all.Select(r => r.Driver), offers);
            foreach (var row in _all)
            {
                row.Offer = matches.GetValueOrDefault(row.Driver.InstanceId);
            }

            _checkedAt = _clock.GetLocalNow();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
#pragma warning disable CA1031 // Shown to the user; the inventory stays on screen.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            UpdateError = _describeUpdateError(ex);
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    private void Refreshed(string? selectedId)
    {
        Summary = BuildSummary();
        OnCountsChanged();
        ApplyFilter();
        SelectedRow = Rows.FirstOrDefault(r => r.Driver.InstanceId == selectedId) ?? Rows.FirstOrDefault();
    }

    private string BuildSummary()
    {
        var check = _checkedAt is { } at
            ? $"checked with Windows Update at {at:HH:mm}"
            : $"read at {_readAt:HH:mm} · click Check for updates to ask Windows Update";
        return $"{DriverCount} drivers · {check} · HubWarden sends nothing about your PC";
    }

    private void ApplyFilter()
    {
        var search = SearchText.Trim();
        var visible = _all.Where(r => Filter switch
        {
            DriverFilter.Updates => r.Status == DriverStatus.UpdateAvailable,
            DriverFilter.Old => r.Status == DriverStatus.Old,
            DriverFilter.Problems => r.Status == DriverStatus.Problem,
            DriverFilter.System => r.Driver.IsSystem,
            _ => !r.Driver.IsSystem,
        }).Where(r => r.Matches(search));

        Rows.Clear();
        foreach (var row in visible)
        {
            Rows.Add(row);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    private void OnCountsChanged()
    {
        foreach (var name in new[]
        {
            nameof(DriverCount), nameof(UpToDateCount), nameof(UpdateCount), nameof(OldCount), nameof(ProblemCount), nameof(SystemCount),
            nameof(AllLabel), nameof(UpdatesLabel), nameof(OldLabel), nameof(ProblemsLabel), nameof(SystemLabel),
        })
        {
            OnPropertyChanged(name);
        }
    }

    private static string Label(string text, int count) => $"{text} {count.ToString(CultureInfo.CurrentCulture)}";
}
