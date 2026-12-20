using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Displays the path to the current resource using a horizontal hierarchy of <see cref="BreadcrumbItem"/>,
/// <see cref="BreadcrumbSeparator"/>, and <see cref="BreadcrumbEllipsis"/> elements.
/// </summary>
public class Breadcrumb : ItemsControl
{
    static Breadcrumb()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Breadcrumb),
            new FrameworkPropertyMetadata(typeof(Breadcrumb)));
        FocusableProperty.OverrideMetadata(
            typeof(Breadcrumb),
            new FrameworkPropertyMetadata(false));
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is BreadcrumbItem || item is BreadcrumbSeparator || item is BreadcrumbEllipsis;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new BreadcrumbItem();
}

/// <summary>
/// A single navigation crumb inside a <see cref="Breadcrumb"/>.
/// </summary>
public class BreadcrumbItem : ContentControl
{
    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(BreadcrumbItem));

    /// <summary>Identifies the <see cref="IsCurrent"/> dependency property.</summary>
    public static readonly DependencyProperty IsCurrentProperty =
        DependencyProperty.Register(
            nameof(IsCurrent),
            typeof(bool),
            typeof(BreadcrumbItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(BreadcrumbItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(BreadcrumbItem),
            new FrameworkPropertyMetadata(null));

    static BreadcrumbItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BreadcrumbItem),
            new FrameworkPropertyMetadata(typeof(BreadcrumbItem)));
    }

    /// <summary>Occurs when a non-current breadcrumb item is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets whether this item represents the active current page.</summary>
    public bool IsCurrent
    {
        get => (bool)GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <summary>Gets or sets an optional command invoked when clicked.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the parameter passed to <see cref="Command"/>.</summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsCurrent || !IsEnabled)
        {
            return;
        }

        Activate();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || e.Key is not (Key.Enter or Key.Space))
        {
            return;
        }

        if (!IsCurrent)
        {
            Activate();
        }

        e.Handled = true;
    }

    private void Activate()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }
}

/// <summary>
/// Renders a visual separator between <see cref="BreadcrumbItem"/> elements (defaults to a <see cref="SharpIconKind.ChevronRight"/> icon).
/// </summary>
public class BreadcrumbSeparator : ContentControl
{
    static BreadcrumbSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BreadcrumbSeparator),
            new FrameworkPropertyMetadata(typeof(BreadcrumbSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(BreadcrumbSeparator),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// Represents collapsed intermediate items inside a <see cref="Breadcrumb"/> using a horizontal ellipsis icon.
/// </summary>
public class BreadcrumbEllipsis : Control
{
    static BreadcrumbEllipsis()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BreadcrumbEllipsis),
            new FrameworkPropertyMetadata(typeof(BreadcrumbEllipsis)));
        FocusableProperty.OverrideMetadata(
            typeof(BreadcrumbEllipsis),
            new FrameworkPropertyMetadata(false));
    }
}
