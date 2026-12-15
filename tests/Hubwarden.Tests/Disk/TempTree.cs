namespace Hubwarden.Tests.Disk;

/// <summary>Temporary folder tree deleted at the end of a test.</summary>
internal sealed class TempTree : IDisposable
{
    public TempTree() => Directory.CreateDirectory(Root);

    public string Root { get; } = Path.Join(Path.GetTempPath(), "hubwarden-tests", Guid.NewGuid().ToString("N"));

    public string File(string relative, int size, byte fill = 1)
    {
        var path = Path.Join(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, Enumerable.Repeat(fill, size).ToArray());
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // Best effort: the OS cleans the temp folder anyway.
        }
    }
}
