using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace SharpCN.Controls;

/// <summary>
/// A lightweight semantic shadcn-style table displaying a header row, body rows, optional footer row, and caption.
/// </summary>
public class Table : ItemsControl
{
    /// <summary>Identifies the <see cref="Caption"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(
            nameof(Caption),
            typeof(string),
            typeof(Table),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderRow"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderRowProperty =
        DependencyProperty.Register(
            nameof(HeaderRow),
            typeof(TableRow),
            typeof(Table),
            new FrameworkPropertyMetadata(null, OnLayoutPropertyChanged));

    /// <summary>Identifies the <see cref="FooterRow"/> dependency property.</summary>
    public static readonly DependencyProperty FooterRowProperty =
        DependencyProperty.Register(
            nameof(FooterRow),
            typeof(TableRow),
            typeof(Table),
            new FrameworkPropertyMetadata(null, OnLayoutPropertyChanged));

    /// <summary>Identifies the <see cref="ColumnWidths"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnWidthsProperty =
        DependencyProperty.Register(
            nameof(ColumnWidths),
            typeof(string),
            typeof(Table),
            new FrameworkPropertyMetadata(null, OnLayoutPropertyChanged));

    static Table()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Table),
            new FrameworkPropertyMetadata(typeof(Table)));
        FocusableProperty.OverrideMetadata(
            typeof(Table),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets an optional caption shown below the table.</summary>
    public string? Caption
    {
        get => (string?)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    /// <summary>Gets or sets the header <see cref="TableRow"/>.</summary>
    public TableRow? HeaderRow
    {
        get => (TableRow?)GetValue(HeaderRowProperty);
        set => SetValue(HeaderRowProperty, value);
    }

    /// <summary>Gets or sets the optional footer <see cref="TableRow"/>.</summary>
    public TableRow? FooterRow
    {
        get => (TableRow?)GetValue(FooterRowProperty);
        set => SetValue(FooterRowProperty, value);
    }

    /// <summary>
    /// Gets or sets comma-separated WPF grid widths (e.g. "110,*,120,100"). When omitted, columns share equal width.
    /// </summary>
    public string? ColumnWidths
    {
        get => (string?)GetValue(ColumnWidthsProperty);
        set => SetValue(ColumnWidthsProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        SyncAllRows();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncAllRows();
    }

    private void SyncAllRows()
    {
        IReadOnlyList<GridLength> widths = ParseWidths(ColumnWidths);

        if (HeaderRow is not null)
        {
            HeaderRow.IsHeader = true;
            HeaderRow.ApplyColumnWidths(widths);
        }

        foreach (object? obj in Items)
        {
            if (obj is TableRow row)
            {
                row.ApplyColumnWidths(widths);
            }
        }

        if (FooterRow is not null)
        {
            FooterRow.IsFooter = true;
            FooterRow.ApplyColumnWidths(widths);
        }
    }

    internal static IReadOnlyList<GridLength> ParseWidths(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec))
        {
            return Array.Empty<GridLength>();
        }

        var converter = new GridLengthConverter();
        var list = new List<GridLength>();
        foreach (string part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                if (converter.ConvertFromInvariantString(part) is GridLength gl)
                {
                    list.Add(gl);
                }
            }
            catch
            {
                list.Add(new GridLength(1, GridUnitType.Star));
            }
        }

        return list;
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Table table)
        {
            table.SyncAllRows();
        }
    }
}

/// <summary>
/// A single row inside a <see cref="Table"/> containing <see cref="TableHead"/> or <see cref="TableCell"/> elements.
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartCellsGrid, Type = typeof(Grid))]
public class TableRow : Control
{
    private const string PartCellsGrid = "PART_CellsGrid";
    private Grid? _cellsGrid;
    private IReadOnlyList<GridLength> _columnWidths = Array.Empty<GridLength>();

    /// <summary>Identifies the <see cref="IsHeader"/> dependency property.</summary>
    public static readonly DependencyProperty IsHeaderProperty =
        DependencyProperty.Register(
            nameof(IsHeader),
            typeof(bool),
            typeof(TableRow),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsFooter"/> dependency property.</summary>
    public static readonly DependencyProperty IsFooterProperty =
        DependencyProperty.Register(
            nameof(IsFooter),
            typeof(bool),
            typeof(TableRow),
            new FrameworkPropertyMetadata(false));

    static TableRow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TableRow),
            new FrameworkPropertyMetadata(typeof(TableRow)));
        FocusableProperty.OverrideMetadata(
            typeof(TableRow),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of <see cref="TableRow"/>.</summary>
    public TableRow()
    {
        Items = [];
        Items.CollectionChanged += (_, _) => RebuildCells();
    }

    /// <summary>Gets the collection of cell elements in this row.</summary>
    public ObservableCollection<UIElement> Items { get; }

    /// <summary>Gets or sets whether this row is rendered as a table header row.</summary>
    public bool IsHeader
    {
        get => (bool)GetValue(IsHeaderProperty);
        set => SetValue(IsHeaderProperty, value);
    }

    /// <summary>Gets or sets whether this row is rendered as a table footer row.</summary>
    public bool IsFooter
    {
        get => (bool)GetValue(IsFooterProperty);
        set => SetValue(IsFooterProperty, value);
    }

    internal void ApplyColumnWidths(IReadOnlyList<GridLength> widths)
    {
        _columnWidths = widths;
        RebuildCells();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _cellsGrid = GetTemplateChild(PartCellsGrid) as Grid;
        RebuildCells();
    }

    private void RebuildCells()
    {
        if (_cellsGrid is null)
        {
            return;
        }

        _cellsGrid.Children.Clear();
        _cellsGrid.ColumnDefinitions.Clear();

        int count = Items.Count;
        for (int i = 0; i < count; i++)
        {
            GridLength width = i < _columnWidths.Count
                ? _columnWidths[i]
                : new GridLength(1, GridUnitType.Star);
            _cellsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });

            UIElement element = Items[i];
            if (System.Windows.Media.VisualTreeHelper.GetParent(element) is Panel oldParent)
            {
                oldParent.Children.Remove(element);
            }

            Grid.SetColumn(element, i);
            _cellsGrid.Children.Add(element);
        }
    }
}

/// <summary>
/// A header cell inside a <see cref="TableRow"/>.
/// </summary>
public class TableHead : ContentControl
{
    static TableHead()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TableHead),
            new FrameworkPropertyMetadata(typeof(TableHead)));
        FocusableProperty.OverrideMetadata(
            typeof(TableHead),
            new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// A body or footer cell inside a <see cref="TableRow"/>.
/// </summary>
public class TableCell : ContentControl
{
    static TableCell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TableCell),
            new FrameworkPropertyMetadata(typeof(TableCell)));
        FocusableProperty.OverrideMetadata(
            typeof(TableCell),
            new FrameworkPropertyMetadata(false));
    }
}
