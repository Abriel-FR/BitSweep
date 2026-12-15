using System.Collections.ObjectModel;
using System.Windows.Input;
using Hubwarden.Core.Modules;
using Hubwarden.Modules.Disk;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Hubwarden.Presentation.Disk;

/// <summary>"Disk usage" tab: pick a drive or folder, scan it, browse the size tree.</summary>
public sealed class DiskViewModel : ObservableObject
{
    private readonly Func<IReadOnlyList<DriveSummary>> _listDrives;
    private readonly Func<string, long?, IProgress<ScanProgress>?, CancellationToken, Task<DiskNode>> _scan;
    private DriveSummary? _selectedDrive;
    private string? _folder;
    private DiskNode? _root;
    private double _progress;
    private bool _isIndeterminate;
    private string _status = "Choose a drive or a folder, then scan.";
    private bool _hasError;
    private bool _isScanning;

    public DiskViewModel(DiskModule module)
        : this(DriveCatalog.GetDrives, DiskScanner.ScanAsync)
    {
        ArgumentNullException.ThrowIfNull(module);
        Title = module.Title;
        Description = module.Description;
    }

    public DiskViewModel(
        Func<IReadOnlyList<DriveSummary>> listDrives,
        Func<string, long?, IProgress<ScanProgress>?, CancellationToken, Task<DiskNode>> scan)
    {
        _listDrives = listDrives;
        _scan = scan;
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => ScanTarget is not null);
        CancelCommand = ScanCommand.CreateCancelCommand();
        RefreshDrivesCommand = new RelayCommand(RefreshDrives);
        RefreshDrives();
    }

    public string Title { get; } = "Disk usage";

    public string Description { get; } = string.Empty;

    public ObservableCollection<DriveSummary> Drives { get; } = [];

    /// <summary>Flattened, visible lines of the tree.</summary>
    public ObservableCollection<DiskRowViewModel> Rows { get; } = [];

    public IAsyncRelayCommand ScanCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand RefreshDrivesCommand { get; }

    public DiskNode? Root
    {
        get => _root;
        private set => SetProperty(ref _root, value);
    }

    public DriveSummary? SelectedDrive
    {
        get => _selectedDrive;
        set
        {
            SetProperty(ref _selectedDrive, value);
            if (value is not null)
            {
                Folder = null;
            }

            OnScanTargetChanged();
        }
    }

    /// <summary>Folder chosen with the folder picker; takes precedence over the drive.</summary>
    public string? Folder
    {
        get => _folder;
        set
        {
            if (SetProperty(ref _folder, value))
            {
                OnScanTargetChanged();
            }
        }
    }

    public string? ScanTarget => Folder ?? SelectedDrive?.RootPath;

    public double Progress
    {
        get => _progress;
        private set => SetProperty(ref _progress, value);
    }

    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        private set => SetProperty(ref _isIndeterminate, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                OnPropertyChanged(nameof(IsIdle));
            }
        }
    }

    public bool IsIdle => !IsScanning;

    private void OnScanTargetChanged()
    {
        OnPropertyChanged(nameof(ScanTarget));
        ScanCommand.NotifyCanExecuteChanged();
    }

    private void RefreshDrives()
    {
        var previous = SelectedDrive?.RootPath;
        Drives.Clear();
        foreach (var d in _listDrives())
        {
            Drives.Add(d);
        }

        SelectedDrive = Drives.FirstOrDefault(d => string.Equals(d.RootPath, previous, StringComparison.OrdinalIgnoreCase)) ?? Drives.FirstOrDefault();
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        var target = ScanTarget;
        if (target is null)
        {
            return;
        }

        // A whole drive: compare with the used space to show a percentage and what could not be read.
        var isDriveRoot = Folder is null;
        long? expected = isDriveRoot ? SelectedDrive?.UsedBytes : null;

        IsScanning = true;
        HasError = false;
        IsIndeterminate = expected is null;
        Progress = 0;
        Status = $"Scanning {target}...";
        Root = null;
        Rows.Clear();

        var progress = new Progress<ScanProgress>(p =>
        {
            if (p.Percent >= 0)
            {
                Progress = p.Percent;
            }

            Status = p.Status;
        });

        var started = DateTime.UtcNow;
        try
        {
            Root = await _scan(target, expected, progress, cancellationToken);
            ShowRoot();
            Status = $"{target}: {ByteSize.Format(Root.Size)} in {Root.FileCount:N0} files, scanned in {(DateTime.UtcNow - started).TotalSeconds:0} s.";
        }
        catch (OperationCanceledException)
        {
            Status = "Scan cancelled.";
        }
#pragma warning disable CA1031 // Shown to the user instead of crashing the app.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            HasError = true;
            Status = $"Scan failed: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            IsIndeterminate = false;
        }
    }

    private void ShowRoot()
    {
        Rows.Clear();
        if (Root is null)
        {
            return;
        }

        foreach (var child in Root.Children)
        {
            Rows.Add(new DiskRowViewModel(child, 0));
        }
    }
}
