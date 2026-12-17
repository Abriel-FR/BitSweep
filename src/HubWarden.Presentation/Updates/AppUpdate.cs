using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HubWarden.Presentation.Updates;

/// <summary>A newer HubWarden release found on GitHub, with the installer to download and its expected SHA-256.</summary>
public sealed record AvailableUpdate(Version Version, string Tag, Uri Page, string InstallerName, Uri InstallerUrl, string InstallerSha256, bool IsPreview);

/// <summary>
/// S-07: reads the public release list of the HubWarden repository and picks a newer version.
/// Only public data is read; nothing about the PC is sent. Pure parsing here so it is unit-tested.
/// </summary>
public static partial class AppUpdate
{
    public const string Repository = "Abriel-FR/HubWarden";

    /// <summary>Public release list (no account, no identifier: a fixed address for every user).</summary>
    public static readonly Uri ReleasesApi = new($"https://api.github.com/repos/{Repository}/releases?per_page=10");

    private static readonly string DownloadPrefix = $"https://github.com/{Repository}/releases/download/";

    /// <summary>
    /// Newest release above <paramref name="current"/> that has a well-formed installer and digest, or null.
    /// Previews (pre-releases) only count while the installed version is a 0.x preview itself.
    /// </summary>
    public static AvailableUpdate? PickNewest(string json, Version current)
    {
        ArgumentNullException.ThrowIfNull(current);
        AvailableUpdate? best = null;
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var release in doc.RootElement.EnumerateArray())
        {
            if (TryRead(release, current.Major == 0, out var update) && update.Version > current && (best is null || update.Version > best.Version))
            {
                best = update;
            }
        }

        return best;
    }

    /// <summary>"1.2.3" from "1.2.3", "1.2.3-beta" or "1.2.3+abc"; 0.0.0 if unreadable.</summary>
    public static Version ParseVersion(string text)
    {
        var match = VersionPattern().Match(text ?? string.Empty);
        return match.Success
            ? new Version(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture))
            : new Version(0, 0, 0);
    }

    private static bool TryRead(JsonElement release, bool acceptPreviews, out AvailableUpdate update)
    {
        update = null!;
        if (Bool(release, "draft") || (Bool(release, "prerelease") && !acceptPreviews))
        {
            return false;
        }

        var tag = Text(release, "tag_name");
        var tagMatch = TagPattern().Match(tag);
        if (!tagMatch.Success || !Uri.TryCreate(Text(release, "html_url"), UriKind.Absolute, out var page)
            || !page.AbsoluteUri.StartsWith($"https://github.com/{Repository}/releases/", StringComparison.Ordinal))
        {
            return false;
        }

        var version = ParseVersion(tag[1..]);
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            var name = Text(asset, "name");
            var url = Text(asset, "browser_download_url");
            var digest = Text(asset, "digest");
            if (name == $"HubWarden-Setup-{version}-x64.exe"
                && url == $"{DownloadPrefix}{Uri.EscapeDataString(tag)}/{name}"
                && DigestPattern().Match(digest) is { Success: true } d)
            {
                update = new AvailableUpdate(version, tag, page, name, new Uri(url), d.Groups[1].Value, Bool(release, "prerelease"));
                return true;
            }
        }

        return false;
    }

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    [GeneratedRegex(@"^(\d{1,4})\.(\d{1,4})\.(\d{1,6})")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^v\d{1,4}\.\d{1,4}\.\d{1,6}$")]
    private static partial Regex TagPattern();

    [GeneratedRegex("^sha256:([0-9a-f]{64})$")]
    private static partial Regex DigestPattern();
}
