namespace HubWarden.Modules.Drivers;

/// <summary>
/// One device present on this PC and the driver Windows loaded for it. Read locally, never sent anywhere.
/// <see cref="HardwareIds"/> lists the hardware IDs, most specific first, then the compatible IDs.
/// </summary>
public sealed record InstalledDriver(
    string InstanceId,
    string DeviceName,
    string Category,
    string Provider,
    string Manufacturer,
    string Version,
    DateOnly? Date,
    string InfName,
    IReadOnlyList<string> HardwareIds,
    int ProblemCode)
{
    /// <summary>Windows reports this code for a device the user turned off: not a fault.</summary>
    public const int DisabledProblemCode = 22;

    /// <summary>
    /// Driver shipped inside Windows (INF not renamed to oemNN.inf by the driver store).
    /// Windows keeps those up to date with its own monthly updates, so the tab folds them away.
    /// </summary>
    public bool IsInbox => InfName.Length > 0 && !InfName.StartsWith("oem", StringComparison.OrdinalIgnoreCase);

    public bool IsDisabled => ProblemCode == DisabledProblemCode;

    public bool HasProblem => ProblemCode != 0 && !IsDisabled;

    /// <summary>Hidden under "Windows drivers" unless something is wrong with the device.</summary>
    public bool IsSystem => IsInbox && !HasProblem;

    /// <summary>Who published the driver, or the device maker when the driver does not say.</summary>
    public string Publisher => Provider.Length > 0 ? Provider : Manufacturer;
}
