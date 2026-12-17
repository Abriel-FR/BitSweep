using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HubWarden.Modules.Drivers;

public enum DriverRollbackOutcome
{
    RolledBack,
    RolledBackRebootRequired,
    NoPreviousDriver,
    DeviceNotFound,
    Failed,
}

/// <summary>
/// P-05: puts back the previous driver Windows kept for a device (the "Roll Back Driver" button of Device Manager),
/// through DiRollbackDriver. Needs administrator rights: only called by the elevated helper.
/// </summary>
[SupportedOSPlatform("windows")]
public static unsafe partial class DriverRollback
{
    private const int ErrorNoMoreItems = 259;
    private const uint RollbackFlagNoUi = 0x1;
    private static readonly nint InvalidHandle = -1;

    public static DriverRollbackOutcome Run(string instanceId)
    {
        ArgumentException.ThrowIfNullOrEmpty(instanceId);
        var set = SetupDiCreateDeviceInfoList(null, 0);
        if (set == InvalidHandle)
        {
            return DriverRollbackOutcome.Failed;
        }

        try
        {
            var data = new SpDevInfoData { CbSize = (uint)sizeof(SpDevInfoData) };
            if (!SetupDiOpenDeviceInfoW(set, instanceId, 0, 0, &data))
            {
                return DriverRollbackOutcome.DeviceNotFound;
            }

            int reboot = 0;
            if (DiRollbackDriver(set, &data, 0, RollbackFlagNoUi, &reboot))
            {
                return reboot != 0 ? DriverRollbackOutcome.RolledBackRebootRequired : DriverRollbackOutcome.RolledBack;
            }

            return Marshal.GetLastPInvokeError() == ErrorNoMoreItems ? DriverRollbackOutcome.NoPreviousDriver : DriverRollbackOutcome.Failed;
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDevInfoData
    {
        public uint CbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public nint Reserved;
    }

    [LibraryImport("setupapi.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint SetupDiCreateDeviceInfoList(Guid* classGuid, nint hwndParent);

    [LibraryImport("setupapi.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiOpenDeviceInfoW(nint set, string instanceId, nint hwndParent, uint flags, SpDevInfoData* data);

    [LibraryImport("setupapi.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiDestroyDeviceInfoList(nint set);

    [LibraryImport("newdev.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DiRollbackDriver(nint set, SpDevInfoData* data, nint hwndParent, uint flags, int* needReboot);
}
