using HubWarden.Core.Health;

namespace HubWarden.Tests.Home;

public sealed class FolderHistoryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private readonly string _path = Path.Join(Path.GetTempPath(), $"hw-folders-{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Record_ReplacesTheSameDriveAndKeepsOthers()
    {
        FolderHistory.Record(_path, new DriveFolders(@"D:\", Now, [new FolderSize(@"D:\Old", 1)]));
        FolderHistory.Record(_path, new DriveFolders(@"E:\", Now, [new FolderSize(@"E:\Media", 5)]));
        FolderHistory.Record(_path, new DriveFolders(@"d:\", Now, [new FolderSize(@"D:\Games", 9)]));

        var all = FolderHistory.Load(_path);
        Assert.Equal(2, all.Count);
        Assert.Equal(@"D:\Games", Assert.Single(all, d => d.Root.StartsWith('d')).Folders[0].Path);
    }

    [Fact]
    public void Record_KeepsTheTenLargest()
    {
        var folders = Enumerable.Range(1, 15).Select(i => new FolderSize($@"D:\F{i}", i)).ToList();
        FolderHistory.Record(_path, new DriveFolders(@"D:\", Now, folders));

        var kept = Assert.Single(FolderHistory.Load(_path)).Folders;
        Assert.Equal(10, kept.Count);
        Assert.Equal(15, kept[0].Bytes);
    }

    [Fact]
    public void Merge_FreshSystemDriveWinsAndDrivesAreMixedBySize()
    {
        var current = new DiskHealth(Now, @"C:\", 0, 0, [new FolderSize(@"C:\Users", 100), new FolderSize(@"C:\Windows", 30)]);
        var history = new[]
        {
            new DriveFolders("C:", Now, [new FolderSize(@"C:\Stale", 999)]),
            new DriveFolders(@"D:\", Now, [new FolderSize(@"D:\Games", 50)]),
        };

        var merged = FolderHistory.Merge(current, history);

        Assert.Equal([@"C:\Users", @"D:\Games", @"C:\Windows"], merged.Select(f => f.Path));
    }

    [Fact]
    public void Load_DamagedFileMeansNoHistory()
    {
        File.WriteAllText(_path, "{not json");
        Assert.Empty(FolderHistory.Load(_path));
    }
}
