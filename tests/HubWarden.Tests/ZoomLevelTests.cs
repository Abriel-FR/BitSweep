using HubWarden.Presentation;

namespace HubWarden.Tests;

public sealed class ZoomLevelTests
{
    [Fact]
    public void Zoom_moves_in_steps_between_the_limits()
    {
        Assert.Equal(1.1, ZoomLevel.In(1.0));
        Assert.Equal(0.9, ZoomLevel.Out(1.0));
        Assert.Equal(1.5, ZoomLevel.In(1.5));
        Assert.Equal(0.5, ZoomLevel.Out(0.5));
        Assert.Equal(0.7, ZoomLevel.Out(0.8));
        Assert.Equal(1, ZoomLevel.Clamp(double.NaN));
    }

    [Fact]
    public void Zoom_is_saved_and_a_bad_file_means_100_percent()
    {
        var path = Path.Join(Path.GetTempPath(), $"hw-zoom-{Guid.NewGuid():N}", "zoom.txt");
        ZoomLevel.Save(path, 1.3);
        Assert.Equal(1.3, ZoomLevel.Load(path));

        File.WriteAllText(path, "9000");
        Assert.Equal(1.5, ZoomLevel.Load(path));
        File.WriteAllText(path, "big");
        Assert.Equal(1, ZoomLevel.Load(path));
        Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }
}
