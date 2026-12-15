using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A surface container with subtle 1px border and rounded corners matching shadcn/ui Card.
/// </summary>
public class Card : ContentControl
{
    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Card),
            new FrameworkPropertyMetadata(new CornerRadius(12)));

    static Card()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Card),
            new FrameworkPropertyMetadata(typeof(Card)));
        FocusableProperty.OverrideMetadata(
            typeof(Card),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the corner radius of the card.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}

/// <summary>
/// Header section for <see cref="Card"/> supporting title, description, and an optional right-aligned action slot.
/// </summary>
public class CardHeader : ContentControl
{
    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(object),
            typeof(CardHeader),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(object),
            typeof(CardHeader),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Action"/> dependency property.</summary>
    public static readonly DependencyProperty ActionProperty =
        DependencyProperty.Register(
            nameof(Action),
            typeof(object),
            typeof(CardHeader),
            new FrameworkPropertyMetadata(null));

    static CardHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CardHeader),
            new FrameworkPropertyMetadata(typeof(CardHeader)));
        FocusableProperty.OverrideMetadata(
            typeof(CardHeader),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the card title.</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the muted card description text or content.</summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets an optional action element displayed at the top-right of the header.</summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }
}

/// <summary>
/// Main body container for <see cref="Card"/>.
/// </summary>
public class CardContent : ContentControl
{
    static CardContent()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CardContent),
            new FrameworkPropertyMetadata(typeof(CardContent)));
        FocusableProperty.OverrideMetadata(
            typeof(CardContent),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// Footer section for <see cref="Card"/>, typically housing action buttons.
/// </summary>
public class CardFooter : ContentControl
{
    static CardFooter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CardFooter),
            new FrameworkPropertyMetadata(typeof(CardFooter)));
        FocusableProperty.OverrideMetadata(
            typeof(CardFooter),
            new FrameworkPropertyMetadata(false));
    }
}
