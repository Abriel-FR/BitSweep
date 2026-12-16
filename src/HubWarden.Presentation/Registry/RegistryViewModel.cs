using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubWarden.Core.Logging;
using HubWarden.Core.Modules;
using HubWarden.Modules.Registry;

namespace HubWarden.Presentation.Registry;

public enum RegistryFilter
{
    All,
    SafeToRemove,
    ToCheck,
    Hijackable,
}

/// <summary>"Registry" tab: read-only analysis of orphan references and unusual startup hooks.</summary>
public sealed class RegistryViewModel : ObservableObject
{
    private readonly Func<IProgress<ScanProgress>?, CancellationToken, Task<IReadOnlyList<RegistryIssue>>> _analyze;
    private readonly TimeProvider _clock;
    private readonly List<RegistryRowViewModel> _all = [];
    private RegistryFilter _filter = RegistryFilter.All;
    private string _searchText = string.Empty;
    private RegistryRowViewModel? _selectedRow;
    private string _summary = "Not analysed yet.";
    private string _error = string.Empty;
    private bool _isBusy;
    private bool _isLoaded;
    private DateTimeOffset? _analysedAt;

    public RegistryViewModel(RegistryModule module, TimeProvider clock)
        : this(RegistryModule.AnalyzeAsync, clock)
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
    }

    public RegistryViewModel(
        Func<IProgress<ScanProgress>?, CancellationToken, Task<IReadOnlyList<RegistryIssue>>> analyze,
        TimeProvider clock)
    {
        _analyze = analyze;
        _clock = clock;
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync, () => !IsBusy);
        FilterCommand = new RelayCommand<string>(f =>
        {
            if (Enum.TryParse<RegistryFilter>(f, out var filter))
            {
                // The KPI cards are the filters: clicking the active one goes back to "All".
                Filter = filter == Filter ? RegistryFilter.All : filter;
            }
        });
    }

    public string Title { get; } = "Registry";

    public ObservableCollection<RegistryRowViewModel> Rows { get; } = [];

    /// <summary>Reads the registry again (read-only, no admin rights, no network).</summary>
    public IAsyncRelayCommand AnalyzeCommand { get; }

    public IRelayCommand<string> FilterCommand { get; }

    public RegistryFilter Filter
    {
        get => _filter;
        set
        {
            if (SetProperty(ref _filter, value))
            {
                ApplyFilter();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value?.Trim() ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    public RegistryRowViewModel? SelectedRow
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

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                AnalyzeCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public DateTimeOffset? AnalysedAt => _analysedAt;

    public int IssueCount => _all.Count;

    public int SafeCount => _all.Count(r => r.Issue.Risk == RegistryRisk.SafeToRemove);

    public int ToCheckCount => _all.Count(r => r.Issue.Risk == RegistryRisk.ToCheck);

    public int HijackableCount => _all.Count(r => r.IsHijackable);

    /// <summary>The "could be hijacked" card only shows when there is something in it.</summary>
    public bool HasHijackable => HijackableCount > 0;

    public bool IsEmpty => !IsBusy && Rows.Count == 0;

    /// <summary>Shown when the analysis found nothing at all.</summary>
    public bool IsClean => _isLoaded && !IsBusy && !HasError && _all.Count == 0;

    public string EmptyText => IsClean
        ? "Nothing to clean: no entry points to a missing file and no unusual startup hook was found."
        : "No entry matches this filter.";

    public async Task EnsureLoadedAsync()
    {
        if (!_isLoaded && !IsBusy)
        {
            await AnalyzeCommand.ExecuteAsync(null).ConfigureAwait(true);
        }
    }

    private async Task AnalyzeAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        Error = string.Empty;
        Summary = "Analysing the registry...";
        var progress = new Progress<ScanProgress>(p => Summary = p.Status);
        try
        {
            var issues = await _analyze(progress, cancellationToken).ConfigureAwait(true);
            _all.Clear();
            _all.AddRange(issues
                .OrderBy(i => i.Category == RegistryCategory.Persistence ? 0 : i.InUserWritableFolder ? 1 : 2)
                .ThenBy(i => i.Category)
                .ThenBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(i => new RegistryRowViewModel(i)));
            _analysedAt = _clock.GetUtcNow();
            _isLoaded = true;
            AppLog.Current.Info("registry", $"Analysis: {SafeCount} safe to remove, {ToCheckCount} to check.");
        }
        catch (OperationCanceledException)
        {
            Summary = "Analysis cancelled.";
            return;
        }
#pragma warning disable CA1031 // Any read error is shown to the user instead of crashing the app.
        catch (Exception e)
#pragma warning restore CA1031
        {
            Error = e.Message;
            AppLog.Current.Error("registry", "Analysis failed.", e);
        }
        finally
        {
            IsBusy = false;
        }

        Summary = BuildSummary();
        ApplyFilter();
        OnPropertyChanged(nameof(IssueCount));
        OnPropertyChanged(nameof(SafeCount));
        OnPropertyChanged(nameof(ToCheckCount));
        OnPropertyChanged(nameof(HijackableCount));
        OnPropertyChanged(nameof(HasHijackable));
        OnPropertyChanged(nameof(AnalysedAt));
    }

    private string BuildSummary()
    {
        if (HasError)
        {
            return "The registry could not be read.";
        }

        var when = _analysedAt?.ToLocalTime().ToString("t", CultureInfo.CurrentCulture) ?? string.Empty;
        return _all.Count == 0
            ? $"Analysed at {when}: nothing to clean. Read-only, nothing was changed."
            : $"Analysed at {when}: {_all.Count} {(_all.Count == 1 ? "entry" : "entries")} found. Read-only, nothing was changed.";
    }

    private void ApplyFilter()
    {
        var selected = SelectedRow;
        Rows.Clear();
        foreach (var row in _all.Where(r => Keep(r) && r.Matches(SearchText)))
        {
            Rows.Add(row);
        }

        SelectedRow = selected is not null && Rows.Contains(selected) ? selected : Rows.FirstOrDefault();
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsClean));
        OnPropertyChanged(nameof(EmptyText));
    }

    private bool Keep(RegistryRowViewModel row) => Filter switch
    {
        RegistryFilter.SafeToRemove => row.Issue.Risk == RegistryRisk.SafeToRemove,
        RegistryFilter.ToCheck => row.Issue.Risk == RegistryRisk.ToCheck,
        RegistryFilter.Hijackable => row.IsHijackable,
        _ => true,
    };
}
