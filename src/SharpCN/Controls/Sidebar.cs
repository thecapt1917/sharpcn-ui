using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// A collapsible desktop workspace sidebar supporting expanded and icon-only modes,
/// <see cref="SidebarGroup"/> sections, <see cref="SidebarMenuItem"/> entries, and Ctrl+B toggling.
/// </summary>
[TemplatePart(Name = PartToggleButton, Type = typeof(ButtonBase))]
public class Sidebar : ItemsControl
{
    private const string PartToggleButton = "PART_ToggleButton";
    private ButtonBase? _toggleButton;
    private Window? _hostWindow;

    /// <summary>Identifies the <see cref="IsCollapsed"/> dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty =
        DependencyProperty.Register(
            nameof(IsCollapsed),
            typeof(bool),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCollapsedChanged));

    /// <summary>Identifies the <see cref="ExpandedWidth"/> dependency property.</summary>
    public static readonly DependencyProperty ExpandedWidthProperty =
        DependencyProperty.Register(
            nameof(ExpandedWidth),
            typeof(double),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(232.0, OnCollapsedChanged));

    /// <summary>Identifies the <see cref="CollapsedWidth"/> dependency property.</summary>
    public static readonly DependencyProperty CollapsedWidthProperty =
        DependencyProperty.Register(
            nameof(CollapsedWidth),
            typeof(double),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(58.0, OnCollapsedChanged));

    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Footer"/> dependency property.</summary>
    public static readonly DependencyProperty FooterProperty =
        DependencyProperty.Register(
            nameof(Footer),
            typeof(object),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="EnableKeyboardShortcut"/> dependency property.</summary>
    public static readonly DependencyProperty EnableKeyboardShortcutProperty =
        DependencyProperty.Register(
            nameof(EnableKeyboardShortcut),
            typeof(bool),
            typeof(Sidebar),
            new FrameworkPropertyMetadata(true));

    static Sidebar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Sidebar),
            new FrameworkPropertyMetadata(typeof(Sidebar)));
        FocusableProperty.OverrideMetadata(
            typeof(Sidebar),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of <see cref="Sidebar"/>.</summary>
    public Sidebar()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets whether the sidebar is collapsed to icon-only width.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>Gets or sets the width when expanded (default 232).</summary>
    public double ExpandedWidth
    {
        get => (double)GetValue(ExpandedWidthProperty);
        set => SetValue(ExpandedWidthProperty, value);
    }

    /// <summary>Gets or sets the width when collapsed (default 58).</summary>
    public double CollapsedWidth
    {
        get => (double)GetValue(CollapsedWidthProperty);
        set => SetValue(CollapsedWidthProperty, value);
    }

    /// <summary>Gets or sets optional header content displayed at the top of the sidebar.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets optional footer content pinned at the bottom of the sidebar.</summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>Gets or sets whether Ctrl+B toggles <see cref="IsCollapsed"/> (default true).</summary>
    public bool EnableKeyboardShortcut
    {
        get => (bool)GetValue(EnableKeyboardShortcutProperty);
        set => SetValue(EnableKeyboardShortcutProperty, value);
    }

    /// <summary>Toggles <see cref="IsCollapsed"/>.</summary>
    public void Toggle()
    {
        IsCollapsed = !IsCollapsed;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_toggleButton is not null)
        {
            _toggleButton.Click -= OnToggleClick;
        }

        base.OnApplyTemplate();

        _toggleButton = GetTemplateChild(PartToggleButton) as ButtonBase;
        if (_toggleButton is not null)
        {
            _toggleButton.Click += OnToggleClick;
        }

        UpdateEffectiveWidth();
    }

    internal void SetActiveItem(SidebarMenuItem active)
    {
        foreach (object? obj in Items)
        {
            if (obj is SidebarGroup group)
            {
                foreach (object? child in group.Items)
                {
                    if (child is SidebarMenuItem item)
                    {
                        item.IsActive = ReferenceEquals(item, active);
                    }
                }
            }
            else if (obj is SidebarMenuItem direct)
            {
                direct.IsActive = ReferenceEquals(direct, active);
            }
        }
    }

    internal static Sidebar? FindParentSidebar(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is Sidebar sb)
            {
                return sb;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateEffectiveWidth();
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown -= OnHostWindowPreviewKeyDown;
        }

        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown += OnHostWindowPreviewKeyDown;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown -= OnHostWindowPreviewKeyDown;
            _hostWindow = null;
        }
    }

    private void OnHostWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (EnableKeyboardShortcut &&
            e.Key == Key.B &&
            (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
            Keyboard.FocusedElement is not TextBox)
        {
            Toggle();
            e.Handled = true;
        }
    }

    private void OnToggleClick(object sender, RoutedEventArgs e)
    {
        Toggle();
    }

    private void UpdateEffectiveWidth(bool animate = false)
    {
        double target = IsCollapsed ? CollapsedWidth : ExpandedWidth;
        if (!animate || !IsLoaded || Primitives.MotionHelper.IsReducedMotionEnabled)
        {
            BeginAnimation(WidthProperty, null);
            Width = target;
            return;
        }

        double from = ActualWidth > 0 ? ActualWidth : (double.IsNaN(Width) ? target : Width);
        var anim = new System.Windows.Media.Animation.DoubleAnimation(
            from,
            target,
            new Duration(TimeSpan.FromMilliseconds(180)))
        {
            EasingFunction = Primitives.MotionHelper.EaseDecel
        };
        BeginAnimation(WidthProperty, anim);
    }

    private static void OnCollapsedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Sidebar sb)
        {
            sb.UpdateEffectiveWidth(animate: true);
        }
    }
}

/// <summary>
/// A titled group of <see cref="SidebarMenuItem"/> elements inside a <see cref="Sidebar"/>.
/// </summary>
public class SidebarGroup : HeaderedItemsControl
{
    static SidebarGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SidebarGroup),
            new FrameworkPropertyMetadata(typeof(SidebarGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(SidebarGroup),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// A navigation item inside a <see cref="Sidebar"/> or <see cref="SidebarGroup"/>.
/// </summary>
public class SidebarMenuItem : Control
{
    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(SidebarMenuItem));

    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(SidebarMenuItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(SidebarMenuItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="BadgeText"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(SidebarMenuItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsActive"/> dependency property.</summary>
    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(
            nameof(IsActive),
            typeof(bool),
            typeof(SidebarMenuItem),
            new FrameworkPropertyMetadata(false));

    static SidebarMenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SidebarMenuItem),
            new FrameworkPropertyMetadata(typeof(SidebarMenuItem)));
    }

    /// <summary>Occurs when this sidebar item is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the item label text.</summary>
    public string? Label
    {
        get => (string?)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Gets or sets the leading Lucide icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets an optional trailing badge text (e.g. unread count).</summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Gets or sets whether this item is currently active.</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        Sidebar.FindParentSidebar(this)?.SetActiveItem(this);
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        e.Handled = true;
    }
}
