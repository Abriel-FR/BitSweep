using HubWarden.Modules.Cve;
using HubWarden.Presentation.Cve;

namespace HubWarden.Tests.Cve;

public class SoftwareInventoryTests
{
    private static UninstallEntry Entry(
        string? name,
        string? version = "1.0",
        string? publisher = "Maker",
        string? date = null,
        bool system = false,
        string? parent = null,
        string? releaseType = null,
        InstallScope scope = InstallScope.Machine) =>
        new(name, publisher, version, date, system, parent, releaseType, scope);

    [Fact]
    public void Hides_entries_that_Settings_hides()
    {
        var list = SoftwareInventory.Build(
        [
            Entry("Visible"),
            Entry(null),
            Entry("  "),
            Entry("Hidden component", system: true),
            Entry("Patch", parent: "Office"),
            Entry("KB123", releaseType: "Security Update"),
        ]);

        Assert.Equal(["Visible"], list.Select(s => s.Name));
    }

    [Fact]
    public void Merges_the_same_program_registered_twice_and_keeps_the_richer_entry()
    {
        var list = SoftwareInventory.Build(
        [
            Entry("7-Zip 24.08 (x64)", "24.08", publisher: null),
            Entry("7-zip 24.08 (X64)", "24.08", publisher: "Igor Pavlov", date: "20241005"),
            Entry("7-Zip 24.08 (x64)", "23.01"),
        ]);

        Assert.Equal(2, list.Count);
        var merged = Assert.Single(list, s => s.Version == "24.08");
        Assert.Equal("Igor Pavlov", merged.Publisher);
        Assert.Equal(new DateOnly(2024, 10, 5), merged.InstallDate);
    }

    [Theory]
    [InlineData("20240229", 2024, 2, 29)]
    [InlineData(" 20231231 ", 2023, 12, 31)]
    public void Parses_install_dates(string value, int y, int m, int d) =>
        Assert.Equal(new DateOnly(y, m, d), SoftwareInventory.ParseDate(value));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2024-02-29")]
    [InlineData("20241399")]
    public void Ignores_unusual_install_dates(string? value) => Assert.Null(SoftwareInventory.ParseDate(value));

    [Fact]
    public async Task View_model_lists_and_searches_programs()
    {
        IReadOnlyList<InstalledSoftware> software =
        [
            new("Firefox", "Mozilla", "133.0", null, InstallScope.Machine),
            new("Notepad++", "Notepad++ Team", "8.7", null, InstallScope.User),
        ];
        var vm = new VulnerabilitiesViewModel(_ => Task.FromResult(software));

        await vm.EnsureLoadedAsync();
        Assert.Equal(2, vm.Rows.Count);
        Assert.Equal("2 programs installed.", vm.Summary);

        vm.SearchText = "mozilla";
        Assert.Equal("Firefox", Assert.Single(vm.Rows).Name);

        vm.SearchText = "nothing";
        Assert.True(vm.IsEmpty);
    }
}
