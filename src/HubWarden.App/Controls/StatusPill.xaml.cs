using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HubWarden.App.Controls;

/// <summary>Rounded status label ("Up to date", "Update available"...) in the status colours of docs/design.md.</summary>
public sealed partial class StatusPill : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(StatusPill), new PropertyMetadata(string.Empty));

    /// <summary>Good, Warning, Critical or Neutral.</summary>
    public static readonly DependencyProperty KindProperty =
        DependencyProperty.Register(nameof(Kind), typeof(string), typeof(StatusPill), new PropertyMetadata("Neutral"));

    public StatusPill() => InitializeComponent();

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public static Visibility Show(string kind, string expected) =>
        string.Equals(kind, expected, StringComparison.Ordinal) ? Visibility.Visible : Visibility.Collapsed;
}
