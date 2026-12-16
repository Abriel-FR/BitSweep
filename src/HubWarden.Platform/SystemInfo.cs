using System.Globalization;
using HubWarden.Core.Health;
using Microsoft.Win32;

namespace HubWarden.Platform;

/// <summary>
/// Machine summary and Windows protections for the home page, read from the registry and .NET only (no WMI, no admin rights, no network).
/// Any value that cannot be read shows as "Unknown".
/// </summary>
public sealed class SystemInfo : ISystemInfo
{
    private const string Unknown = "Unknown";
    private const string DisplayClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    public MachineInfo ReadMachine() => new(
        Environment.MachineName,
        ReadOperatingSystem(),
        ReadString(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString")?.Trim() ?? Unknown,
        ReadGraphics(),
        GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
        DriveInfo.GetDrives()
            .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
            .Select(d => new DiskSpace(d.RootDirectory.FullName, d.TotalSize, d.TotalFreeSpace))
            .ToList());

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

    private static string ReadGraphics()
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var adapters = hive.OpenSubKey(DisplayClass);
            var names = (adapters?.GetSubKeyNames() ?? [])
                .Where(n => n.Length == 4 && n.All(char.IsAsciiDigit))
                .Select(n => ReadString($@"{DisplayClass}\{n}", "DriverDesc"))
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Prefer a real graphics card over Windows' basic or remote display drivers.
            var real = names.Where(n => !n.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)).ToList();
            var shown = real.Count > 0 ? real : names;
            return shown.Count == 0 ? Unknown : string.Join(" + ", shown);
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return Unknown;
        }
    }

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
