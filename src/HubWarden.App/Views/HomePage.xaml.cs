using HubWarden.Presentation.Home;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>Home page ("PC health"). Logic lives in HomeViewModel.</summary>
public sealed partial class HomePage : Page
{
    private DispatcherQueueTimer? _loadTimer;
    private bool _reading;

    public HomePage()
    {
        InitializeComponent();
        Unloaded += (_, _) => _loadTimer?.Stop();
    }

    public HomeViewModel ViewModel { get; private set; } = null!;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (HomeViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        StartLoadTimer();
        await ViewModel.EnsureLoadedAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        _loadTimer?.Stop();
        base.OnNavigatedFrom(e);
    }

    // Processor and graphics load, every 2 s while this page is on screen only (no background work).
    private void StartLoadTimer()
    {
        _loadTimer ??= DispatcherQueue.CreateTimer();
        _loadTimer.Interval = TimeSpan.FromSeconds(2);
        _loadTimer.Tick -= OnLoadTick;
        _loadTimer.Tick += OnLoadTick;
        _loadTimer.Start();
        OnLoadTick(_loadTimer, null);
    }

    private async void OnLoadTick(DispatcherQueueTimer sender, object? args)
    {
        if (_reading)
        {
            return;
        }

        _reading = true;
        try
        {
            var load = await Task.Run(ViewModel.ReadLoad);
            ViewModel.ApplyLoad(load);
        }
        finally
        {
            _reading = false;
        }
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

    // Wide = mockup layout, Medium = score and machine stacked, Narrow = cards 2 x 2 (widths in page pixels).
    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e) =>
        VisualStateManager.GoToState(this, StateFor(e.NewSize.Width), false);

    /// <summary>Layout by page width in view pixels (so zooming out to 50 % doubles it).</summary>
    internal static string StateFor(double width) =>
        width >= 1500 ? "UltraWide" : width >= 1180 ? "Wide" : width >= 840 ? "Medium" : "Narrow";

    public static Visibility Not(bool value) => value ? Visibility.Collapsed : Visibility.Visible;
}
