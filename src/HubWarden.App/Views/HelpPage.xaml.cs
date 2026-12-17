using HubWarden.Presentation.Help;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Views;

/// <summary>Built-in help: a user guide per screen and a FAQ. Works offline; links open GitHub only on click.</summary>
public sealed partial class HelpPage : Page
{
    public HelpPage() => InitializeComponent();

    public HelpViewModel ViewModel { get; } = new();
}
