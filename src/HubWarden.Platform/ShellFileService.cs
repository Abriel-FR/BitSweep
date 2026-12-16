using System.Diagnostics;
using HubWarden.Core.Files;
using Microsoft.VisualBasic.FileIO;

namespace HubWarden.Platform;

public sealed class ShellFileService : IShellFileService
{
    public void Reveal(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (path.Contains('"', StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid path.", nameof(path));
        }

        // Full path to explorer.exe: never resolved from PATH or the current folder.
        var explorer = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        using var process = Process.Start(new ProcessStartInfo(explorer, $"/select,\"{path}\"") { UseShellExecute = false });
    }

    public RecycleResult MoveToRecycleBin(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var isFolder = Directory.Exists(path);
        if (!isFolder && !File.Exists(path))
        {
            return new RecycleResult(RecycleOutcome.NotFound, "This item no longer exists.");
        }

        // Removable and network drives have no Recycle Bin: Windows would delete for good.
        if (Path.GetPathRoot(Path.GetFullPath(path)) is not { Length: > 0 } root || new DriveInfo(root).DriveType != DriveType.Fixed)
        {
            return new RecycleResult(RecycleOutcome.NoRecycleBin, "This drive has no Recycle Bin, so nothing is deleted here.");
        }

        try
        {
            // AllDialogs: Windows shows progress and asks before deleting for good
            // (e.g. item too large for the Recycle Bin). Cancelling there is not an error.
            if (isFolder)
            {
                FileSystem.DeleteDirectory(path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);
            }
            else
            {
                FileSystem.DeleteFile(path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return new RecycleResult(RecycleOutcome.Failed, ex.Message);
        }

        return Directory.Exists(path) || File.Exists(path)
            ? new RecycleResult(RecycleOutcome.Cancelled, "Nothing was moved.")
            : new RecycleResult(RecycleOutcome.Recycled, "Moved to the Recycle Bin.");
    }
}
