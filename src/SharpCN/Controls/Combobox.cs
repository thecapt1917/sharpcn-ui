using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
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
/// Lightweight non-visual view-model representing a selected chip in <see cref="Combobox.VisibleSelectedItems"/>
/// so the underlying <see cref="ComboboxItem"/> remains parented inside the dropdown popup.
/// </summary>
public sealed class ComboboxChipItem(ComboboxItem item, string label)
{
    /// <summary>Gets the underlying <see cref="ComboboxItem"/>.</summary>
    public ComboboxItem Item { get; } = item;

    /// <summary>Gets the display label rendered inside the chip.</summary>
    public string Label { get; } = label;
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
    private int _activeIndex = -1;
    private readonly ObservableCollection<ComboboxChipItem> _visibleSelectedItems = [];
    private readonly Dictionary<string, double> _chipWidthCache = [];
    private FontFamily? _cachedChipFontFamily;
    private Typeface? _cachedChipTypeface;
    private double _cachedChipPixelsPerDip;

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

    /// <summary>Identifies the <see cref="ShowChips"/> dependency property.</summary>
    public static readonly DependencyProperty ShowChipsProperty =
        DependencyProperty.Register(
            nameof(ShowChips),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false, OnChipDisplayOptionChanged));

    /// <summary>Identifies the <see cref="MaxVisibleChips"/> dependency property.</summary>
    public static readonly DependencyProperty MaxVisibleChipsProperty =
        DependencyProperty.Register(
            nameof(MaxVisibleChips),
            typeof(int),
            typeof(Combobox),
            new FrameworkPropertyMetadata(0, OnChipDisplayOptionChanged));

    /// <summary>Identifies the <see cref="AllowClear"/> dependency property.</summary>
    public static readonly DependencyProperty AllowClearProperty =
        DependencyProperty.Register(
            nameof(AllowClear),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false, OnChipDisplayOptionChanged));

    private static readonly DependencyPropertyKey OverflowChipCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(OverflowChipCount),
            typeof(int),
            typeof(Combobox),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="OverflowChipCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty OverflowChipCountProperty = OverflowChipCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasOverflowChipsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasOverflowChips),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasOverflowChips"/> read-only dependency property.</summary>
    public static readonly DependencyProperty HasOverflowChipsProperty = HasOverflowChipsPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ShowChipStripPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ShowChipStrip),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="ShowChipStrip"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ShowChipStripProperty = ShowChipStripPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ShowPlainDisplayTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ShowPlainDisplayText),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="ShowPlainDisplayText"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ShowPlainDisplayTextProperty = ShowPlainDisplayTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ShowClearButtonPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ShowClearButton),
            typeof(bool),
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="ShowClearButton"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ShowClearButtonProperty = ShowClearButtonPropertyKey.DependencyProperty;

    static Combobox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Combobox),
            new FrameworkPropertyMetadata(typeof(Combobox)));
        FocusableProperty.OverrideMetadata(
            typeof(Combobox),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Combobox"/> class.</summary>
    public Combobox()
    {
        RemoveChipCommand = new InternalRelayCommand<ComboboxChipItem>(chip => RemoveSelectedItem(chip?.Item));
        ClearSelectionCommand = new InternalRelayCommand<object>(_ => ClearSelection());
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

    /// <summary>Gets or sets whether selected items are rendered as removable chips inside the trigger.</summary>
    public bool ShowChips
    {
        get => (bool)GetValue(ShowChipsProperty);
        set => SetValue(ShowChipsProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum number of chips rendered before collapsing extras into a <c>+N</c> badge.
    /// Set to <c>0</c> (default) for automatic responsive fitting based on available width.
    /// </summary>
    public int MaxVisibleChips
    {
        get => (int)GetValue(MaxVisibleChipsProperty);
        set => SetValue(MaxVisibleChipsProperty, value);
    }

    /// <summary>Gets or sets whether a clear button is displayed when at least one option is selected.</summary>
    public bool AllowClear
    {
        get => (bool)GetValue(AllowClearProperty);
        set => SetValue(AllowClearProperty, value);
    }

    /// <summary>Gets the selected chip view-models currently shown inside the trigger.</summary>
    public ObservableCollection<ComboboxChipItem> VisibleSelectedItems => _visibleSelectedItems;

    /// <summary>Gets the number of additional selected items beyond <see cref="MaxVisibleChips"/>.</summary>
    public int OverflowChipCount
    {
        get => (int)GetValue(OverflowChipCountProperty);
        private set => SetValue(OverflowChipCountPropertyKey, value);
    }

    /// <summary>Gets whether there are hidden overflow chips beyond <see cref="MaxVisibleChips"/>.</summary>
    public bool HasOverflowChips
    {
        get => (bool)GetValue(HasOverflowChipsProperty);
        private set => SetValue(HasOverflowChipsPropertyKey, value);
    }

    /// <summary>Gets whether the chip strip is currently shown.</summary>
    public bool ShowChipStrip
    {
        get => (bool)GetValue(ShowChipStripProperty);
        private set => SetValue(ShowChipStripPropertyKey, value);
    }

    /// <summary>Gets whether the plain comma-separated display text is currently shown.</summary>
    public bool ShowPlainDisplayText
    {
        get => (bool)GetValue(ShowPlainDisplayTextProperty);
        private set => SetValue(ShowPlainDisplayTextPropertyKey, value);
    }

    /// <summary>Gets whether the inline clear button is currently visible.</summary>
    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        private set => SetValue(ShowClearButtonPropertyKey, value);
    }

    /// <summary>Command invoked by chip remove buttons to deselect a specific <see cref="ComboboxItem"/>.</summary>
    public ICommand RemoveChipCommand { get; }

    /// <summary>Command invoked by the clear button to clear all selected items.</summary>
    public ICommand ClearSelectionCommand { get; }

    /// <summary>Toggles or selects the specified <see cref="ComboboxItem"/> according to <see cref="SelectionMode"/>.</summary>
    public void SelectItem(ComboboxItem item) => HandleItemClicked(item);

    /// <summary>Deselects the specified <see cref="ComboboxItem"/> and updates chips/display text.</summary>
    public void RemoveSelectedItem(ComboboxItem? item)
    {
        if (item is null || !item.IsSelected || _syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            item.IsSelected = false;
            if (SelectionMode == ComboboxSelectionMode.Single)
            {
                SelectedValue = null;
            }

            UpdateDisplayText();
        }
        finally
        {
            _syncing = false;
        }

        RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
    }

    /// <summary>Clears all currently selected items.</summary>
    public void ClearSelection()
    {
        if (_syncing)
        {
            return;
        }

        bool changed = false;
        _syncing = true;
        try
        {
            foreach (ComboboxItem item in EnumerateComboboxItems())
            {
                if (item.IsSelected)
                {
                    item.IsSelected = false;
                    changed = true;
                }
            }

            if (SelectedValue is not null)
            {
                SelectedValue = null;
                changed = true;
            }

            UpdateDisplayText();
        }
        finally
        {
            _syncing = false;
        }

        if (changed)
        {
            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
        }
    }

    /// <summary>Returns all currently selected values.</summary>
    public IReadOnlyList<object?> GetSelectedValues()
    {
        var values = new List<object?>();
        var seen = new HashSet<object>();
        foreach (ComboboxItem item in EnumerateComboboxItems())
        {
            if (item.IsSelected)
            {
                object? value = item.Value ?? item.Content;
                if (value is not null && seen.Add(value))
                {
                    values.Add(value);
                }
            }
        }

        // Single-mode SelectedValue is authoritative even before data-item containers are generated.
        if (values.Count == 0 && SelectionMode == ComboboxSelectionMode.Single && SelectedValue is not null)
        {
            values.Add(SelectedValue);
        }

        return values;
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ComboboxItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new ComboboxItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ComboboxItem cbItem && !ReferenceEquals(cbItem, item))
        {
            cbItem.Value = item;
            if (SelectionMode == ComboboxSelectionMode.Single && SelectedValue is not null)
            {
                cbItem.IsSelected = Equals(item, SelectedValue);
            }
        }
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
            _popup.PreviewKeyDown -= OnPopupPreviewKeyDown;
            _popup.Opened -= OnPopupOpened;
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
            _popup.PreviewKeyDown += OnPopupPreviewKeyDown;
            _popup.Opened += OnPopupOpened;
        }

        SyncSelectionFromValue();
        UpdateDisplayText();
        ApplyFilter(SearchText);
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        // Item containers are generated once the popup HWND is shown; re-sync selection/filter after layout.
        Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Loaded,
            new Action(() =>
            {
                SyncSelectionFromValue();
                if (SelectionMode == ComboboxSelectionMode.Multiple)
                {
                    UpdateDisplayText();
                }

                ApplyFilter(SearchText);
            }));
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
                foreach (ComboboxItem other in EnumerateComboboxItems())
                {
                    other.IsSelected = select && ReferenceEquals(other, item);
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

    internal void NotifyItemSelectionChanged()
    {
        if (!_syncing)
        {
            UpdateDisplayText();
        }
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
        foreach (ComboboxItem item in EnumerateComboboxItems())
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
            foreach (ComboboxItem item in EnumerateComboboxItems())
            {
                object? val = item.Value ?? item.Content;
                item.IsSelected = target is not null && Equals(val, target);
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
        var selected = new List<ComboboxItem>();
        var labels = new List<string>();
        foreach (ComboboxItem item in EnumerateComboboxItems())
        {
            if (item.IsSelected)
            {
                selected.Add(item);
                labels.Add(item.Content?.ToString() ?? item.Value?.ToString() ?? string.Empty);
            }
        }

        // Single-mode SelectedValue is authoritative before data-item containers are generated.
        if (labels.Count == 0 && SelectionMode == ComboboxSelectionMode.Single && SelectedValue is not null)
        {
            labels.Add(SelectedValue.ToString() ?? string.Empty);
        }

        DisplayText = labels.Count == 0 ? null : string.Join(", ", labels);

        bool hasSelection = labels.Count > 0;
        ShowChipStrip = ShowChips && hasSelection;
        ShowPlainDisplayText = !ShowChips && hasSelection;
        ShowClearButton = AllowClear && hasSelection;

        int visibleCount = selected.Count == 0 ? 0 : ComputeVisibleChipCount(labels, ShowClearButton);
        bool chipsChanged = _visibleSelectedItems.Count != visibleCount;
        if (!chipsChanged)
        {
            for (int i = 0; i < visibleCount; i++)
            {
                if (!ReferenceEquals(_visibleSelectedItems[i].Item, selected[i]) || _visibleSelectedItems[i].Label != labels[i])
                {
                    chipsChanged = true;
                    break;
                }
            }
        }

        if (chipsChanged)
        {
            _visibleSelectedItems.Clear();
            for (int i = 0; i < visibleCount; i++)
            {
                _visibleSelectedItems.Add(new ComboboxChipItem(selected[i], labels[i]));
            }
        }

        int overflow = Math.Max(0, selected.Count - visibleCount);
        OverflowChipCount = overflow;
        HasOverflowChips = overflow > 0;
    }

    private int ComputeVisibleChipCount(List<string> labels, bool showClearButton)
    {
        int total = labels.Count;
        if (total == 0)
        {
            return 0;
        }

        int hardCap = MaxVisibleChips > 0 ? Math.Min(total, MaxVisibleChips) : total;

        // If the control has not been laid out yet (e.g., headless unit tests), honor hardCap directly.
        if (ActualWidth <= 1.0)
        {
            return hardCap;
        }

        // Trigger chrome: Padding (24) + Border (2) + Chevron (20) + optional Clear button (22) + buffer (4).
        double chromeWidth = showClearButton ? 72.0 : 50.0;
        double available = Math.Max(48.0, ActualWidth - chromeWidth);

        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FontFamily family = TryFindResource("Sh.Font.Sans") as FontFamily ?? FontFamily ?? SystemFonts.MessageFontFamily;
        if (!ReferenceEquals(family, _cachedChipFontFamily) || _cachedChipTypeface is null || Math.Abs(_cachedChipPixelsPerDip - ppd) > 0.01)
        {
            _cachedChipFontFamily = family;
            _cachedChipTypeface = new Typeface(family, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
            _cachedChipPixelsPerDip = ppd;
            _chipWidthCache.Clear();
        }

        Typeface typeface = _cachedChipTypeface;

        // Measure each unique candidate chip label once (cache keyed by label; invalidated on font/DPI change).
        double[] chipWidths = new double[hardCap];
        for (int i = 0; i < hardCap; i++)
        {
            string label = labels[i];
            if (!_chipWidthCache.TryGetValue(label, out double width))
            {
                var ft = new FormattedText(
                    label,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    12.0,
                    Brushes.Black,
                    ppd);
                // Chip chrome: Padding(7+4) + Border(2) + RemoveBtn(4+4+11) + Margin(4) + buffer(2) = 38px.
                width = Math.Ceiling(ft.WidthIncludingTrailingWhitespace) + 38.0;
                _chipWidthCache[label] = width;
            }

            chipWidths[i] = width;
        }

        // Fast path: if all chips fit (and no hard-cap overflow), show all of them without reserving +N space.
        double sumAll = 0;
        for (int i = 0; i < hardCap; i++)
        {
            sumAll += chipWidths[i];
        }

        bool hasHardCapOverflow = total > hardCap;
        const double overflowBadgeWidth = 38.0;
        if (!hasHardCapOverflow && sumAll <= available)
        {
            return hardCap;
        }

        // Otherwise reserve space for the +N badge and greedily fit as many chips as possible (minimum 1).
        double budget = Math.Max(0, available - overflowBadgeWidth);
        double used = 0;
        int fit = 0;
        for (int i = 0; i < hardCap; i++)
        {
            if (fit > 0 && used + chipWidths[i] > budget)
            {
                break;
            }

            used += chipWidths[i];
            fit++;
        }

        return Math.Max(1, fit);
    }

    /// <inheritdoc />
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (ShowChips && sizeInfo.WidthChanged && DisplayText is not null)
        {
            UpdateDisplayText();
        }
    }

    private IEnumerable<ComboboxItem> EnumerateComboboxItems()
    {
        foreach (object? obj in Items)
        {
            if (obj is ComboboxItem item)
            {
                yield return item;
            }
            else if (obj is not null && ItemContainerGenerator.ContainerFromItem(obj) is ComboboxItem generated)
            {
                yield return generated;
            }
        }
    }

    private static void OnChipDisplayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Combobox cb)
        {
            cb.UpdateDisplayText();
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

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
        _activeIndex = -1;
        SearchText = string.Empty;
    }

    private void OnPopupPreviewKeyDown(object sender, KeyEventArgs e)
    {
        List<ComboboxItem> visible = GetVisibleItems();
        if (e.Key == Key.Escape)
        {
            IsOpen = false;
            _triggerButton?.Focus();
            e.Handled = true;
            return;
        }

        if (visible.Count == 0)
        {
            return;
        }

        if (e.Key is Key.Down or Key.Up or Key.Home or Key.End)
        {
            int current = _activeIndex;
            if (current < 0 || current >= visible.Count)
            {
                current = visible.FindIndex(item => item.IsSelected);
            }

            int next = e.Key switch
            {
                Key.Home => 0,
                Key.End => visible.Count - 1,
                Key.Down => current < 0 ? 0 : (current + 1) % visible.Count,
                _ => current <= 0 ? visible.Count - 1 : current - 1
            };

            _activeIndex = next;
            visible[next].BringIntoView();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            int index = _activeIndex;
            if (index < 0 || index >= visible.Count)
            {
                index = visible.FindIndex(item => item.IsSelected);
            }

            if (index >= 0)
            {
                HandleItemClicked(visible[index]);
            }

            e.Handled = true;
        }
    }

    private List<ComboboxItem> GetVisibleItems()
    {
        var items = new List<ComboboxItem>();
        foreach (ComboboxItem item in EnumerateComboboxItems())
        {
            if (item.Visibility == Visibility.Visible)
            {
                items.Add(item);
            }
        }

        return items;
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
            new FrameworkPropertyMetadata(false, OnIsSelectedChanged));

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ComboboxItem item)
        {
            Combobox.FindParentCombobox(item)?.NotifyItemSelectionChanged();
        }
    }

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
