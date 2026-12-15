using Hubwarden.Core.Elevation;
using Hubwarden.Core.Modules;
using Hubwarden.Core.Restore;
using Hubwarden.Modules.Cve;
using Hubwarden.Modules.Disk;
using Hubwarden.Modules.Drivers;
using Hubwarden.Modules.Registry;
using Hubwarden.Platform;
using Hubwarden.Presentation;
using Hubwarden.Presentation.Disk;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace Hubwarden.App;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => CrashLog.Write(e.ExceptionObject);
        UnhandledException += (_, e) => CrashLog.Write(e.Exception);
        InitializeComponent();
        DebugSettings.XamlResourceReferenceFailed += (_, e) => CrashLog.Write($"XAML resource reference failed: {e.Message}");
        DebugSettings.BindingFailed += (_, e) => CrashLog.Write($"Binding failed: {e.Message}");
        Services = ConfigureServices();
    }

    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = Services.GetRequiredService<MainWindow>();
        _window.Activate();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);

        // One line per tab. Modules are registered statically on purpose (no plugin loading).
        services.AddSingleton<IFeatureModule, RegistryModule>();
        services.AddSingleton<DiskModule>();
        services.AddSingleton<IFeatureModule>(sp => sp.GetRequiredService<DiskModule>());
        services.AddSingleton<IFeatureModule, DriversModule>();
        services.AddSingleton<IFeatureModule, CveModule>();

        services.AddSingleton<IElevationService, ElevationService>();
        services.AddSingleton<IRestorePointService, RestorePointService>();

        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<DiskViewModel>();
        services.AddSingleton<MainWindow>();
        return services.BuildServiceProvider();
    }
}
