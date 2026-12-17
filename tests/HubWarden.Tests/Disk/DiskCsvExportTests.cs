using System.Globalization;
using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public sealed class DiskCsvExportTests
{
    [Theory]
    [InlineData("=cmd|' /C calc'!A0", "\"'=cmd|' /C calc'!A0\"")]
    [InlineData("+1", "\"'+1\"")]
    [InlineData("-2", "\"'-2\"")]
    [InlineData("@SUM(A1)", "\"'@SUM(A1)\"")]
    [InlineData("plain.txt", "plain.txt")]
    [InlineData("a;b.txt", "\"a;b.txt\"")]
    [InlineData("say \"hi\".txt", "\"say \"\"hi\"\".txt\"")]
    public void Fields_are_quoted_and_formulas_neutralised(string value, string expected) =>
        Assert.Equal(expected, DiskCsvExport.Field(value, ";"));

    [Fact]
    public async Task Tree_is_written_largest_first_with_the_culture_separator()
    {
        using var t = new TempTree();
        t.File("big/x.bin", 300);
        t.File("=evil.txt", 10);
        var root = await DiskScanner.ScanAsync(t.Root, null, null, TestContext.Current.CancellationToken);
        using var writer = new StringWriter();

        var count = await DiskCsvExport.WriteAsync(root, writer, ";", CultureInfo.GetCultureInfo("fr-FR"), TestContext.Current.CancellationToken);

        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, count);
        Assert.Equal(5, lines.Length);
        Assert.StartsWith("Path;Type;Size (bytes)", lines[0], StringComparison.Ordinal);
        Assert.Contains(";Folder;310;", lines[1], StringComparison.Ordinal);
        Assert.EndsWith("big", lines[2].Split(';')[0], StringComparison.Ordinal);
        Assert.Contains(";File;300;", lines[3], StringComparison.Ordinal);
        Assert.Contains("96,8", lines[2], StringComparison.Ordinal);
        // Full paths start with the drive, so a file named "=..." never starts a cell.
        Assert.StartsWith(t.Root, lines[4], StringComparison.Ordinal);
        Assert.Contains("=evil.txt", lines[4], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_command_saves_where_the_user_chose_and_does_nothing_when_cancelled()
    {
        using var t = new TempTree();
        t.File("a.bin", 10);
        var vm = new HubWarden.Presentation.Disk.DiskViewModel(() => [new DriveSummary(t.Root, "", "", 100, 50, true)], DiskScanner.ScanAsync);
        Assert.False(vm.ExportCsvCommand.CanExecute(null));
        await vm.ScanCommand.ExecuteAsync(null);
        Assert.True(vm.ExportCsvCommand.CanExecute(null));

        var output = Path.Join(Path.GetTempPath(), "hw-export-" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            vm.PickCsvPathAsync = _ => Task.FromResult<string?>(null);
            await vm.ExportCsvCommand.ExecuteAsync(null);
            Assert.False(File.Exists(output));

            vm.PickCsvPathAsync = _ => Task.FromResult<string?>(output);
            await vm.ExportCsvCommand.ExecuteAsync(null);
            var bytes = await File.ReadAllBytesAsync(output, TestContext.Current.CancellationToken);
            Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
            Assert.Contains("Path", System.Text.Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
            Assert.False(vm.HasError);
            // Status is not asserted: a late scan progress report (thread pool, no UI context in tests) can overwrite it.
        }
        finally
        {
            File.Delete(output);
        }
    }
}
