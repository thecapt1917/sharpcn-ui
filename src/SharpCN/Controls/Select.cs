using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled dropdown select control built on <see cref="SharpPopup"/> with keyboard navigation,
/// typeahead search, grouping, and checkmark selection indicator.
/// </summary>
[TemplatePart(Name = PartTrigger, Type = typeof(ToggleButton))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
public class Select : ItemsControl
{
    private const string PartTrigger = "PART_Trigger";
    private const string PartPopup = "PART_Popup";

    private ToggleButton? _trigger;
    private SharpPopup? _popup;
    private bool _isSyncing;
    private string _typeaheadBuffer = string.Empty;
    private DateTime _lastTypeaheadUtc = DateTime.MinValue;

    private static readonly DependencyPropertyKey SelectedTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(SelectedText),
            typeof(string),
            typeof(Select),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="SelectedText"/> read-only dependency property.</summary>
    public static readonly DependencyProperty SelectedTextProperty = SelectedTextPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(Select),
            new FrameworkPropertyMetadata("Select an option..."));

    /// <summary>Identifies the <see cref="IsDropDownOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(Select),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged));

    /// <summary>Identifies the <see cref="SelectedItem"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(Select),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(Select),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(Select),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="MaxDropDownHeight"/> dependency property.</summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(Select),
            new FrameworkPropertyMetadata(260.0));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Select),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Select));

    static Select()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Select),
            new FrameworkPropertyMetadata(typeof(Select)));
        FocusableProperty.OverrideMetadata(
            typeof(Select),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Select"/> class.</summary>
    public Select()
    {
        Loaded += (_, _) => SyncSelection();
    }

    /// <summary>Occurs when the selected item or value changes.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets the resolved display text of the currently selected item.</summary>
    public string? SelectedText => (string?)GetValue(SelectedTextProperty);

    /// <summary>Gets or sets placeholder text shown when no item is selected.</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets whether the dropdown popup is currently open.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets or sets the currently selected item (the data item when backed by <c>ItemsSource</c>, otherwise the <see cref="SelectItem"/>).</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>Gets or sets the value of the currently selected item.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Gets or sets whether the select trigger displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <summary>Gets or sets the maximum height of the dropdown list in DIPs (default 260).</summary>
    public double MaxDropDownHeight
    {
        get => (double)GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the trigger button.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// Finds the index of the first label in <paramref name="labels"/> starting with <paramref name="prefix"/>
    /// (case-insensitive), searching forward from <paramref name="startIndex"/> with wrap-around.
    /// </summary>
    public static int FindTypeaheadMatch(IReadOnlyList<string> labels, string prefix, int startIndex = 0)
    {
        if (labels.Count == 0 || string.IsNullOrEmpty(prefix))
        {
            return -1;
        }

        int normalizedStart = ((startIndex % labels.Count) + labels.Count) % labels.Count;
        for (int offset = 0; offset < labels.Count; offset++)
        {
            int idx = (normalizedStart + offset) % labels.Count;
            if (labels[idx].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return idx;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup.PreviewKeyDown -= OnPopupPreviewKeyDown;
            _popup.Opened -= OnPopupOpened;
        }

        base.OnApplyTemplate();

        _trigger = GetTemplateChild(PartTrigger) as ToggleButton;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;

        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
            _popup.PreviewKeyDown += OnPopupPreviewKeyDown;
            _popup.Opened += OnPopupOpened;
        }

        SyncSelection();
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        // Containers are generated once the popup HWND is shown; re-sync after layout settles.
        Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Loaded,
            new Action(() =>
            {
                if (SelectedItem is null && SelectedValue is not null)
                {
                    SyncFromSelectedValue();
                }
                else
                {
                    SyncSelection();
                }
            }));
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is SelectItem || item is SelectGroup || item is SelectLabel || item is SelectSeparator;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() =>
        new SelectItem { OwnerSelect = this };

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is SelectItem si)
        {
            si.OwnerSelect = this;
            if (!ReferenceEquals(si, item))
            {
                si.Value = item;
                si.IsSelected = (SelectedValue is not null && Equals(item, SelectedValue))
                    || (SelectedItem is not null && Equals(item, SelectedItem));
            }
        }
    }

    /// <inheritdoc />
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is SelectItem si)
        {
            si.OwnerSelect = null;
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncSelection();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!IsDropDownOpen)
        {
            if (e.Key is Key.Down or Key.Up or Key.Enter or Key.Space)
            {
                IsDropDownOpen = true;
                e.Handled = true;
                return;
            }
        }

        base.OnPreviewKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        HandleTypeahead(e.Text);
    }

    internal void SelectContainer(SelectItem item)
    {
        if (!item.IsEnabled)
        {
            return;
        }

        _isSyncing = true;
        try
        {
            object? dataItem = ItemContainerGenerator.ItemFromContainer(item);
            bool isDataBacked = item.Value is not null && dataItem is not null && !ReferenceEquals(dataItem, DependencyProperty.UnsetValue);
            SelectedItem = isDataBacked ? dataItem : item;
            SelectedValue = item.Value ?? item.Content;
            SetValue(SelectedTextPropertyKey, GetItemDisplayText(item));
            UpdateItemSelectionStates(item);
        }
        finally
        {
            _isSyncing = false;
        }

        IsDropDownOpen = false;
        _trigger?.Focus();
        RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
    }

    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Select select && (bool)e.NewValue)
        {
            select.SyncSelection();
            select.Dispatcher.BeginInvoke(() =>
            {
                List<SelectItem> items = select.GetSelectableItems();
                SelectItem? target = items.FirstOrDefault(i => i.IsSelected) ?? items.FirstOrDefault();
                target?.Focus();
            });
        }
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Select select && !select._isSyncing)
        {
            select.SyncFromSelectedItem();
            select.RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, select));
        }
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Select select && !select._isSyncing)
        {
            select.SyncFromSelectedValue();
            select.RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, select));
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (IsDropDownOpen)
        {
            IsDropDownOpen = false;
        }
    }

    private void OnPopupPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            _trigger?.Focus();
            e.Handled = true;
            return;
        }

        List<SelectItem> items = GetSelectableItems();
        if (items.Count == 0)
        {
            return;
        }

        int current = items.FindIndex(i => i.IsKeyboardFocused);
        if (current < 0)
        {
            current = items.FindIndex(i => i.IsSelected);
        }

        if (e.Key == Key.Down)
        {
            int next = (current + 1) % items.Count;
            items[next].Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            int prev = current <= 0 ? items.Count - 1 : current - 1;
            items[prev].Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Home)
        {
            items[0].Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.End)
        {
            items[^1].Focus();
            e.Handled = true;
        }
    }

    private void HandleTypeahead(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        if ((now - _lastTypeaheadUtc).TotalMilliseconds > 700)
        {
            _typeaheadBuffer = text;
        }
        else
        {
            _typeaheadBuffer += text;
        }

        _lastTypeaheadUtc = now;

        List<SelectItem> items = GetSelectableItems();
        if (items.Count == 0)
        {
            return;
        }

        List<string> labels = items.Select(GetItemDisplayText).ToList();
        int current = items.FindIndex(i => i.IsSelected);
        int match = FindTypeaheadMatch(labels, _typeaheadBuffer, current + 1);
        if (match < 0 && _typeaheadBuffer.Length > 1)
        {
            _typeaheadBuffer = text;
            match = FindTypeaheadMatch(labels, _typeaheadBuffer, current + 1);
        }

        if (match >= 0)
        {
            if (IsDropDownOpen)
            {
                items[match].Focus();
            }
            else
            {
                SelectContainer(items[match]);
            }
        }
    }

    private void SyncSelection()
    {
        if (SelectedItem is not null)
        {
            SyncFromSelectedItem();
        }
        else if (SelectedValue is not null)
        {
            SyncFromSelectedValue();
        }
        else
        {
            UpdateItemSelectionStates(null);
        }
    }

    private void SyncFromSelectedItem()
    {
        _isSyncing = true;
        try
        {
            List<SelectItem> items = GetSelectableItems();
            SelectItem? matched = SelectedItem as SelectItem
                ?? items.FirstOrDefault(i => Equals(i.Value ?? i.Content, SelectedItem));

            if (matched is not null)
            {
                SelectedValue = matched.Value ?? matched.Content;
                SetValue(SelectedTextPropertyKey, GetItemDisplayText(matched));
                UpdateItemSelectionStates(matched);
            }
            else
            {
                SetValue(SelectedTextPropertyKey, SelectedItem?.ToString());
                UpdateItemSelectionStates(null);
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SyncFromSelectedValue()
    {
        _isSyncing = true;
        try
        {
            List<SelectItem> items = GetSelectableItems();
            SelectItem? matched = SelectedValue is null
                ? null
                : items.FirstOrDefault(i => Equals(i.Value ?? i.Content, SelectedValue));

            if (matched is not null)
            {
                object? dataItem = ItemContainerGenerator.ItemFromContainer(matched);
                bool isDataBacked = matched.Value is not null && dataItem is not null && !ReferenceEquals(dataItem, DependencyProperty.UnsetValue);
                SelectedItem = isDataBacked ? dataItem : matched;
                SetValue(SelectedTextPropertyKey, GetItemDisplayText(matched));
                UpdateItemSelectionStates(matched);
            }
            else
            {
                SetValue(SelectedTextPropertyKey, SelectedValue?.ToString());
                UpdateItemSelectionStates(null);
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void UpdateItemSelectionStates(SelectItem? selected)
    {
        foreach (SelectItem item in GetAllItems())
        {
            item.OwnerSelect = this;
            item.IsSelected = ReferenceEquals(item, selected);
        }
    }

    private List<SelectItem> GetAllItems()
    {
        List<SelectItem> result = [];
        CollectItems(Items, result);
        return result;
    }

    private List<SelectItem> GetSelectableItems() =>
        GetAllItems().Where(i => i.IsEnabled).ToList();

    private void CollectItems(ItemCollection items, List<SelectItem> result)
    {
        foreach (object obj in items)
        {
            if (obj is SelectItem si)
            {
                si.OwnerSelect = this;
                result.Add(si);
            }
            else if (obj is SelectGroup group)
            {
                CollectItems(group.Items, result);
            }
            else if (ItemContainerGenerator.ContainerFromItem(obj) is SelectItem generated)
            {
                generated.OwnerSelect = this;
                result.Add(generated);
            }
        }
    }

    private static string GetItemDisplayText(SelectItem item) =>
        item.Content?.ToString() ?? item.Value?.ToString() ?? string.Empty;
}

/// <summary>
/// A selectable option inside a <see cref="Select"/> or <see cref="SelectGroup"/>.
/// </summary>
public class SelectItem : ContentControl
{
    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(object),
            typeof(SelectItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(SelectItem),
            new FrameworkPropertyMetadata(false));

    internal Select? OwnerSelect { get; set; }

    static SelectItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SelectItem),
            new FrameworkPropertyMetadata(typeof(SelectItem)));
        FocusableProperty.OverrideMetadata(
            typeof(SelectItem),
            new FrameworkPropertyMetadata(true));
    }

    /// <summary>Gets or sets the logical value emitted to <see cref="Select.SelectedValue"/> when selected.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets whether this item is currently selected.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ResolveOwnerSelect()?.SelectContainer(this);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Enter or Key.Space)
        {
            ResolveOwnerSelect()?.SelectContainer(this);
            e.Handled = true;
        }
    }

    private Select? ResolveOwnerSelect()
    {
        if (OwnerSelect is not null)
        {
            return OwnerSelect;
        }

        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is Select select)
            {
                OwnerSelect = select;
                return select;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}

/// <summary>
/// Groups related <see cref="SelectItem"/> options with an optional heading label inside a <see cref="Select"/>.
/// </summary>
public class SelectGroup : ItemsControl
{
    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(SelectGroup),
            new FrameworkPropertyMetadata(null));

    static SelectGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SelectGroup),
            new FrameworkPropertyMetadata(typeof(SelectGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(SelectGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets an optional group header label.</summary>
    public string? Label
    {
        get => (string?)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is SelectItem || item is SelectLabel || item is SelectSeparator;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new SelectItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is SelectItem si && !ReferenceEquals(si, item))
        {
            si.Value = item;
        }
    }
}

/// <summary>
/// A non-interactive section label inside a <see cref="Select"/> dropdown.
/// </summary>
public class SelectLabel : ContentControl
{
    static SelectLabel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SelectLabel),
            new FrameworkPropertyMetadata(typeof(SelectLabel)));
        FocusableProperty.OverrideMetadata(
            typeof(SelectLabel),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// A 1px horizontal divider inside a <see cref="Select"/> dropdown.
/// </summary>
public class SelectSeparator : Control
{
    static SelectSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SelectSeparator),
            new FrameworkPropertyMetadata(typeof(SelectSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(SelectSeparator),
            new FrameworkPropertyMetadata(false));
    }
}
