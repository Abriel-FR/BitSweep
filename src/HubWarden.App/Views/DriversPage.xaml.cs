using System.Diagnostics;
using HubWarden.Presentation.Drivers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>"Drivers" tab. Logic lives in DriversViewModel; this file only handles WinUI-specific bits.</summary>
public sealed partial class DriversPage : Page
{
    public DriversPage() => InitializeComponent();

    public DriversViewModel ViewModel { get; private set; } = null!;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (DriversViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        SyncFilterButtons();
        await ViewModel.EnsureLoadedAsync();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton { Tag: string tag } && Enum.TryParse<DriverFilter>(tag, out var filter))
        {
            ViewModel.Filter = filter;
        }

        // Filters behave like radio buttons: exactly one stays on.
        SyncFilterButtons();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    private void SyncFilterButtons()
    {
        AllFilter.IsChecked = ViewModel.Filter == DriverFilter.All;
        UpdatesFilter.IsChecked = ViewModel.Filter == DriverFilter.Updates;
        OldFilter.IsChecked = ViewModel.Filter == DriverFilter.Old;
        ProblemsFilter.IsChecked = ViewModel.Filter == DriverFilter.Problems;
        SystemFilter.IsChecked = ViewModel.Filter == DriverFilter.System;
    }

    private void OnRowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RowList.SelectedItem is DriverRowViewModel row)
        {
            ViewModel.SelectedRow = row;
        }
    }

    // Device Manager is a Windows tool: it asks for admin rights itself if the user changes something.
    private void OnOpenDeviceManager(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedRow is null)
        {
            return;
        }

        var path = Path.Join(Environment.SystemDirectory, "devmgmt.msc");
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
