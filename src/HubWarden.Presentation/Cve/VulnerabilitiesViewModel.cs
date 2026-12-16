using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubWarden.Modules.Cve;

namespace HubWarden.Presentation.Cve;

/// <summary>"Vulnerabilities" tab: installed programs, later matched against published CVEs (locally).</summary>
public sealed class VulnerabilitiesViewModel : ObservableObject
{
    private readonly Func<CancellationToken, Task<IReadOnlyList<InstalledSoftware>>> _listSoftware;
    private readonly List<SoftwareRowViewModel> _all = [];
    private string _searchText = string.Empty;
    private SoftwareRowViewModel? _selectedRow;
    private string _summary = "Reading installed software...";
    private string _error = string.Empty;
    private bool _isBusy;
    private bool _isLoaded;

    public VulnerabilitiesViewModel(CveModule module)
        : this(CveModule.ListSoftwareAsync)
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
    }

    public VulnerabilitiesViewModel(Func<CancellationToken, Task<IReadOnlyList<InstalledSoftware>>> listSoftware)
    {
        _listSoftware = listSoftware;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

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
        private set => SetProperty(ref _isBusy, value);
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
