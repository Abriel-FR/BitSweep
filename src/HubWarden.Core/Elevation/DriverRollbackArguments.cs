namespace HubWarden.Core.Elevation;

/// <summary>
/// The device instance ID passed to <see cref="ElevatedCommand.RollbackDriver"/>, checked on both sides.
/// It is only looked up by SetupAPI in the helper: never used as a path or a command.
/// </summary>
public static class DriverRollbackArguments
{
    /// <summary>MAX_DEVICE_ID_LEN in cfgmgr32.h.</summary>
    public const int MaxLength = 200;

    public static IReadOnlyList<string> Pack(string instanceId) =>
        IsValid(instanceId) ? [instanceId] : throw new ArgumentException($"Not a device instance ID: {instanceId}", nameof(instanceId));

    public static bool TryUnpack(IReadOnlyList<string> arguments, out string instanceId)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        instanceId = arguments.Count == 1 && IsValid(arguments[0]) ? arguments[0] : string.Empty;
        return instanceId.Length > 0;
    }

    /// <summary>
    /// "ENUMERATOR\ID\INSTANCE" (e.g. PCI\VEN_10DE&amp;DEV_2484\4&amp;1B2C3D&amp;0&amp;0019): letters, digits and
    /// the few signs Windows uses in device IDs; no drive letter, slash, space or quote. At least one backslash, not at the ends.
    /// </summary>
    public static bool IsValid(string? instanceId) =>
        instanceId is { Length: > 2 and <= MaxLength }
        && instanceId.All(c => char.IsAsciiLetterOrDigit(c) || "\\&_-.{}#$+~".Contains(c, StringComparison.Ordinal))
        && instanceId.Contains('\\', StringComparison.Ordinal)
        && instanceId[0] != '\\'
        && instanceId[^1] != '\\';
}
