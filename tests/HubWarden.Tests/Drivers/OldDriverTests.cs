using HubWarden.Modules.Drivers;
using HubWarden.Presentation.Drivers;
using static HubWarden.Tests.Drivers.DriverInventoryTests;

namespace HubWarden.Tests.Drivers;

public class OldDriverTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);

    [Fact]
    public void Driver_older_than_five_years_without_update_is_old()
    {
        var old = Driver("Scanner", provider: "Canon") with { Date = new DateOnly(2019, 5, 14) };
        Assert.Equal(DriverStatus.Old, DriverRules.Evaluate(old, null, Today));
        Assert.Equal(DriverStatus.UpdateAvailable, DriverRules.Evaluate(old, new DriverOffer("id", "t", "h", "p", "m", Today), Today));
        Assert.Equal(DriverStatus.UpToDate, DriverRules.Evaluate(old with { Date = new DateOnly(2022, 1, 1) }, null, Today));
    }

    [Fact]
    public void Windows_own_drivers_are_never_old()
    {
        var inbox = Driver("Root port", inf: "machine.inf") with { Date = new DateOnly(2006, 6, 21) };
        Assert.Equal(DriverStatus.UpToDate, DriverRules.Evaluate(inbox, null, Today));
    }

    [Fact]
    public void Old_row_shows_the_makers_site()
    {
        var row = new DriverRowViewModel(Driver("Scanner", provider: "Canon") with { Date = new DateOnly(2019, 5, 14) }, Today);
        Assert.Equal("Old", row.StatusText);
        Assert.Equal("Neutral", row.StatusKind);
        Assert.True(row.HasManufacturerLink);
        Assert.Equal("See Canon drivers site", row.ManufacturerLinkText);
        Assert.NotEmpty(row.OldText);
        Assert.False(new DriverRowViewModel(Driver("Audio"), Today).HasManufacturerLink);
    }

    [Theory]
    [InlineData("Advanced Micro Devices, Inc.", "AMD")]
    [InlineData("NVIDIA", "NVIDIA")]
    [InlineData("Intel Corporation", "Intel")]
    [InlineData("HP", "HP")]
    [InlineData("Hewlett-Packard Company", "HP")]
    [InlineData("Micro-Star International", "MSI")]
    [InlineData("SEIKO EPSON Corporation", "Epson")]
    public void Publisher_names_map_to_the_official_site(string publisher, string expected)
    {
        Assert.Equal(expected, ManufacturerSupport.Find(Driver("X", provider: publisher))?.Name);
    }

    [Theory]
    [InlineData("Microsoft")]
    [InlineData("Chipset Corp")] // "HP" must not match inside a word.
    [InlineData("")]
    public void Unknown_publisher_has_no_link(string publisher)
    {
        Assert.Null(ManufacturerSupport.Find(Driver("X", provider: publisher)));
    }

    [Fact]
    public void Links_are_official_https_pages_without_any_query()
    {
        Assert.All(ManufacturerSupport.All, link =>
        {
            Assert.Equal(Uri.UriSchemeHttps, link.Url.Scheme);
            Assert.Empty(link.Url.Query);
            Assert.Empty(link.Url.Fragment);
        });
    }
}
