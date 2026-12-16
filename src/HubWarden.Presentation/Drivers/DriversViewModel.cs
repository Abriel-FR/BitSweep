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
        : this(DriversModule.ListDriversAsync, clock)
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
    }

    public DriversViewModel(Func<CancellationToken, Task<IReadOnlyList<InstalledDriver>>> listDrivers, TimeProvider clock)
    {
        _listDrivers = listDrivers;
        _clock = clock;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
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

    public IAsyncRelayCommand RefreshCommand { get; }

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

    /// <summary>First load when the tab opens; later loads come from the "Check again" button.</summary>
    public Task EnsureLoadedAsync() => IsLoaded || IsBusy ? Task.CompletedTask : RefreshCommand.ExecuteAsync(null);

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        Error = string.Empty;
        Summary = "Reading drivers...";
        try
        {
            var drivers = await _listDrivers(cancellationToken).ConfigureAwait(true);
            var selectedId = SelectedRow?.Driver.InstanceId;
            _all.Clear();
            _all.AddRange(drivers
                .Select(d => new DriverRowViewModel(d))
                .OrderByDescending(r => r.Status == DriverStatus.Problem)
                .ThenBy(r => r.Driver.Category, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase));
            IsLoaded = true;
            Summary = $"{DriverCount} drivers · {SystemCount} Windows drivers folded away · read {_clock.GetLocalNow():HH:mm} · nothing about your PC is sent anywhere";
            OnCountsChanged();
            ApplyFilter();
            SelectedRow = Rows.FirstOrDefault(r => r.Driver.InstanceId == selectedId) ?? Rows.FirstOrDefault();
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
        }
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
