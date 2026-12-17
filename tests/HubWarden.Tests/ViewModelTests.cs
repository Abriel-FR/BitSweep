using HubWarden.Core.Elevation;
using HubWarden.Core.Modules;
using HubWarden.Core.Restore;
using HubWarden.Presentation;

namespace HubWarden.Tests;

public class ViewModelTests
{
    private sealed class FakeModule(int order, Func<CancellationToken, Task<ScanResult>> scan) : IFeatureModule
    {
        public string Id => $"m{order}";
        public string Title => $"Module {order}";
        public string Description => "Test module";
        public string IconGlyph => "\uE700";
        public int Order => order;
        public bool RequiresElevation => false;

        public Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken) => scan(cancellationToken);
    }

    private sealed class FakeRestore(ElevationResult result) : IRestorePointService
    {
        public string? LastDescription { get; private set; }

        public Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken)
        {
            LastDescription = description;
            return Task.FromResult(result);
        }
    }

    [Fact]
    public void Shell_orders_modules()
    {
        var shell = new ShellViewModel([
            new FakeModule(30, _ => Task.FromResult(ScanResult.Empty("m30"))),
            new FakeModule(10, _ => Task.FromResult(ScanResult.Empty("m10"))),
        ]);

        Assert.Equal(["m10", "m30"], shell.Modules.Select(m => m.Id));
        Assert.NotNull(shell.Find("m30"));
        Assert.Null(shell.Find("nope"));
    }

    [Fact]
    public async Task Scan_fills_findings()
    {
        var finding = new ScanFinding("Big folder", "C:\\Temp", Severity.Low);
        var vm = new ModuleViewModel(new FakeModule(1, _ =>
            Task.FromResult(new ScanResult("m1", DateTimeOffset.UtcNow, [finding]))));

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal([finding], vm.Findings);
        Assert.False(vm.HasError);
        Assert.Contains("1 item(s) found", vm.Status, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Failing_scan_sets_error_without_throwing()
    {
        var vm = new ModuleViewModel(new FakeModule(1, _ => throw new InvalidOperationException("boom")));

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.True(vm.HasError);
        Assert.Contains("boom", vm.Status, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ElevationExitCode.Success, MessageKind.Success)]
    [InlineData(ElevationExitCode.UserCancelled, MessageKind.Warning)]
    [InlineData(ElevationExitCode.RestoreDisabled, MessageKind.Warning)]
    [InlineData(ElevationExitCode.OperationFailed, MessageKind.Error)]
    public async Task Restore_point_result_maps_to_message(ElevationExitCode code, MessageKind expected)
    {
        var restore = new FakeRestore(new ElevationResult(code));
        var vm = new SettingsViewModel(restore, settings: new HubWarden.Core.Settings.AppSettingsStore(Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json")));

        await vm.CreateRestorePointCommand.ExecuteAsync(null);

        Assert.Equal(expected, vm.MessageKind);
        Assert.False(string.IsNullOrEmpty(vm.Message));
        Assert.NotNull(restore.LastDescription);
    }
}
