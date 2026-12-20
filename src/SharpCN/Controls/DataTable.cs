using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn-style data table wrapping WPF's virtualized <see cref="DataGrid"/> with built-in live search filtering,
/// persistent column visibility toggles, global sorting across pages, reactive <see cref="INotifyCollectionChanged"/>
/// updates, row selection, and client-side pagination.
/// </summary>
[TemplatePart(Name = PartDataGrid, Type = typeof(DataGrid))]
[TemplatePart(Name = PartColumnsMenu, Type = typeof(DropdownMenu))]
[TemplatePart(Name = PartPagination, Type = typeof(Pagination))]
[TemplatePart(Name = PartStatusText, Type = typeof(TextBlock))]
public class DataTable : Control
{
    private const string PartDataGrid = "PART_DataGrid";
    private const string PartColumnsMenu = "PART_ColumnsMenu";
    private const string PartPagination = "PART_Pagination";
    private const string PartStatusText = "PART_StatusText";

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> ReadablePropertiesCache = new();
    private static readonly ConcurrentDictionary<(Type, string), PropertyInfo?> SinglePropertyCache = new();

    private DataGrid? _dataGrid;
    private DropdownMenu? _columnsMenu;
    private Pagination? _pagination;
    private TextBlock? _statusText;
    private List<object> _filteredItems = [];
    private readonly HashSet<string> _hiddenColumns = new(StringComparer.Ordinal);
    private string? _sortProperty;
    private ListSortDirection? _sortDirection;
    private INotifyCollectionChanged? _observableSource;
    private System.Windows.Threading.DispatcherTimer? _filterDebounceTimer;

