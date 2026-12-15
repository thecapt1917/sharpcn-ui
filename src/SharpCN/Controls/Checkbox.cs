using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled checkbox with Lucide checkmark/indeterminate glyphs, validation state, and keyboard-only focus ring.
/// </summary>
public class Checkbox : CheckBox
{
    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(Checkbox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Checkbox),
            new FrameworkPropertyMetadata(new CornerRadius(4)));

    static Checkbox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Checkbox),
            new FrameworkPropertyMetadata(typeof(Checkbox)));
    }

    /// <summary>Gets or sets whether the checkbox displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the checkbox indicator box.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
