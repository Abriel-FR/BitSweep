using HubWarden.Presentation.Registry;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>"Registry" tab. Logic lives in RegistryViewModel; this file only handles WinUI-specific bits.</summary>
public sealed partial class RegistryPage : Page
{
    public RegistryPage() => InitializeComponent();

    public RegistryViewModel ViewModel { get; private set; } = null!;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (RegistryViewModel)e.Parameter;
        base.OnNavigatedTo(e);
        SyncFilterButtons();
        await ViewModel.EnsureLoadedAsync();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    /// <summary>The "could be hijacked" card takes a column only when it is visible.</summary>
    public static GridLength StarIf(bool visible) => visible ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton { Tag: string tag })
        {
            ViewModel.FilterCommand.Execute(tag);
        }

        SyncFilterButtons();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    private void SyncFilterButtons()
    {
        AllFilter.IsChecked = ViewModel.Filter == RegistryFilter.All;
        SafeFilter.IsChecked = ViewModel.Filter == RegistryFilter.SafeToRemove;
        ToCheckFilter.IsChecked = ViewModel.Filter == RegistryFilter.ToCheck;
        HijackableFilter.IsChecked = ViewModel.Filter == RegistryFilter.Hijackable;
    }

    private void OnRowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RowList.SelectedItem is RegistryRowViewModel row)
        {
            ViewModel.SelectedRow = row;
        }
    }
}
