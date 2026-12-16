using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using HubWarden.Modules.Cve;
using HubWarden.Modules.Cve.Data;

namespace HubWarden.Presentation.Cve;

/// <summary>"Vulnerabilities" tab: installed programs, later matched against published CVEs (locally).</summary>
public sealed class VulnerabilitiesViewModel : ObservableObject
{
    private readonly Func<CancellationToken, Task<IReadOnlyList<InstalledSoftware>>> _listSoftware;
    private readonly Func<IProgress<(double Percent, string Status)>, CancellationToken, Task<SyncResult>> _updateDatabase;
    private readonly List<SoftwareRowViewModel> _all = [];
    private string _databaseText = "Vulnerability database not downloaded yet.";
    private string _updateError = string.Empty;
    private double _progress;
    private string _searchText = string.Empty;
    private SoftwareRowViewModel? _selectedRow;
    private string _summary = "Reading installed software...";
    private string _error = string.Empty;
    private bool _isBusy;
    private bool _isLoaded;

    public VulnerabilitiesViewModel(CveModule module)
        : this(CveModule.ListSoftwareAsync, (progress, ct) => module!.UpdateDatabaseAsync(progress, ct))
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
    }

    public VulnerabilitiesViewModel(
        Func<CancellationToken, Task<IReadOnlyList<InstalledSoftware>>> listSoftware,
        Func<IProgress<(double Percent, string Status)>, CancellationToken, Task<SyncResult>> updateDatabase)
    {
        _listSoftware = listSoftware;
        _updateDatabase = updateDatabase;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        CheckCommand = new AsyncRelayCommand(CheckAsync, () => IsIdle);
    }

    /// <summary>
    /// Downloads the public vulnerability data (whole feeds, nothing about this PC is sent), then compares locally.
    /// Only on the user's click (or a scheduled scan they created).
    /// </summary>
    public IAsyncRelayCommand CheckCommand { get; }

    /// <summary>Size and date of the local vulnerability database.</summary>
    public string DatabaseText
    {
        get => _databaseText;
        private set => SetProperty(ref _databaseText, value);
    }

    /// <summary>Why the database could not be updated; the previous one stays in use.</summary>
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

    /// <summary>Download progress, 0 to 100.</summary>
    public double Progress
    {
        get => _progress;
        private set => SetProperty(ref _progress, value);
    }

    public bool IsIdle => !IsBusy;

    public string Title { get; } = "Vulnerabilities";

    /// <summary>Lines shown with the current search.</summary>
    public ObservableCollection<SoftwareRowViewModel> Rows { get; } = [];

    /// <summary>Reads the installed programs on this PC only (no network). Runs when the tab opens.</summary>
    public IAsyncRelayCommand RefreshCommand { get; }

    public int SoftwareCount => _all.Count;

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
                CheckCommand.NotifyCanExecuteChanged();
            }
        }
    }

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

    public SoftwareRowViewModel? SelectedRow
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

    public bool IsEmpty => IsLoaded && Rows.Count == 0;

    public Task EnsureLoadedAsync() => IsLoaded || IsBusy ? Task.CompletedTask : RefreshCommand.ExecuteAsync(null);

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        Error = string.Empty;
        try
        {
            Summary = "Reading installed software...";
            var software = await _listSoftware(cancellationToken).ConfigureAwait(true);
            var selected = SelectedRow?.Software;
            _all.Clear();
            _all.AddRange(software.Select(s => new SoftwareRowViewModel(s)));
            IsLoaded = true;
            OnPropertyChanged(nameof(SoftwareCount));
            Summary = SoftwareCount == 1 ? "1 program installed." : $"{SoftwareCount} programs installed.";
            ApplyFilter();
            SelectedRow = _all.FirstOrDefault(r => r.Software == selected);
        }
        catch (OperationCanceledException)
        {
            Summary = "Reading cancelled.";
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Error = e.Message;
            Summary = "The installed software could not be read.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        UpdateError = string.Empty;
        try
        {
            var progress = new Progress<(double Percent, string Status)>(p =>
            {
                Progress = p.Percent;
                Summary = p.Status;
            });
            var result = await _updateDatabase(progress, cancellationToken).ConfigureAwait(true);
            DatabaseText = Describe(result);
            if (result.Error is { } error)
            {
                UpdateError = result.UpdatedAt is null
                    ? $"{error} Check your connection and try again."
                    : $"{error} The database from {result.UpdatedAt.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)} is used.";
            }

            Summary = SoftwareCount == 1 ? "1 program installed." : $"{SoftwareCount} programs installed.";
        }
        catch (OperationCanceledException)
        {
            Summary = "Check cancelled.";
        }
        finally
        {
            Progress = 0;
            IsBusy = false;
        }
    }

    public static string Describe(SyncResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.UpdatedAt is null)
        {
            return "Vulnerability database not downloaded yet.";
        }

        return string.Format(
            CultureInfo.CurrentCulture,
            "Vulnerability database: {0:N0} flaws in applications, {1:N0} actively exploited. Updated {2:g}.",
            result.CveCount,
            result.KnownExploitedCount,
            result.UpdatedAt.Value.ToLocalTime());
    }

    private void ApplyFilter()
    {
        Rows.Clear();
        foreach (var row in _all.Where(r => SearchText.Length == 0 || r.Matches(SearchText)))
        {
            Rows.Add(row);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }
}
