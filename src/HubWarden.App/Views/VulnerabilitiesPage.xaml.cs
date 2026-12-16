using HubWarden.Presentation.Cve;
using Microsoft.UI.Xaml.Controls;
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
        await ViewModel.EnsureLoadedAsync();
        RowList.SelectedItem = ViewModel.SelectedRow;
    }

    private void OnRowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RowList.SelectedItem is SoftwareRowViewModel row)
        {
            ViewModel.SelectedRow = row;
        }
    }
}
