using HubWarden.Modules.Drivers;
using HubWarden.Presentation.Drivers;
using static HubWarden.Tests.Drivers.DriverInventoryTests;

namespace HubWarden.Tests.Drivers;

public class DriversViewModelTests
{
    private static DriversViewModel Create(params InstalledDriver[] drivers) =>
        new(_ => Task.FromResult<IReadOnlyList<InstalledDriver>>(drivers), TimeProvider.System);

    [Fact]
    public async Task Windows_drivers_are_counted_apart_and_hidden_by_default()
    {
        var vm = Create(Driver("Audio"), Driver("Root port", inf: "machine.inf"), Driver("Broken", inf: "usb.inf", problem: 43));
        await vm.EnsureLoadedAsync();

        Assert.Equal(2, vm.DriverCount);
        Assert.Equal(1, vm.SystemCount);
        Assert.Equal(1, vm.ProblemCount);
        Assert.Equal(["Broken", "Audio"], vm.Rows.Select(r => r.Name));
        Assert.Equal("Broken", vm.SelectedRow?.Name);

        vm.Filter = DriverFilter.System;
        Assert.Equal(["Root port"], vm.Rows.Select(r => r.Name));
        Assert.True(vm.IsSystemFilter);
    }

    [Fact]
    public async Task Search_matches_name_category_and_publisher()
    {
        var vm = Create(Driver("Audio"), Driver("Wi-Fi", category: "Network", provider: "Intel"));
        await vm.EnsureLoadedAsync();

        vm.SearchText = "intel";
        Assert.Equal(["Wi-Fi"], vm.Rows.Select(r => r.Name));
        vm.SearchText = "sound";
        Assert.Equal(["Audio"], vm.Rows.Select(r => r.Name));
        vm.FilterCommand.Execute("Problems");
        Assert.Empty(vm.Rows);
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task Read_error_is_shown_instead_of_crashing()
    {
        var vm = new DriversViewModel(_ => throw new InvalidOperationException("boom"), TimeProvider.System);
        await vm.EnsureLoadedAsync();
        Assert.True(vm.HasError);
        Assert.Equal("boom", vm.Error);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void Row_meta_joins_category_publisher_version_and_date()
    {
        var row = new DriverRowViewModel(Driver("Audio"));
        Assert.Equal("Sound · Realtek · 1.2.3.4 · 2021-08-12", row.Meta);
        Assert.Equal("Up to date", row.StatusText);
    }
}
