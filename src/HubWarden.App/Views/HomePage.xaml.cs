using HubWarden.Presentation.Home;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>Home page ("PC health"). Logic lives in HomeViewModel.</summary>
public sealed partial class HomePage : Page
{
    public HomePage() => InitializeComponent();

    public HomeViewModel ViewModel { get; private set; } = null!;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (HomeViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        await ViewModel.EnsureLoadedAsync();
    }

    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tab })
        {
            if (tab == HealthScore.WindowsSecurity)
            {
                OnOpenWindowsSecurity(sender, e);
                return;
            }

            ViewModel.OpenTabCommand.Execute(tab);
        }
    }

    // Opens Windows' own Security app (built-in URI scheme, nothing to download).
    private async void OnOpenWindowsSecurity(object sender, RoutedEventArgs e) =>
        await Windows.System.Launcher.LaunchUriAsync(new Uri("windowsdefender:"));

    public static Visibility Not(bool value) => value ? Visibility.Collapsed : Visibility.Visible;
}
