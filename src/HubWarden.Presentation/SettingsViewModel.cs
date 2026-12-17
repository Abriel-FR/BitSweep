using System.Globalization;
using System.Reflection;
using HubWarden.Core.Elevation;
using HubWarden.Core.Logging;
using HubWarden.Core.Restore;
using HubWarden.Presentation.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HubWarden.Presentation;

public enum MessageKind
{
    None,
    Success,
    Warning,
    Error,
}

public sealed class SettingsViewModel : ObservableObject
{
    private readonly IRestorePointService _restorePoints;
    private readonly AppUpdateService? _updates;
    private string _message = string.Empty;
    private MessageKind _messageKind;
    private AvailableUpdate? _update;
    private string? _installerPath;
    private string _updateStatus = "Not checked yet. HubWarden only looks for a new version when you ask.";
    private MessageKind _updateKind;
    private double _downloadProgress;
    private bool _isUpdateBusy;

    public SettingsViewModel(IRestorePointService restorePoints, AppUpdateService? updates = null)
    {
        _restorePoints = restorePoints;
        _updates = updates;
        CreateRestorePointCommand = new AsyncRelayCommand(CreateRestorePointAsync);
        CheckUpdateCommand = new AsyncRelayCommand(CheckUpdateAsync, () => _updates is not null && !IsUpdateBusy);
        DownloadUpdateCommand = new AsyncRelayCommand(DownloadUpdateAsync, () => Update is not null && _installerPath is null && !IsUpdateBusy);
        RunInstallerCommand = new AsyncRelayCommand(RunInstallerAsync, () => _installerPath is not null && !IsUpdateBusy);
    }

    // ---- S-07: new HubWarden version ----

    /// <summary>Looks for a newer release on GitHub (public data only).</summary>
    public IAsyncRelayCommand CheckUpdateCommand { get; }

    /// <summary>Downloads the installer and checks its SHA-256 against the digest GitHub published.</summary>
    public IAsyncRelayCommand DownloadUpdateCommand { get; }

    /// <summary>Checks the downloaded installer once more, then starts it (Windows asks for admin rights).</summary>
    public IAsyncRelayCommand RunInstallerCommand { get; }

    /// <summary>Starts the verified installer; set by the view. Returns false if it could not start.</summary>
    public Func<string, bool>? LaunchInstaller { get; set; }

    /// <summary>Raised when a check finds a newer version (the window shows a badge on Settings).</summary>
    public event EventHandler? UpdateFound;

