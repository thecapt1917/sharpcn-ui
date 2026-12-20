using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// A mutually exclusive group of <see cref="RadioGroupItem"/> controls supporting TwoWay <see cref="SelectedValue"/>
/// binding and keyboard arrow navigation.
/// </summary>
public class RadioGroup : ItemsControl
{
    private readonly string _groupName = $"SharpCN_RG_{Guid.NewGuid():N}";
    private bool _isSyncing;

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(RadioGroup),
            new FrameworkPropertyMetadata(Orientation.Vertical));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(RadioGroup),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedValueChanged));

    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(RadioGroup));

    static RadioGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RadioGroup),
            new FrameworkPropertyMetadata(typeof(RadioGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(RadioGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="RadioGroup"/> class.</summary>
    public RadioGroup()
    {
        Loaded += (_, _) => SyncGroupItems();
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>Occurs when <see cref="SelectedValue"/> changes.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets or sets the layout orientation of the radio items.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the value of the currently selected <see cref="RadioGroupItem"/>.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>
    /// Computes the next index when moving by <paramref name="delta"/> with wrap-around across <paramref name="count"/> items.
    /// </summary>
    public static int WrapIndex(int currentIndex, int delta, int count)
    {
        if (count <= 0)
        {
            return -1;
        }

        return ((currentIndex + delta) % count + count) % count;
    }

    internal void NotifyItemChecked(RadioGroupItem item)
    {
        if (_isSyncing)
        {
            return;
        }

        object? itemValue = item.Value ?? item.Content;
        if (!Equals(SelectedValue, itemValue))
        {
            SelectedValue = itemValue;
        }
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RadioGroupItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() =>
        new RadioGroupItem { GroupName = _groupName, OwnerGroup = this };

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is RadioGroupItem radio)
        {
            radio.GroupName = _groupName;
            radio.OwnerGroup = this;
            if (!ReferenceEquals(radio, item))
            {
                radio.Value = item;
                radio.IsChecked = SelectedValue is not null && Equals(item, SelectedValue);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncGroupItems();
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioGroup group)
        {
            group.SyncGroupItems();
            group.RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, group));
        }
    }

    private void SyncGroupItems()
    {
        if (_isSyncing)
        {
            return;
        }

        _isSyncing = true;
        try
        {
            foreach (object obj in Items)
            {
                RadioGroupItem? item = obj as RadioGroupItem ?? ItemContainerGenerator.ContainerFromItem(obj) as RadioGroupItem;
                if (item is not null)
                {
                    item.GroupName = _groupName;
                    item.OwnerGroup = this;
                    object? itemValue = item.Value ?? item.Content;
                    bool shouldCheck = SelectedValue is not null && Equals(itemValue, SelectedValue);
                    if (item.IsChecked != shouldCheck)
                    {
                        item.IsChecked = shouldCheck;
                    }
                }
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        int delta = e.Key switch
        {
            Key.Down or Key.Right => 1,
            Key.Up or Key.Left => -1,
            _ => 0
        };

        if (delta == 0)
        {
            return;
        }

        List<RadioGroupItem> enabledItems = GetEnabledRadioItems();
        if (enabledItems.Count == 0)
        {
            return;
        }

        int currentIndex = enabledItems.FindIndex(i => i.IsKeyboardFocused || i.IsChecked == true);
        if (currentIndex < 0)
        {
            currentIndex = 0;
        }

        int nextIndex = WrapIndex(currentIndex, delta, enabledItems.Count);
        RadioGroupItem nextItem = enabledItems[nextIndex];
        nextItem.IsChecked = true;
        nextItem.Focus();
        e.Handled = true;
    }

    private List<RadioGroupItem> GetEnabledRadioItems()
    {
        var enabledItems = new List<RadioGroupItem>();
        int count = Items.Count;
        for (int i = 0; i < count; i++)
        {
            object? obj = Items[i];
            RadioGroupItem? item = obj as RadioGroupItem
                ?? ItemContainerGenerator.ContainerFromIndex(i) as RadioGroupItem;
            if (item is not null && item.IsEnabled)
            {
                enabledItems.Add(item);
            }
        }

        return enabledItems;
    }
}

/// <summary>
/// An individual selectable radio option inside a <see cref="RadioGroup"/>.
/// </summary>
public class RadioGroupItem : RadioButton
{
    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(object),
            typeof(RadioGroupItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsInvalid"/> dependency property.</summary>
    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.Register(
            nameof(IsInvalid),
            typeof(bool),
            typeof(RadioGroupItem),
            new FrameworkPropertyMetadata(false));

    internal RadioGroup? OwnerGroup { get; set; }

    static RadioGroupItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RadioGroupItem),
            new FrameworkPropertyMetadata(typeof(RadioGroupItem)));
    }

    /// <summary>Gets or sets the logical value emitted to <see cref="RadioGroup.SelectedValue"/> when checked.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Gets or sets whether the radio item displays an invalid/error border.</summary>
    public bool IsInvalid
    {
        get => (bool)GetValue(IsInvalidProperty);
        set => SetValue(IsInvalidProperty, value);
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        OwnerGroup?.NotifyItemChecked(this);
    }
}
