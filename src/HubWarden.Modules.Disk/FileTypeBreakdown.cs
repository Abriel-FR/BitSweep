namespace HubWarden.Modules.Disk;

/// <summary>Space taken by one family of files (videos, images...) in a scan result.</summary>
public sealed record FileTypeShare(FileFamily Family, long Bytes, long Files, double Share);

/// <summary>D-05: how the scanned space splits by file type. Uses the scan result only (no new disk read).</summary>
public static class FileTypeBreakdown
{
    /// <summary>Families found under <paramref name="root"/>, largest first. Lines that are not real files are left out.</summary>
    public static IReadOnlyList<FileTypeShare> Of(DiskNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        var bytes = new long[Enum.GetValues<FileFamily>().Length];
        var files = new long[bytes.Length];

        var stack = new Stack<DiskNode>();
        stack.Push(root);
        while (stack.TryPop(out var node))
        {
            if (node.IsVirtual)
            {
                continue;
            }

            if (node.IsDirectory)
            {
                foreach (var child in node.Children)
                {
                    stack.Push(child);
                }

                continue;
            }

            var family = (int)FileFamilies.Of(node.Name);
            bytes[family] += node.Size;
            files[family]++;
        }

        var total = bytes.Sum();
        return Enum.GetValues<FileFamily>()
            .Where(f => files[(int)f] > 0)
            .Select(f => new FileTypeShare(f, bytes[(int)f], files[(int)f], total > 0 ? (double)bytes[(int)f] / total : 0))
            .OrderByDescending(s => s.Bytes)
            .ThenBy(s => s.Family)
            .ToArray();
    }
}