    public AvailableUpdate? Update
    {
        get => _update;
        private set
        {
            if (SetProperty(ref _update, value))
            {
                OnPropertyChanged(nameof(HasUpdate));
                OnPropertyChanged(nameof(ReleasePage));
                DownloadUpdateCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool HasUpdate => Update is not null;

    public Uri ReleasePage => Update?.Page ?? new Uri($"https://github.com/{AppUpdate.Repository}/releases");

    public bool IsInstallerReady => _installerPath is not null;

    public string UpdateStatus
    {
        get => _updateStatus;
        private set => SetProperty(ref _updateStatus, value);
    }

    public MessageKind UpdateKind
    {
        get => _updateKind;
        private set => SetProperty(ref _updateKind, value);
    }

    public double DownloadProgress
    {
        get => _downloadProgress;
        private set => SetProperty(ref _downloadProgress, value);
    }

    public bool IsUpdateBusy
    {
        get => _isUpdateBusy;
        private set
        {
            if (SetProperty(ref _isUpdateBusy, value))
            {
                CheckUpdateCommand.NotifyCanExecuteChanged();
                DownloadUpdateCommand.NotifyCanExecuteChanged();
                RunInstallerCommand.NotifyCanExecuteChanged();
            }
        }
    }

    private async Task CheckUpdateAsync(CancellationToken cancellationToken)
    {
        if (_updates is null)
        {
            return;
        }

        IsUpdateBusy = true;
        try
        {
            var update = await _updates.CheckAsync(AppUpdate.ParseVersion(Version), cancellationToken).ConfigureAwait(true);
            if (update is not null && update.Version != Update?.Version)
            {
                _installerPath = null;
                OnPropertyChanged(nameof(IsInstallerReady));
            }

            Update = update;
            UpdateKind = update is null ? MessageKind.Success : MessageKind.Warning;
            UpdateStatus = update is null
                ? $"HubWarden {Version} is the latest version."
                : $"HubWarden {update.Version}{(update.IsPreview ? " (preview)" : string.Empty)} is available. You have {Version}.";
            AppLog.Current.Info("update", update is null ? "check: up to date" : string.Create(CultureInfo.InvariantCulture, $"check: {update.Version} available"));
            if (update is not null)
            {
                UpdateFound?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            AppLog.Current.Info("update", "check failed: " + ex.GetType().Name);
            UpdateKind = MessageKind.Error;
            UpdateStatus = "Could not reach GitHub. Check your connection and try again.";
        }
        finally
        {
            IsUpdateBusy = false;
        }
    }

    private async Task DownloadUpdateAsync(CancellationToken cancellationToken)
    {
        if (_updates is null || Update is not { } update)
        {
            return;
        }

        IsUpdateBusy = true;
        DownloadProgress = 0;
        try
        {
            UpdateKind = MessageKind.None;
            UpdateStatus = $"Downloading HubWarden {update.Version}...";
            _installerPath = await _updates.DownloadAsync(update, new Progress<double>(p => DownloadProgress = p * 100), cancellationToken).ConfigureAwait(true);
            UpdateKind = MessageKind.Success;
            UpdateStatus = $"HubWarden {update.Version} is downloaded and matches the checksum published on GitHub. Ready to install.";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _installerPath = null;
            UpdateKind = MessageKind.Error;
            UpdateStatus = ex is InvalidDataException ? ex.Message : "The download failed. Try again later.";
            AppLog.Current.Info("update", "download failed: " + ex.GetType().Name);
        }
        finally
        {
            OnPropertyChanged(nameof(IsInstallerReady));
            IsUpdateBusy = false;
        }
    }

    private async Task RunInstallerAsync(CancellationToken cancellationToken)
    {
        if (_installerPath is not { } path || Update is not { } update || LaunchInstaller is null)
        {
            return;
        }

        IsUpdateBusy = true;
        try
        {
            if (!await AppUpdateService.IsIntactAsync(path, update.InstallerSha256, cancellationToken).ConfigureAwait(true))
            {
                File.Delete(path);
                _installerPath = null;
                UpdateKind = MessageKind.Error;
                UpdateStatus = "The installer changed on disk since it was checked. It was deleted: download it again.";
                return;
            }

            if (!LaunchInstaller(path))
            {
                UpdateKind = MessageKind.Warning;
                UpdateStatus = "The installer did not start (administrator permission declined?).";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _installerPath = null;
            UpdateKind = MessageKind.Error;
            UpdateStatus = "The downloaded installer could not be read. Download it again.";
        }
        finally
        {
            OnPropertyChanged(nameof(IsInstallerReady));
            IsUpdateBusy = false;
        }
    }

    public static string Version =>
        typeof(SettingsViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    public IAsyncRelayCommand CreateRestorePointCommand { get; }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public MessageKind MessageKind
    {
        get => _messageKind;
        private set => SetProperty(ref _messageKind, value);
    }

    private async Task CreateRestorePointAsync(CancellationToken cancellationToken)
    {
        MessageKind = MessageKind.None;
        var result = await _restorePoints.CreateAsync("Manual restore point", cancellationToken);
        Message = result.Succeeded
            ? "Restore point created. Windows keeps at most one automatic point per 24 hours, so a recent one may have been reused."
            : result.Message ?? ElevationMessages.Describe(result.Code);
        MessageKind = result.Code switch
        {
            ElevationExitCode.Success => MessageKind.Success,
            ElevationExitCode.UserCancelled or ElevationExitCode.RestoreDisabled => MessageKind.Warning,
            _ => MessageKind.Error,
        };
    }
}
