using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Event arguments raised when a <see cref="CommandItem"/> is invoked inside a <see cref="Command"/> palette.
/// </summary>
public sealed class CommandItemSelectedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of <see cref="CommandItemSelectedEventArgs"/>.</summary>
    public CommandItemSelectedEventArgs(RoutedEvent routedEvent, object source, CommandItem item)
        : base(routedEvent, source)
    {
        Item = item;
    }

    /// <summary>Gets the selected <see cref="CommandItem"/>.</summary>
    public CommandItem Item { get; }
}

/// <summary>
/// A searchable command palette supporting live filtering, grouped <see cref="CommandItem"/> entries,
/// and full keyboard navigation (Up/Down/Enter/Escape).
/// </summary>
[TemplatePart(Name = PartSearchBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartEmptyText, Type = typeof(UIElement))]
public class Command : ItemsControl
{
    private const string PartSearchBox = "PART_SearchBox";
    private const string PartEmptyText = "PART_EmptyText";

    private TextBox? _searchBox;
    private UIElement? _emptyText;
    private CommandItem? _activeItem;

    /// <summary>Identifies the <see cref="ItemSelected"/> routed event.</summary>
    public static readonly RoutedEvent ItemSelectedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ItemSelected),
            RoutingStrategy.Bubble,
            typeof(EventHandler<CommandItemSelectedEventArgs>),
            typeof(Command));

    /// <summary>Identifies the <see cref="SearchText"/> dependency property.</summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(Command),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSearchTextChanged));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(Command),
            new FrameworkPropertyMetadata("Type a command or search..."));

    /// <summary>Identifies the <see cref="EmptyText"/> dependency property.</summary>
    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(
            nameof(EmptyText),
            typeof(string),
            typeof(Command),
            new FrameworkPropertyMetadata("No results found."));

    static Command()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Command),
            new FrameworkPropertyMetadata(typeof(Command)));
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is CommandGroup || item is CommandItem || item is CommandSeparator;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new CommandItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is CommandItem commandItem && !ReferenceEquals(commandItem, item))
        {
            commandItem.Label = item?.ToString();
            commandItem.Content = item;
        }
    }

    /// <summary>Occurs when a <see cref="CommandItem"/> is clicked or confirmed via Enter.</summary>
    public event EventHandler<CommandItemSelectedEventArgs> ItemSelected
    {
        add => AddHandler(ItemSelectedEvent, value);
        remove => RemoveHandler(ItemSelectedEvent, value);
    }

    /// <summary>Gets or sets the live filter query.</summary>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <summary>Gets or sets the search input placeholder text.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets the message shown when no command items match the search query.</summary>
    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>Focuses the internal search input box.</summary>
    public void FocusSearch()
    {
        _searchBox?.Focus();
        _searchBox?.SelectAll();
    }

    /// <summary>Filters all descendant <see cref="CommandItem"/> and <see cref="CommandGroup"/> elements.</summary>
    public int ApplyFilter(string? query)
    {
        string trimmed = (query ?? string.Empty).Trim();
        int visibleCount = 0;
        CommandItem? firstVisible = null;

        foreach (object? obj in Items)
        {
            if (obj is CommandGroup group)
            {
                int groupVisible = 0;
                foreach (object? child in group.Items)
                {
                    if (child is CommandItem item)
                    {
                        bool match = Matches(item, trimmed);
                        item.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                        if (match)
                        {
                            groupVisible++;
                            visibleCount++;
                            firstVisible ??= item;
                        }
                    }
                }

                group.Visibility = groupVisible > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (obj is CommandItem directItem)
            {
                bool match = Matches(directItem, trimmed);
                directItem.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                if (match)
                {
                    visibleCount++;
                    firstVisible ??= directItem;
                }
            }
            else if (obj is CommandSeparator sep)
            {
                sep.Visibility = string.IsNullOrEmpty(trimmed) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        if (_emptyText is not null)
        {
            _emptyText.Visibility = visibleCount == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        SetActiveItem(firstVisible);
        return visibleCount;
    }

    /// <summary>Moves active highlight by <paramref name="delta"/> (+1 next, -1 previous) among visible items.</summary>
    public void MoveSelection(int delta)
    {
        var visible = GetVisibleItems();
        if (visible.Count == 0)
        {
            SetActiveItem(null);
            return;
        }

        int currentIdx = _activeItem is null ? -1 : visible.IndexOf(_activeItem);
        int nextIdx = currentIdx < 0
            ? (delta >= 0 ? 0 : visible.Count - 1)
            : (currentIdx + delta + visible.Count) % visible.Count;

        SetActiveItem(visible[nextIdx]);
        visible[nextIdx].BringIntoView();
    }

    /// <summary>Invokes the currently highlighted <see cref="CommandItem"/>.</summary>
    public bool InvokeActiveItem()
    {
        if (_activeItem is not null && _activeItem.IsEnabled && _activeItem.Visibility == Visibility.Visible)
        {
            NotifyItemInvoked(_activeItem);
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_searchBox is not null)
        {
            _searchBox.PreviewKeyDown -= OnSearchKeyDown;
        }

        base.OnApplyTemplate();

        _searchBox = GetTemplateChild(PartSearchBox) as TextBox;
        _emptyText = GetTemplateChild(PartEmptyText) as UIElement;

        if (_searchBox is not null)
        {
            _searchBox.PreviewKeyDown += OnSearchKeyDown;
        }

        ApplyFilter(SearchText);
    }

    internal void NotifyItemInvoked(CommandItem item)
    {
        if (!item.IsEnabled)
        {
            return;
        }

        SetActiveItem(item);
        item.RaiseClick();
        RaiseEvent(new CommandItemSelectedEventArgs(ItemSelectedEvent, this, item));
    }

    internal void SetActiveItem(CommandItem? item)
    {
        if (ReferenceEquals(_activeItem, item))
        {
            return;
        }

        if (_activeItem is not null)
        {
            _activeItem.IsActive = false;
        }

        _activeItem = item;

        if (_activeItem is not null)
        {
            _activeItem.IsActive = true;
        }
    }

    internal static Command? FindParentCommand(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is Command cmd)
            {
                return cmd;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private static bool Matches(CommandItem item, string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        string label = item.Label ?? item.Content?.ToString() ?? string.Empty;
        if (label.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(item.Keywords) &&
            item.Keywords.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private List<CommandItem> GetVisibleItems()
    {
        var list = new List<CommandItem>();
        foreach (object? obj in Items)
        {
            if (obj is CommandGroup group && group.Visibility == Visibility.Visible)
            {
                foreach (object? child in group.Items)
                {
                    if (child is CommandItem item && item.Visibility == Visibility.Visible && item.IsEnabled)
                    {
                        list.Add(item);
                    }
                }
            }
            else if (obj is CommandItem direct && direct.Visibility == Visibility.Visible && direct.IsEnabled)
            {
                list.Add(direct);
            }
        }

        return list;
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                if (InvokeActiveItem())
                {
                    e.Handled = true;
                }
                break;
        }
    }

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Command command)
        {
            command.ApplyFilter(e.NewValue as string);
        }
    }
}

/// <summary>
/// A titled group of <see cref="CommandItem"/> entries inside a <see cref="Command"/> palette.
/// </summary>
public class CommandGroup : HeaderedItemsControl
{
    static CommandGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CommandGroup),
            new FrameworkPropertyMetadata(typeof(CommandGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(CommandGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is CommandItem || item is CommandSeparator || item is CommandGroup;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new CommandItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is CommandItem commandItem && !ReferenceEquals(commandItem, item))
        {
            commandItem.Label = item?.ToString();
            commandItem.Content = item;
        }
    }
}

/// <summary>
/// A single actionable item inside a <see cref="Command"/> or <see cref="CommandGroup"/>.
/// </summary>
public class CommandItem : ContentControl
{
    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(CommandItem));

    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Keywords"/> dependency property.</summary>
    public static readonly DependencyProperty KeywordsProperty =
        DependencyProperty.Register(
            nameof(Keywords),
            typeof(string),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(
            nameof(Shortcut),
            typeof(string),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(object),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsActive"/> dependency property.</summary>
    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(
            nameof(IsActive),
            typeof(bool),
            typeof(CommandItem),
            new FrameworkPropertyMetadata(false));

    static CommandItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CommandItem),
            new FrameworkPropertyMetadata(typeof(CommandItem)));
    }

    /// <summary>Occurs when this command item is clicked or invoked via keyboard Enter.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the primary display label used for filtering when set.</summary>
    public string? Label
    {
        get => (string?)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Gets or sets additional space-separated keywords matched during filtering.</summary>
    public string? Keywords
    {
        get => (string?)GetValue(KeywordsProperty);
        set => SetValue(KeywordsProperty, value);
    }

    /// <summary>Gets or sets the optional leading Lucide icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the optional trailing keyboard shortcut hint (e.g. "Ctrl+K").</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>Gets or sets an optional payload value associated with this item.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets whether this item is currently keyboard-highlighted.</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    internal void RaiseClick()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (IsEnabled)
        {
            Command.FindParentCommand(this)?.SetActiveItem(this);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsEnabled)
        {
            Command? parent = Command.FindParentCommand(this);
            if (parent is not null)
            {
                parent.NotifyItemInvoked(this);
            }
            else
            {
                RaiseClick();
            }

            e.Handled = true;
        }
    }
}

/// <summary>
/// A horizontal divider line inside a <see cref="Command"/> palette.
/// </summary>
public class CommandSeparator : Control
{
    static CommandSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CommandSeparator),
            new FrameworkPropertyMetadata(typeof(CommandSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(CommandSeparator),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// Helper to present a <see cref="Command"/> palette inside an <see cref="OverlayHost"/> modal dialog (e.g. Ctrl+K).
/// </summary>
public static class CommandDialog
{
    /// <summary>
    /// Opens a modal command palette inside the active <see cref="OverlayHost"/> and returns the selected
    /// <see cref="CommandItem"/>, or null if dismissed via Escape or backdrop click.
    /// </summary>
    public static async Task<CommandItem?> ShowAsync(Command command, OverlayHost? owner = null, double maxWidth = 520)
    {
        OverlayHost? host = owner ?? OverlayHost.GetDefault();
        if (host is null)
        {
            return null;
        }

        command.Width = maxWidth;
        command.SearchText = string.Empty;

        var entry = new OverlayEntry(command)
        {
            CloseOnBackdropClick = true,
            CloseOnEscape = true,
            AnimationStyle = OverlayAnimationStyle.FadeScale,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };

        command.Margin = new Thickness(0, 72, 0, 0);

        void OnSelected(object? sender, CommandItemSelectedEventArgs e)
        {
            entry.Close(e.Item);
        }

        command.ItemSelected += OnSelected;
        _ = command.Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Input,
            new Action(command.FocusSearch));

        try
        {
            object? result = await host.ShowAsync(entry);
            return result as CommandItem;
        }
        finally
        {
            command.ItemSelected -= OnSelected;
        }
    }
}
