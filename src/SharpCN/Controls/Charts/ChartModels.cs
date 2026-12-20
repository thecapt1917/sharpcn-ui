using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// Represents a single labeled numeric data point in a SharpCN chart.
/// </summary>
public sealed class ChartDataPoint
{
    /// <summary>Initializes a new <see cref="ChartDataPoint"/>.</summary>
    public ChartDataPoint() { }

    /// <summary>Initializes a new <see cref="ChartDataPoint"/> with label, value, and optional brush.</summary>
    public ChartDataPoint(string label, double value, Brush? brush = null)
    {
        Label = label;
        Value = value;
        Brush = brush;
    }

    /// <summary>Gets or sets the category or X-axis label.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Gets or sets the numeric value.</summary>
    public double Value { get; set; }

    /// <summary>Gets or sets an optional custom brush overriding the theme chart palette.</summary>
    public Brush? Brush { get; set; }
}

/// <summary>
/// Represents a named data series rendered in <see cref="BarChart"/> or <see cref="LineChart"/>.
/// </summary>
public sealed class ChartSeries
{
    /// <summary>Initializes a new <see cref="ChartSeries"/>.</summary>
    public ChartSeries() { }

    /// <summary>Initializes a new <see cref="ChartSeries"/> with a name, points, and optional brush.</summary>
    public ChartSeries(string name, IEnumerable<ChartDataPoint> points, Brush? brush = null)
    {
        Name = name;
        Brush = brush;
        foreach (ChartDataPoint pt in points)
        {
            Points.Add(pt);
        }
    }

    /// <summary>Gets or sets the series display name shown in legends and tooltips.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets an optional custom brush overriding the theme chart palette.</summary>
    public Brush? Brush { get; set; }

    /// <summary>Gets the collection of data points belonging to this series.</summary>
    public ObservableCollection<ChartDataPoint> Points { get; } = [];
}

/// <summary>
/// Legend entry model generated automatically by <see cref="ChartBase"/>.
/// </summary>
public sealed class ChartLegendItem(string label, Brush brush)
{
    /// <summary>Gets the legend label.</summary>
    public string Label { get; } = label;

    /// <summary>Gets the swatch brush.</summary>
    public Brush Brush { get; } = brush;
}

/// <summary>
/// Shared abstract base class for zero-dependency vector WPF charts (<see cref="BarChart"/>,
/// <see cref="LineChart"/>, <see cref="DonutChart"/>) with automatic theme-token palette resolution
/// and interactive hover tooltips.
/// </summary>
public abstract class ChartBase : Control
{
    private static readonly string[] ChartBrushKeys =
    [
        "Sh.Brush.Chart1",
        "Sh.Brush.Chart2",
        "Sh.Brush.Chart3",
        "Sh.Brush.Chart4",
        "Sh.Brush.Chart5"
    ];

    private static readonly Brush[] FallbackBrushes =
    [
        FreezeBrush(Color.FromRgb(0xF5, 0x49, 0x00)),
        FreezeBrush(Color.FromRgb(0x00, 0x96, 0x89)),
        FreezeBrush(Color.FromRgb(0x10, 0x4E, 0x64)),
        FreezeBrush(Color.FromRgb(0xFF, 0xB9, 0x00)),
        FreezeBrush(Color.FromRgb(0xFE, 0x9A, 0x00))
    ];

    private readonly ObservableCollection<ChartLegendItem> _legendItems = [];
    private readonly List<INotifyCollectionChanged> _observedPointCollections = [];
    private INotifyCollectionChanged? _observedPoints;
    private INotifyCollectionChanged? _observedSeries;
    private UIElement? _surfaceElement;
    private Pen? _cachedGridPen;
    private Pen? _cachedTooltipBorderPen;
    private Typeface? _cachedNormalTypeface;
    private Typeface? _cachedSemiBoldTypeface;
    private Typeface? _cachedBoldTypeface;
    private FontFamily? _cachedFontFamily;

    /// <summary>Identifies the <see cref="Points"/> dependency property.</summary>
    public static readonly DependencyProperty PointsProperty =
        DependencyProperty.Register(
            nameof(Points),
            typeof(IEnumerable<ChartDataPoint>),
            typeof(ChartBase),
            new FrameworkPropertyMetadata(null, OnDataSourceChanged));

    /// <summary>Identifies the <see cref="Series"/> dependency property.</summary>
    public static readonly DependencyProperty SeriesProperty =
        DependencyProperty.Register(
            nameof(Series),
            typeof(IEnumerable<ChartSeries>),
            typeof(ChartBase),
            new FrameworkPropertyMetadata(null, OnDataSourceChanged));

