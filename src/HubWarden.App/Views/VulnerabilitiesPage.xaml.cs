using HubWarden.Presentation.Cve;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>"Vulnerabilities" tab. Logic lives in VulnerabilitiesViewModel; this file only handles WinUI-specific bits.</summary>
public sealed partial class VulnerabilitiesPage : Page
{
    public VulnerabilitiesPage() => InitializeComponent();

    public VulnerabilitiesViewModel ViewModel { get; private set; } = null!;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (VulnerabilitiesViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        SyncFilterButtons();
        await ViewModel.EnsureLoadedAsync();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    /// <summary>The "exploited" card takes a column only when it is visible.</summary>
    public static GridLength StarIf(bool visible) => visible ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton { Tag: string tag })
        {
            // Clicking the active card goes back to "All" (handled by the view model).
            ViewModel.FilterCommand.Execute(tag);
        }

        // Cards behave like radio buttons: exactly one stays on.
        SyncFilterButtons();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    private void SyncFilterButtons()
    {
        AllFilter.IsChecked = ViewModel.Filter == VulnerabilityFilter.All;
        VulnerableFilter.IsChecked = ViewModel.Filter == VulnerabilityFilter.Vulnerable;
        ExploitedFilter.IsChecked = ViewModel.Filter == VulnerabilityFilter.Exploited;
    }

    private void OnRowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RowList.SelectedItem is SoftwareRowViewModel row)
        {
            ViewModel.SelectedRow = row;
        }
    }
}
