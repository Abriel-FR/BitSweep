using HubWarden.Modules.Drivers;
using static HubWarden.Tests.Drivers.DriverInventoryTests;

namespace HubWarden.Tests.Drivers;

public class DriverOfferMatcherTests
{
    private static DriverOffer Offer(string hardwareId, DateOnly? date, string title = "Realtek - Audio - 6.0.9733.1") =>
        new("guid", title, hardwareId, "Realtek", "Audio", date);

    [Theory]
    [InlineData("Realtek Semiconductor Corp. - Audio - 6.0.9733.1", "6.0.9733.1")]
    [InlineData("Intel - Net - 23.60.1.2", "23.60.1.2")]
    [InlineData("INTEL - System - 10.1.1.44 (KB123)", "")]
    [InlineData("Some driver without version", "")]
    public void Version_is_read_from_the_end_of_the_title(string title, string expected)
    {
        Assert.Equal(expected, DriverOfferMatcher.VersionFromTitle(title));
    }

    [Fact]
    public void Offer_matches_on_any_hardware_or_compatible_id_ignoring_case()
    {
        var driver = Driver("Audio") with { HardwareIds = ["HDAUDIO\\FUNC_01&VEN_10EC&DEV_0256", "HDAUDIO\\FUNC_01"] };
        var matches = DriverOfferMatcher.Match([driver], [Offer("hdaudio\\func_01", new DateOnly(2025, 1, 1))]);
        Assert.True(matches.ContainsKey(driver.InstanceId));
    }

    [Fact]
    public void Older_offer_is_never_proposed()
    {
        var driver = Driver("Audio");
        Assert.Empty(DriverOfferMatcher.Match([driver], [Offer(driver.HardwareIds[0], new DateOnly(2020, 1, 1))]));
        Assert.Empty(DriverOfferMatcher.Match([driver], [Offer(driver.HardwareIds[0], null)]));
    }

    [Fact]
    public void Same_date_needs_a_higher_version()
    {
        var driver = Driver("Audio");
        var date = driver.Date;
        Assert.True(DriverOfferMatcher.IsNewer(Offer("x", date, "Realtek - Audio - 1.2.3.5"), driver));
        Assert.False(DriverOfferMatcher.IsNewer(Offer("x", date, "Realtek - Audio - 1.2.3.4"), driver));
    }

    [Fact]
    public void Device_without_driver_takes_any_offer()
    {
        var driver = Driver("Audio", problem: 28) with { Version = string.Empty, Date = null };
        Assert.True(DriverOfferMatcher.IsNewer(Offer("x", null), driver));
    }
}
