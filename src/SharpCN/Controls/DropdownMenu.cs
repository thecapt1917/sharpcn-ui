using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn-style dropdown menu anchored to a <see cref="Trigger"/> element via <see cref="SharpPopup"/>,
/// supporting standard items, nested submenus, checkbox items, radio groups, labels, shortcuts, and destructive items.
/// </summary>
[TemplatePart(Name = PartTriggerHost, Type = typeof(UIElement))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
public class DropdownMenu : ItemsControl
{
    private const string PartTriggerHost = "PART_TriggerHost";
    private const string PartPopup = "PART_Popup";

    private UIElement? _triggerHost;
    private SharpPopup? _popup;
    private DateTime _lastClosedUtc;

    /// <summary>Identifies the <see cref="Trigger"/> dependency property.</summary>
    public static readonly DependencyProperty TriggerProperty =
        DependencyProperty.Register(
            nameof(Trigger),
            typeof(object),
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(SharpPopupPlacement),
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(SharpPopupPlacement.BottomStart));

    /// <summary>Identifies the <see cref="SideOffset"/> dependency property.</summary>
    public static readonly DependencyProperty SideOffsetProperty =
        DependencyProperty.Register(
            nameof(SideOffset),
            typeof(double),
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(4.0));

    /// <summary>Identifies the <see cref="MinMenuWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinMenuWidthProperty =
        DependencyProperty.Register(
            nameof(MinMenuWidth),
            typeof(double),
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(200.0));

    static DropdownMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(typeof(DropdownMenu)));
        FocusableProperty.OverrideMetadata(
            typeof(DropdownMenu),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the trigger element that opens the dropdown menu when clicked.</summary>
    public object? Trigger
    {
        get => GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>Gets or sets whether the dropdown menu is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the preferred placement relative to <see cref="Trigger"/>.</summary>
    public SharpPopupPlacement Placement
    {
        get => (SharpPopupPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Gets or sets the gap in DIPs between trigger and menu (default 4).</summary>
    public double SideOffset
    {
        get => (double)GetValue(SideOffsetProperty);
        set => SetValue(SideOffsetProperty, value);
    }

    /// <summary>Gets or sets the minimum width of the floating menu surface (default 200).</summary>
    public double MinMenuWidth
    {
        get => (double)GetValue(MinMenuWidthProperty);
        set => SetValue(MinMenuWidthProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp -= OnTriggerMouseUp;
        }

        if (_popup is not null)
        {
            _popup.PreviewKeyDown -= OnPopupKeyDown;
            _popup.Closed -= OnPopupClosed;
        }

        base.OnApplyTemplate();

        _triggerHost = GetTemplateChild(PartTriggerHost) as UIElement;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;

        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp += OnTriggerMouseUp;
        }

        if (_popup is not null)
        {
            _popup.PreviewKeyDown += OnPopupKeyDown;
            _popup.Closed += OnPopupClosed;
        }
    }

    internal static DropdownMenu? FindOwnerMenu(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is DropdownMenu menu)
            {
                return menu;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
    }

    private void OnTriggerMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsOpen)
        {
            IsOpen = false;
            e.Handled = true;
        }
    }
}

/// <summary>
/// An interactive item inside a <see cref="DropdownMenu"/>, optionally hosting nested submenu items.
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartSubmenuBorder, Type = typeof(UIElement))]
public class DropdownMenuItem : ItemsControl
{
    private const string PartSubmenuBorder = "PART_SubmenuBorder";

