namespace HubWarden.Modules.Registry;

/// <summary>Writes to the registry. Only the elevated helper uses the Windows implementation.</summary>
public interface IRegistryEditor
{
    void DeleteKeyTree(RegistryRoot root, string path);

    void DeleteValue(RegistryRoot root, string path, string name);

    void SetString(RegistryRoot root, string path, string name, string value);
}

/// <summary>
/// Applies fixes found by <see cref="RegistryScanner"/>. Refuses any target outside the scanned locations,
/// and never deletes a location itself (only keys under it).
/// </summary>
public static class RegistryFixer
{
    public static bool IsAllowed(RegistryTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.KeyPath.Contains("..", StringComparison.Ordinal) || target.KeyPath.Length == 0
            || !RegFile.IsSafeName(target.KeyPath) || (target.ValueName is { } value && value.Any(char.IsControl)))
        {
            return false;
        }

        foreach (var (root, path) in RegistryScanner.Locations)
        {
            if (root != target.Root)
            {
                continue;
            }

            var exact = target.KeyPath.Equals(path, StringComparison.OrdinalIgnoreCase);
            var under = target.KeyPath.StartsWith(path + "\\", StringComparison.OrdinalIgnoreCase);
            if (target.Action == RegistryAction.DeleteKey ? under : exact || under)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Applies every target of every issue. Returns the issues that could not be fully fixed.</summary>
    public static IReadOnlyList<RegistryIssue> Apply(IRegistryEditor editor, IEnumerable<RegistryIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(issues);
        var failed = new List<RegistryIssue>();
        foreach (var issue in issues)
        {
            var ok = true;
            foreach (var target in issue.Targets)
            {
                if (!IsAllowed(target))
                {
                    ok = false;
                    continue;
                }

                try
                {
                    switch (target.Action)
                    {
                        case RegistryAction.DeleteKey:
                            editor.DeleteKeyTree(target.Root, target.KeyPath);
                            break;
                        case RegistryAction.DeleteValue when target.ValueName is not null:
                            editor.DeleteValue(target.Root, target.KeyPath, target.ValueName);
                            break;
                        case RegistryAction.ResetValue when target.ValueName is not null && target.ResetTo is not null:
                            editor.SetString(target.Root, target.KeyPath, target.ValueName, target.ResetTo);
                            break;
                        default:
                            ok = false;
                            break;
                    }
                }
                catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException or ArgumentException)
                {
                    ok = false;
                }
            }

            if (!ok)
            {
                failed.Add(issue);
            }
        }

        return failed;
    }
}
