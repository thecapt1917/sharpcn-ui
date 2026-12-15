using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled horizontal desktop action toolbar hosting icon buttons, toggles, split buttons,
/// <see cref="ToolBarSeparator"/> dividers, and an optional overflow menu popup.
/// </summary>
public class ToolBar : ItemsControl
{
    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(Orientation.Horizontal));

    /// <summary>Identifies the <see cref="IsOverflowOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOverflowOpenProperty =
        DependencyProperty.Register(
            nameof(IsOverflowOpen),
            typeof(bool),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasOverflowItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasOverflowItems),
            typeof(bool),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasOverflowItems"/> dependency property.</summary>
    public static readonly DependencyProperty HasOverflowItemsProperty = HasOverflowItemsPropertyKey.DependencyProperty;

    static ToolBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToolBar),
            new FrameworkPropertyMetadata(typeof(ToolBar)));
        FocusableProperty.OverrideMetadata(
            typeof(ToolBar),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="ToolBar"/> class.</summary>
    public ToolBar()
    {
        OverflowItems = new ObservableCollection<object>();
        OverflowItems.CollectionChanged += OnOverflowItemsChanged;
        AddHandler(DropdownMenuItem.ClickEvent, new RoutedEventHandler(OnOverflowMenuItemClick));
    }

    /// <summary>Gets or sets the corner radius of the toolbar surface.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets the layout orientation of the toolbar items.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets whether the overflow popup menu is currently open.</summary>
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty);
        set => SetValue(IsOverflowOpenProperty, value);
    }

    /// <summary>Gets the collection of secondary items displayed inside the toolbar overflow popup.</summary>
    public ObservableCollection<object> OverflowItems { get; }

    /// <summary>Gets whether <see cref="OverflowItems"/> contains at least one item.</summary>
    public bool HasOverflowItems
    {
        get => (bool)GetValue(HasOverflowItemsProperty);
        private set => SetValue(HasOverflowItemsPropertyKey, value);
    }

    private void OnOverflowItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        HasOverflowItems = OverflowItems.Count > 0;
    }

    private void OnOverflowMenuItemClick(object sender, RoutedEventArgs e)
    {
        IsOverflowOpen = false;
    }
}

/// <summary>
/// A subtle 1px vertical divider separating groups of actions inside a <see cref="ToolBar"/>.
/// </summary>
public class ToolBarSeparator : Control
{
    static ToolBarSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToolBarSeparator),
            new FrameworkPropertyMetadata(typeof(ToolBarSeparator)));
        FocusableProperty.OverrideMetadata(
            typeof(ToolBarSeparator),
            new FrameworkPropertyMetadata(false));
    }
}
