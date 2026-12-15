using Hubwarden.Modules.Disk;
using Hubwarden.Presentation.Disk;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace Hubwarden.App.Views;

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
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= OnViewModelChanged;
        base.OnNavigatedFrom(e);
    }

    private void OnViewModelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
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
}
