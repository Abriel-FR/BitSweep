using System.Globalization;
using Hubwarden.Modules.Disk;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Hubwarden.Presentation.Disk;

/// <summary>One line of the size tree (a file or a folder at a given depth).</summary>
public sealed class DiskRowViewModel(DiskNode node, int depth) : ObservableObject
{
    private bool _isExpanded;

    public DiskNode Node { get; } = node;

    public int Depth { get; } = depth;

    public double IndentWidth => Depth * 20.0;

    public string Name => Node.Name;

    public string FullPath => Node.FullPath;

    public bool IsDirectory => Node.IsDirectory;

    public string IconGlyph => Node.IsVirtual ? "" : Node.IsDirectory ? "" : "";

    public string SizeText => ByteSize.Format(Node.Size);

    /// <summary>Share of the parent folder, 0 to 100.</summary>
    public double Percent => Node.ShareOfParent * 100;

    public string PercentText => Percent.ToString("0.0", CultureInfo.InvariantCulture) + " %";

    public string FilesText => Node.IsDirectory ? Node.FileCount.ToString("N0", CultureInfo.InvariantCulture) : string.Empty;

    public string ModifiedText => Node.IsVirtual || Node.LastWriteUtc == default
        ? string.Empty
        : Node.LastWriteUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public bool CanExpand => Node.HasChildren;

    public string ExpanderGlyph => !CanExpand ? string.Empty : IsExpanded ? "" : "";

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                OnPropertyChanged(nameof(ExpanderGlyph));
            }
        }
    }
}