    private UIElement? _submenuBorder;
    private System.Windows.Threading.DispatcherTimer? _submenuCloseTimer;
    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DropdownMenuItem));

    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(
            nameof(Shortcut),
            typeof(string),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsDestructive"/> dependency property.</summary>
    public static readonly DependencyProperty IsDestructiveProperty =
        DependencyProperty.Register(
            nameof(IsDestructive),
            typeof(bool),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsSubmenuOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsSubmenuOpenProperty =
        DependencyProperty.Register(
            nameof(IsSubmenuOpen),
            typeof(bool),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="CommandParameter"/> dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(null));

    static DropdownMenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DropdownMenuItem),
            new FrameworkPropertyMetadata(typeof(DropdownMenuItem)));
    }

    /// <summary>Initializes a new instance of the <see cref="DropdownMenuItem"/> class.</summary>
    public DropdownMenuItem()
    {
        Unloaded += (_, _) => StopSubmenuCloseTimer();
    }

    /// <summary>Occurs when the menu item is clicked or activated via keyboard.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the display header of the menu item.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets the optional leading Lucide icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the optional right-aligned keyboard shortcut hint (e.g. "Ctrl+C").</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>Gets or sets whether this item renders in the destructive accent color.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <summary>Gets or sets whether the nested submenu popup is currently open.</summary>
    public bool IsSubmenuOpen
    {
        get => (bool)GetValue(IsSubmenuOpenProperty);
        set => SetValue(IsSubmenuOpenProperty, value);
    }

    /// <summary>Gets or sets an optional command executed on activation.</summary>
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
    public override void OnApplyTemplate()
    {
        if (_submenuBorder is not null)
        {
            _submenuBorder.MouseEnter -= OnSubmenuMouseEnter;
            _submenuBorder.MouseLeave -= OnSubmenuMouseLeave;
        }

        base.OnApplyTemplate();

        _submenuBorder = GetTemplateChild(PartSubmenuBorder) as UIElement;
        if (_submenuBorder is not null)
        {
            _submenuBorder.MouseEnter += OnSubmenuMouseEnter;
            _submenuBorder.MouseLeave += OnSubmenuMouseLeave;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        StopSubmenuCloseTimer();
        if (HasItems)
        {
            IsSubmenuOpen = true;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (HasItems)
        {
            ScheduleSubmenuClose();
        }
    }

    private void OnSubmenuMouseEnter(object sender, MouseEventArgs e)
    {
        _submenuCloseTimer?.Stop();
    }

    private void OnSubmenuMouseLeave(object sender, MouseEventArgs e)
    {
        ScheduleSubmenuClose();
    }

    private void ScheduleSubmenuClose()
    {
        if (_submenuCloseTimer is null)
        {
            _submenuCloseTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            _submenuCloseTimer.Tick += OnSubmenuCloseTick;
        }
        else
        {
            _submenuCloseTimer.Stop();
        }

        _submenuCloseTimer.Start();
    }

    private void OnSubmenuCloseTick(object? sender, EventArgs e)
    {
        _submenuCloseTimer?.Stop();
        if (!IsMouseOver && _submenuBorder?.IsMouseOver != true)
        {
            IsSubmenuOpen = false;
        }
    }

    private void StopSubmenuCloseTimer()
    {
        if (_submenuCloseTimer is not null)
        {
            _submenuCloseTimer.Stop();
            _submenuCloseTimer.Tick -= OnSubmenuCloseTick;
            _submenuCloseTimer = null;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        if (HasItems)
        {
            IsSubmenuOpen = !IsSubmenuOpen;
            e.Handled = true;
            return;
        }

        Activate();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Enter or Key.Space)
        {
            if (HasItems)
            {
                IsSubmenuOpen = true;
            }
            else
            {
                Activate();
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Right && HasItems)
        {
            IsSubmenuOpen = true;
            e.Handled = true;
        }
        else if (e.Key == Key.Left && IsSubmenuOpen)
        {
            IsSubmenuOpen = false;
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

        var owner = DropdownMenu.FindOwnerMenu(this);
        if (owner is not null)
        {
            owner.IsOpen = false;
        }
    }
}

/// <summary>
/// A toggleable checkbox item inside a <see cref="DropdownMenu"/>.
/// </summary>
public class DropdownMenuCheckboxItem : Control
{
    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object), typeof(DropdownMenuCheckboxItem), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsChecked"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(
            nameof(IsChecked),
            typeof(bool),
            typeof(DropdownMenuCheckboxItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsCheckedChanged));

    internal event Action<bool>? IsCheckedChanged;

    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DropdownMenuCheckboxItem item)
        {
            item.IsCheckedChanged?.Invoke((bool)e.NewValue);
        }
    }

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(nameof(Shortcut), typeof(string), typeof(DropdownMenuCheckboxItem), new FrameworkPropertyMetadata(null));

    static DropdownMenuCheckboxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DropdownMenuCheckboxItem), new FrameworkPropertyMetadata(typeof(DropdownMenuCheckboxItem)));
    }

    /// <summary>Gets or sets the item label.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets whether this checkbox item is checked.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets an optional shortcut hint.</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (IsEnabled)
        {
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        IsChecked = !IsChecked;
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Enter or Key.Space)
        {
            IsChecked = !IsChecked;
            e.Handled = true;
        }
    }
}

