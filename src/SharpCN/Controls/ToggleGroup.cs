using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Selection behavior for <see cref="ToggleGroup"/>.
/// </summary>
public enum ToggleGroupSelectionMode
{
    /// <summary>Only one item can be active at a time (default).</summary>
    Single,
    /// <summary>Any number of items can be toggled independently.</summary>
    Multiple
}

/// <summary>
/// A set of two-state <see cref="ToggleGroupItem"/> buttons supporting Single or Multiple selection.
/// </summary>
public class ToggleGroup : ItemsControl
{
    private bool _syncing;

    /// <summary>Identifies the <see cref="SelectionChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectionChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ToggleGroup));

    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            nameof(SelectionMode),
            typeof(ToggleGroupSelectionMode),
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(ToggleGroupSelectionMode.Single));

    /// <summary>Identifies the <see cref="Variant"/> dependency property.</summary>
    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(ToggleVariant),
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(ToggleVariant.Default, OnAppearanceChanged));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(ToggleSize),
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(ToggleSize.Default, OnAppearanceChanged));

    /// <summary>Identifies the <see cref="SelectedValue"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            nameof(SelectedValue),
            typeof(object),
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    static ToggleGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(typeof(ToggleGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(ToggleGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when the toggle group selection changes.</summary>
    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>Gets or sets whether a single item or multiple items can be toggled on.</summary>
    public ToggleGroupSelectionMode SelectionMode
    {
        get => (ToggleGroupSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>Gets or sets the shared variant applied to child <see cref="ToggleGroupItem"/> buttons.</summary>
    public ToggleVariant Variant
    {
        get => (ToggleVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>Gets or sets the shared size applied to child <see cref="ToggleGroupItem"/> buttons.</summary>
    public ToggleSize Size
    {
        get => (ToggleSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the selected item value in <see cref="ToggleGroupSelectionMode.Single"/> mode.</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Returns the currently checked values across all child <see cref="ToggleGroupItem"/> controls.</summary>
    public IReadOnlyList<object?> GetSelectedValues()
    {
        var list = new List<object?>();
        foreach (ToggleGroupItem item in EnumerateToggleItems())
        {
            if (item.IsChecked == true)
            {
                list.Add(item.Value ?? item.Content);
            }
        }

        return list;
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ToggleGroupItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() =>
        new ToggleGroupItem { Variant = Variant, Size = Size };

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ToggleGroupItem toggle)
        {
            toggle.Variant = Variant;
            toggle.Size = Size;
            if (!ReferenceEquals(toggle, item))
            {
                toggle.Value = item;
                if (SelectionMode == ToggleGroupSelectionMode.Single)
                {
                    toggle.IsChecked = SelectedValue is not null && Equals(item, SelectedValue);
                }
            }
        }
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncChildrenAppearance();
        SyncSingleSelectionFromValue();
    }

    internal void HandleItemCheckedChanged(ToggleGroupItem changedItem)
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            if (SelectionMode == ToggleGroupSelectionMode.Single)
            {
                if (changedItem.IsChecked == true)
                {
                    foreach (ToggleGroupItem other in EnumerateToggleItems())
                    {
                        if (!ReferenceEquals(other, changedItem) && other.IsChecked == true)
                        {
                            other.IsChecked = false;
                        }
                    }

                    SelectedValue = changedItem.Value ?? changedItem.Content;
                }
                else if (Equals(SelectedValue, changedItem.Value ?? changedItem.Content))
                {
                    SelectedValue = null;
                }
            }
        }
        finally
        {
            _syncing = false;
        }

        RaiseEvent(new RoutedEventArgs(SelectionChangedEvent, this));
    }

    private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleGroup group)
        {
            group.SyncChildrenAppearance();
        }
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleGroup group && !group._syncing)
        {
            group.SyncSingleSelectionFromValue();
        }
    }

    private void SyncChildrenAppearance()
    {
        foreach (ToggleGroupItem item in EnumerateToggleItems())
        {
            item.Variant = Variant;
            item.Size = Size;
        }
    }

    private void SyncSingleSelectionFromValue()
    {
        if (SelectionMode != ToggleGroupSelectionMode.Single)
        {
            return;
        }

        _syncing = true;
        try
        {
            foreach (ToggleGroupItem item in EnumerateToggleItems())
            {
                object? itemVal = item.Value ?? item.Content;
                item.IsChecked = SelectedValue is not null && Equals(itemVal, SelectedValue);
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private IEnumerable<ToggleGroupItem> EnumerateToggleItems()
    {
        foreach (object? obj in Items)
        {
            if (obj is ToggleGroupItem item)
            {
                yield return item;
            }
            else if (obj is not null && ItemContainerGenerator.ContainerFromItem(obj) is ToggleGroupItem generated)
            {
                yield return generated;
            }
        }
    }

    internal static ToggleGroup? FindParentGroup(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is ToggleGroup group)
            {
                return group;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}

/// <summary>
/// A single toggleable item inside a <see cref="ToggleGroup"/>.
/// </summary>
public class ToggleGroupItem : Toggle
{
    /// <summary>Identifies the <see cref="Value"/> dependency property.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(object),
            typeof(ToggleGroupItem),
            new FrameworkPropertyMetadata(null));

    /// <summary>Gets or sets the logical value associated with this toggle group item.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        ToggleGroup.FindParentGroup(this)?.HandleItemCheckedChanged(this);
    }

    /// <inheritdoc />
    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        ToggleGroup.FindParentGroup(this)?.HandleItemCheckedChanged(this);
    }
}
