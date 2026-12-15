using HubWarden.Modules.Disk;
using HubWarden.Presentation.Disk;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace HubWarden.App.Views;

/// <summary>"Disk usage" tab. Logic lives in DiskViewModel; this file only handles WinUI-specific bits.</summary>
public sealed partial class DiskPage : Page
{
    public DiskPage()
    {
        InitializeComponent();
    }

    public DiskViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (DiskViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        DriveBox.SelectedItem = ViewModel.Folder is null ? ViewModel.SelectedDrive : null;
        ViewModel.PropertyChanged += OnViewModelChanged;
        DrawTreemap();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= OnViewModelChanged;
        base.OnNavigatedFrom(e);
    }

    private void OnViewModelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DiskViewModel.Root))
        {
            DrawTreemap();
        }

        if (e.PropertyName == nameof(DiskViewModel.SelectedRow) && !ReferenceEquals(RowList.SelectedItem, ViewModel.SelectedRow))
        {
            RowList.SelectedItem = ViewModel.SelectedRow;
            if (ViewModel.SelectedRow is { } row)
            {
                RowList.ScrollIntoView(row);
            }
        }
    }

    private void OnRowSelected(object sender, SelectionChangedEventArgs e) =>
        ViewModel.SelectedRow = RowList.SelectedItem as DiskRowViewModel;

    private void OnToggle(object sender, RoutedEventArgs e) =>
        ViewModel.ToggleCommand.Execute((sender as FrameworkElement)?.Tag as DiskRowViewModel);

    private void OnRowDoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e) =>
        ViewModel.ToggleCommand.Execute((e.OriginalSource as FrameworkElement)?.DataContext as DiskRowViewModel);

    private void OnDriveChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DriveBox.SelectedItem is DriveSummary drive)
        {
            ViewModel.SelectedDrive = drive;
        }
    }

    private async void OnChooseFolder(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");

        // Unpackaged app: the picker must be told which window owns it.
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Services.GetRequiredService<MainWindow>());
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        if (await picker.PickSingleFolderAsync() is { } folder)
        {
            DriveBox.SelectedItem = null;
            ViewModel.Folder = folder.Path;
        }
    }

    private IReadOnlyList<TreemapTile> _tiles = [];

    private static readonly Dictionary<FileFamily, Windows.UI.Color> FamilyColors = new()
    {
        [FileFamily.Video] = Windows.UI.Color.FromArgb(255, 0xE0, 0x6C, 0x5B),
        [FileFamily.Image] = Windows.UI.Color.FromArgb(255, 0x5B, 0xB0, 0x7A),
        [FileFamily.Audio] = Windows.UI.Color.FromArgb(255, 0xB0, 0x7C, 0xD8),
        [FileFamily.Archive] = Windows.UI.Color.FromArgb(255, 0xE3, 0xA9, 0x3B),
        [FileFamily.Document] = Windows.UI.Color.FromArgb(255, 0x4F, 0x8F, 0xE0),
        [FileFamily.Program] = Windows.UI.Color.FromArgb(255, 0x3B, 0xB8, 0xC4),
        [FileFamily.DiskImage] = Windows.UI.Color.FromArgb(255, 0xD8, 0x6B, 0xA8),
        [FileFamily.System] = Windows.UI.Color.FromArgb(255, 0x8A, 0x8F, 0x98),
        [FileFamily.Other] = Windows.UI.Color.FromArgb(255, 0xA8, 0xA8, 0xA8),
    };

    /// <summary>Called by the view model owner when the tree changed (scan, deletion).</summary>
    public void DrawTreemap()
    {
        TreemapCanvas.Children.Clear();
        _tiles = ViewModel?.Root is { } root
            ? TreemapLayout.Build(root, TreemapCanvas.ActualWidth, TreemapCanvas.ActualHeight)
            : [];

        var folderStroke = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(90, 0, 0, 0));
        var brushes = FamilyColors.ToDictionary(kv => kv.Key, kv => new Microsoft.UI.Xaml.Media.SolidColorBrush(kv.Value));
        foreach (var tile in _tiles)
        {
            var isFolder = tile.Node.IsDirectory && tile.Node.HasChildren;
            var rect = new Microsoft.UI.Xaml.Shapes.Rectangle
            {
                Width = tile.Width,
                Height = tile.Height,
                Fill = isFolder ? new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb((byte)(20 + (tile.Depth * 12)), 0x80, 0x80, 0x80)) : brushes[tile.Family],
                Stroke = folderStroke,
                StrokeThickness = isFolder ? 1 : 0.5,
                IsHitTestVisible = false,
            };
            Canvas.SetLeft(rect, tile.X);
            Canvas.SetTop(rect, tile.Y);
            TreemapCanvas.Children.Add(rect);
        }
    }

    private void OnTreemapSizeChanged(object sender, SizeChangedEventArgs e) => DrawTreemap();

    private void OnTreemapPointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(TreemapCanvas).Position;
        if (TreemapLayout.HitTest(_tiles, p.X, p.Y) is { } tile)
        {
            TreemapInfo.Text = $"{tile.Node.FullPath}  -  {ByteSize.Format(tile.Node.Size)}";
        }
    }

    private void OnTreemapPointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) =>
        TreemapInfo.Text = "Hover the map to see a path, click to find it in the list.";

    private void OnTreemapTapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
    {
        var p = e.GetPosition(TreemapCanvas);
        if (TreemapLayout.HitTest(_tiles, p.X, p.Y) is { } tile)
        {
            ViewModel.Select(tile.Node);
        }
    }
}
