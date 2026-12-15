using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Event arguments for tab close actions on <see cref="DocumentTabs"/>.
/// </summary>
public sealed class DocumentTabClosedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DocumentTabClosedEventArgs"/> class.</summary>
    public DocumentTabClosedEventArgs(RoutedEvent routedEvent, object source, DocumentTabItem tabItem, object? item)
        : base(routedEvent, source)
    {
        TabItem = tabItem;
        Item = item;
    }

    /// <summary>Gets the tab container whose close was requested.</summary>
    public DocumentTabItem TabItem { get; }

    /// <summary>Gets the underlying data item or tab element.</summary>
    public object? Item { get; }

    /// <summary>Gets or sets whether automatic removal from <see cref="ItemsControl.Items"/> should be canceled.</summary>
    public bool Cancel { get; set; }
}

/// <summary>
/// Event arguments raised when a tab is reordered via drag-and-drop in <see cref="DocumentTabs"/>.
/// </summary>
public sealed class DocumentTabReorderedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DocumentTabReorderedEventArgs"/> class.</summary>
    public DocumentTabReorderedEventArgs(RoutedEvent routedEvent, object source, int oldIndex, int newIndex)
        : base(routedEvent, source)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
    }

    /// <summary>Gets the previous zero-based index of the moved tab.</summary>
    public int OldIndex { get; }

    /// <summary>Gets the new zero-based index of the moved tab.</summary>
    public int NewIndex { get; }
}

/// <summary>
/// A desktop IDE/browser-style document tab strip supporting closable tabs, dirty indicators,
/// pinned tabs, horizontal overflow scrolling, optional add-tab button, and drag-to-reorder.
/// </summary>
[TemplatePart(Name = PartSelectedContentHost, Type = typeof(UIElement))]
[TemplatePart(Name = PartTabScrollViewer, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartAddButton, Type = typeof(System.Windows.Controls.Primitives.ButtonBase))]
public class DocumentTabs : TabControl
{
    private const string PartSelectedContentHost = "PART_SelectedContentHost";
    private const string PartTabScrollViewer = "PART_TabScrollViewer";
    private const string PartAddButton = "PART_AddButton";

    private UIElement? _selectedContentHost;
    private ScrollViewer? _tabScrollViewer;
    private System.Windows.Controls.Primitives.ButtonBase? _addButton;

    /// <summary>Identifies the <see cref="ShowAddButton"/> dependency property.</summary>
    public static readonly DependencyProperty ShowAddButtonProperty =
        DependencyProperty.Register(
            nameof(ShowAddButton),
            typeof(bool),
            typeof(DocumentTabs),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="AddTabCommand"/> dependency property.</summary>
    public static readonly DependencyProperty AddTabCommandProperty =
        DependencyProperty.Register(
            nameof(AddTabCommand),
            typeof(ICommand),
            typeof(DocumentTabs),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="AllowDragReorder"/> dependency property.</summary>
    public static readonly DependencyProperty AllowDragReorderProperty =
        DependencyProperty.Register(
            nameof(AllowDragReorder),
            typeof(bool),
            typeof(DocumentTabs),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(DocumentTabs),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="TabClosed"/> routed event.</summary>
    public static readonly RoutedEvent TabClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TabClosed),
            RoutingStrategy.Bubble,
            typeof(EventHandler<DocumentTabClosedEventArgs>),
            typeof(DocumentTabs));

    /// <summary>Identifies the <see cref="TabReordered"/> routed event.</summary>
    public static readonly RoutedEvent TabReorderedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(TabReordered),
            RoutingStrategy.Bubble,
            typeof(EventHandler<DocumentTabReorderedEventArgs>),
            typeof(DocumentTabs));

