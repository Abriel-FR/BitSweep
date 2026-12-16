using System.Text;

namespace HubWarden.Modules.Drivers;

/// <summary>Decodes raw device property buffers (DEVPROP_TYPE_*). Pure code, unit-tested on any OS.</summary>
public static class DevicePropertyParser
{
    public static string ReadString(ReadOnlySpan<byte> buffer) =>
        Encoding.Unicode.GetString(buffer).TrimEnd('\0').Trim();

    /// <summary>REG_MULTI_SZ style list: strings separated by NUL, ended by two NULs.</summary>
    public static IReadOnlyList<string> ReadStringList(ReadOnlySpan<byte> buffer) =>
        Encoding.Unicode.GetString(buffer)
            .Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Driver dates are stored as a FILETIME at midnight; only the day matters.</summary>
    public static DateOnly? ReadFileTimeDate(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < sizeof(long))
        {
            return null;
        }

        var ticks = BitConverter.ToInt64(buffer);
        if (ticks <= 0 || ticks > DateTime.MaxValue.ToFileTimeUtc())
        {
            return null;
        }

        return DateOnly.FromDateTime(DateTime.FromFileTimeUtc(ticks));
    }

    public static int ReadUInt32(ReadOnlySpan<byte> buffer) =>
        buffer.Length < sizeof(uint) ? 0 : unchecked((int)BitConverter.ToUInt32(buffer));
}
