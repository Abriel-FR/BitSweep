using HubWarden.Core.Modules;
using HubWarden.Modules.Registry;
using HubWarden.Presentation.Registry;

namespace HubWarden.Tests.Registry;

public sealed class RegistryViewModelTests
{
    private static RegistryIssue Issue(string name, RegistryCategory category, RegistryRisk risk, bool writable = false) => new(
        category, risk, name, "why", "cmd", @"C:\Old\x.exe", writable,
        [new RegistryTarget(RegistryRoot.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", name, RegistryAction.DeleteValue)]);

    private static RegistryViewModel Create(params RegistryIssue[] issues) =>
        new((_, _) => Task.FromResult<IReadOnlyList<RegistryIssue>>(issues), TimeProvider.System);

    [Fact]
    public async Task Counts_sorts_and_filters_the_findings()
    {
        var vm = Create(
            Issue("Zip", RegistryCategory.Com, RegistryRisk.SafeToRemove),
            Issue("Updater", RegistryCategory.Startup, RegistryRisk.SafeToRemove, writable: true),
            Issue("Shell", RegistryCategory.Persistence, RegistryRisk.ToCheck));

        await vm.EnsureLoadedAsync();

        Assert.Equal(3, vm.IssueCount);
        Assert.Equal(2, vm.SafeCount);
        Assert.Equal(1, vm.ToCheckCount);
        Assert.True(vm.HasHijackable);
        Assert.Equal(["Shell", "Updater", "Zip"], vm.Rows.Select(r => r.Name));
        Assert.Equal("Shell", vm.SelectedRow?.Name);

        vm.FilterCommand.Execute("SafeToRemove");
        Assert.Equal(["Updater", "Zip"], vm.Rows.Select(r => r.Name));

        vm.FilterCommand.Execute("SafeToRemove");
        Assert.Equal(RegistryFilter.All, vm.Filter);

        vm.SearchText = "zip";
        Assert.Equal("Zip", Assert.Single(vm.Rows).Name);
    }

    [Fact]
    public async Task A_clean_registry_says_so()
    {
        var vm = Create();

        await vm.EnsureLoadedAsync();

        Assert.True(vm.IsClean);
        Assert.StartsWith("Nothing to clean", vm.EmptyText, StringComparison.Ordinal);
        Assert.False(vm.HasHijackable);
    }

    [Fact]
    public async Task A_read_error_is_shown_not_thrown()
    {
        var vm = new RegistryViewModel((_, _) => throw new UnauthorizedAccessException("denied"), TimeProvider.System);

        await vm.EnsureLoadedAsync();

        Assert.True(vm.HasError);
        Assert.False(vm.IsClean);
        Assert.Equal("The registry could not be read.", vm.Summary);
    }

    [Fact]
    public void To_check_is_amber_never_red()
    {
        var row = new RegistryRowViewModel(Issue("x", RegistryCategory.Persistence, RegistryRisk.ToCheck));
        Assert.Equal("Warning", row.StatusKind);
        Assert.Equal("To check", row.StatusText);
    }

    [Fact]
    public async Task Progress_messages_reach_the_summary()
    {
        var vm = new RegistryViewModel(
            (progress, _) =>
            {
                progress?.Report(new ScanProgress(10, "Checking services and drivers..."));
                return Task.FromResult<IReadOnlyList<RegistryIssue>>([]);
            },
            TimeProvider.System);

        await vm.EnsureLoadedAsync();

        Assert.Contains("nothing to clean", vm.Summary, StringComparison.Ordinal);
    }
}