    /// <summary>Identifies the <see cref="ShowGridLines"/> dependency property.</summary>
    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(
            nameof(ShowGridLines),
            typeof(bool),
            typeof(ChartBase),
            new FrameworkPropertyMetadata(true, OnVisualPropertyChanged));

    /// <summary>Identifies the <see cref="ShowLegend"/> dependency property.</summary>
    public static readonly DependencyProperty ShowLegendProperty =
        DependencyProperty.Register(
            nameof(ShowLegend),
            typeof(bool),
            typeof(ChartBase),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowTooltip"/> dependency property.</summary>
    public static readonly DependencyProperty ShowTooltipProperty =
        DependencyProperty.Register(
            nameof(ShowTooltip),
            typeof(bool),
            typeof(ChartBase),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ValueFormat"/> dependency property.</summary>
    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(
            nameof(ValueFormat),
            typeof(string),
            typeof(ChartBase),
            new FrameworkPropertyMetadata("N0", OnVisualPropertyChanged));

    /// <summary>Initializes a new instance of <see cref="ChartBase"/>.</summary>
    protected ChartBase()
    {
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Loaded += OnChartLoaded;
        Unloaded += OnChartUnloaded;
    }

    /// <summary>Gets or sets a single-series sequence of <see cref="ChartDataPoint"/> items.</summary>
    public IEnumerable<ChartDataPoint>? Points
    {
        get => (IEnumerable<ChartDataPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Gets or sets a multi-series sequence of <see cref="ChartSeries"/> items.</summary>
    public IEnumerable<ChartSeries>? Series
    {
        get => (IEnumerable<ChartSeries>?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    /// <summary>Gets or sets whether subtle horizontal grid lines are drawn.</summary>
    public bool ShowGridLines
    {
        get => (bool)GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    /// <summary>Gets or sets whether the color legend is displayed.</summary>
    public bool ShowLegend
    {
        get => (bool)GetValue(ShowLegendProperty);
        set => SetValue(ShowLegendProperty, value);
    }

    /// <summary>Gets or sets whether interactive hover tooltips are enabled.</summary>
    public bool ShowTooltip
    {
        get => (bool)GetValue(ShowTooltipProperty);
        set => SetValue(ShowTooltipProperty, value);
    }

    /// <summary>Gets or sets the .NET numeric format string used for axis labels and tooltips (default <c>"N0"</c>).</summary>
    public string ValueFormat
    {
        get => (string)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>Gets the legend items computed from the current data and active theme palette.</summary>
    public ObservableCollection<ChartLegendItem> LegendItems => _legendItems;

    /// <summary>Gets the active hover tooltip title, if any.</summary>
    protected internal string? HoverTitle { get; private set; }

    /// <summary>Gets the active hover tooltip detail text, if any.</summary>
    protected internal string? HoverDetail { get; private set; }

    /// <summary>Gets the active hover anchor point inside the chart surface.</summary>
    protected internal Point HoverPoint { get; private set; }

    /// <summary>Gets whether a hover tooltip is currently active.</summary>
    protected internal bool IsHoverVisible { get; private set; }

    /// <summary>Resolves the active series list from <see cref="Series"/> or a single-series <see cref="Points"/>.</summary>
    protected List<ChartSeries> ResolveSeries()
    {
        if (Series is not null)
        {
            return Series.ToList();
        }

        if (Points is not null)
        {
            return [new ChartSeries(string.Empty, Points)];
        }

        return [];
    }

    /// <summary>Resolves a series brush from the active theme (<c>Sh.Brush.Chart1..5</c>) with fallback.</summary>
    protected Brush ResolvePaletteBrush(int index, Brush? customBrush = null)
    {
        if (customBrush is not null)
        {
            return customBrush;
        }

        int slot = ((index % ChartBrushKeys.Length) + ChartBrushKeys.Length) % ChartBrushKeys.Length;
        if (TryFindResource(ChartBrushKeys[slot]) is Brush themeBrush)
        {
            return themeBrush;
        }

        return FallbackBrushes[slot];
    }

    /// <summary>Resolves a theme brush by resource key with a safe frozen fallback.</summary>
    protected Brush ResolveThemeBrush(string key, Color fallbackColor)
        => TryFindResource(key) is Brush b ? b : FreezeBrush(fallbackColor);

    /// <summary>Formats a numeric value using <see cref="ValueFormat"/>.</summary>
    protected string FormatValue(double value)
    {
        try
        {
            return value.ToString(string.IsNullOrWhiteSpace(ValueFormat) ? "N0" : ValueFormat, CultureInfo.CurrentCulture);
        }
        catch
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>Computes a clean, human-readable axis upper bound for a given maximum value.</summary>
    protected static double ComputeNiceMax(double rawMax)
    {
        if (rawMax <= 0 || double.IsNaN(rawMax) || double.IsInfinity(rawMax))
        {
            return 10;
        }

        double exp = Math.Floor(Math.Log10(rawMax));
        double fraction = rawMax / Math.Pow(10, exp);
        double niceFraction = fraction switch
        {
            <= 1.0 => 1.0,
            <= 2.0 => 2.0,
            <= 5.0 => 5.0,
            _ => 10.0
        };
        return niceFraction * Math.Pow(10, exp);
    }

    /// <summary>Gets a cached frozen dashed grid pen synchronized with the active theme.</summary>
    protected Pen GetGridPen()
    {
        if (_cachedGridPen is null)
        {
            var pen = new Pen(ResolveThemeBrush("Sh.Brush.Border", Colors.LightGray), 1) { DashStyle = DashStyles.Dash };
            pen.Freeze();
            _cachedGridPen = pen;
        }

        return _cachedGridPen;
    }

    /// <summary>Builds a <see cref="FormattedText"/> instance aware of current DPI using cached <see cref="Typeface"/> instances.</summary>
    protected FormattedText CreateText(string text, double fontSize, Brush foreground, FontWeight? weight = null)
    {
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FontFamily family = FontFamily ?? SystemFonts.MessageFontFamily;
        if (!ReferenceEquals(family, _cachedFontFamily))
        {
            _cachedFontFamily = family;
            _cachedNormalTypeface = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            _cachedSemiBoldTypeface = new Typeface(family, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            _cachedBoldTypeface = new Typeface(family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        }

        Typeface typeface = weight == FontWeights.Bold
            ? _cachedBoldTypeface!
            : weight == FontWeights.SemiBold
                ? _cachedSemiBoldTypeface!
                : _cachedNormalTypeface!;

        return new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            foreground,
            ppd);
    }

    /// <summary>Updates hover state and triggers redraw.</summary>
    protected void SetHoverState(bool visible, string? title, string? detail, Point anchor)
    {
        bool changed = IsHoverVisible != visible
            || HoverTitle != title
            || HoverDetail != detail
            || (visible && (Math.Abs(HoverPoint.X - anchor.X) > 1.5 || Math.Abs(HoverPoint.Y - anchor.Y) > 1.5));

        IsHoverVisible = visible;
        HoverTitle = title;
        HoverDetail = detail;
        HoverPoint = anchor;

        if (changed)
        {
            InvalidateChartSurface();
        }
    }

    /// <summary>Draws the floating hover tooltip directly inside the chart <see cref="DrawingContext"/>.</summary>
    protected void DrawHoverTooltip(DrawingContext dc, Size surfaceSize)
    {
        if (!ShowTooltip || !IsHoverVisible || string.IsNullOrEmpty(HoverTitle))
        {
            return;
        }

        Brush bg = ResolveThemeBrush("Sh.Brush.Popover", Colors.White);
        Brush fg = ResolveThemeBrush("Sh.Brush.PopoverForeground", Colors.Black);
        Brush muted = ResolveThemeBrush("Sh.Brush.MutedForeground", Colors.Gray);
        Brush border = ResolveThemeBrush("Sh.Brush.Border", Colors.LightGray);

        FormattedText titleText = CreateText(HoverTitle, 11.5, fg, FontWeights.SemiBold);
        FormattedText? detailText = string.IsNullOrEmpty(HoverDetail) ? null : CreateText(HoverDetail, 11, muted);

        const double padX = 10;
        const double padY = 6;
        double contentW = Math.Max(titleText.Width, detailText?.Width ?? 0);
        double contentH = titleText.Height + (detailText is not null ? detailText.Height + 2 : 0);
        double boxW = contentW + (padX * 2);
        double boxH = contentH + (padY * 2);

        double x = HoverPoint.X + 12;
        if (x + boxW > surfaceSize.Width - 4)
        {
            x = Math.Max(4, HoverPoint.X - boxW - 12);
        }

        double y = Math.Clamp(HoverPoint.Y - (boxH / 2), 4, Math.Max(4, surfaceSize.Height - boxH - 4));

        if (_cachedTooltipBorderPen is null)
        {
            var pen = new Pen(border, 1);
            pen.Freeze();
            _cachedTooltipBorderPen = pen;
        }

        dc.DrawRoundedRectangle(bg, _cachedTooltipBorderPen, new Rect(x, y, boxW, boxH), 6, 6);
        dc.DrawText(titleText, new Point(x + padX, y + padY));
        if (detailText is not null)
        {
            dc.DrawText(detailText, new Point(x + padX, y + padY + titleText.Height + 2));
        }
    }

    /// <summary>Rebuilds <see cref="LegendItems"/> for the current data and theme.</summary>
    protected abstract void RebuildLegend();

    /// <summary>Renders the chart geometry onto the inner drawing surface.</summary>
    protected internal abstract void RenderChart(DrawingContext dc, Size size);

    /// <summary>Handles pointer movement over the chart surface for hover hit-testing.</summary>
    protected internal abstract void HandleSurfaceMouseMove(Point position, Size size);

    /// <summary>Handles pointer exit from the chart surface.</summary>
    protected internal virtual void HandleSurfaceMouseLeave()
    {
        SetHoverState(false, null, null, default);
    }

    /// <summary>Triggers a visual refresh of the inner chart drawing surface.</summary>
    protected void InvalidateChartSurface()
    {
        (_surfaceElement ??= GetTemplateChild("PART_Surface") as UIElement)?.InvalidateVisual();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _surfaceElement = GetTemplateChild("PART_Surface") as UIElement;
        RebuildLegend();
        InvalidateChartSurface();
    }

    private void OnChartLoaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;
        AttachCollections();
        RebuildLegend();
        InvalidateChartSurface();
    }

    private void OnChartUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        DetachCollections();
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        _cachedGridPen = null;
        _cachedTooltipBorderPen = null;
        RebuildLegend();
        InvalidateChartSurface();
    }

    private static void OnDataSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChartBase chart)
        {
            chart.AttachCollections();
            chart.RebuildLegend();
            chart.InvalidateChartSurface();
        }
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChartBase chart)
        {
            chart.InvalidateChartSurface();
        }
    }

    private void AttachCollections()
    {
        DetachCollections();
        if (Points is INotifyCollectionChanged pObs)
        {
            _observedPoints = pObs;
            _observedPoints.CollectionChanged += OnCollectionChanged;
        }

        if (Series is INotifyCollectionChanged sObs)
        {
            _observedSeries = sObs;
            _observedSeries.CollectionChanged += OnCollectionChanged;
        }

        // Also observe each series' Points collection so live point edits trigger a redraw/legend rebuild.
        if (Series is not null)
        {
            foreach (ChartSeries chartSeries in Series)
            {
                if (chartSeries?.Points is INotifyCollectionChanged seriesPoints && !_observedPointCollections.Contains(seriesPoints))
                {
                    _observedPointCollections.Add(seriesPoints);
                    seriesPoints.CollectionChanged += OnCollectionChanged;
                }
            }
        }
    }

    private void DetachCollections()
    {
        if (_observedPoints is not null)
        {
            _observedPoints.CollectionChanged -= OnCollectionChanged;
            _observedPoints = null;
        }

        if (_observedSeries is not null)
        {
            _observedSeries.CollectionChanged -= OnCollectionChanged;
            _observedSeries = null;
        }

        foreach (INotifyCollectionChanged observed in _observedPointCollections)
        {
            observed.CollectionChanged -= OnCollectionChanged;
        }

        _observedPointCollections.Clear();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, _observedSeries))
        {
            // Series list changed: reconcile per-series Points subscriptions (add new, drop removed).
            AttachCollections();
        }

        RebuildLegend();
        InvalidateChartSurface();
    }

    private static SolidColorBrush FreezeBrush(Color color)
    {
        var b = new SolidColorBrush(color);
        b.Freeze();
        return b;
    }
}

/// <summary>
/// Internal lightweight <see cref="FrameworkElement"/> host that delegates vector rendering and hit-testing
/// to its owning <see cref="ChartBase"/>.
/// </summary>
public sealed class ChartSurface : FrameworkElement
{
    private ChartBase? _owner;

    /// <summary>Initializes a new instance of <see cref="ChartSurface"/>.</summary>
    public ChartSurface()
    {
        ClipToBounds = true;
        Loaded += (_, _) => _owner = FindOwner();
        MouseMove += OnSurfaceMouseMove;
        MouseLeave += OnSurfaceMouseLeave;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        _owner ??= FindOwner();
        if (_owner is null || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        // Transparent hit-test fill so MouseMove fires everywhere inside the chart area.
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        _owner.RenderChart(drawingContext, new Size(ActualWidth, ActualHeight));
    }

    private void OnSurfaceMouseMove(object sender, MouseEventArgs e)
    {
        _owner ??= FindOwner();
        if (_owner is null || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        _owner.HandleSurfaceMouseMove(e.GetPosition(this), new Size(ActualWidth, ActualHeight));
    }

    private void OnSurfaceMouseLeave(object sender, MouseEventArgs e)
    {
        _owner?.HandleSurfaceMouseLeave();
    }

    private ChartBase? FindOwner()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is ChartBase chart)
            {
                return chart;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
