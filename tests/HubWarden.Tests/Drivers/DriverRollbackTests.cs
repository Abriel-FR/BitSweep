using HubWarden.Core.Elevation;
using HubWarden.Modules.Drivers;
using HubWarden.Presentation.Drivers;
using static HubWarden.Tests.Drivers.DriverInventoryTests;

namespace HubWarden.Tests.Drivers;

public sealed class DriverRollbackTests
{
    private static async Task<(DriversViewModel Vm, List<string> Calls)> CreateAsync(ElevationExitCode code, bool confirm = true)
    {
        var calls = new List<string>();
        var vm = new DriversViewModel(
            _ => Task.FromResult<IReadOnlyList<InstalledDriver>>([Driver("Audio"), Driver("Inbox", inf: "hdaudio.inf", problem: 10)]),
            _ => Task.FromResult<IReadOnlyList<DriverOffer>>([]),
            e => e.Message,
            TimeProvider.System,
            rollback: (id, _) =>
            {
                calls.Add(id);
                return Task.FromResult(new ElevationResult(code));
            })
        {
            ConfirmRollbackAsync = _ => Task.FromResult(confirm),
        };
        await vm.RefreshCommand.ExecuteAsync(null);
        vm.SelectedRow = vm.Rows.Single(r => r.Driver.DeviceName == "Audio");
        return (vm, calls);
    }

    [Fact]
    public async Task Rollback_sends_only_the_selected_device_id()
    {
        var (vm, calls) = await CreateAsync(ElevationExitCode.Success);
        Assert.True(vm.CanRollBackSelected);

        await vm.RollbackSelectedCommand.ExecuteAsync(null);

        Assert.Equal(["PCI\\Audio"], calls);
        Assert.Equal(InstallResultKind.Success, vm.InstallResult);
    }

    [Fact]
    public async Task No_previous_driver_is_a_calm_warning()
    {
        var (vm, _) = await CreateAsync(ElevationExitCode.NoPreviousDriver);
        await vm.RollbackSelectedCommand.ExecuteAsync(null);

        Assert.Equal(InstallResultKind.Warning, vm.InstallResult);
        Assert.Contains("no previous driver", vm.InstallMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Nothing_happens_without_confirmation_or_for_a_driver_shipped_with_Windows()
    {
        var (vm, calls) = await CreateAsync(ElevationExitCode.Success, confirm: false);
        await vm.RollbackSelectedCommand.ExecuteAsync(null);
        Assert.Empty(calls);

        vm.SelectedRow = vm.Rows.Single(r => r.Driver.DeviceName == "Inbox");
        Assert.False(vm.CanRollBackSelected);
        Assert.False(vm.RollbackSelectedCommand.CanExecute(null));
    }
}
