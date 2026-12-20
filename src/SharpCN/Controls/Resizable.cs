using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// A split-pane container hosting <see cref="ResizablePanel"/> and <see cref="ResizableHandle"/> children
/// arranged horizontally or vertically with smooth drag resizing and min/max bounds.
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartLayoutGrid, Type = typeof(Grid))]
public class ResizablePanelGroup : Control
{
    private const string PartLayoutGrid = "PART_LayoutGrid";
    private Grid? _layoutGrid;

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(ResizablePanelGroup),
            new FrameworkPropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    static ResizablePanelGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ResizablePanelGroup),
            new FrameworkPropertyMetadata(typeof(ResizablePanelGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(ResizablePanelGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of <see cref="ResizablePanelGroup"/>.</summary>
    public ResizablePanelGroup()
    {
        Items = [];
        Items.CollectionChanged += (_, _) => RebuildLayout();
    }

    /// <summary>Gets the collection of <see cref="ResizablePanel"/> and <see cref="ResizableHandle"/> elements.</summary>
    public ObservableCollection<UIElement> Items { get; }

    /// <summary>Gets or sets whether child panels split horizontally or vertically.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _layoutGrid = GetTemplateChild(PartLayoutGrid) as Grid;
        RebuildLayout();
    }

    private void RebuildLayout()
    {
        if (_layoutGrid is null)
        {
            return;
        }

        _layoutGrid.Children.Clear();
        _layoutGrid.ColumnDefinitions.Clear();
        _layoutGrid.RowDefinitions.Clear();

        bool isHorizontal = Orientation == Orientation.Horizontal;

        for (int i = 0; i < Items.Count; i++)
        {
            object? item = Items[i];
            if (item is not UIElement element)
            {
                continue;
            }

            if (VisualTreeHelper.GetParent(element) is Panel oldParent)
            {
                oldParent.Children.Remove(element);
            }

            if (element is ResizableHandle handle)
            {
                handle.Orientation = Orientation;
                handle.ResizeBehavior = GridResizeBehavior.PreviousAndNext;
                handle.ResizeDirection = isHorizontal ? GridResizeDirection.Columns : GridResizeDirection.Rows;
                handle.HorizontalAlignment = HorizontalAlignment.Stretch;
                handle.VerticalAlignment = VerticalAlignment.Stretch;

                if (isHorizontal)
                {
                    _layoutGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    Grid.SetColumn(handle, i);
                }
                else
                {
                    _layoutGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    Grid.SetRow(handle, i);
                }
            }
            else if (element is ResizablePanel panel)
            {
                panel.SetCurrentValue(HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
                panel.SetCurrentValue(VerticalAlignmentProperty, VerticalAlignment.Stretch);

                double weight = Math.Max(1, panel.DefaultSize);
                if (isHorizontal)
                {
                    var col = new ColumnDefinition
                    {
                        Width = new GridLength(weight, GridUnitType.Star),
                        MinWidth = panel.MinSize
                    };
                    if (!double.IsInfinity(panel.MaxSize) && panel.MaxSize > 0)
                    {
                        col.MaxWidth = panel.MaxSize;
                    }

                    _layoutGrid.ColumnDefinitions.Add(col);
                    Grid.SetColumn(panel, i);
                }
                else
                {
                    var row = new RowDefinition
                    {
                        Height = new GridLength(weight, GridUnitType.Star),
                        MinHeight = panel.MinSize
                    };
                    if (!double.IsInfinity(panel.MaxSize) && panel.MaxSize > 0)
                    {
                        row.MaxHeight = panel.MaxSize;
                    }

                    _layoutGrid.RowDefinitions.Add(row);
                    Grid.SetRow(panel, i);
                }
            }
            else
            {
                if (isHorizontal)
                {
                    _layoutGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    Grid.SetColumn(element, i);
                }
                else
                {
                    _layoutGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    Grid.SetRow(element, i);
                }
            }

            _layoutGrid.Children.Add(element);
        }
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ResizablePanelGroup group)
        {
            group.RebuildLayout();
        }
    }
}

/// <summary>
/// A resizable pane hosted inside a <see cref="ResizablePanelGroup"/>.
/// </summary>
public class ResizablePanel : ContentControl
{
    /// <summary>Identifies the <see cref="DefaultSize"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultSizeProperty =
        DependencyProperty.Register(
            nameof(DefaultSize),
            typeof(double),
            typeof(ResizablePanel),
            new FrameworkPropertyMetadata(50.0));

    /// <summary>Identifies the <see cref="MinSize"/> dependency property.</summary>
    public static readonly DependencyProperty MinSizeProperty =
        DependencyProperty.Register(
            nameof(MinSize),
            typeof(double),
            typeof(ResizablePanel),
            new FrameworkPropertyMetadata(80.0));

    /// <summary>Identifies the <see cref="MaxSize"/> dependency property.</summary>
    public static readonly DependencyProperty MaxSizeProperty =
        DependencyProperty.Register(
            nameof(MaxSize),
            typeof(double),
            typeof(ResizablePanel),
            new FrameworkPropertyMetadata(double.PositiveInfinity));

    static ResizablePanel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ResizablePanel),
            new FrameworkPropertyMetadata(typeof(ResizablePanel)));
        FocusableProperty.OverrideMetadata(
            typeof(ResizablePanel),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the initial proportional weight (default 50).</summary>
    public double DefaultSize
    {
        get => (double)GetValue(DefaultSizeProperty);
        set => SetValue(DefaultSizeProperty, value);
    }

    /// <summary>Gets or sets the minimum size in pixels along the group's orientation (default 80).</summary>
    public double MinSize
    {
        get => (double)GetValue(MinSizeProperty);
        set => SetValue(MinSizeProperty, value);
    }

    /// <summary>Gets or sets the maximum size in pixels along the group's orientation.</summary>
    public double MaxSize
    {
        get => (double)GetValue(MaxSizeProperty);
        set => SetValue(MaxSizeProperty, value);
    }
}

/// <summary>
/// A draggable splitter handle placed between <see cref="ResizablePanel"/> elements.
/// </summary>
public class ResizableHandle : GridSplitter
{
    /// <summary>Identifies the <see cref="WithHandle"/> dependency property.</summary>
    public static readonly DependencyProperty WithHandleProperty =
        DependencyProperty.Register(
            nameof(WithHandle),
            typeof(bool),
            typeof(ResizableHandle),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(ResizableHandle),
            new FrameworkPropertyMetadata(Orientation.Horizontal));

    static ResizableHandle()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ResizableHandle),
            new FrameworkPropertyMetadata(typeof(ResizableHandle)));
    }

    /// <summary>Gets or sets whether a visible grip pill icon is rendered on the handle (default true).</summary>
    public bool WithHandle
    {
        get => (bool)GetValue(WithHandleProperty);
        set => SetValue(WithHandleProperty, value);
    }

    /// <summary>Gets or sets the splitter orientation synced from <see cref="ResizablePanelGroup"/>.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }
}
