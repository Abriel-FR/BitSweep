using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public class DuplicateFinderTests
{
    [Fact]
    public async Task Finds_identical_files_only()
    {
        using var t = new TempTree();
        t.File("a/one.bin", 200_000, fill: 7);
        t.File("b/copy.bin", 200_000, fill: 7);
        t.File("c/copy2.bin", 200_000, fill: 7);
        t.File("same-size-other-content.bin", 200_000, fill: 8);
        var tail = t.File("same-start-different-end.bin", 200_000, fill: 7);
        using (var s = new FileStream(tail, FileMode.Open))
        {
            s.Seek(-1, SeekOrigin.End);
            s.WriteByte(0);
        }

        t.File("tiny1.txt", 10);
        t.File("tiny2.txt", 10);

        var groups = await DuplicateFinder.FindAsync(t.Root, minSize: 1024, null, TestContext.Current.CancellationToken);

        var g = Assert.Single(groups);
        Assert.Equal(3, g.Files.Count);
        Assert.Equal(400_000, g.WastedBytes);
        Assert.DoesNotContain(g.Files, f => f.Path.EndsWith("end.bin", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Small_files_under_the_partial_size_are_compared_fully()
    {
        using var t = new TempTree();
        t.File("x.txt", 2000, fill: 1);
        t.File("y.txt", 2000, fill: 1);

        var groups = await DuplicateFinder.FindAsync(t.Root, minSize: 1, null, TestContext.Current.CancellationToken);

        Assert.Equal(2, Assert.Single(groups).Files.Count);
    }

    [Fact]
    public async Task Cancellation_is_honoured()
    {
        using var t = new TempTree();
        t.File("x.txt", 10);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DuplicateFinder.FindAsync(t.Root, 1, null, cts.Token));
    }
}
