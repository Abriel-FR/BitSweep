using HubWarden.Core.Elevation;
using HubWarden.Core.Restore;
using HubWarden.Core.Settings;
using HubWarden.Modules.Cve.Data;
using HubWarden.Presentation;

namespace HubWarden.Tests.Settings;

public sealed class DatabaseSettingsTests : IDisposable
{
    private readonly string _folder = Path.Join(Path.GetTempPath(), "hw-db-" + Guid.NewGuid().ToString("N"));

    private string DbPath => Path.Join(_folder, "vulnerabilities.db");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Reading_a_missing_database_does_not_create_it()
    {
        Assert.Null(VulnerabilityDatabase.Read(DbPath));
        Assert.False(File.Exists(DbPath));
    }

    [Fact]
    public void Read_then_delete_removes_every_file()
    {
        using (new VulnerabilityStore(DbPath))
        {
        }

        var info = VulnerabilityDatabase.Read(DbPath);
        Assert.NotNull(info);
        Assert.Equal(0, info.CveCount);
        Assert.True(info.Bytes > 0);

        VulnerabilityDatabase.Delete(DbPath);

        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Theory]
    [InlineData(512, "512 bytes")]
    [InlineData(2048, "2 KB")]
    [InlineData(5L * 1024 * 1024, "5 MB")]
    public void Sizes_are_readable(long bytes, string expected)
    {
        using var _ = new CultureScope("en-US");
        Assert.Equal(expected, SettingsViewModel.FormatSize(bytes));
    }

    [Fact]
    public async Task Page_shows_the_database_state_and_reset_deletes_it()
    {
        using (new VulnerabilityStore(DbPath))
        {
        }

        var vm = new SettingsViewModel(new NoRestore(), settings: new AppSettingsStore(Path.Join(_folder, "settings.json")), databasePath: DbPath);
        await vm.RefreshStorageAsync();
        Assert.True(vm.HasDatabase);
        Assert.StartsWith("0 flaws", vm.DatabaseText, StringComparison.Ordinal);

        await vm.ResetDatabaseCommand.ExecuteAsync(null);

        Assert.False(vm.HasDatabase);
        Assert.False(File.Exists(DbPath));
        Assert.StartsWith("Not downloaded yet", vm.DatabaseText, StringComparison.Ordinal);
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly System.Globalization.CultureInfo _previous = System.Globalization.CultureInfo.CurrentCulture;

        public CultureScope(string name) => System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(name);

        public void Dispose() => System.Globalization.CultureInfo.CurrentCulture = _previous;
    }

    private sealed class NoRestore : IRestorePointService
    {
        public Task<ElevationResult> CreateAsync(string description, CancellationToken cancellationToken) =>
            Task.FromResult(new ElevationResult(ElevationExitCode.Success));
    }
}
