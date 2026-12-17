using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace HubWarden.App.Controls;

/// <summary>Score ring (0 to 100) with a rounded arc, coloured Brand, Good, Warning or Critical (docs/design.md).</summary>
public sealed partial class ScoreRing : UserControl
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ScoreRing), new PropertyMetadata(0.0, OnShapeChanged));

    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(ScoreRing), new PropertyMetadata(10.0, OnShapeChanged));

    /// <summary>Brand, Good, Warning, Critical or Neutral (track only).</summary>
    public static readonly DependencyProperty KindProperty =
        DependencyProperty.Register(nameof(Kind), typeof(string), typeof(ScoreRing), new PropertyMetadata("Brand"));

    public ScoreRing()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private static void OnShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ScoreRing)d).Redraw();

    private void Redraw()
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0 || Track is null)
        {
            return;
        }

        var thickness = Math.Min(Thickness, size / 2);
        var radius = (size - thickness) / 2;
        Track.StrokeThickness = thickness;
        Track.Width = Track.Height = size;

        var sweep = Math.Clamp(Value, 0, 100) / 100 * 359.99;
        foreach (var arc in new[] { BrandArc, GoodArc, WarningArc, CriticalArc })
        {
            arc.StrokeThickness = thickness;
            arc.Data = sweep <= 0 ? null : Arc(size / 2, size / 2, radius, sweep);
        }
    }

    // Clockwise arc from 12 o'clock.
    private static PathGeometry Arc(double cx, double cy, double radius, double sweepDegrees)
    {
        var end = sweepDegrees * Math.PI / 180;
        var figure = new PathFigure
        {
            StartPoint = new Point(cx, cy - radius),
            IsClosed = false,
            IsFilled = false,
        };
        figure.Segments.Add(new ArcSegment
        {
            Point = new Point(cx + (radius * Math.Sin(end)), cy - (radius * Math.Cos(end))),
            Size = new Size(radius, radius),
            IsLargeArc = sweepDegrees > 180,
            SweepDirection = SweepDirection.Clockwise,
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
