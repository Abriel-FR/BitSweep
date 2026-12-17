using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Controls;

/// <summary>A Settings row (docs/design.md): label and explanation on the left, one control on the right.</summary>
public sealed partial class SettingRow : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ActionProperty =
        DependencyProperty.Register(nameof(Action), typeof(object), typeof(SettingRow), new PropertyMetadata(null));

    public static readonly DependencyProperty IsFirstProperty =
        DependencyProperty.Register(nameof(IsFirst), typeof(bool), typeof(SettingRow), new PropertyMetadata(false, OnIsFirstChanged));

    public SettingRow()
    {
        InitializeComponent();
        Root.BorderThickness = new Thickness(0, 1, 0, 0);
    }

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

    /// <summary>The control on the right (button, toggle, segmented choice).</summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    /// <summary>The first row sits right under the section rule, so it has no hairline.</summary>
    public bool IsFirst
    {
        get => (bool)GetValue(IsFirstProperty);
        set => SetValue(IsFirstProperty, value);
    }

    private static void OnIsFirstChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SettingRow)d).Root.BorderThickness = new Thickness(0, (bool)e.NewValue ? 0 : 1, 0, 0);
}
