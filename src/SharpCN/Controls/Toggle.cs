using System.Windows;
using System.Windows.Controls.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Visual variants for <see cref="Toggle"/> and <see cref="ToggleGroup"/>.
/// </summary>
public enum ToggleVariant
{
    /// <summary>Borderless ghost-style toggle button (default).</summary>
    Default,
    /// <summary>Bordered outline toggle button.</summary>
    Outline
}

/// <summary>
/// Size presets for <see cref="Toggle"/> and <see cref="ToggleGroup"/>.
/// </summary>
public enum ToggleSize
{
    /// <summary>Small (32px height).</summary>
    Sm,
    /// <summary>Default (36px height).</summary>
    Default,
    /// <summary>Large (40px height).</summary>
    Lg
}

/// <summary>
/// A two-state button that can be either on or off, matching shadcn/ui Toggle.
/// </summary>
public class Toggle : ToggleButton
{
    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(ToggleVariant),
            typeof(Toggle),
            new FrameworkPropertyMetadata(ToggleVariant.Default));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(ToggleSize),
            typeof(Toggle),
            new FrameworkPropertyMetadata(ToggleSize.Default));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Toggle),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    static Toggle()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Toggle),
            new FrameworkPropertyMetadata(typeof(Toggle)));
    }

    /// <summary>Gets or sets the visual style variant (<see cref="ToggleVariant.Default"/> or <see cref="ToggleVariant.Outline"/>).</summary>
    public ToggleVariant Variant
    {
        get => (ToggleVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the size preset (<see cref="ToggleSize.Sm"/>, <see cref="ToggleSize.Default"/>, <see cref="ToggleSize.Lg"/>).</summary>
    public ToggleSize Size
    {
        get => (ToggleSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the toggle button.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