    /// <summary>Identifies the <see cref="ItemsSource"/> dependency property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(IEnumerable),
            typeof(DataTable),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>Identifies the <see cref="FilterText"/> dependency property.</summary>
    public static readonly DependencyProperty FilterTextProperty =
        DependencyProperty.Register(
            nameof(FilterText),
            typeof(string),
            typeof(DataTable),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnFilterChanged));

    /// <summary>Identifies the <see cref="FilterPlaceholder"/> dependency property.</summary>
    public static readonly DependencyProperty FilterPlaceholderProperty =
        DependencyProperty.Register(
            nameof(FilterPlaceholder),
            typeof(string),
            typeof(DataTable),
            new FrameworkPropertyMetadata("Filter rows..."));

    /// <summary>Identifies the <see cref="PageSize"/> dependency property.</summary>
    public static readonly DependencyProperty PageSizeProperty =
        DependencyProperty.Register(
            nameof(PageSize),
            typeof(int),
            typeof(DataTable),
            new FrameworkPropertyMetadata(10, OnDataChanged));

    /// <summary>Identifies the <see cref="CurrentPage"/> dependency property.</summary>
    public static readonly DependencyProperty CurrentPageProperty =
        DependencyProperty.Register(
            nameof(CurrentPage),
            typeof(int),
            typeof(DataTable),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPageChanged));

    /// <summary>Identifies the <see cref="SelectedItem"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            nameof(SelectedItem),
            typeof(object),
            typeof(DataTable),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="ShowSearch"/> dependency property.</summary>
    public static readonly DependencyProperty ShowSearchProperty =
        DependencyProperty.Register(
            nameof(ShowSearch),
            typeof(bool),
            typeof(DataTable),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowPagination"/> dependency property.</summary>
    public static readonly DependencyProperty ShowPaginationProperty =
        DependencyProperty.Register(
            nameof(ShowPagination),
            typeof(bool),
            typeof(DataTable),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="FilterDebounceMs"/> dependency property.</summary>
    public static readonly DependencyProperty FilterDebounceMsProperty =
        DependencyProperty.Register(
            nameof(FilterDebounceMs),
            typeof(int),
            typeof(DataTable),
            new FrameworkPropertyMetadata(0));

    static DataTable()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DataTable),
            new FrameworkPropertyMetadata(typeof(DataTable)));
        FocusableProperty.OverrideMetadata(
            typeof(DataTable),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="DataTable"/> class.</summary>
    public DataTable()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the source collection displayed in the data table.</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Gets or sets the live search filter query applied across all item properties.</summary>
    public string FilterText
    {
        get => (string)GetValue(FilterTextProperty);
        set => SetValue(FilterTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the optional debounce delay in milliseconds before applying <see cref="FilterText"/> changes.
    /// Set to <c>0</c> (default) for immediate filtering, or e.g. <c>150</c> for large datasets.
    /// </summary>
    public int FilterDebounceMs
    {
        get => (int)GetValue(FilterDebounceMsProperty);
        set => SetValue(FilterDebounceMsProperty, value);
    }

    /// <summary>Gets or sets the placeholder text for the search input.</summary>
    public string FilterPlaceholder
    {
        get => (string)GetValue(FilterPlaceholderProperty);
        set => SetValue(FilterPlaceholderProperty, value);
    }

    /// <summary>Gets or sets the number of rows displayed per page (default 10).</summary>
    public int PageSize
    {
        get => (int)GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }

    /// <summary>Gets or sets the active 1-based page number.</summary>
    public int CurrentPage
    {
        get => (int)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    /// <summary>Gets or sets the currently selected row item.</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>Gets or sets whether the top search &amp; columns toolbar is visible.</summary>
    public bool ShowSearch
    {
        get => (bool)GetValue(ShowSearchProperty);
        set => SetValue(ShowSearchProperty, value);
    }

    /// <summary>Gets or sets whether the pagination footer is visible.</summary>
    public bool ShowPagination
    {
        get => (bool)GetValue(ShowPaginationProperty);
        set => SetValue(ShowPaginationProperty, value);
    }

    /// <summary>Gets the number of rows currently matching <see cref="FilterText"/>.</summary>
    public int FilteredCount => _filteredItems.Count;

    /// <summary>Gets the active global sort property name, if any.</summary>
    public string? SortProperty => _sortProperty;

    /// <summary>Gets the active global sort direction, if any.</summary>
    public ListSortDirection? SortDirection => _sortDirection;

    /// <summary>Gets a read-only snapshot of the current page's items.</summary>
    public IReadOnlyList<object> CurrentPageItems
    {
        get
        {
            int pageSize = Math.Max(1, PageSize);
            int page = Math.Max(1, CurrentPage);
            int skip = (page - 1) * pageSize;
            return _filteredItems.Skip(skip).Take(pageSize).ToList();
        }
    }

    /// <summary>
    /// Programmatically applies global sorting across all filtered items (before pagination slicing).
    /// Pass <see langword="null"/> for <paramref name="propertyName"/> or <paramref name="direction"/> to clear sorting.
    /// </summary>
    public void ApplySort(string? propertyName, ListSortDirection? direction)
    {
        _sortProperty = string.IsNullOrWhiteSpace(propertyName) ? null : propertyName;
        _sortDirection = _sortProperty is null ? null : direction;
        SyncColumnSortDirections();
        RefreshData(resetPage: false);
    }

    /// <summary>Sets whether a column identified by its member path or header key is visible.</summary>
    public void SetColumnVisibility(string columnKey, bool isVisible)
    {
        if (string.IsNullOrEmpty(columnKey))
        {
            return;
        }

        if (isVisible)
        {
            _hiddenColumns.Remove(columnKey);
        }
        else
        {
            _hiddenColumns.Add(columnKey);
        }

        ApplyHiddenColumnsToGrid();
    }

    /// <summary>Returns whether a column identified by its member path or header key is currently visible.</summary>
    public bool IsColumnVisible(string columnKey) => !_hiddenColumns.Contains(columnKey);

    /// <summary>Filters a sequence of objects by checking all readable public properties against <paramref name="query"/>.</summary>
    public static List<object> FilterItems(IEnumerable? source, string? query)
    {
        var result = new List<object>();
        if (source is null)
        {
            return result;
        }

        string trimmed = (query ?? string.Empty).Trim();
        bool hasQuery = !string.IsNullOrEmpty(trimmed);
        PropertyInfo[]? cachedProps = null;
        Type? cachedType = null;

        foreach (object? item in source)
        {
            if (item is null)
            {
                continue;
            }

            if (!hasQuery)
            {
                result.Add(item);
                continue;
            }

            Type type = item.GetType();
            if (type != cachedType)
            {
                cachedType = type;
                cachedProps = ReadablePropertiesCache.GetOrAdd(
                    type,
                    static t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Where(static p => p.CanRead && p.GetIndexParameters().Length == 0)
                        .ToArray());
            }

            bool matched = false;
            if (cachedProps is { Length: > 0 })
            {
                foreach (PropertyInfo prop in cachedProps)
                {
                    object? val;
                    try
                    {
                        val = prop.GetValue(item);
                    }
                    catch
                    {
                        continue;
                    }

                    if (val?.ToString()?.Contains(trimmed, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        matched = true;
                        break;
                    }
                }
            }
            else if (item.ToString()?.Contains(trimmed, StringComparison.OrdinalIgnoreCase) == true)
            {
                matched = true;
            }

            if (matched)
            {
                result.Add(item);
            }
        }

        return result;
    }

    /// <summary>Sorts <paramref name="items"/> in place by <paramref name="propertyName"/> in the requested <paramref name="direction"/>.</summary>
    public static void SortItems(List<object> items, string propertyName, ListSortDirection direction)
    {
        if (items.Count <= 1 || string.IsNullOrWhiteSpace(propertyName))
        {
            return;
        }

        object? GetValue(object item)
        {
            Type type = item.GetType();
            PropertyInfo? prop = SinglePropertyCache.GetOrAdd(
                (type, propertyName),
                static key =>
                {
                    PropertyInfo? p = key.Item1.GetProperty(key.Item2, BindingFlags.Public | BindingFlags.Instance);
                    return p is not null && p.CanRead && p.GetIndexParameters().Length == 0 ? p : null;
                });

            try
            {
                return prop?.GetValue(item);
            }
            catch
            {
                return null;
            }
        }

        int sign = direction == ListSortDirection.Ascending ? 1 : -1;
        items.Sort((a, b) =>
        {
            object? va = GetValue(a);
            object? vb = GetValue(b);
            if (ReferenceEquals(va, vb))
            {
                return 0;
            }

            if (va is null)
            {
                return 1;
            }

            if (vb is null)
            {
                return -1;
            }

            int cmp;
            if (va is string sa && vb is string sb)
            {
                cmp = StringComparer.OrdinalIgnoreCase.Compare(sa, sb);
            }
            else if (va is IComparable ca && va.GetType() == vb.GetType())
            {
                cmp = ca.CompareTo(vb);
            }
            else
            {
                cmp = StringComparer.OrdinalIgnoreCase.Compare(va.ToString(), vb.ToString());
            }

            return cmp * sign;
        });
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_dataGrid is not null)
        {
            _dataGrid.AutoGeneratedColumns -= OnAutoGeneratedColumns;
            _dataGrid.Sorting -= OnDataGridSorting;
        }

        base.OnApplyTemplate();

        _dataGrid = GetTemplateChild(PartDataGrid) as DataGrid;
        _columnsMenu = GetTemplateChild(PartColumnsMenu) as DropdownMenu;
        _pagination = GetTemplateChild(PartPagination) as Pagination;
        _statusText = GetTemplateChild(PartStatusText) as TextBlock;

        if (_dataGrid is not null)
        {
            _dataGrid.AutoGeneratedColumns += OnAutoGeneratedColumns;
            _dataGrid.Sorting += OnDataGridSorting;
        }

        RefreshData(resetPage: false);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachObservableSource(ItemsSource);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachObservableSource();
        DisposeFilterDebounceTimer();
    }

    private void AttachObservableSource(IEnumerable? source)
    {
        if (ReferenceEquals(_observableSource, source))
        {
            return;
        }

        DetachObservableSource();

        if (source is INotifyCollectionChanged incc)
        {
            _observableSource = incc;
            _observableSource.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void DetachObservableSource()
    {
        if (_observableSource is not null)
        {
            _observableSource.CollectionChanged -= OnSourceCollectionChanged;
            _observableSource = null;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshData(resetPage: false);
    }

    private void OnAutoGeneratedColumns(object? sender, EventArgs e)
    {
        SyncColumnSortDirections();
        RebuildColumnsMenu();
    }

    private void OnDataGridSorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        string? memberPath = GetColumnKey(e.Column);
        if (string.IsNullOrEmpty(memberPath))
        {
            return;
        }

        ListSortDirection nextDirection =
            string.Equals(_sortProperty, memberPath, StringComparison.Ordinal) && _sortDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;

        ApplySort(memberPath, nextDirection);
    }

    private static string GetColumnKey(DataGridColumn column) =>
        !string.IsNullOrEmpty(column.SortMemberPath)
            ? column.SortMemberPath
            : column.Header?.ToString() ?? string.Empty;

    private void SyncColumnSortDirections()
    {
        if (_dataGrid is null)
        {
            return;
        }

        foreach (DataGridColumn col in _dataGrid.Columns)
        {
            string key = GetColumnKey(col);
            col.SortDirection = !string.IsNullOrEmpty(_sortProperty) && string.Equals(key, _sortProperty, StringComparison.Ordinal)
                ? _sortDirection
                : null;
        }
    }

    private void ApplyHiddenColumnsToGrid()
    {
        if (_dataGrid is null)
        {
            return;
        }

        foreach (DataGridColumn col in _dataGrid.Columns)
        {
            string key = GetColumnKey(col);
            col.Visibility = _hiddenColumns.Contains(key) ? Visibility.Collapsed : Visibility.Visible;
        }

        if (_columnsMenu is not null)
        {
            foreach (object? item in _columnsMenu.Items)
            {
                if (item is DropdownMenuCheckboxItem checkItem && checkItem.Tag is string key)
                {
                    checkItem.IsChecked = !_hiddenColumns.Contains(key);
                }
            }
        }
    }

    private void RebuildColumnsMenu()
    {
        if (_columnsMenu is null || _dataGrid is null)
        {
            return;
        }

        _columnsMenu.Items.Clear();
        _columnsMenu.Items.Add(new DropdownMenuLabel { Content = "Toggle Columns" });
        _columnsMenu.Items.Add(new DropdownMenuSeparator());

        foreach (DataGridColumn col in _dataGrid.Columns)
        {
            DataGridColumn targetCol = col;
            string colKey = GetColumnKey(targetCol);
            bool isVisible = !_hiddenColumns.Contains(colKey);
            targetCol.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;

            var checkItem = new DropdownMenuCheckboxItem
            {
                Header = targetCol.Header?.ToString() ?? "Column",
                Tag = colKey,
                IsChecked = isVisible
            };
            checkItem.IsCheckedChanged += isChecked =>
            {
                if (isChecked)
                {
                    _hiddenColumns.Remove(colKey);
                }
                else
                {
                    _hiddenColumns.Add(colKey);
                }

                targetCol.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
            };
            _columnsMenu.Items.Add(checkItem);
        }
    }

    private void RefreshData(bool resetPage)
    {
        _filteredItems = FilterItems(ItemsSource, FilterText);
        if (!string.IsNullOrEmpty(_sortProperty) && _sortDirection is { } dir)
        {
            SortItems(_filteredItems, _sortProperty, dir);
        }

        int pageSize = Math.Max(1, PageSize);
        int totalPages = Math.Max(1, (int)Math.Ceiling(_filteredItems.Count / (double)pageSize));

        if (resetPage || CurrentPage > totalPages)
        {
            CurrentPage = Math.Clamp(resetPage ? 1 : CurrentPage, 1, totalPages);
        }

        if (_pagination is not null)
        {
            _pagination.TotalPages = totalPages;
            _pagination.CurrentPage = CurrentPage;
        }

        ApplyPageSlice();
    }

    private void ApplyPageSlice()
    {
        int pageSize = Math.Max(1, PageSize);
        int page = Math.Max(1, CurrentPage);
        int skip = (page - 1) * pageSize;

        var slice = _filteredItems.Skip(skip).Take(pageSize).ToList();

        if (_dataGrid is not null)
        {
            _dataGrid.ItemsSource = slice;
            SyncColumnSortDirections();
        }

        if (_statusText is not null)
        {
            int from = _filteredItems.Count == 0 ? 0 : skip + 1;
            int to = Math.Min(skip + slice.Count, _filteredItems.Count);
            _statusText.Text = $"Showing {from}–{to} of {_filteredItems.Count} row(s)";
        }
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataTable dt)
        {
            dt.AttachObservableSource(e.NewValue as IEnumerable);
            dt.RefreshData(resetPage: true);
        }
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataTable dt)
        {
            dt.RefreshData(resetPage: true);
        }
    }

    private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataTable dt)
        {
            dt.ScheduleFilterRefresh();
        }
    }

    private void ScheduleFilterRefresh()
    {
        if (FilterDebounceMs <= 0)
        {
            _filterDebounceTimer?.Stop();
            RefreshData(resetPage: true);
            return;
        }

        if (_filterDebounceTimer is null)
        {
            _filterDebounceTimer = new System.Windows.Threading.DispatcherTimer();
            _filterDebounceTimer.Tick += OnFilterDebounceTick;
        }
        else
        {
            _filterDebounceTimer.Stop();
        }

        _filterDebounceTimer.Interval = TimeSpan.FromMilliseconds(FilterDebounceMs);
        _filterDebounceTimer.Start();
    }

    private void OnFilterDebounceTick(object? sender, EventArgs e)
    {
        _filterDebounceTimer?.Stop();
        RefreshData(resetPage: true);
    }

    private void DisposeFilterDebounceTimer()
    {
        if (_filterDebounceTimer is not null)
        {
            _filterDebounceTimer.Stop();
            _filterDebounceTimer.Tick -= OnFilterDebounceTick;
            _filterDebounceTimer = null;
        }
    }

    private static void OnPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataTable dt)
        {
            dt.ApplyPageSlice();
        }
    }
}
