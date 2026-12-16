using System.Diagnostics;
using System.Globalization;

namespace HubWarden.Modules.Cve;

public enum UpdateOutcomeKind
{
    Updated,
    RebootRequired,
    NoUpdate,
    NotInWinget,
    Ambiguous,
    Cancelled,
    WingetMissing,
    Failed,
}

/// <summary>Result of "winget upgrade" for one program, with a sentence for the user.</summary>
public sealed record UpdateOutcome(UpdateOutcomeKind Kind, string Message)
{
    public bool Succeeded => Kind is UpdateOutcomeKind.Updated or UpdateOutcomeKind.RebootRequired;
}

/// <summary>
/// Updates a program with winget, Microsoft's package manager built into Windows 11.
/// Only the official "winget" source is used: its index is downloaded whole and searched on this PC
/// (the Microsoft Store source, which sends search queries, is never used). The installer itself comes
/// from the address listed in the reviewed winget manifest and is checked against its SHA-256 by winget.
/// Runs without admin rights; an installer that needs them asks Windows for permission itself.
/// </summary>
public static class WingetUpdater
{
    /// <summary>winget return codes (github.com/microsoft/winget-cli, doc/.../returnCodes.md).</summary>
    private const int NoApplicationsFound = unchecked((int)0x8A150014);
    private const int MultipleApplicationsFound = unchecked((int)0x8A150016);
    private const int UpdateNotApplicable = unchecked((int)0x8A15002B);
    private const int UpgradeVersionUnknown = unchecked((int)0x8A150050);
    private const int RebootRequiredToFinish = unchecked((int)0x8A150109);
    private const int RebootRequiredForInstall = unchecked((int)0x8A15010A);
    private const int CancelledByUser = unchecked((int)0x8A15010C);
    private const int InstallerHashMismatch = unchecked((int)0x8A150011);

    /// <summary>
    /// Arguments for one upgrade, matched on the exact name shown in Settings > Apps.
    /// Passed as a list (never a command line string), so a name cannot inject options.
    /// </summary>
    public static IReadOnlyList<string> UpgradeArguments(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        return
        [
            "upgrade", "--name", displayName.Trim(), "--exact",
            "--source", "winget",
            "--silent", "--disable-interactivity",
            "--accept-source-agreements", "--accept-package-agreements",
        ];
    }

    public static UpdateOutcome Describe(int exitCode) => exitCode switch
    {
        0 => new(UpdateOutcomeKind.Updated, "Updated to the latest version."),
        RebootRequiredToFinish or RebootRequiredForInstall => new(UpdateOutcomeKind.RebootRequired, "Updated. Restart the PC to finish."),
        UpdateNotApplicable or UpgradeVersionUnknown => new(UpdateOutcomeKind.NoUpdate, "winget has no newer version yet. Check the publisher's website."),
        NoApplicationsFound => new(UpdateOutcomeKind.NotInWinget, "This program is not in the official winget catalogue. Update it from the publisher's website."),
        MultipleApplicationsFound => new(UpdateOutcomeKind.Ambiguous, "Several installed programs have this name. Update it from the program itself or the publisher's website."),
        CancelledByUser => new(UpdateOutcomeKind.Cancelled, "The update was cancelled."),
        InstallerHashMismatch => new(UpdateOutcomeKind.Failed, "The downloaded installer did not match its published checksum, so winget refused it. Nothing was installed."),
        _ => new(UpdateOutcomeKind.Failed, string.Create(CultureInfo.InvariantCulture, $"winget could not update this program (code 0x{exitCode:X8}).")),
    };

    /// <summary>winget.exe is an app execution alias in the user's WindowsApps folder.</summary>
    public static string? FindWinget()
    {
        var path = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");
        return OperatingSystem.IsWindows() && File.Exists(path) ? path : null;
    }

    public static async Task<UpdateOutcome> UpgradeAsync(string displayName, CancellationToken cancellationToken)
    {
        var winget = FindWinget();
        if (winget is null)
        {
            return new(UpdateOutcomeKind.WingetMissing, "winget is not installed. Install \"App Installer\" from the Microsoft Store, or update the program from the publisher's website.");
        }

        var start = new ProcessStartInfo(winget) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in UpgradeArguments(displayName))
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("winget could not be started.");
        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stop waiting only: killing winget mid-install could leave the program broken.
            return new(UpdateOutcomeKind.Cancelled, "HubWarden stopped waiting; winget may still finish the update.");
        }

        return Describe(process.ExitCode);
    }
}