    /// <summary>Identifies the <see cref="AddTabRequested"/> routed event.</summary>
    public static readonly RoutedEvent AddTabRequestedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(AddTabRequested),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(DocumentTabs));

    static DocumentTabs()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DocumentTabs),
            new FrameworkPropertyMetadata(typeof(DocumentTabs)));
    }

    /// <summary>Gets or sets whether a trailing '+' button is shown to create new tabs.</summary>
    public bool ShowAddButton
    {
        get => (bool)GetValue(ShowAddButtonProperty);
        set => SetValue(ShowAddButtonProperty, value);
    }

    /// <summary>Gets or sets the command executed when the '+' add-tab button is clicked.</summary>
    public ICommand? AddTabCommand
    {
        get => (ICommand?)GetValue(AddTabCommandProperty);
        set => SetValue(AddTabCommandProperty, value);
    }

    /// <summary>Gets or sets whether tabs can be reordered by dragging them along the tab strip.</summary>
    public bool AllowDragReorder
    {
        get => (bool)GetValue(AllowDragReorderProperty);
        set => SetValue(AllowDragReorderProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius of the document tab surface.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Occurs when a tab's close button or middle-click is triggered.</summary>
    public event EventHandler<DocumentTabClosedEventArgs> TabClosed
    {
        add => AddHandler(TabClosedEvent, value);
        remove => RemoveHandler(TabClosedEvent, value);
    }

    /// <summary>Occurs after a tab is moved to a new index via drag-and-drop or <see cref="MoveTab"/>.</summary>
    public event EventHandler<DocumentTabReorderedEventArgs> TabReordered
    {
        add => AddHandler(TabReorderedEvent, value);
        remove => RemoveHandler(TabReorderedEvent, value);
    }

    /// <summary>Occurs when the trailing '+' add-tab button is clicked.</summary>
    public event RoutedEventHandler AddTabRequested
    {
        add => AddHandler(AddTabRequestedEvent, value);
        remove => RemoveHandler(AddTabRequestedEvent, value);
    }

    /// <summary>
    /// Moves a tab from <paramref name="oldIndex"/> to <paramref name="newIndex"/> in the underlying collection.
    /// </summary>
    /// <returns><see langword="true"/> if the tab was moved; otherwise <see langword="false"/>.</returns>
    public bool MoveTab(int oldIndex, int newIndex)
    {
        int count = Items.Count;
        if (oldIndex == newIndex || oldIndex < 0 || oldIndex >= count || newIndex < 0 || newIndex >= count)
        {
            return false;
        }

        bool wasSelected = SelectedIndex == oldIndex;
        if (ItemsSource is IList list && !list.IsReadOnly && !list.IsFixedSize)
        {
            object? item = list[oldIndex];
            list.RemoveAt(oldIndex);
            list.Insert(newIndex, item);
        }
        else if (ItemsSource is null)
        {
            object? item = Items[oldIndex];
            Items.RemoveAt(oldIndex);
            Items.Insert(newIndex, item);
        }
        else
        {
            return false;
        }

        if (wasSelected)
        {
            SelectedIndex = newIndex;
        }

        RaiseEvent(new DocumentTabReorderedEventArgs(TabReorderedEvent, this, oldIndex, newIndex));
        return true;
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_tabScrollViewer is not null)
        {
            _tabScrollViewer.PreviewMouseWheel -= OnTabStripMouseWheel;
        }

        if (_addButton is not null)
        {
            _addButton.Click -= OnAddButtonClick;
        }

        base.OnApplyTemplate();

        _selectedContentHost = GetTemplateChild(PartSelectedContentHost) as UIElement;
        _tabScrollViewer = GetTemplateChild(PartTabScrollViewer) as ScrollViewer;
        _addButton = GetTemplateChild(PartAddButton) as System.Windows.Controls.Primitives.ButtonBase;

        if (_tabScrollViewer is not null)
        {
            _tabScrollViewer.PreviewMouseWheel += OnTabStripMouseWheel;
        }

        if (_addButton is not null)
        {
            _addButton.Click += OnAddButtonClick;
        }
    }

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new DocumentTabItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is DocumentTabItem;

    /// <inheritdoc />
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (ReferenceEquals(e.OriginalSource, this) &&
            IsLoaded &&
            _selectedContentHost is not null &&
            !MotionHelper.IsReducedMotionEnabled)
        {
            Duration dur = MotionHelper.EffectiveDuration(new Duration(TimeSpan.FromMilliseconds(120)));
            var fade = new DoubleAnimation(0.4, 1.0, dur) { EasingFunction = MotionHelper.EaseDecel };
            _selectedContentHost.BeginAnimation(OpacityProperty, fade);
        }
    }

    internal void RequestCloseTab(DocumentTabItem tabItem)
    {
        if (!tabItem.IsClosable || tabItem.IsPinned)
        {
            return;
        }

        object? item = ItemContainerGenerator.ItemFromContainer(tabItem);
        if (item == DependencyProperty.UnsetValue)
        {
            item = tabItem;
        }

        var args = new DocumentTabClosedEventArgs(TabClosedEvent, this, tabItem, item);
        RaiseEvent(args);
        if (args.Cancel)
        {
            return;
        }

        if (ItemsSource is IList list && !list.IsReadOnly && !list.IsFixedSize)
        {
            list.Remove(item);
        }
        else if (ItemsSource is null)
        {
            Items.Remove(item);
        }
    }

    internal void HandleTabDrop(DocumentTabItem draggedTab, DocumentTabItem targetTab)
    {
        if (!AllowDragReorder || ReferenceEquals(draggedTab, targetTab))
        {
            return;
        }

        int oldIndex = ItemContainerGenerator.IndexFromContainer(draggedTab);
        int newIndex = ItemContainerGenerator.IndexFromContainer(targetTab);
        MoveTab(oldIndex, newIndex);
    }

    private void OnTabStripMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_tabScrollViewer is null || _tabScrollViewer.ScrollableWidth <= 0)
        {
            return;
        }

        double offset = _tabScrollViewer.HorizontalOffset - (e.Delta * 0.5);
        _tabScrollViewer.ScrollToHorizontalOffset(Math.Clamp(offset, 0, _tabScrollViewer.ScrollableWidth));
        e.Handled = true;
    }

    private void OnAddButtonClick(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(AddTabRequestedEvent, this));
        if (AddTabCommand?.CanExecute(null) == true)
        {
            AddTabCommand.Execute(null);
        }
    }
}

