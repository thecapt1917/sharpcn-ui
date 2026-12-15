using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled scroll container with thin, minimal scrollbars that fade in smoothly on hover.
/// </summary>
public class ScrollArea : ScrollViewer
{
    /// <summary>Identifies the <see cref="AutoHideScrollBars"/> dependency property.</summary>
    public static readonly DependencyProperty AutoHideScrollBarsProperty =
        DependencyProperty.Register(
            nameof(AutoHideScrollBars),
            typeof(bool),
            typeof(ScrollArea),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ScrollArea),
            new FrameworkPropertyMetadata(new CornerRadius(0)));

    static ScrollArea()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ScrollArea),
            new FrameworkPropertyMetadata(typeof(ScrollArea)));
    }

    /// <summary>Gets or sets whether scrollbars fade out when the pointer is not over the area (default true).</summary>
    public bool AutoHideScrollBars
    {
        get => (bool)GetValue(AutoHideScrollBarsProperty);
        set => SetValue(AutoHideScrollBarsProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the scroll area clip container.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
