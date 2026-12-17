using System.Collections;
using System.Runtime.Versioning;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace HubWarden.Modules.Registry;

/// <summary>Reads the real registry (64-bit view), read-only. Keys that cannot be opened are treated as empty.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryView : IRegistryView
{
    public IReadOnlyList<string> SubKeyNames(RegistryRoot root, string path) =>
        Read(root, path, key => key.GetSubKeyNames(), []);

    public IReadOnlyList<string> ValueNames(RegistryRoot root, string path) =>
        Read(root, path, key => key.GetValueNames(), []);

    public object? Value(RegistryRoot root, string path, string name) =>
        Read<object?>(root, path, key => key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames), null);

    public (RegKind Kind, object Data)? Raw(RegistryRoot root, string path, string name) =>
        Read<(RegKind, object)?>(
            root,
            path,
            key =>
            {
                var data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (data is null)
                {
                    return null;
                }

                var kind = key.GetValueKind(name) switch
                {
                    RegistryValueKind.String => RegKind.Text,
                    RegistryValueKind.ExpandString => RegKind.ExpandText,
                    RegistryValueKind.Binary => RegKind.Bytes,
                    RegistryValueKind.DWord => RegKind.DWord,
                    RegistryValueKind.MultiString => RegKind.MultiText,
                    RegistryValueKind.QWord => RegKind.QWord,
                    RegistryValueKind.None => RegKind.None,
                    _ => RegKind.Unknown,
                };
                return (kind, data);
            },
            null);

    public bool CanAdminChange(RegistryTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        // The user's own keys are theirs to change.
        if (target.Root == RegistryRoot.CurrentUser)
        {
            return true;
        }

        var needed = target.Action == RegistryAction.DeleteKey ? RegistryRights.Delete : RegistryRights.SetValue;
        try
        {
            using var hive = OpenHive(target.Root);
            var budget = 200;

            // A whole key goes with its subkeys: each of them must be deletable too.
            return Allows(hive, target.KeyPath, needed, recurse: target.Action == RegistryAction.DeleteKey, ref budget);
        }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
        {
            return true; // permissions unreadable: keep the entry rather than guess
        }
    }

    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

    private static bool Allows(RegistryKey hive, string path, RegistryRights needed, bool recurse, ref int budget)
    {
        using var key = hive.OpenSubKey(path, RegistryKeyPermissionCheck.Default, RegistryRights.ReadPermissions | RegistryRights.EnumerateSubKeys);
        if (key is null)
        {
            return true; // already gone: the analysis will not list it anyway
        }

        var allowed = false;
        foreach (RegistryAccessRule rule in key.GetAccessControl(AccessControlSections.Access).GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (!Administrators.Equals(rule.IdentityReference) || (rule.RegistryRights & needed) == 0
                || rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly))
            {
                continue;
            }

            if (rule.AccessControlType == AccessControlType.Deny)
            {
                return false;
            }

            allowed = true;
        }

        if (!allowed || !recurse)
        {
            return allowed;
        }

        foreach (var name in key.GetSubKeyNames())
        {
            if (--budget < 0)
            {
                return true; // very large tree: the helper will tell if it fails
            }

            if (!Allows(hive, path + "\\" + name, needed, recurse: true, ref budget))
            {
                return false;
            }
        }

        return true;
    }

    internal static RegistryKey OpenHive(RegistryRoot root) => RegistryKey.OpenBaseKey(
        root == RegistryRoot.CurrentUser ? RegistryHive.CurrentUser : RegistryHive.LocalMachine,
        RegistryView.Registry64);

    private static T Read<T>(RegistryRoot root, string path, Func<RegistryKey, T> read, T fallback)
    {
        try
        {
            using var hive = OpenHive(root);
            using var key = hive.OpenSubKey(path, writable: false);
            return key is null ? fallback : read(key);
        }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
        {
            return fallback;
        }
    }
}

/// <summary>
/// File checks that only say "missing" when Windows says so (file or folder not found).
/// No access, a disk that is not plugged in or any other error is <see cref="FileState.Unknown"/>.
/// </summary>
public sealed class FileProbe : IFileProbe
{
    public FileState Probe(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
            {
                return FileState.Unknown;
            }

            _ = File.GetAttributes(path);
            return FileState.Exists;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return FileState.Missing;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException)
        {
            return FileState.Unknown;
        }
    }
}

public static class WindowsEnvironment
{
    /// <summary>Current process environment variables, used to expand %VARIABLES% in registry values.</summary>
    public static IReadOnlyDictionary<string, string> Read()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key && entry.Value is string value)
            {
                result[key] = value;
            }
        }

        return result;
    }
}
