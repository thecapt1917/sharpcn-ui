using System.Windows;

namespace SharpCN.Primitives;

/// <summary>
/// Attached properties for customizing SharpCN's keyboard-only focus ring appearance.
/// </summary>
public static class FocusRingHelper
{
    /// <summary>
    /// Identifies the <see cref="P:SharpCN.Primitives.FocusRingHelper.CornerRadius"/> attached property.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.RegisterAttached(
            "CornerRadius",
            typeof(CornerRadius),
            typeof(FocusRingHelper),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>
    /// Gets the corner radius used by the focus ring visual for the specified element.
    /// </summary>
    public static CornerRadius GetCornerRadius(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (CornerRadius)element.GetValue(CornerRadiusProperty);
    }

    /// <summary>
    /// Sets the corner radius used by the focus ring visual for the specified element.
    /// </summary>
    public static void SetCornerRadius(DependencyObject element, CornerRadius value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CornerRadiusProperty, value);
    }
}
