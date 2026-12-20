using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Severity level for a <see cref="LogEntry"/> rendered inside <see cref="LogViewer"/>.
/// </summary>
public enum LogLevel
{
    /// <summary>Verbose diagnostic trace.</summary>
    Trace = 0,
    /// <summary>Debug message.</summary>
    Debug = 1,
    /// <summary>Standard informational log.</summary>
    Info = 2,
    /// <summary>Non-fatal warning.</summary>
    Warning = 3,
    /// <summary>Failure or error log.</summary>
    Error = 4
}

/// <summary>
/// Represents a single structured log line displayed in <see cref="LogViewer"/>.
/// </summary>
public sealed class LogEntry
{
    /// <summary>Initializes a new <see cref="LogEntry"/>.</summary>
    public LogEntry(LogLevel level, string message, string? source = null, DateTime? timestamp = null)
    {
        Level = level;
        Message = message ?? string.Empty;
        Source = source;
        Timestamp = timestamp ?? DateTime.Now;
    }

    /// <summary>Gets the timestamp of the log entry.</summary>
    public DateTime Timestamp { get; }

    /// <summary>Gets the severity level.</summary>
    public LogLevel Level { get; }

    /// <summary>Gets the log message text.</summary>
    public string Message { get; }

    /// <summary>Gets an optional category or source tag (for example <c>"Build"</c> or <c>"HTTP"</c>).</summary>
    public string? Source { get; }

    /// <summary>Gets the formatted <c>HH:mm:ss.fff</c> timestamp string.</summary>
    public string TimestampText => Timestamp.ToString("HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Gets the short uppercase severity label.</summary>
    public string LevelTag => Level switch
    {
        LogLevel.Trace => "TRC",
        LogLevel.Debug => "DBG",
        LogLevel.Info => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        _ => "INF"
    };

    /// <inheritdoc />
    public override string ToString()
        => string.IsNullOrEmpty(Source)
            ? $"[{TimestampText}] [{LevelTag}] {Message}"
            : $"[{TimestampText}] [{LevelTag}] [{Source}] {Message}";
}

/// <summary>
/// A high-performance virtualized monospace log console with severity filtering, live search,
/// smart auto-scroll, clipboard export, and clear actions.
/// </summary>
[TemplatePart(Name = PartListBox, Type = typeof(ListBox))]
[TemplatePart(Name = PartCopyButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartClearButton, Type = typeof(ButtonBase))]
public class LogViewer : Control
{
    private const string PartListBox = "PART_ListBox";
    private const string PartCopyButton = "PART_CopyButton";
    private const string PartClearButton = "PART_ClearButton";

    private readonly ObservableCollection<LogEntry> _filteredEntries = [];
    private INotifyCollectionChanged? _observedSource;
    private ListBox? _listBox;
    private ScrollViewer? _scrollViewer;
    private ButtonBase? _copyButton;
    private ButtonBase? _clearButton;
    private bool _userScrolledAway;
    private System.Windows.Threading.DispatcherTimer? _filterDebounceTimer;

