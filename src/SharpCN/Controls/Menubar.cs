using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A desktop horizontal menu bar hosting <see cref="MenubarMenu"/> triggers with hover-switch when open.
/// </summary>
public class Menubar : ItemsControl
{
    static Menubar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Menubar),
            new FrameworkPropertyMetadata(typeof(Menubar)));
        FocusableProperty.OverrideMetadata(
            typeof(Menubar),
            new FrameworkPropertyMetadata(false));
    }

    internal bool HasAnyOpenMenu()
    {
        foreach (object? obj in Items)
        {
            if (obj is MenubarMenu { IsOpen: true })
            {
                return true;
            }
        }

        return false;
    }

    internal void CloseOtherMenus(MenubarMenu active)
    {
        foreach (object? obj in Items)
        {
            if (obj is MenubarMenu other && !ReferenceEquals(other, active) && other.IsOpen)
            {
                other.IsOpen = false;
            }
        }
    }

    internal static Menubar? FindParentMenubar(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is Menubar bar)
            {
                return bar;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is MenubarMenu;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new MenubarMenu();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is MenubarMenu menu && !ReferenceEquals(menu, item))
        {
            menu.Header = item;
        }
    }
}

/// <summary>
/// A single top-level menu inside a <see cref="Menubar"/> (e.g. File, Edit, View).
/// </summary>
[TemplatePart(Name = PartTriggerButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
public class MenubarMenu : HeaderedItemsControl
{
    private const string PartTriggerButton = "PART_TriggerButton";
    private const string PartPopup = "PART_Popup";

    private ButtonBase? _triggerButton;
    private SharpPopup? _popup;
    private DateTime _lastClosedUtc;

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(MenubarMenu),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    static MenubarMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MenubarMenu),
            new FrameworkPropertyMetadata(typeof(MenubarMenu)));
        FocusableProperty.OverrideMetadata(
            typeof(MenubarMenu),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether this menu's dropdown is open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerButton is not null)
        {
            _triggerButton.Click -= OnTriggerClick;
            _triggerButton.MouseEnter -= OnTriggerMouseEnter;
        }

        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup.PreviewKeyDown -= OnPopupPreviewKeyDown;
        }

        base.OnApplyTemplate();

        _triggerButton = GetTemplateChild(PartTriggerButton) as ButtonBase;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;

        if (_triggerButton is not null)
        {
            _triggerButton.Click += OnTriggerClick;
            _triggerButton.MouseEnter += OnTriggerMouseEnter;
        }

        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
            _popup.PreviewKeyDown += OnPopupPreviewKeyDown;
        }
    }

    private void OnPopupPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsOpen)
        {
            IsOpen = false;
            _triggerButton?.Focus();
            e.Handled = true;
        }
    }

    private void OnTriggerClick(object sender, RoutedEventArgs e)
    {
        if (!IsOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnTriggerMouseEnter(object sender, MouseEventArgs e)
    {
        if (!IsOpen && Menubar.FindParentMenubar(this)?.HasAnyOpenMenu() == true)
        {
            IsOpen = true;
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MenubarMenu menu && (bool)e.NewValue)
        {
            Menubar.FindParentMenubar(menu)?.CloseOtherMenus(menu);
        }
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is MenubarItem || item is MenubarCheckboxItem || item is MenubarSeparator;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new MenubarItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is MenubarItem menuItem && !ReferenceEquals(menuItem, item))
        {
            menuItem.Header = item;
        }
    }
}

/// <summary>
/// An actionable item inside a <see cref="MenubarMenu"/>.
/// </summary>
public class MenubarItem : ContentControl
{
    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MenubarItem));

    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(MenubarItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(
            nameof(Shortcut),
            typeof(string),
            typeof(MenubarItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(MenubarItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="IsDestructive"/> dependency property.</summary>
    public static readonly DependencyProperty IsDestructiveProperty =
        DependencyProperty.Register(
            nameof(IsDestructive),
            typeof(bool),
            typeof(MenubarItem),
            new FrameworkPropertyMetadata(false));

    static MenubarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MenubarItem),
            new FrameworkPropertyMetadata(typeof(MenubarItem)));
    }

    /// <summary>Occurs when this menubar item is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the item label.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets the optional keyboard shortcut text.</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>Gets or sets the optional leading icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets whether destructive styling is applied.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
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

        Activate();
        e.Handled = true;
    }

    private void Activate()
    {
        CloseParentMenu();
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    private void CloseParentMenu()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is MenubarMenu menu)
            {
                menu.IsOpen = false;
                break;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }
    }
}

/// <summary>
/// A checkable toggle item inside a <see cref="MenubarMenu"/>.
/// </summary>
public class MenubarCheckboxItem : Control
{
    /// <summary>Identifies the <see cref="CheckedChanged"/> routed event.</summary>
    public static readonly RoutedEvent CheckedChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(CheckedChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(MenubarCheckboxItem));

    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(MenubarCheckboxItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsChecked"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(
            nameof(IsChecked),
            typeof(bool),
            typeof(MenubarCheckboxItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(
            nameof(Shortcut),
            typeof(string),
            typeof(MenubarCheckboxItem),
            new FrameworkPropertyMetadata(null));

    static MenubarCheckboxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MenubarCheckboxItem),
            new FrameworkPropertyMetadata(typeof(MenubarCheckboxItem)));
    }

    /// <summary>Occurs when <see cref="IsChecked"/> is toggled.</summary>
    public event RoutedEventHandler CheckedChanged
    {
        add => AddHandler(CheckedChangedEvent, value);
        remove => RemoveHandler(CheckedChangedEvent, value);
    }

    /// <summary>Gets or sets the item header.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets whether the checkbox item is checked.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets the optional shortcut hint.</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        ToggleChecked();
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

        ToggleChecked();
        e.Handled = true;
    }

    private void ToggleChecked()
    {
        IsChecked = !IsChecked;
        RaiseEvent(new RoutedEventArgs(CheckedChangedEvent, this));
    }
}

/// <summary>
/// A horizontal separator line inside a <see cref="MenubarMenu"/>.
/// </summary>
public class MenubarSeparator : Control
{
    static MenubarSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MenubarSeparator),
            new FrameworkPropertyMetadata(typeof(MenubarSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(MenubarSeparator),
            new FrameworkPropertyMetadata(false));
    }
}
