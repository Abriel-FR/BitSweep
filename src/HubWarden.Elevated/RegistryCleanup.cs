using HubWarden.Core.Elevation;
using HubWarden.Modules.Registry;

namespace HubWarden.Elevated;

/// <summary>
/// Removes registry entries chosen in the Registry tab. One UAC prompt for the whole job.
/// The app only sends fingerprints: the helper analyses the registry itself and fixes only matching issues,
/// so it can never be asked to touch another key. Order: restore point (stop on failure), backup, removal.
/// </summary>
internal static class RegistryCleanup
{
    private const string RestorePointDescription = "Registry clean-up";

    public static ElevationExitCode Clean(IReadOnlyList<string> arguments)
    {
        if (!RegistryFixArguments.TryUnpack(arguments, out var fixIds))
        {
            return ElevationExitCode.InvalidArguments;
        }

        var files = new FileProbe();
        var registry = new WindowsRegistryView();
        var wanted = new HashSet<string>(fixIds, StringComparer.Ordinal);
        var selected = new RegistryScanner(registry, files, new PathResolver(WindowsEnvironment.Read(), files))
            .Scan()
            .Where(i => wanted.Contains(i.FixId) && i.Targets.All(RegistryFixer.IsAllowed))
            .ToList();
        if (selected.Count == 0)
        {
            return ElevationExitCode.NothingToInstall;
        }

        var restore = RestorePoint.Create([RestorePointDescription]);
        if (restore != ElevationExitCode.Success)
        {
            return restore;
        }

        var names = string.Join(", ", selected.Take(3).Select(i => i.Name)) + (selected.Count > 3 ? ", ..." : string.Empty);
        var title = $"{selected.Count} {(selected.Count == 1 ? "entry" : "entries")} removed: {names}";
        RegistryBackups.Save(RegFile.Write(registry, selected.SelectMany(i => i.Targets), title), DateTimeOffset.UtcNow);

        var failed = RegistryFixer.Apply(new WindowsRegistryEditor(), selected);
        return failed == 0 && selected.Count == wanted.Count ? ElevationExitCode.Success : ElevationExitCode.PartiallyInstalled;
    }
}