/// <summary>
/// Groups mutually exclusive <see cref="DropdownMenuRadioItem"/> elements inside a <see cref="DropdownMenu"/>.
/// </summary>
public class DropdownMenuRadioGroup : ItemsControl
{
    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DropdownMenuRadioGroup));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(DropdownMenuRadioGroup),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    static DropdownMenuRadioGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DropdownMenuRadioGroup), new FrameworkPropertyMetadata(typeof(DropdownMenuRadioGroup)));
        FocusableProperty.OverrideMetadata(typeof(DropdownMenuRadioGroup), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when <see cref="SelectedValue"/> changes.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets or sets the currently selected radio item value.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncSelection();
    }

    internal void SelectItem(DropdownMenuRadioItem item)
    {
        object? newValue = item.Value ?? item.Header;
        if (!Equals(SelectedValue, newValue))
        {
            SelectedValue = newValue;
        }
        else
        {
            SyncSelection();
        }
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DropdownMenuRadioGroup group)
        {
            group.SyncSelection();
            group.RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, group));
        }
    }

    private void SyncSelection()
    {
        foreach (object? obj in Items)
        {
            if (obj is DropdownMenuRadioItem radio)
            {
                object? radioVal = radio.Value ?? radio.Header;
                radio.IsChecked = Equals(radioVal, SelectedValue);
            }
        }
    }
}

/// <summary>
/// A single radio option inside a <see cref="DropdownMenuRadioGroup"/>.
/// </summary>
public class DropdownMenuRadioItem : Control
{
    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object), typeof(DropdownMenuRadioItem), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(object), typeof(DropdownMenuRadioItem), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsChecked"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(nameof(IsChecked), typeof(bool), typeof(DropdownMenuRadioItem), new FrameworkPropertyMetadata(false));

    static DropdownMenuRadioItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DropdownMenuRadioItem), new FrameworkPropertyMetadata(typeof(DropdownMenuRadioItem)));
    }

    /// <summary>Gets or sets the display label.</summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets the value associated with this radio item.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets whether this radio item is currently selected.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (IsEnabled)
        {
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsEnabled)
        {
            return;
        }

        SelectInGroup();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Enter or Key.Space)
        {
            SelectInGroup();
            e.Handled = true;
        }
    }

    private void SelectInGroup()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is DropdownMenuRadioGroup group)
            {
                group.SelectItem(this);
                return;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        IsChecked = true;
    }
}

/// <summary>
/// A non-interactive section heading inside a <see cref="DropdownMenu"/>.
/// </summary>
public class DropdownMenuLabel : ContentControl
{
    static DropdownMenuLabel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DropdownMenuLabel), new FrameworkPropertyMetadata(typeof(DropdownMenuLabel)));
        FocusableProperty.OverrideMetadata(typeof(DropdownMenuLabel), new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// A subtle 1px horizontal divider inside a <see cref="DropdownMenu"/>.
/// </summary>
public class DropdownMenuSeparator : Control
{
    static DropdownMenuSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DropdownMenuSeparator), new FrameworkPropertyMetadata(typeof(DropdownMenuSeparator)));
        FocusableProperty.OverrideMetadata(typeof(DropdownMenuSeparator), new FrameworkPropertyMetadata(false));
    }
}
