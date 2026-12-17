using System.Globalization;
using System.Runtime.InteropServices;
using HubWarden.Core.Health;
using Microsoft.Win32;

namespace HubWarden.Platform;

/// <summary>
/// Machine summary and Windows protections for the home page, read from the registry and .NET only (no WMI, no admin rights, no network).
/// Any value that cannot be read shows as "Unknown".
/// </summary>
public sealed partial class SystemInfo : ISystemInfo
{
    private const string Unknown = "Unknown";
    private const string DisplayClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    public MachineInfo ReadMachine()
    {
        var (graphics, driver) = ReadGraphics();
        var (total, inUse) = ReadMemory();
        return new(
            Environment.MachineName,
            ReadOperatingSystem(),
            ReadString(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString")?.Trim() ?? Unknown,
            graphics,
            total,
            DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
                .Select(d => new DiskSpace(d.RootDirectory.FullName, d.TotalSize, d.TotalFreeSpace))
                .ToList(),
            Environment.ProcessorCount,
            inUse,
            driver);
    }

    private static (long Total, long InUse) ReadMemory()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        if (GlobalMemoryStatusEx(ref status))
        {
            return ((long)status.TotalPhys, (long)(status.TotalPhys - status.AvailPhys));
        }

        return (GC.GetGCMemoryInfo().TotalAvailableMemoryBytes, 0);
    }

    public IReadOnlyList<SecurityCheck> ReadSecurity() => SecurityStatus.Read();

    private static string ReadOperatingSystem()
    {
        const string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var name = ReadString(key, "ProductName") ?? "Windows";
        var build = int.TryParse(ReadString(key, "CurrentBuild"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var b) ? b : 0;

        // Windows 11 still says "Windows 10" in ProductName; the build number tells them apart.
        if (build >= 22000 && name.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase))
        {
            name = "Windows 11" + name["Windows 10".Length..];
        }

        var version = ReadString(key, "DisplayVersion");
        return version is null ? name : $"{name} {version}";
    }

    private static (string Name, string? Driver) ReadGraphics()
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var adapters = hive.OpenSubKey(DisplayClass);
            var cards = (adapters?.GetSubKeyNames() ?? [])
                .Where(n => n.Length == 4 && n.All(char.IsAsciiDigit))
                .Select(n => (Name: ReadString($@"{DisplayClass}\{n}", "DriverDesc"), Driver: ReadString($@"{DisplayClass}\{n}", "DriverVersion")))
                .Where(c => c.Name is not null)
                .DistinctBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Prefer a real graphics card over Windows' basic or remote display drivers.
            var real = cards.Where(c => !c.Name!.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)).ToList();
            var shown = real.Count > 0 ? real : cards;
            return shown.Count == 0 ? (Unknown, null) : (string.Join(" + ", shown.Select(c => c.Name)), shown[0].Driver);
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return (Unknown, null);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalMemoryStatusEx(ref MemoryStatus status);

    private static string? ReadString(string path, string name)
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hive.OpenSubKey(path);
            return key?.GetValue(name) as string;
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}
