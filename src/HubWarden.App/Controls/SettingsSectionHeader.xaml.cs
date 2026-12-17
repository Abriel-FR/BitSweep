using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Controls;

/// <summary>Header of one Settings section: diamond, title, explanation line and the Azur-to-grey rule.</summary>
public sealed partial class SettingsSectionHeader : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SettingsSectionHeader), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingsSectionHeader), new PropertyMetadata(string.Empty));

    public SettingsSectionHeader() => InitializeComponent();

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
