using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Selection mode for <see cref="Combobox"/>.
/// </summary>
public enum ComboboxSelectionMode
{
    /// <summary>Single option selection (default).</summary>
    Single,
    /// <summary>Multiple options can be toggled on/off.</summary>
    Multiple
}

/// <summary>
/// A searchable autocomplete dropdown combining a trigger button, <see cref="SharpPopup"/>, live filter box,
/// and selectable <see cref="ComboboxItem"/> list (supporting Single or Multiple selection).
/// </summary>
[TemplatePart(Name = PartTriggerButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
[TemplatePart(Name = PartSearchBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartEmptyText, Type = typeof(UIElement))]
public class Combobox : ItemsControl
{
    private const string PartTriggerButton = "PART_TriggerButton";
    private const string PartPopup = "PART_Popup";
    private const string PartSearchBox = "PART_SearchBox";
    private const string PartEmptyText = "PART_EmptyText";

    private ButtonBase? _triggerButton;
    private SharpPopup? _popup;
    private TextBox? _searchBox;
    private UIElement? _emptyText;
    private DateTime _lastClosedUtc;
    private bool _syncing;

    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Combobox));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            nameof(SelectionMode),
            typeof(ComboboxSelectionMode),
            typeof(Combobox),
            new FrameworkPropertyMetadata(ComboboxSelectionMode.Single));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(Combobox),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>Identifies the <see cref="DisplayText"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(
            nameof(DisplayText),
            typeof(string),
            typeof(Combobox),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Placeholder"/> dependency property.</summary>
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(Combobox),
            new FrameworkPropertyMetadata("Select option..."));

    /// <summary>Identifies the <see cref="SearchPlaceholder"/> dependency property.</summary>
    public static readonly DependencyProperty SearchPlaceholderProperty =
        DependencyProperty.Register(
            nameof(SearchPlaceholder),
            typeof(string),
            typeof(Combobox),
            new FrameworkPropertyMetadata("Search..."));

    /// <summary>Identifies the <see cref="EmptyText"/> dependency property.</summary>
    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(
            nameof(EmptyText),
            typeof(string),
            typeof(Combobox),
            new FrameworkPropertyMetadata("No option found."));

    /// <summary>Identifies the <see cref="SearchText"/> dependency property.</summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(Combobox),
            new FrameworkPropertyMetadata(string.Empty, OnSearchTextChanged));

    static Combobox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Combobox),
            new FrameworkPropertyMetadata(typeof(Combobox)));
        FocusableProperty.OverrideMetadata(
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when the selected option(s) change.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets or sets whether the dropdown popup is open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets Single vs Multiple selection mode.</summary>
    public ComboboxSelectionMode SelectionMode
    {
        get => (ComboboxSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>Gets or sets the selected value in Single mode.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Gets the formatted display text shown on the trigger button.</summary>
    public string? DisplayText
    {
        get => (string?)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextProperty, value);
    }

    /// <summary>Gets or sets the placeholder text when nothing is selected.</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>Gets or sets the search input placeholder inside the popup.</summary>
    public string SearchPlaceholder
    {
        get => (string)GetValue(SearchPlaceholderProperty);
        set => SetValue(SearchPlaceholderProperty, value);
    }

    /// <summary>Gets or sets the empty state text when search yields no matches.</summary>
    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>Gets or sets the current search filter query.</summary>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <summary>Toggles or selects the specified <see cref="ComboboxItem"/> according to <see cref="SelectionMode"/>.</summary>
    public void SelectItem(ComboboxItem item) => HandleItemClicked(item);

    /// <summary>Returns all currently selected values.</summary>
    public IReadOnlyList<object?> GetSelectedValues()
    {
        var values = new List<object?>();
        foreach (object? obj in Items)
        {
            if (obj is ComboboxItem { IsSelected: true } item)
            {
                values.Add(item.Value ?? item.Content);
            }
        }

        return values;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerButton is not null)
        {
            _triggerButton.Click -= OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
        }

        base.OnApplyTemplate();

        _triggerButton = GetTemplateChild(PartTriggerButton) as ButtonBase;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;
        _searchBox = GetTemplateChild(PartSearchBox) as TextBox;
        _emptyText = GetTemplateChild(PartEmptyText) as UIElement;

        if (_triggerButton is not null)
        {
            _triggerButton.Click += OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
        }

        SyncSelectionFromValue();
        UpdateDisplayText();
        ApplyFilter(SearchText);
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncSelectionFromValue();
        UpdateDisplayText();
    }

    internal void HandleItemClicked(ComboboxItem item)
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            if (SelectionMode == ComboboxSelectionMode.Single)
            {
                bool select = !item.IsSelected;
                foreach (object? obj in Items)
                {
                    if (obj is ComboboxItem other)
                    {
                        other.IsSelected = select && ReferenceEquals(other, item);
                    }
                }

                SelectedValue = select ? (item.Value ?? item.Content) : null;
                IsOpen = false;
            }
            else
            {
                item.IsSelected = !item.IsSelected;
            }

            UpdateDisplayText();
        }
        finally
        {
            _syncing = false;
        }

        RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
    }

    internal static Combobox? FindParentCombobox(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is Combobox cb)
            {
                return cb;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private void ApplyFilter(string? query)
    {
        string trimmed = (query ?? string.Empty).Trim();
        int visible = 0;
        foreach (object? obj in Items)
        {
            if (obj is ComboboxItem item)
            {
                string text = item.Content?.ToString() ?? item.Value?.ToString() ?? string.Empty;
                bool match = string.IsNullOrEmpty(trimmed) ||
                             text.Contains(trimmed, StringComparison.OrdinalIgnoreCase);
                item.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                if (match)
                {
                    visible++;
                }
            }
        }

        if (_emptyText is not null)
        {
            _emptyText.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SyncSelectionFromValue()
    {
        if (_syncing || SelectionMode != ComboboxSelectionMode.Single)
        {
            return;
        }

        _syncing = true;
        try
        {
            object? target = SelectedValue;
            foreach (object? obj in Items)
            {
                if (obj is ComboboxItem item)
                {
                    object? val = item.Value ?? item.Content;
                    item.IsSelected = target is not null && Equals(val, target);
                }
            }

            UpdateDisplayText();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateDisplayText()
    {
        var labels = new List<string>();
        foreach (object? obj in Items)
        {
            if (obj is ComboboxItem { IsSelected: true } item)
            {
                labels.Add(item.Content?.ToString() ?? item.Value?.ToString() ?? string.Empty);
            }
        }

        DisplayText = labels.Count == 0 ? null : string.Join(", ", labels);
    }

    private void OnTriggerClick(object sender, RoutedEventArgs e)
    {
        if (!IsOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
        SearchText = string.Empty;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Combobox cb && (bool)e.NewValue)
        {
            cb.ApplyFilter(cb.SearchText);
            cb.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Input,
                new Action(() => cb._searchBox?.Focus()));
        }
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Combobox cb && !cb._syncing)
        {
            cb.SyncSelectionFromValue();
        }
    }

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Combobox cb)
        {
            cb.ApplyFilter(e.NewValue as string);
        }
    }
}

/// <summary>
/// A selectable option inside a <see cref="Combobox"/>.
/// </summary>
public class ComboboxItem : ContentControl
{
    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(object),
            typeof(ComboboxItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(ComboboxItem),
            new FrameworkPropertyMetadata(false));

    static ComboboxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ComboboxItem),
            new FrameworkPropertyMetadata(typeof(ComboboxItem)));
    }

    /// <summary>Gets or sets the underlying value for this option.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets whether this option is currently selected.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsEnabled)
        {
            Combobox.FindParentCombobox(this)?.HandleItemClicked(this);
            e.Handled = true;
        }
    }
}
