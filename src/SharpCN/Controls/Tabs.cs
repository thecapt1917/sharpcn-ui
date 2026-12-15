using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Visual variants for <see cref="Tabs"/> matching shadcn/ui.
/// </summary>
public enum TabsVariant
{
    /// <summary>Pill-shaped tab list on a muted surface.</summary>
    Default,
    /// <summary>Minimal tab list with a primary underline indicator.</summary>
    Line
}

/// <summary>
/// A shadcn/ui styled tab control supporting pill (<see cref="TabsVariant.Default"/>)
/// and underline (<see cref="TabsVariant.Line"/>) variants in horizontal or vertical orientation.
/// </summary>
public class Tabs : TabControl
{
    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(TabsVariant),
            typeof(Tabs),
            new FrameworkPropertyMetadata(TabsVariant.Default));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Tabs),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    static Tabs()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Tabs),
            new FrameworkPropertyMetadata(typeof(Tabs)));
    }

    /// <summary>Gets or sets the visual variant of the tab strip.</summary>
    public TabsVariant Variant
    {
        get => (TabsVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the pill tab list container.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    private UIElement? _selectedContentHost;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _selectedContentHost = GetTemplateChild("PART_SelectedContentHost") as UIElement;
    }

    /// <inheritdoc />
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (ReferenceEquals(e.OriginalSource, this) &&
            IsLoaded &&
            _selectedContentHost is not null &&
            !MotionHelper.IsReducedMotionEnabled)
        {
            Duration dur = MotionHelper.EffectiveDuration(new Duration(TimeSpan.FromMilliseconds(130)));
            var fade = new DoubleAnimation(0.35, 1.0, dur) { EasingFunction = MotionHelper.EaseDecel };
            _selectedContentHost.BeginAnimation(OpacityProperty, fade);
        }
    }
}
