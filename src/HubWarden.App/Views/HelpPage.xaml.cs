using HubWarden.Presentation.Help;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Views;

/// <summary>Built-in help (ST-04): works offline, links open GitHub in the browser only on click.</summary>
public sealed partial class HelpPage : Page
{
    public HelpPage() => InitializeComponent();

    public HelpViewModel ViewModel { get; } = new();

    public static Visibility Not(bool value) => value ? Visibility.Collapsed : Visibility.Visible;
}
