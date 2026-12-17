using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public sealed class FileTypeBreakdownTests
{
    [Fact]
    public async Task Space_is_split_by_family_largest_first()
    {
        using var t = new TempTree();
        t.File("films/a.mp4", 600);
        t.File("films/deep/b.MKV", 200);
        t.File("photos/c.jpg", 150);
        t.File("notes.txt", 50);
        t.File("nothing.unknownext", 0);
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        var shares = FileTypeBreakdown.Of(root);

        Assert.Equal([FileFamily.Video, FileFamily.Image, FileFamily.Document, FileFamily.Other], shares.Select(s => s.Family));
        var video = shares[0];
        Assert.Equal(800, video.Bytes);
        Assert.Equal(2, video.Files);
        Assert.Equal(0.8, video.Share, 3);
        Assert.Equal(1.0, shares.Sum(s => s.Share), 3);
    }

    [Fact]
    public async Task Empty_folder_gives_no_family()
    {
        using var t = new TempTree();
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        Assert.Empty(FileTypeBreakdown.Of(root));
    }

    [Fact]
    public async Task View_model_fills_the_breakdown_after_a_scan()
    {
        using var t = new TempTree();
        t.File("a.mp3", 100);
        var vm = new HubWarden.Presentation.Disk.DiskViewModel(() => [new DriveSummary(t.Root, "", "", 1000, 900, true)], DiskScanner.ScanAsync);

        Assert.Empty(vm.TypeBreakdown);
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(FileFamily.Audio, Assert.Single(vm.TypeBreakdown).Family);
        Assert.Equal("App/game data", HubWarden.Presentation.Disk.DiskViewModel.FamilyLabel(FileFamily.System));
    }
}
