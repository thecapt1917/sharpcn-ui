using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Visual variants for <see cref="Alert"/>.
/// </summary>
public enum AlertVariant
{
    /// <summary>Neutral informational alert.</summary>
    Default,
    /// <summary>Error or destructive alert.</summary>
    Destructive,
    /// <summary>Positive confirmation alert.</summary>
    Success,
    /// <summary>Cautionary warning alert.</summary>
    Warning,
    /// <summary>Accented informational banner alert.</summary>
    Info
}

/// <summary>
/// A callout or persistent non-modal banner displaying a status icon, title, description,
/// optional body/action content, and optional dismissible close button.
/// </summary>
[TemplatePart(Name = PartCloseButton, Type = typeof(ButtonBase))]
public class Alert : ContentControl
{
    private const string PartCloseButton = "PART_CloseButton";
    private ButtonBase? _closeButton;
    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(AlertVariant),
            typeof(Alert),
            new FrameworkPropertyMetadata(AlertVariant.Default));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(object),
            typeof(Alert),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(object),
            typeof(Alert),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(Alert),
            new FrameworkPropertyMetadata(SharpIconKind.Info));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Alert),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    /// <summary>Identifies the <see cref="IsClosable"/> dependency property.</summary>
    public static readonly DependencyProperty IsClosableProperty =
        DependencyProperty.Register(
            nameof(IsClosable),
            typeof(bool),
            typeof(Alert),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Alert),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>Identifies the <see cref="ActionContent"/> dependency property.</summary>
    public static readonly DependencyProperty ActionContentProperty =
        DependencyProperty.Register(
            nameof(ActionContent),
            typeof(object),
            typeof(Alert),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Closed"/> routed event.</summary>
    public static readonly RoutedEvent ClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Closed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Alert));

    static Alert()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Alert),
            new FrameworkPropertyMetadata(typeof(Alert)));
        FocusableProperty.OverrideMetadata(
            typeof(Alert),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the visual variant of the alert.</summary>
    public AlertVariant Variant
    {
        get => (AlertVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the alert heading.</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the alert description text or content.</summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the Lucide icon displayed on the leading edge of the alert.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the alert container.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets whether a dismiss ('×') button is shown on the trailing edge.</summary>
    public bool IsClosable
    {
        get => (bool)GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <summary>Gets or sets whether the alert banner is visible.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets optional inline action content (such as a retry or learn-more button).</summary>
    public object? ActionContent
    {
        get => GetValue(ActionContentProperty);
        set => SetValue(ActionContentProperty, value);
    }

    /// <summary>Occurs when the user dismisses the alert via its close button or <see cref="Close"/>.</summary>
    public event RoutedEventHandler Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>Dismisses the alert by setting <see cref="IsOpen"/> to <see langword="false"/>.</summary>
    public void Close()
    {
        if (IsOpen)
        {
            IsOpen = false;
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseButtonClick;
        }

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild(PartCloseButton) as ButtonBase;
        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseButtonClick;
        }
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        Close();
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Alert alert)
        {
            alert.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
