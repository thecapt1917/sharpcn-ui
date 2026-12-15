using System.Windows;
using System.Windows.Controls;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Visual surface styles for <see cref="EmptyState"/>.
/// </summary>
public enum EmptyStateVariant
{
    /// <summary>Clean card surface with a solid 1px border.</summary>
    Default,
    /// <summary>Dashed outline placeholder container.</summary>
    Dashed,
    /// <summary>Borderless compact empty state for tight panels or sidebars.</summary>
    Compact
}

/// <summary>
/// A standardized empty, no-results, or error placeholder layout displaying a Lucide icon,
/// title, helper description, and optional primary/secondary call-to-action slot.
/// </summary>
public class EmptyState : ContentControl
{
    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(EmptyState),
            new FrameworkPropertyMetadata(SharpIconKind.Box));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(EmptyState),
            new FrameworkPropertyMetadata("No items found"));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(EmptyState),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="ActionContent"/> dependency property.</summary>
    public static readonly DependencyProperty ActionContentProperty =
        DependencyProperty.Register(
            nameof(ActionContent),
            typeof(object),
            typeof(EmptyState),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(EmptyStateVariant),
            typeof(EmptyState),
            new FrameworkPropertyMetadata(EmptyStateVariant.Default));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(EmptyState),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    static EmptyState()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(EmptyState),
            new FrameworkPropertyMetadata(typeof(EmptyState)));
        FocusableProperty.OverrideMetadata(
            typeof(EmptyState),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the Lucide icon displayed in the badge header.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the primary empty-state heading.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets optional descriptive helper text beneath <see cref="Title"/>.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets optional call-to-action controls (for example a <see cref="Button"/>).</summary>
    public object? ActionContent
    {
        get => GetValue(ActionContentProperty);
        set => SetValue(ActionContentProperty, value);
    }

    /// <summary>Gets or sets the visual container variant.</summary>
    public EmptyStateVariant Variant
    {
        get => (EmptyStateVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the empty-state container.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
