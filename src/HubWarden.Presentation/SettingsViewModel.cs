using System.Reflection;
using HubWarden.Core.Elevation;
using HubWarden.Core.Restore;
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
    private string _message = string.Empty;
    private MessageKind _messageKind;

    public SettingsViewModel(IRestorePointService restorePoints)
    {
        _restorePoints = restorePoints;
        CreateRestorePointCommand = new AsyncRelayCommand(CreateRestorePointAsync);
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
