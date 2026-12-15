using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled multi-line text area supporting placeholders, validation state, and optional auto-grow height.
/// </summary>
public class Textarea : TextBox
{
    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(Textarea),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(Textarea),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="AutoGrow"/> dependency property.</summary>
    public static readonly DependencyProperty AutoGrowProperty =
        DependencyProperty.Register(
            nameof(AutoGrow),
            typeof(bool),
            typeof(Textarea),
            new FrameworkPropertyMetadata(false, OnAutoGrowChanged));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Textarea),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    static Textarea()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Textarea),
            new FrameworkPropertyMetadata(typeof(Textarea)));
        AcceptsReturnProperty.OverrideMetadata(
            typeof(Textarea),
            new FrameworkPropertyMetadata(true));
        TextWrappingProperty.OverrideMetadata(
            typeof(Textarea),
            new FrameworkPropertyMetadata(TextWrapping.Wrap));
    }

    /// <summary>Gets or sets placeholder text shown when the textarea is empty.</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether the textarea displays an invalid/error border and focus ring.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets whether the textarea automatically grows in height with its content up to <see cref="FrameworkElement.MaxHeight"/>.</summary>
    public bool AutoGrow
    {
        get => (bool)GetValue(AutoGrowProperty);
        set => SetValue(AutoGrowProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the textarea border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    private static void OnAutoGrowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Textarea textarea && (bool)e.NewValue)
        {
            textarea.Height = double.NaN;
        }
    }
}
