using System.Windows;
using System.Windows.Controls;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Visual style variants for <see cref="Badge"/> matching shadcn/ui.
/// </summary>
public enum BadgeVariant
{
    /// <summary>Primary solid badge.</summary>
    Default,
    /// <summary>Muted secondary solid badge.</summary>
    Secondary,
    /// <summary>Destructive alert badge.</summary>
    Destructive,
    /// <summary>Bordered outline badge.</summary>
    Outline
}

/// <summary>
/// A compact pill-shaped status or category badge with optional leading and trailing icons.
/// </summary>
public class Badge : ContentControl
{
    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(BadgeVariant),
            typeof(Badge),
            new FrameworkPropertyMetadata(BadgeVariant.Default));

    /// <summary>Identifies the <see cref="LeadingIcon"/> dependency property.</summary>
    public static readonly DependencyProperty LeadingIconProperty =
        DependencyProperty.Register(
            nameof(LeadingIcon),
            typeof(SharpIconKind),
            typeof(Badge),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="TrailingIcon"/> dependency property.</summary>
    public static readonly DependencyProperty TrailingIconProperty =
        DependencyProperty.Register(
            nameof(TrailingIcon),
            typeof(SharpIconKind),
            typeof(Badge),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Badge),
            new FrameworkPropertyMetadata(new CornerRadius(12)));

    static Badge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Badge),
            new FrameworkPropertyMetadata(typeof(Badge)));
        FocusableProperty.OverrideMetadata(
            typeof(Badge),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the visual variant of the badge.</summary>
    public BadgeVariant Variant
    {
        get => (BadgeVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets an optional icon rendered before the badge content.</summary>
    public SharpIconKind LeadingIcon
    {
        get => (SharpIconKind)GetValue(LeadingIconProperty);
        set => SetValue(LeadingIconProperty, value);
    }

    /// <summary>Gets or sets an optional icon rendered after the badge content.</summary>
    public SharpIconKind TrailingIcon
    {
        get => (SharpIconKind)GetValue(TrailingIconProperty);
        set => SetValue(TrailingIconProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the badge.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
