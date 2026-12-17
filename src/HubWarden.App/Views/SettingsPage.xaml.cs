using HubWarden.Presentation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
        ViewModel.LaunchInstaller = LaunchInstaller;
        InitializeComponent();
    }

    // Starts the verified installer; Windows shows its own UAC prompt (Inno Setup).
    private static bool LaunchInstaller(string path)
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            return process is not null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    public SettingsViewModel ViewModel { get; }

    public static string Version => $"v{SettingsViewModel.Version}";

    public static InfoBarSeverity ToSeverity(MessageKind kind) => kind switch
    {
        MessageKind.Success => InfoBarSeverity.Success,
        MessageKind.Warning => InfoBarSeverity.Warning,
        MessageKind.Error => InfoBarSeverity.Error,
        _ => InfoBarSeverity.Informational,
    };

    public static bool HasMessage(MessageKind kind) => kind != MessageKind.None;
}
