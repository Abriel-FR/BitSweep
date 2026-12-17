using HubWarden.Core.Health;

namespace HubWarden.Tests.Home;

public sealed class AntivirusProductsTests
{
    // Values reported by Microsoft Defender: 0x061100 real-time on, 0x060100 real-time off.
    [Theory]
    [InlineData(0x061100, SecurityState.Good)]
    [InlineData(0x060100, SecurityState.Off)]
    [InlineData(0x062100, SecurityState.Warning)]
    [InlineData(0x061110, SecurityState.Warning)]
    public void Defender_state_is_read_from_product_state(int state, SecurityState expected) =>
        Assert.Equal(expected, AntivirusProducts.Read([("Microsoft Defender Antivirus", state)])!.State);

    [Fact]
    public void One_active_product_is_enough()
    {
        var check = AntivirusProducts.Read([("Microsoft Defender Antivirus", 0x060100), ("Other AV", 0x061000)]);

        Assert.Equal(SecurityState.Good, check!.State);
        Assert.Equal("Other AV", check.Detail);
    }

    [Fact]
    public void No_product_means_no_answer() => Assert.Null(AntivirusProducts.Read([]));
}
