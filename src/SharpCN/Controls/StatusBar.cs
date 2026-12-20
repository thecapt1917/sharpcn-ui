using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// Horizontal alignment zone for an item inside a <see cref="StatusBar"/>.
/// </summary>
public enum StatusBarDock
{
    /// <summary>Docked on the leading (left) side of the status bar.</summary>
    Left,
    /// <summary>Docked on the trailing (right) side of the status bar.</summary>
    Right
}

/// <summary>
/// A compact desktop window footer bar (inspired by VS Code / Visual Studio) supporting
/// left- and right-docked <see cref="StatusBarItem"/> elements and <see cref="StatusBarSeparator"/> dividers.
/// </summary>
public class StatusBar : ItemsControl
{
    /// <summary>Identifies the <see cref="DockProperty"/> attached property.</summary>
    public static readonly DependencyProperty DockProperty =
        DependencyProperty.RegisterAttached(
            "Dock",
            typeof(StatusBarDock),
            typeof(StatusBar),
            new FrameworkPropertyMetadata(StatusBarDock.Left, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    static StatusBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(StatusBar),
            new FrameworkPropertyMetadata(typeof(StatusBar)));
        FocusableProperty.OverrideMetadata(
            typeof(StatusBar),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets the dock zone for an element inside a <see cref="StatusBar"/>.</summary>
    public static StatusBarDock GetDock(DependencyObject element) => (StatusBarDock)element.GetValue(DockProperty);

    /// <summary>Sets the dock zone for an element inside a <see cref="StatusBar"/>.</summary>
    public static void SetDock(DependencyObject element, StatusBarDock value) => element.SetValue(DockProperty, value);

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new StatusBarItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is StatusBarItem or StatusBarSeparator;
}

/// <summary>
/// An individual status indicator or clickable action item inside a <see cref="StatusBar"/>.
/// </summary>
public class StatusBarItem : ContentControl
{
    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(StatusBarItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="IsInteractive"/> dependency property.</summary>
    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(
            nameof(IsInteractive),
            typeof(bool),
            typeof(StatusBarItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(StatusBarItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(StatusBarItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Dock"/> dependency property.</summary>
    public static readonly DependencyProperty DockProperty =
        StatusBar.DockProperty.AddOwner(typeof(StatusBarItem));

    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StatusBarItem));

    static StatusBarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(StatusBarItem),
            new FrameworkPropertyMetadata(typeof(StatusBarItem)));
    }

    /// <summary>Gets or sets the optional leading Lucide icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets whether the status item displays hover feedback and raises <see cref="Click"/>.</summary>
    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    /// <summary>Gets or sets the command invoked when an interactive status item is clicked.</summary>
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

    /// <summary>Gets or sets whether this item docks on the left or right side of the <see cref="StatusBar"/>.</summary>
    public StatusBarDock Dock
    {
        get => (StatusBarDock)GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }

    /// <summary>Occurs when an interactive status bar item is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsInteractive && Command is null)
        {
            return;
        }

        Activate();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || e.Key is not (Key.Enter or Key.Space))
        {
            return;
        }

        if (IsInteractive || Command is not null)
        {
            Activate();
            e.Handled = true;
        }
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
/// A subtle 1px vertical divider between <see cref="StatusBarItem"/> elements.
/// </summary>
public class StatusBarSeparator : Control
{
    /// <summary>Identifies the <see cref="Dock"/> dependency property.</summary>
    public static readonly DependencyProperty DockProperty =
        StatusBar.DockProperty.AddOwner(typeof(StatusBarSeparator));

    static StatusBarSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(StatusBarSeparator),
            new FrameworkPropertyMetadata(typeof(StatusBarSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(StatusBarSeparator),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether this separator docks on the left or right side of the <see cref="StatusBar"/>.</summary>
    public StatusBarDock Dock
    {
        get => (StatusBarDock)GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }
}

/// <summary>
/// Custom layout panel that arranges <see cref="StatusBarDock.Left"/> children left-to-right
/// and <see cref="StatusBarDock.Right"/> children right-to-left along a single horizontal strip.
/// </summary>
public sealed class StatusBarPanel : Panel
{
    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double totalWidth = 0;
        double maxHeight = 0;
        var childConstraint = new Size(double.PositiveInfinity, availableSize.Height);

        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            child.Measure(childConstraint);
            totalWidth += child.DesiredSize.Width;
            maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
        }

        double width = double.IsInfinity(availableSize.Width) ? totalWidth : Math.Min(totalWidth, availableSize.Width);
        return new Size(width, maxHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double leftX = 0;
        double rightX = finalSize.Width;

        // First measure total width of right-docked items so they keep their declared left-to-right order.
        double rightTotalWidth = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility != Visibility.Collapsed && StatusBar.GetDock(child) == StatusBarDock.Right)
            {
                rightTotalWidth += child.DesiredSize.Width;
            }
        }

        double rightCursor = Math.Max(leftX, rightX - rightTotalWidth);

        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            double w = child.DesiredSize.Width;
            if (StatusBar.GetDock(child) == StatusBarDock.Right)
            {
                child.Arrange(new Rect(rightCursor, 0, w, finalSize.Height));
                rightCursor += w;
            }
            else
            {
                child.Arrange(new Rect(leftX, 0, w, finalSize.Height));
                leftX += w;
            }
        }

        return finalSize;
    }
}
