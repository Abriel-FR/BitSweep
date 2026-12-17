using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace HubWarden.App.Controls;

/// <summary>
/// Vertical bar dragged left or right to share the width of two columns (Disk tab, D-12).
/// Mouse, touch and keyboard (Left / Right arrows when focused). Shows the left-right resize cursor.
/// The visible grip is its content, set in XAML with the theme brushes.
/// </summary>
public sealed partial class SplitterBar : UserControl
{
    private const double KeyStep = 24;

    public SplitterBar()
    {
        Width = 12;
        IsTabStop = true;
        UseSystemFocusVisuals = true;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        ManipulationMode = ManipulationModes.TranslateX;
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
        AutomationProperties.SetName(this, "Resize the tree and the map");
        ToolTipService.SetToolTip(this, "Drag to resize (or Left / Right arrows)");

        ManipulationDelta += (_, e) => Moved?.Invoke(this, e.Delta.Translation.X);
        ManipulationCompleted += (_, _) => Committed?.Invoke(this, EventArgs.Empty);
        KeyDown += OnKeyDown;
    }

    /// <summary>The bar moved by this many pixels (negative = left).</summary>
    public event EventHandler<double>? Moved;

    /// <summary>The drag or key press is over: time to save the new size.</summary>
    public event EventHandler? Committed;

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        double? delta = e.Key switch
        {
            VirtualKey.Left => -KeyStep,
            VirtualKey.Right => KeyStep,
            _ => null,
        };
        if (delta is { } step)
        {
            Moved?.Invoke(this, step);
            Committed?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }
}
