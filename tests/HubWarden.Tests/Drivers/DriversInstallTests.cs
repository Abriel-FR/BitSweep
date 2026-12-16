using HubWarden.Core.Elevation;
using HubWarden.Modules.Drivers;
using HubWarden.Presentation.Drivers;
using static HubWarden.Tests.Drivers.DriverInventoryTests;

namespace HubWarden.Tests.Drivers;

public class DriversInstallTests
{
    private static readonly DriverOffer AudioOffer = new("0b6f6f2e-1d3a-4c0e-9f4e-5c1b2a3d4e5f", "Realtek - Audio - 6.0.9733.1", "PCI\\VEN_Audio", "Realtek", "Audio", new DateOnly(2025, 10, 3));

    private static async Task<(DriversViewModel Vm, List<IReadOnlyList<string>> Calls)> CreateAsync(ElevationExitCode code, bool confirm = true)
    {
        var calls = new List<IReadOnlyList<string>>();
        var vm = new DriversViewModel(
            _ => Task.FromResult<IReadOnlyList<InstalledDriver>>([Driver("Audio"), Driver("Wi-Fi")]),
            _ => Task.FromResult<IReadOnlyList<DriverOffer>>([AudioOffer]),
            e => e.Message,
            TimeProvider.System,
            (ids, _) =>
            {
                calls.Add(ids);
                return Task.FromResult(new ElevationResult(code));
            })
        {
            ConfirmInstallAsync = _ => Task.FromResult(confirm),
        };
        await vm.CheckUpdatesCommand.ExecuteAsync(null);
        return (vm, calls);
    }

    [Fact]
    public async Task Offered_updates_are_ticked_and_installed_in_one_call()
    {
        var (vm, calls) = await CreateAsync(ElevationExitCode.Success);
        Assert.Equal(1, vm.CheckedCount);
        Assert.Equal("Install 1 update", vm.InstallLabel);
        Assert.True(vm.InstallCommand.CanExecute(null));

        await vm.InstallCommand.ExecuteAsync(null);

        Assert.Equal([[AudioOffer.UpdateId]], calls);
        Assert.Equal(InstallResultKind.Success, vm.InstallResult);
    }

    [Fact]
    public async Task Nothing_is_installed_without_confirmation()
    {
        var (vm, calls) = await CreateAsync(ElevationExitCode.Success, confirm: false);
        await vm.InstallCommand.ExecuteAsync(null);
        Assert.Empty(calls);
        Assert.False(vm.HasInstallResult);
    }

    [Fact]
    public async Task Unticking_disables_install()
    {
        var (vm, _) = await CreateAsync(ElevationExitCode.Success);
        vm.Rows.Single(r => r.HasOffer).IsChecked = false;
        Assert.Equal(0, vm.CheckedCount);
        Assert.False(vm.InstallCommand.CanExecute(null));
        vm.Rows.Single(r => !r.HasOffer).IsChecked = true;
        Assert.Equal(0, vm.CheckedCount);
    }

    [Theory]
    [InlineData(ElevationExitCode.RestoreDisabled, InstallResultKind.Error)]
    [InlineData(ElevationExitCode.RebootRequired, InstallResultKind.Warning)]
    [InlineData(ElevationExitCode.UserCancelled, InstallResultKind.Warning)]
    [InlineData(ElevationExitCode.OperationFailed, InstallResultKind.Error)]
    public async Task Helper_result_is_shown_in_plain_words(ElevationExitCode code, InstallResultKind expected)
    {
        var (vm, _) = await CreateAsync(code);
        vm.SelectedRow = vm.Rows.Single(r => r.HasOffer);
        await vm.InstallSelectedCommand.ExecuteAsync(null);
        Assert.Equal(expected, vm.InstallResult);
        Assert.NotEmpty(vm.InstallMessage);
    }
}
