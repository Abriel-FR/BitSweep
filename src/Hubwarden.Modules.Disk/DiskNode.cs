namespace Hubwarden.Modules.Disk;

/// <summary>A file or folder in a scan result. Sizes of folders include everything below them.</summary>
public sealed class DiskNode
{
    private static readonly DiskNode[] NoChildren = [];

    internal DiskNode(string name, DiskNode? parent, bool isDirectory)
    {
        Name = name;
        Parent = parent;
        IsDirectory = isDirectory;
    }

    /// <summary>File or folder name; for the scan root, the full path.</summary>
    public string Name { get; }

    public DiskNode? Parent { get; private set; }

    public bool IsDirectory { get; }

    /// <summary>Synthetic entry (e.g. space that could not be read without admin rights).</summary>
    public bool IsVirtual { get; internal init; }

    /// <summary>Size in bytes (logical size; cloud-only files count as 0).</summary>
    public long Size { get; internal set; }

    /// <summary>Number of files, this one included for a file.</summary>
    public long FileCount { get; internal set; }

    public DateTime LastWriteUtc { get; internal set; }

    /// <summary>Children sorted by size, largest first.</summary>
    public IReadOnlyList<DiskNode> Children { get; internal set; } = NoChildren;

    public bool HasChildren => Children.Count > 0;

    public string FullPath => Parent is null ? Name : Path.Join(Parent.FullPath, Name);

    /// <summary>Share of the parent's size, from 0 to 1.</summary>
    public double ShareOfParent => Parent is { Size: > 0 } p ? (double)Size / p.Size : 1;

    /// <summary>Removes this node from its parent and subtracts its size and file count up the tree.</summary>
    public void Detach()
    {
        if (Parent is not { } parent)
        {
            return;
        }

        parent.Children = parent.Children.Where(c => !ReferenceEquals(c, this)).ToArray();
        for (var p = parent; p is not null; p = p.Parent)
        {
            p.Size -= Size;
            p.FileCount -= FileCount;
        }

        Parent = null;
    }
}
