using Hubwarden.Modules.Disk;
using Hubwarden.Presentation.Disk;

namespace Hubwarden.Tests.Disk;

public class DiskViewModelTests
{
    private static readonly DriveSummary C = new(@"C:\", "System", "NTFS", 1000, 400, IsFixed: true);

    [Fact]
    public async Task Drive_scan_passes_used_space_and_shows_top_level_rows()
    {
        using var t = new TempTree();
        t.File("a/x.bin", 100);
        t.File("b.bin", 10);
        long? expected = null;
        var vm = new DiskViewModel(() => [C], (_, exp, p, ct) =>
        {
            expected = exp;
            return DiskScanner.ScanAsync(t.Root, null, p, ct);
        });

        Assert.Equal(C, vm.SelectedDrive);
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(600, expected);
        Assert.Equal(["a", "b.bin"], vm.Rows.Select(r => r.Name));
        Assert.False(vm.HasError);
    }

    [Fact]
    public async Task Folder_scan_takes_precedence_and_has_no_expected_size()
    {
        string? target = null;
        long? expected = 1;
        var vm = new DiskViewModel(() => [C], (path, exp, _, _) =>
        {
            target = path;
            expected = exp;
            return Task.FromException<DiskNode>(new IOException("boom"));
        });

        vm.Folder = @"D:\Photos";
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(@"D:\Photos", target);
        Assert.Null(expected);
        Assert.True(vm.HasError);
        Assert.Contains("boom", vm.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void Choosing_a_drive_clears_the_folder()
    {
        var vm = new DiskViewModel(() => [C], (_, _, _, _) => Task.FromException<DiskNode>(new InvalidOperationException()))
        {
            Folder = @"C:\Users",
        };
        vm.SelectedDrive = C;
        Assert.Null(vm.Folder);
        Assert.Equal(@"C:\", vm.ScanTarget);
    }
}