    /// <summary>Identifies the <see cref="ClearRequested"/> routed event.</summary>
    public static readonly RoutedEvent ClearRequestedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ClearRequested),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(LogViewer));

    /// <summary>Identifies the <see cref="ItemsSource"/> dependency property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(IEnumerable<LogEntry>),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>Identifies the <see cref="SearchText"/> dependency property.</summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(string.Empty, OnFilterChanged));

    /// <summary>Identifies the <see cref="MinimumLevel"/> dependency property.</summary>
    public static readonly DependencyProperty MinimumLevelProperty =
        DependencyProperty.Register(
            nameof(MinimumLevel),
            typeof(LogLevel),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(LogLevel.Trace, OnFilterChanged));

    /// <summary>Identifies the <see cref="SearchDebounceMs"/> dependency property.</summary>
    public static readonly DependencyProperty SearchDebounceMsProperty =
        DependencyProperty.Register(
            nameof(SearchDebounceMs),
            typeof(int),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(150));

    /// <summary>Identifies the <see cref="AutoScroll"/> dependency property.</summary>
    public static readonly DependencyProperty AutoScrollProperty =
        DependencyProperty.Register(
            nameof(AutoScroll),
            typeof(bool),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowTimestamp"/> dependency property.</summary>
    public static readonly DependencyProperty ShowTimestampProperty =
        DependencyProperty.Register(
            nameof(ShowTimestamp),
            typeof(bool),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowToolbar"/> dependency property.</summary>
    public static readonly DependencyProperty ShowToolbarProperty =
        DependencyProperty.Register(
            nameof(ShowToolbar),
            typeof(bool),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="WrapText"/> dependency property.</summary>
    public static readonly DependencyProperty WrapTextProperty =
        DependencyProperty.Register(
            nameof(WrapText),
            typeof(bool),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    private static readonly DependencyPropertyKey TotalCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(TotalCount),
            typeof(int),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="TotalCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty TotalCountProperty = TotalCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey FilteredCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(FilteredCount),
            typeof(int),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="FilteredCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty FilteredCountProperty = FilteredCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ErrorCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ErrorCount),
            typeof(int),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="ErrorCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ErrorCountProperty = ErrorCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey WarningCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(WarningCount),
            typeof(int),
            typeof(LogViewer),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="WarningCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty WarningCountProperty = WarningCountPropertyKey.DependencyProperty;

    static LogViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(LogViewer),
            new FrameworkPropertyMetadata(typeof(LogViewer)));
    }

    /// <summary>Initializes a new instance of the <see cref="LogViewer"/> class.</summary>
    public LogViewer()
    {
        Unloaded += OnUnloaded;
        Loaded += OnLoaded;
    }

    /// <summary>Occurs when the user clicks the toolbar Clear button.</summary>
    public event RoutedEventHandler ClearRequested
    {
        add => AddHandler(ClearRequestedEvent, value);
        remove => RemoveHandler(ClearRequestedEvent, value);
    }

    /// <summary>Gets or sets the source sequence of <see cref="LogEntry"/> items.</summary>
    public IEnumerable<LogEntry>? ItemsSource
    {
        get => (IEnumerable<LogEntry>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Gets or sets the live text search filter applied to message and source fields.</summary>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <summary>Gets or sets the minimum <see cref="LogLevel"/> included in the filtered view.</summary>
    public LogLevel MinimumLevel
    {
        get => (LogLevel)GetValue(MinimumLevelProperty);
        set => SetValue(MinimumLevelProperty, value);
    }

    /// <summary>Gets or sets whether new entries automatically scroll into view when anchored at the bottom.</summary>
    public bool AutoScroll
    {
        get => (bool)GetValue(AutoScrollProperty);
        set => SetValue(AutoScrollProperty, value);
    }

    /// <summary>Gets or sets whether timestamps are displayed on each row.</summary>
    public bool ShowTimestamp
    {
        get => (bool)GetValue(ShowTimestampProperty);
        set => SetValue(ShowTimestampProperty, value);
    }

    /// <summary>Gets or sets whether the top filter/search toolbar is visible.</summary>
    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    /// <summary>Gets or sets the debounce delay in milliseconds for <see cref="SearchText"/> filtering while loaded (default 150).</summary>
    public int SearchDebounceMs
    {
        get => (int)GetValue(SearchDebounceMsProperty);
        set => SetValue(SearchDebounceMsProperty, value);
    }

    /// <summary>Gets or sets whether long log lines wrap instead of scrolling horizontally.</summary>
    public bool WrapText
    {
        get => (bool)GetValue(WrapTextProperty);
        set => SetValue(WrapTextProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets the filtered entries bound to the virtualized list.</summary>
    public ObservableCollection<LogEntry> FilteredEntries => _filteredEntries;

    /// <summary>Gets the total number of entries in <see cref="ItemsSource"/>.</summary>
    public int TotalCount
    {
        get => (int)GetValue(TotalCountProperty);
        private set => SetValue(TotalCountPropertyKey, value);
    }

    /// <summary>Gets the number of entries matching the current filter.</summary>
    public int FilteredCount
    {
        get => (int)GetValue(FilteredCountProperty);
        private set => SetValue(FilteredCountPropertyKey, value);
    }

    /// <summary>Gets the number of <see cref="LogLevel.Error"/> entries in <see cref="ItemsSource"/>.</summary>
    public int ErrorCount
    {
        get => (int)GetValue(ErrorCountProperty);
        private set => SetValue(ErrorCountPropertyKey, value);
    }

    /// <summary>Gets the number of <see cref="LogLevel.Warning"/> entries in <see cref="ItemsSource"/>.</summary>
    public int WarningCount
    {
        get => (int)GetValue(WarningCountProperty);
        private set => SetValue(WarningCountPropertyKey, value);
    }

    /// <summary>Copies all currently filtered log lines to the system clipboard.</summary>
    public void CopyLogsToClipboard()
    {
        if (_filteredEntries.Count == 0)
        {
            return;
        }

        var sb = new StringBuilder(_filteredEntries.Count * 64);
        foreach (LogEntry entry in _filteredEntries)
        {
            sb.AppendLine(entry.ToString());
        }

        try
        {
            Clipboard.SetText(sb.ToString());
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Clipboard can be temporarily locked by another process; fail gracefully.
        }
    }

    /// <summary>Scrolls the log list to the latest entry and re-enables auto-scroll tracking.</summary>
    public void ScrollToBottom()
    {
        _userScrolledAway = false;
        if (_listBox is not null && _filteredEntries.Count > 0)
        {
            _listBox.ScrollIntoView(_filteredEntries[^1]);
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachTemplateHandlers();
        base.OnApplyTemplate();

        _listBox = GetTemplateChild(PartListBox) as ListBox;
        _copyButton = GetTemplateChild(PartCopyButton) as ButtonBase;
        _clearButton = GetTemplateChild(PartClearButton) as ButtonBase;

        if (_copyButton is not null)
        {
            _copyButton.Click += OnCopyClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        if (_listBox is not null)
        {
            _listBox.Loaded += OnListBoxLoaded;
        }

        RebuildFilteredEntries();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => AttachSource(ItemsSource);

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachSource();
        DisposeFilterDebounceTimer();
    }

    private void OnListBoxLoaded(object sender, RoutedEventArgs e)
    {
        if (_scrollViewer is not null)
        {
            _scrollViewer.ScrollChanged -= OnScrollChanged;
        }

        _scrollViewer = _listBox is not null ? FindDescendant<ScrollViewer>(_listBox) : null;
        if (_scrollViewer is not null)
        {
            _scrollViewer.ScrollChanged += OnScrollChanged;
        }
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_scrollViewer is null || e.ExtentHeightChange != 0)
        {
            return;
        }

        double distanceFromBottom = _scrollViewer.ExtentHeight - (_scrollViewer.VerticalOffset + _scrollViewer.ViewportHeight);
        _userScrolledAway = distanceFromBottom > 2.0;
    }

    private void OnCopyClick(object sender, RoutedEventArgs e) => CopyLogsToClipboard();

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        if (ItemsSource is IList mutableList && !mutableList.IsReadOnly)
        {
            mutableList.Clear();
        }

        RaiseEvent(new RoutedEventArgs(ClearRequestedEvent, this));
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LogViewer viewer)
        {
            viewer.AttachSource(e.NewValue as IEnumerable<LogEntry>);
            viewer.RebuildFilteredEntries();
        }
    }

    private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not LogViewer viewer)
        {
            return;
        }

        // Only SearchText keystrokes are debounced while loaded; programmatic/filter changes stay immediate.
        if (e.Property == SearchTextProperty && viewer.IsLoaded && viewer.SearchDebounceMs > 0)
        {
            viewer.ScheduleFilterRefresh();
            return;
        }

        viewer.RebuildFilteredEntries();
    }

    private void ScheduleFilterRefresh()
    {
        if (_filterDebounceTimer is null)
        {
            _filterDebounceTimer = new System.Windows.Threading.DispatcherTimer();
            _filterDebounceTimer.Tick += OnFilterDebounceTick;
        }
        else
        {
            _filterDebounceTimer.Stop();
        }

        _filterDebounceTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, SearchDebounceMs));
        _filterDebounceTimer.Start();
    }

    private void OnFilterDebounceTick(object? sender, EventArgs e)
    {
        _filterDebounceTimer?.Stop();
        RebuildFilteredEntries();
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

    private void AttachSource(IEnumerable<LogEntry>? source)
    {
        DetachSource();
        if (source is INotifyCollectionChanged observable)
        {
            _observedSource = observable;
            _observedSource.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void DetachSource()
    {
        if (_observedSource is not null)
        {
            _observedSource.CollectionChanged -= OnSourceCollectionChanged;
            _observedSource = null;
        }
    }

    private void DetachTemplateHandlers()
    {
        if (_copyButton is not null)
        {
            _copyButton.Click -= OnCopyClick;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        if (_listBox is not null)
        {
            _listBox.Loaded -= OnListBoxLoaded;
        }

        if (_scrollViewer is not null)
        {
            _scrollViewer.ScrollChanged -= OnScrollChanged;
            _scrollViewer = null;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is not null)
        {
            int addedTotal = 0;
            int addedErrors = 0;
            int addedWarnings = 0;
            bool addedFiltered = false;
            string query = (SearchText ?? string.Empty).Trim();

            foreach (object? raw in e.NewItems)
            {
                if (raw is not LogEntry entry)
                {
                    continue;
                }

                addedTotal++;
                if (entry.Level == LogLevel.Error)
                {
                    addedErrors++;
                }
                else if (entry.Level == LogLevel.Warning)
                {
                    addedWarnings++;
                }

                if (MatchesFilter(entry, MinimumLevel, query))
                {
                    _filteredEntries.Add(entry);
                    addedFiltered = true;
                }
            }

            TotalCount += addedTotal;
            ErrorCount += addedErrors;
            WarningCount += addedWarnings;
            FilteredCount = _filteredEntries.Count;

            if (addedFiltered && AutoScroll && !_userScrolledAway)
            {
                ScrollToBottom();
            }

            return;
        }

        RebuildFilteredEntries();
    }

    private void RebuildFilteredEntries()
    {
        _filteredEntries.Clear();
        int total = 0;
        int errors = 0;
        int warnings = 0;
        string query = (SearchText ?? string.Empty).Trim();
        LogLevel minLevel = MinimumLevel;

        if (ItemsSource is not null)
        {
            foreach (LogEntry entry in ItemsSource)
            {
                total++;
                if (entry.Level == LogLevel.Error)
                {
                    errors++;
                }
                else if (entry.Level == LogLevel.Warning)
                {
                    warnings++;
                }

                if (MatchesFilter(entry, minLevel, query))
                {
                    _filteredEntries.Add(entry);
                }
            }
        }

        TotalCount = total;
        ErrorCount = errors;
        WarningCount = warnings;
        FilteredCount = _filteredEntries.Count;

        if (AutoScroll && !_userScrolledAway)
        {
            ScrollToBottom();
        }
    }

    private static bool MatchesFilter(LogEntry entry, LogLevel minLevel, string query)
    {
        if (entry.Level < minLevel)
        {
            return false;
        }

        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        return entry.Message.Contains(query, StringComparison.OrdinalIgnoreCase)
               || (entry.Source is not null && entry.Source.Contains(query, StringComparison.OrdinalIgnoreCase))
               || entry.LevelTag.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            T? nested = FindDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
