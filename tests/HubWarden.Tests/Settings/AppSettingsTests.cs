using HubWarden.Core.Elevation;
using HubWarden.Core.Restore;
using HubWarden.Core.Settings;
using HubWarden.Presentation;

namespace HubWarden.Tests.Settings;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _folder = Path.Join(Path.GetTempPath(), "hw-settings-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Join(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var store = new AppSettingsStore(FilePath);

        Assert.Equal(AppTheme.System, store.Current.Theme);
        Assert.False(store.Current.OfflineMode);
    }

    [Fact]
    public void Change_is_saved_and_read_back()
    {
        var store = new AppSettingsStore(FilePath);
        AppSettings? raised = null;
        store.Changed += (_, s) => raised = s;

        Assert.True(store.Update(s => s with { Theme = AppTheme.Dark }));

        Assert.Equal(AppTheme.Dark, raised?.Theme);
        Assert.Equal(AppTheme.Dark, new AppSettingsStore(FilePath).Current.Theme);
        Assert.Contains("\"Dark\"", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"Theme\": 42}")]
    [InlineData("{\"Theme\": \"Purple\"}")]
    public void Damaged_file_falls_back_to_defaults(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, content);

        Assert.Equal(AppTheme.System, new AppSettingsStore(FilePath).Current.Theme);
    }

    [Fact]
    public void Reset_deletes_the_file_and_restores_defaults()
    {
        var store = new AppSettingsStore(FilePath);
        store.Update(s => s with { Theme = AppTheme.Light, OfflineMode = true });

        Assert.True(store.Reset());

        Assert.Equal(new AppSettings(), store.Current);
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void View_model_theme_choice_goes_to_the_store()
    {
        var store = new AppSettingsStore(FilePath);
        var vm = new SettingsViewModel(new NoRestore(), settings: store);

        vm.ThemeIndex = 1;
        Assert.Equal(AppTheme.Light, store.Current.Theme);

        vm.ThemeIndex = 7;
        Assert.Equal(AppTheme.Light, store.Current.Theme);

        vm.ResetSettingsCommand.Execute(null);
        Assert.Equal(0, vm.ThemeIndex);
        Assert.Equal(MessageKind.Success, vm.MessageKind);
    }

    [Fact]
    public void View_model_offline_switch_goes_to_the_store()
    {
        var store = new AppSettingsStore(FilePath);
        var vm = new SettingsViewModel(new NoRestore(), settings: store);

        vm.OfflineMode = true;

        Assert.True(new AppSettingsStore(FilePath).Current.OfflineMode);
    }

    private sealed class NoRestore : IRestorePointService
    {
        public Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken) =>
            Task.FromResult(new ElevationResult(ElevationExitCode.Success));
    }
}
