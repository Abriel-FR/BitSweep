using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public class DriveSummaryTests
{
    [Theory]
    [InlineData(0.0, "Good")]
    [InlineData(0.7499, "Good")]
    [InlineData(0.75, "Warning")]
    [InlineData(0.90, "Warning")]
    [InlineData(0.9001, "Critical")]
    [InlineData(1.0, "Critical")]
    public void Fill_colour_follows_the_agreed_thresholds(double usedShare, string expected) =>
        Assert.Equal(expected, DriveSummary.FillKindFor(usedShare));

    [Fact]
    public void Card_texts_describe_the_drive()
    {
        var gb = 1024L * 1024 * 1024;
        var drive = new DriveSummary(@"D:\", "Data", "NTFS", 100 * gb, 5 * gb, true);

        Assert.Equal("D: Data", drive.Name);
        Assert.Equal(95, drive.UsedPercent, 3);
        Assert.Equal("Critical", drive.FillKind);
        Assert.Contains("free of", drive.FreeText, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_drive_size_does_not_divide_by_zero()
    {
        var drive = new DriveSummary(@"E:\", "", "", 0, 0, false);

        Assert.Equal("E:", drive.Name);
        Assert.Equal(0, drive.UsedPercent);
        Assert.Equal("Good", drive.FillKind);
    }
}
