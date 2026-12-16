using System.Text;
using HubWarden.Modules.Drivers;

namespace HubWarden.Tests.Drivers;

public class DriverInventoryTests
{
    internal static InstalledDriver Driver(string name, string inf = "oem12.inf", int problem = 0, string category = "Sound", string provider = "Realtek") =>
        new($"PCI\\{name}", name, category, provider, provider, "1.2.3.4", new DateOnly(2024, 8, 12), inf, [$"PCI\\VEN_{name}"], problem);

    [Fact]
    public void String_list_is_split_on_nul_characters()
    {
        var bytes = Encoding.Unicode.GetBytes("PCI\\VEN_10EC&DEV_0256\0PCI\\VEN_10EC\0\0");
        Assert.Equal(["PCI\\VEN_10EC&DEV_0256", "PCI\\VEN_10EC"], DevicePropertyParser.ReadStringList(bytes));
    }

    [Fact]
    public void String_drops_the_trailing_nul()
    {
        Assert.Equal("Realtek", DevicePropertyParser.ReadString(Encoding.Unicode.GetBytes("Realtek\0")));
    }

    [Fact]
    public void File_time_becomes_a_date()
    {
        var bytes = BitConverter.GetBytes(new DateTime(2021, 8, 12, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc());
        Assert.Equal(new DateOnly(2021, 8, 12), DevicePropertyParser.ReadFileTimeDate(bytes));
        Assert.Null(DevicePropertyParser.ReadFileTimeDate([1, 2]));
        Assert.Null(DevicePropertyParser.ReadFileTimeDate(BitConverter.GetBytes(0L)));
    }

    [Theory]
    [InlineData("oem42.inf", 0, false, false)]
    [InlineData("OEM3.INF", 0, false, false)]
    [InlineData("hdaudio.inf", 0, true, true)]
    [InlineData("hdaudio.inf", 43, true, false)]
    [InlineData("hdaudio.inf", 22, true, true)]
    public void Windows_drivers_are_folded_away_unless_the_device_has_a_problem(string inf, int problem, bool inbox, bool system)
    {
        var driver = Driver("X", inf, problem);
        Assert.Equal(inbox, driver.IsInbox);
        Assert.Equal(system, driver.IsSystem);
    }

    [Fact]
    public void Disabled_device_is_not_a_problem()
    {
        Assert.False(Driver("X", problem: InstalledDriver.DisabledProblemCode).HasProblem);
        Assert.True(Driver("X", problem: 28).HasProblem);
        Assert.Contains("No driver", DriverText.Problem(28), StringComparison.Ordinal);
    }
}
