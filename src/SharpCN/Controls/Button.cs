using System.Windows;

namespace SharpCN.Controls;

/// <summary>
/// Visual style variants for <see cref="Button"/> matching shadcn/ui.
/// </summary>
public enum ButtonVariant
{
    /// <summary>Primary solid button.</summary>
    Default,
    /// <summary>Destructive action button.</summary>
    Destructive,
    /// <summary>Bordered button with transparent/background surface.</summary>
    Outline,
    /// <summary>Muted secondary solid button.</summary>
    Secondary,
    /// <summary>Minimal button with hover accent surface.</summary>
    Ghost,
    /// <summary>Text link button with underline on hover.</summary>
    Link
}

/// <summary>
/// Size presets for <see cref="Button"/> matching shadcn/ui.
/// </summary>
public enum ButtonSize
{
    /// <summary>Extra-small compact button (24px min height).</summary>
    Xs,
    /// <summary>Small button (32px min height).</summary>
    Sm,
    /// <summary>Standard button (36px min height).</summary>
    Default,
    /// <summary>Large button (40px min height).</summary>
    Lg,
    /// <summary>Square icon-only button (36x36).</summary>
    Icon,
    /// <summary>Small square icon-only button (32x32).</summary>
    IconSm,
    /// <summary>Large square icon-only button (40x40).</summary>
    IconLg
}

/// <summary>
/// A shadcn/ui styled button supporting variants, size presets, keyboard-only focus ring, and loading state.
/// </summary>
public class Button : System.Windows.Controls.Button
{
    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(ButtonVariant),
            typeof(Button),
            new FrameworkPropertyMetadata(ButtonVariant.Default));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(ButtonSize),
            typeof(Button),
            new FrameworkPropertyMetadata(ButtonSize.Default));

    /// <summary>Identifies the <see cref="IsLoading"/> dependency property.</summary>
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(
            nameof(IsLoading),
            typeof(bool),
            typeof(Button),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Button),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    static Button()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Button),
            new FrameworkPropertyMetadata(typeof(Button)));
    }

    /// <summary>Gets or sets the visual variant of the button.</summary>
    public ButtonVariant Variant
    {
        get => (ButtonVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the size preset of the button.</summary>
    public ButtonSize Size
    {
        get => (ButtonSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets whether the button displays a spinning loader and suppresses click invocation.</summary>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the button border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <inheritdoc />
    protected override void OnClick()
    {
        if (IsLoading)
        {
            return;
        }

        base.OnClick();
    }
}
