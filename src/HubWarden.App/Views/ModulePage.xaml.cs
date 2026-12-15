using HubWarden.Presentation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace HubWarden.App.Views;

/// <summary>Generic tab page. Sprints 2 to 5 replace it with a dedicated page per module.</summary>
public sealed partial class ModulePage : Page
{
    public ModulePage()
    {
        InitializeComponent();
    }

    public ModuleViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ModuleViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
