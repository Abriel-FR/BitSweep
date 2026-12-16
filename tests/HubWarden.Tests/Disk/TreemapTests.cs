using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public class TreemapTests
{
    [Fact]
    public async Task Top_level_areas_are_proportional_and_fill_the_space()
    {
        using var t = new TempTree();
        t.File("a.bin", 600);
        t.File("b.bin", 300);
        t.File("c.bin", 100);
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        var tiles = TreemapLayout.Build(root, 200, 100);

        Assert.Equal(3, tiles.Count);
        Assert.Equal(20000, tiles.Sum(x => x.Width * x.Height), 3);
        Assert.Equal(12000, tiles.Single(x => x.Node.Name == "a.bin").Width * tiles.Single(x => x.Node.Name == "a.bin").Height, 3);
        Assert.All(tiles, x => Assert.True(x.X >= 0 && x.Y >= 0 && x.X + x.Width <= 200.0001 && x.Y + x.Height <= 100.0001));
    }

    [Fact]
    public async Task Folders_contain_their_files_and_hit_test_returns_the_deepest()
    {
        using var t = new TempTree();
        t.File("dir/movie.mp4", 900);
        t.File("other.txt", 100);
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        var tiles = TreemapLayout.Build(root, 400, 300);
        var dir = tiles.Single(x => x.Node.Name == "dir");
        var movie = tiles.Single(x => x.Node.Name == "movie.mp4");

        Assert.Equal(1, movie.Depth);
        Assert.Equal(FileFamily.Video, movie.Family);
        Assert.True(movie.X >= dir.X && movie.X + movie.Width <= dir.X + dir.Width + 0.001);
        Assert.Same(movie.Node, TreemapLayout.HitTest(tiles, movie.X + 1, movie.Y + 1)?.Node);
        Assert.Null(TreemapLayout.HitTest(tiles, -5, -5));
    }

    [Fact]
    public async Task Tiny_tiles_are_skipped_and_tile_count_is_capped()
    {
        using var t = new TempTree();
        for (var i = 0; i < 50; i++)
        {
            t.File($"f{i}.bin", i == 0 ? 100000 : 1);
        }

        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        Assert.Single(TreemapLayout.Build(root, 100, 100, minSide: 4));
        Assert.Equal(10, TreemapLayout.Build(root, 10000, 10000, minSide: 0, maxTiles: 10).Count);
    }

    [Theory]
    [InlineData("Film.MKV", FileFamily.Video)]
    [InlineData("photo.heic", FileFamily.Image)]
    [InlineData("setup.exe", FileFamily.Program)]
    [InlineData("noextension", FileFamily.Other)]
    public void Families_come_from_the_extension(string name, FileFamily expected) => Assert.Equal(expected, FileFamilies.Of(name));

    [Fact]
    public async Task FindTile_returns_the_item_or_its_closest_drawn_parent()
    {
        using var t = new TempTree();
        t.File("dir/big.bin", 100_000);
        t.File("dir/tiny.bin", 1);
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);
        var tiles = TreemapLayout.Build(root, 200, 200, minSide: 4);
        var dir = root.Children[0];
        var big = dir.Children[0];
        var tiny = dir.Children[1];

        Assert.Same(big, TreemapLayout.FindTile(tiles, big)?.Node);
        Assert.Same(dir, TreemapLayout.FindTile(tiles, tiny)?.Node);
        Assert.Null(TreemapLayout.FindTile(tiles, null));
    }
}