/// <summary>
/// An individual document tab inside <see cref="DocumentTabs"/> with optional icon, dirty dot,
/// pinned state, close button, middle-click close, and drag-to-reorder support.
/// </summary>
[TemplatePart(Name = PartCloseButton, Type = typeof(System.Windows.Controls.Primitives.ButtonBase))]
public class DocumentTabItem : TabItem
{
    private const string PartCloseButton = "PART_CloseButton";
    private System.Windows.Controls.Primitives.ButtonBase? _closeButton;
    private Point _dragStartPoint;
    private bool _isPotentialDrag;

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="IsDirty"/> dependency property.</summary>
    public static readonly DependencyProperty IsDirtyProperty =
        DependencyProperty.Register(
            nameof(IsDirty),
            typeof(bool),
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsClosable"/> dependency property.</summary>
    public static readonly DependencyProperty IsClosableProperty =
        DependencyProperty.Register(
            nameof(IsClosable),
            typeof(bool),
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsPinned"/> dependency property.</summary>
    public static readonly DependencyProperty IsPinnedProperty =
        DependencyProperty.Register(
            nameof(IsPinned),
            typeof(bool),
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CloseCommand"/> dependency property.</summary>
    public static readonly DependencyProperty CloseCommandProperty =
        DependencyProperty.Register(
            nameof(CloseCommand),
            typeof(ICommand),
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(null));

    static DocumentTabItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DocumentTabItem),
            new FrameworkPropertyMetadata(typeof(DocumentTabItem)));
    }

    /// <summary>Initializes a new instance of the <see cref="DocumentTabItem"/> class.</summary>
    public DocumentTabItem()
    {
        AllowDrop = true;
    }

    /// <summary>Gets or sets the optional leading Lucide icon for this tab.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets whether the document has unsaved changes (displays a subtle dot indicator).</summary>
    public bool IsDirty
    {
        get => (bool)GetValue(IsDirtyProperty);
        set => SetValue(IsDirtyProperty, value);
    }

    /// <summary>Gets or sets whether the tab can be closed by the user.</summary>
    public bool IsClosable
    {
        get => (bool)GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <summary>Gets or sets whether the tab is pinned (hides the close button).</summary>
    public bool IsPinned
    {
        get => (bool)GetValue(IsPinnedProperty);
        set => SetValue(IsPinnedProperty, value);
    }

    /// <summary>Gets or sets an optional command executed when the close button is clicked.</summary>
    public ICommand? CloseCommand
    {
        get => (ICommand?)GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseButtonClick;
        }

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild(PartCloseButton) as System.Windows.Controls.Primitives.ButtonBase;
        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseButtonClick;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.ChangedButton == MouseButton.Middle && IsClosable && !IsPinned)
        {
            e.Handled = true;
            TriggerClose();
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        _dragStartPoint = e.GetPosition(this);
        _isPotentialDrag = true;
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (!_isPotentialDrag || e.LeftButton != MouseButtonState.Pressed)
        {
            _isPotentialDrag = false;
            return;
        }

        DocumentTabs? parent = FindParentDocumentTabs();
        if (parent is null || !parent.AllowDragReorder)
        {
            return;
        }

        Point current = e.GetPosition(this);
        if (Math.Abs(current.X - _dragStartPoint.X) >= SystemParameters.MinimumHorizontalDragDistance)
        {
            _isPotentialDrag = false;
            DragDrop.DoDragDrop(this, new DataObject(typeof(DocumentTabItem), this), DragDropEffects.Move);
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        _isPotentialDrag = false;
    }

    /// <inheritdoc />
    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effects = e.Data.GetDataPresent(typeof(DocumentTabItem)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (e.Data.GetData(typeof(DocumentTabItem)) is DocumentTabItem draggedTab)
        {
            FindParentDocumentTabs()?.HandleTabDrop(draggedTab, this);
            e.Handled = true;
        }
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        TriggerClose();
    }

    private void TriggerClose()
    {
        if (CloseCommand?.CanExecute(DataContext) == true)
        {
            CloseCommand.Execute(DataContext);
            return;
        }

        FindParentDocumentTabs()?.RequestCloseTab(this);
    }

    private DocumentTabs? FindParentDocumentTabs()
    {
        DependencyObject? current = VisualTreeHelper.GetParent(this);
        while (current is not null)
        {
            if (current is DocumentTabs tabs)
            {
                return tabs;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return ItemsControl.ItemsControlFromItemContainer(this) as DocumentTabs;
    }
}
