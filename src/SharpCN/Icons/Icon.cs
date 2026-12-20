using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SharpCN.Icons;

/// <summary>
/// Renders a crisp, Lucide-style vector icon from <see cref="SharpIconKind"/> with zero external dependencies.
/// </summary>
public class Icon : Control
{
    private static readonly DependencyPropertyKey GeometryDataPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(GeometryData),
            typeof(Geometry),
            typeof(Icon),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="GeometryData"/> read-only dependency property.</summary>
    public static readonly DependencyProperty GeometryDataProperty = GeometryDataPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="Kind"/> dependency property.</summary>
    public static readonly DependencyProperty KindProperty =
        DependencyProperty.Register(
            nameof(Kind),
            typeof(SharpIconKind),
            typeof(Icon),
            new FrameworkPropertyMetadata(SharpIconKind.None, OnKindChanged));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(double),
            typeof(Icon),
            new FrameworkPropertyMetadata(16.0));

    /// <summary>Identifies the <see cref="StrokeThickness"/> dependency property.</summary>
    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(
            nameof(StrokeThickness),
            typeof(double),
            typeof(Icon),
            new FrameworkPropertyMetadata(1.75));

    /// <summary>Identifies the <see cref="IsSpinning"/> dependency property.</summary>
    public static readonly DependencyProperty IsSpinningProperty =
        DependencyProperty.Register(
            nameof(IsSpinning),
            typeof(bool),
            typeof(Icon),
            new FrameworkPropertyMetadata(false, null, CoerceIsSpinning));

    private static object CoerceIsSpinning(DependencyObject d, object baseValue)
    {
        // Respect OS reduced-motion preference; the spinner becomes static.
        return baseValue is true && !SharpCN.Primitives.MotionHelper.IsReducedMotionEnabled;
    }

    static Icon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Icon),
            new FrameworkPropertyMetadata(typeof(Icon)));
        FocusableProperty.OverrideMetadata(
            typeof(Icon),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the built-in icon kind to display.</summary>
    public SharpIconKind Kind
    {
        get => (SharpIconKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>Gets or sets the width and height of the icon in DIPs (default 16).</summary>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the vector stroke thickness in 24x24 viewBox units (default 1.75).</summary>
    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    /// <summary>Gets or sets whether the icon continuously rotates (for loading indicators).</summary>
    public bool IsSpinning
    {
        get => (bool)GetValue(IsSpinningProperty);
        set => SetValue(IsSpinningProperty, value);
    }

    /// <summary>Gets the resolved frozen <see cref="Geometry"/> for the current <see cref="Kind"/>.</summary>
    public Geometry? GeometryData => (Geometry?)GetValue(GeometryDataProperty);

    private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Icon icon)
        {
            icon.SetValue(GeometryDataPropertyKey, SharpIconData.GetGeometry((SharpIconKind)e.NewValue));
        }
    }
}
