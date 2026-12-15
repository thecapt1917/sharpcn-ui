using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A 1px visual divider line matching shadcn/ui Separator.
/// </summary>
public class Separator : Control
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(Separator),
            new FrameworkPropertyMetadata(Orientation.Horizontal));

    /// <summary>Identifies the <see cref="Thickness"/> dependency property.</summary>
    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(
            nameof(Thickness),
            typeof(double),
            typeof(Separator),
            new FrameworkPropertyMetadata(1.0));

    static Separator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Separator),
            new FrameworkPropertyMetadata(typeof(Separator)));
        FocusableProperty.OverrideMetadata(
            typeof(Separator),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether the separator is horizontal or vertical.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the stroke thickness in DIPs (default 1).</summary>
    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }
}
