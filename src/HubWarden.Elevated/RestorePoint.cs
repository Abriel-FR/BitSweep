using System.Runtime.InteropServices;
using HubWarden.Core.Elevation;
using HubWarden.Core.Restore;

namespace HubWarden.Elevated;

/// <summary>
/// Creates a System Restore point with SRSetRestorePointW (srclient.dll).
/// Note: Windows creates at most one restore point per 24 h by default
/// (SystemRestorePointCreationFrequency). A second call inside that window
/// succeeds without creating a new point; we do not change that system setting.
/// </summary>
internal static partial class RestorePoint
{
    private const int BeginSystemChange = 100;
    private const int EndSystemChange = 101;
    private const int ModifySettings = 12;
    private const int ErrorSuccess = 0;
    private const int ErrorServiceDisabled = 1058;

    public static ElevationExitCode Create(IReadOnlyList<string> arguments)
    {
        if (arguments.Count != 1)
        {
            return ElevationExitCode.InvalidArguments;
        }

        var description = RestorePointDescription.Normalize(arguments[0]);

        var begin = NewInfo(BeginSystemChange, 0, description);
        if (!SRSetRestorePointW(ref begin, out var status))
        {
            return status.Status == ErrorServiceDisabled
                ? ElevationExitCode.RestoreDisabled
                : ElevationExitCode.OperationFailed;
        }

        // Close the change immediately: the restore point is a snapshot "before".
        var end = NewInfo(EndSystemChange, status.SequenceNumber, description);
        SRSetRestorePointW(ref end, out var endStatus);
        return endStatus.Status == ErrorSuccess ? ElevationExitCode.Success : ElevationExitCode.OperationFailed;
    }

    private static unsafe RestorePointInfo NewInfo(int eventType, long sequence, string description)
    {
        var info = new RestorePointInfo
        {
            EventType = eventType,
            RestorePointType = ModifySettings,
            SequenceNumber = sequence,
        };
        var length = Math.Min(description.Length, RestorePointInfo.DescriptionLength - 1);
        for (var i = 0; i < length; i++)
        {
            info.Description[i] = description[i];
        }

        info.Description[length] = '\0';
        return info;
    }

    // srrestoreptapi.h uses #pragma pack(1).
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private unsafe struct RestorePointInfo
    {
        public const int DescriptionLength = 256;
        public int EventType;
        public int RestorePointType;
        public long SequenceNumber;
        public fixed char Description[DescriptionLength];
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct StateManagerStatus
    {
        public int Status;
        public long SequenceNumber;
    }

    // Loaded from System32 only, never from the application folder (DLL hijacking).
    [LibraryImport("srclient.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SRSetRestorePointW(ref RestorePointInfo info, out StateManagerStatus status);
}
