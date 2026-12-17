using HubWarden.Presentation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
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

    public static string AboutLine => $"HubWarden {Version} · GPL-3.0 · free and open source.";

    // Sub-menu: brings the chosen section to the top of the column.
    private void OnSectionChosen(object sender, SelectionChangedEventArgs e)
    {
        FrameworkElement? target = SectionList.SelectedIndex switch
        {
            0 => AppearanceSection,
            1 => PrivacySection,
            2 => ProtectionSection,
            3 => AboutSection,
            _ => null,
        };
        target?.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0, AnimationDesired = true });
    }

    private void OnOpenLogs(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(SettingsViewModel.LogsFolder);
            // Full path to explorer.exe: never resolved from PATH or the current folder.
            var explorer = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(explorer, $"\"{SettingsViewModel.LogsFolder}\"") { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            // Explorer could not start: nothing else to do, the logs stay where they are.
        }
    }

    // Opens the download log in Notepad (full path, never resolved from PATH).
    private void OnOpenDownloadLog(object sender, RoutedEventArgs e)
    {
        try
        {
            var log = SettingsViewModel.DownloadLogPath;
            if (!File.Exists(log))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(log)!);
                File.WriteAllText(log, "No download yet." + Environment.NewLine);
            }

            var notepad = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(notepad, $"\"{log}\"") { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            // Notepad could not start: the log stays in the logs folder (About > Logs).
        }
    }

    // Reset is destructive for preferences, so Windows-style confirmation first.
    private async void OnResetSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ActualTheme,
            Title = "Reset all settings?",
            Content = "Theme and other preferences go back to their defaults. Your scans, backups and logs are kept.",
            PrimaryButtonText = "Reset",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            ViewModel.ResetSettingsCommand.Execute(null);
        }
    }

    public static InfoBarSeverity ToSeverity(MessageKind kind) => kind switch
    {
        MessageKind.Success => InfoBarSeverity.Success,
        MessageKind.Warning => InfoBarSeverity.Warning,
        MessageKind.Error => InfoBarSeverity.Error,
        _ => InfoBarSeverity.Informational,
    };

    public static bool HasMessage(MessageKind kind) => kind != MessageKind.None;
}
