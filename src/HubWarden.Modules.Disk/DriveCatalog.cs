namespace HubWarden.Modules.Disk;

public sealed record DriveSummary(string RootPath, string Label, string Format, long TotalBytes, long FreeBytes, bool IsFixed)
{
    public long UsedBytes => TotalBytes - FreeBytes;

    public double UsedShare => TotalBytes > 0 ? (double)UsedBytes / TotalBytes : 0;

    /// <summary>e.g. "C:\ System - 120 GB free of 476 GB".</summary>
    public string DisplayText =>
        $"{RootPath} {Label} - {ByteSize.Format(FreeBytes)} free of {ByteSize.Format(TotalBytes)}".Replace("  ", " ", StringComparison.Ordinal);
}

public static class DriveCatalog
{
    /// <summary>Ready local drives (fixed and removable). Network and optical drives are left out.</summary>
    public static IReadOnlyList<DriveSummary> GetDrives()
    {
        var drives = new List<DriveSummary>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (!d.IsReady || d.DriveType is not (DriveType.Fixed or DriveType.Removable))
                {
                    continue;
                }

                drives.Add(new DriveSummary(d.RootDirectory.FullName, d.VolumeLabel, d.DriveFormat, d.TotalSize, d.TotalFreeSpace, d.DriveType == DriveType.Fixed));
            }
            catch (IOException)
            {
                // Drive ejected or locked while listing: skip it.
            }
            catch (UnauthorizedAccessException)
            {
                // Drive the user may not read (e.g. BitLocker locked): skip it.
            }
        }

        return drives;
    }

    /// <summary>The drive that contains <paramref name="path"/>, if it is listed.</summary>
    public static DriveSummary? Find(IReadOnlyList<DriveSummary> drives, string path)
    {
        ArgumentNullException.ThrowIfNull(drives);
        var root = Path.GetPathRoot(Path.GetFullPath(path));
        return drives.FirstOrDefault(d => string.Equals(d.RootPath, root, StringComparison.OrdinalIgnoreCase));
    }
}
