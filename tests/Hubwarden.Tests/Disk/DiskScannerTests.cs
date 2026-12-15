using Hubwarden.Core.Modules;
using Hubwarden.Modules.Disk;

namespace Hubwarden.Tests.Disk;

public class DiskScannerTests
{
    [Fact]
    public async Task Sizes_and_file_counts_add_up_and_children_are_sorted()
    {
        using var t = new TempTree();
        t.File("small/a.txt", 10);
        t.File("big/b.bin", 3000);
        t.File("big/deep/c.bin", 2000);
        t.File("root.txt", 5);

        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        Assert.Equal(5015, root.Size);
        Assert.Equal(4, root.FileCount);
        Assert.Equal(["big", "small", "root.txt"], root.Children.Select(c => c.Name));
        var big = root.Children[0];
        Assert.Equal(5000, big.Size);
        Assert.Equal(Path.Join(t.Root, "big"), big.FullPath);
        Assert.Equal(0.6, big.Children[0].ShareOfParent, 3);
    }

    [Fact]
    public async Task Symbolic_links_to_folders_are_not_followed()
    {
        using var t = new TempTree();
        t.File("data/x.bin", 1000);
        Directory.CreateSymbolicLink(Path.Join(t.Root, "link"), Path.Join(t.Root, "data"));

        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);

        Assert.Equal(1000, root.Size);
        Assert.Contains(root.Children, c => c.Name == "link" && c.Size == 0);
    }

    [Fact]
    public async Task Space_not_seen_on_a_drive_is_shown_as_unreadable()
    {
        using var t = new TempTree();
        t.File("a.bin", 1000);

        var root = await DiskScanner.ScanAsync(t.Root, expectedBytes: 5000, null, TestContext.Current.CancellationToken);

        Assert.Equal(5000, root.Size);
        var unreadable = Assert.Single(root.Children, c => c.IsVirtual);
        Assert.Equal(4000, unreadable.Size);
        Assert.Equal(DiskScanner.UnreadableLabel, unreadable.Name);
    }

    [Fact]
    public async Task Scan_honours_cancellation()
    {
        using var t = new TempTree();
        t.File("a.bin", 10);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DiskScanner.ScanAsync(t.Root, null, null, cts.Token));
    }

    [Fact]
    public async Task Missing_folder_is_reported()
    {
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            DiskScanner.ScanAsync(Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N")), null, null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Detach_updates_parent_totals()
    {
        using var t = new TempTree();
        t.File("d/a.bin", 100);
        t.File("d/b.bin", 50);

        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);
        var a = root.Children[0].Children[0];
        a.Detach();

        Assert.Equal(50, root.Size);
        Assert.Equal(1, root.FileCount);
        Assert.Single(root.Children[0].Children);
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(250L * 1024 * 1024 * 1024, "250 GB")]
    [InlineData(3L * 1024 * 1024 * 1024 * 1024, "3.0 TB")]
    public void Sizes_use_automatic_units(long bytes, string expected) => Assert.Equal(expected, ByteSize.Format(bytes));

    [Fact]
    public async Task Progress_reports_end_at_100()
    {
        using var t = new TempTree();
        t.File("a.bin", 10);
        var reports = new List<ScanProgress>();
        await DiskScanner.ScanAsync(t.Root, null, new SyncProgress(reports.Add), TestContext.Current.CancellationToken);
        Assert.Equal(100, reports[^1].Percent);
    }

    private sealed class SyncProgress(Action<ScanProgress> report) : IProgress<ScanProgress>
    {
        public void Report(ScanProgress value) => report(value);
    }
}
