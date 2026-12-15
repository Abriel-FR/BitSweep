namespace Hubwarden.Core.Modules;

/// <summary>
/// One tab of the application. Each module lives in its own project
/// (Hubwarden.Modules.*) and is registered statically in the app: no plugin
/// loading from disk, so nothing can be injected into an installed copy.
/// </summary>
public interface IFeatureModule
{
    /// <summary>Stable identifier, also used for navigation (e.g. "disk").</summary>
    string Id { get; }

    /// <summary>Tab title shown in the navigation pane.</summary>
    string Title { get; }

    /// <summary>One-line description shown under the page title.</summary>
    string Description { get; }

    /// <summary>Segoe Fluent Icons glyph (e.g. "").</summary>
    string IconGlyph { get; }

    /// <summary>Order in the navigation pane, lowest first.</summary>
    int Order { get; }

    /// <summary>True when a scan of this module needs administrator rights.</summary>
    bool RequiresElevation { get; }

    /// <summary>Runs the module's scan. Must honour cancellation and report progress.</summary>
    Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}
