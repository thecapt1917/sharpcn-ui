using System.Windows;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Zero-dependency vector line and area chart supporting single or multiple series,
/// translucent area fills, crosshair hover guide, and interactive tooltips.
/// </summary>
public class LineChart : ChartBase
{
    private readonly List<(double X, string Label, List<(string SeriesName, double Value, Point Pos, Brush Brush)> Values)> _columns = [];
    private readonly Dictionary<(Brush Brush, double Thickness), Pen> _linePenCache = [];
    private Brush? _cachedRingBrush;
    private Pen? _cachedRingPen;
    private int _hoveredColumn = -1;

    /// <summary>Identifies the <see cref="ShowArea"/> dependency property.</summary>
    public static readonly DependencyProperty ShowAreaProperty =
        DependencyProperty.Register(
            nameof(ShowArea),
            typeof(bool),
            typeof(LineChart),
            new FrameworkPropertyMetadata(true, (d, _) => (d as LineChart)?.InvalidateChartSurface()));

    /// <summary>Identifies the <see cref="StrokeThickness"/> dependency property.</summary>
    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(
            nameof(StrokeThickness),
            typeof(double),
            typeof(LineChart),
            new FrameworkPropertyMetadata(2.2, (d, _) => (d as LineChart)?.InvalidateChartSurface()));

    static LineChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(LineChart),
            new FrameworkPropertyMetadata(typeof(LineChart)));
    }

    /// <summary>Gets or sets whether a subtle translucent area fill is drawn under each line (default <c>true</c>).</summary>
    public bool ShowArea
    {
        get => (bool)GetValue(ShowAreaProperty);
        set => SetValue(ShowAreaProperty, value);
    }

    /// <summary>Gets or sets the line stroke thickness in DIPs (default 2.2).</summary>
    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    /// <inheritdoc />
    protected override void RebuildLegend()
    {
        LegendItems.Clear();
        List<ChartSeries> seriesList = ResolveSeries();
        for (int i = 0; i < seriesList.Count; i++)
        {
            string name = string.IsNullOrEmpty(seriesList[i].Name) ? $"Series {i + 1}" : seriesList[i].Name;
            LegendItems.Add(new ChartLegendItem(name, ResolvePaletteBrush(i, seriesList[i].Brush)));
        }
    }

    /// <inheritdoc />
    protected internal override void RenderChart(DrawingContext dc, Size size)
    {
        _columns.Clear();
        List<ChartSeries> seriesList = ResolveSeries();
        if (seriesList.Count == 0)
        {
            return;
        }

        int pointCount = 0;
        double maxVal = 0;
        for (int s = 0; s < seriesList.Count; s++)
        {
            var pts = seriesList[s].Points;
            if (pts.Count > pointCount)
            {
                pointCount = pts.Count;
            }

            for (int p = 0; p < pts.Count; p++)
            {
                if (pts[p].Value > maxVal)
                {
                    maxVal = pts[p].Value;
                }
            }
        }

        if (pointCount == 0)
        {
            return;
        }

        double niceMax = ComputeNiceMax(maxVal);

        const double padLeft = 44;
        const double padRight = 14;
        const double padTop = 12;
        const double padBottom = 26;
        double plotW = Math.Max(10, size.Width - padLeft - padRight);
        double plotH = Math.Max(10, size.Height - padTop - padBottom);
        double bottomY = padTop + plotH;

        Brush labelBrush = ResolveThemeBrush("Sh.Brush.MutedForeground", Colors.Gray);
        Brush bgBrush = ResolveThemeBrush("Sh.Brush.Background", Colors.White);
        Pen gridPen = GetGridPen();

        const int gridSteps = 4;
        for (int i = 0; i <= gridSteps; i++)
        {
            double ratio = (double)i / gridSteps;
            double y = bottomY - (ratio * plotH);
            if (ShowGridLines)
            {
                dc.DrawLine(gridPen, new Point(padLeft, y), new Point(padLeft + plotW, y));
            }

            FormattedText yLabel = CreateText(FormatValue(niceMax * ratio), 10.5, labelBrush);
            dc.DrawText(yLabel, new Point(Math.Max(0, padLeft - yLabel.Width - 6), y - (yLabel.Height / 2)));
        }

        double stepX = pointCount > 1 ? plotW / (pointCount - 1) : 0;
        for (int i = 0; i < pointCount; i++)
        {
            double x = pointCount > 1 ? padLeft + (i * stepX) : padLeft + (plotW / 2);
            string label = i < seriesList[0].Points.Count ? seriesList[0].Points[i].Label : string.Empty;
            _columns.Add((x, label, []));

            if (!string.IsNullOrEmpty(label))
            {
                FormattedText xLabel = CreateText(label, 11, labelBrush);
                double lx = Math.Clamp(x - (xLabel.Width / 2), padLeft, Math.Max(padLeft, padLeft + plotW - xLabel.Width));
                dc.DrawText(xLabel, new Point(lx, bottomY + 6));
            }
        }

        for (int sIdx = 0; sIdx < seriesList.Count; sIdx++)
        {
            ChartSeries series = seriesList[sIdx];
            if (series.Points.Count == 0)
            {
                continue;
            }

            Brush strokeBrush = ResolvePaletteBrush(sIdx, series.Brush);
            var coords = new List<Point>(series.Points.Count);
            for (int i = 0; i < series.Points.Count; i++)
            {
                ChartDataPoint pt = series.Points[i];
                double x = _columns[i].X;
                double y = bottomY - (Math.Max(0, pt.Value) / niceMax * plotH);
                var p = new Point(x, y);
                coords.Add(p);
                _columns[i].Values.Add((series.Name, pt.Value, p, strokeBrush));
            }

            if (ShowArea && coords.Count > 1)
            {
                var areaGeo = new StreamGeometry();
                using (StreamGeometryContext ctx = areaGeo.Open())
                {
                    ctx.BeginFigure(new Point(coords[0].X, bottomY), isFilled: true, isClosed: true);
                    for (int i = 0; i < coords.Count; i++)
                    {
                        ctx.LineTo(coords[i], isStroked: false, isSmoothJoin: true);
                    }

                    ctx.LineTo(new Point(coords[^1].X, bottomY), isStroked: false, isSmoothJoin: false);
                }

                areaGeo.Freeze();
                dc.PushOpacity(0.14);
                dc.DrawGeometry(strokeBrush, null, areaGeo);
                dc.Pop();
            }

            if (coords.Count > 1)
            {
                var lineGeo = new StreamGeometry();
                using (StreamGeometryContext ctx = lineGeo.Open())
                {
                    ctx.BeginFigure(coords[0], isFilled: false, isClosed: false);
                    for (int i = 1; i < coords.Count; i++)
                    {
                        ctx.LineTo(coords[i], isStroked: true, isSmoothJoin: true);
                    }
                }

                lineGeo.Freeze();
                Pen linePen = GetOrCreateLinePen(strokeBrush, StrokeThickness);
                dc.DrawGeometry(null, linePen, lineGeo);
            }
        }

        // Crosshair and active point markers
        if (_hoveredColumn >= 0 && _hoveredColumn < _columns.Count)
        {
            var col = _columns[_hoveredColumn];
            dc.DrawLine(gridPen, new Point(col.X, padTop), new Point(col.X, bottomY));
            Pen ringPen = GetOrCreateRingPen(bgBrush);
            foreach (var v in col.Values)
            {
                dc.DrawEllipse(v.Brush, ringPen, v.Pos, 4.5, 4.5);
            }
        }

        DrawHoverTooltip(dc, size);
    }

    private Pen GetOrCreateLinePen(Brush strokeBrush, double thickness)
    {
        var key = (strokeBrush, thickness);
        if (_linePenCache.TryGetValue(key, out Pen? cached))
        {
            return cached;
        }

        if (_linePenCache.Count >= 32)
        {
            _linePenCache.Clear();
        }

        var pen = new Pen(strokeBrush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        _linePenCache[key] = pen;
        return pen;
    }

    private Pen GetOrCreateRingPen(Brush bgBrush)
    {
        if (!ReferenceEquals(_cachedRingBrush, bgBrush) || _cachedRingPen is null)
        {
            _cachedRingBrush = bgBrush;
            var pen = new Pen(bgBrush, 2);
            pen.Freeze();
            _cachedRingPen = pen;
        }

        return _cachedRingPen;
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseMove(Point position, Size size)
    {
        if (_columns.Count == 0)
        {
            return;
        }

        int nearest = -1;
        double minDist = double.MaxValue;
        for (int i = 0; i < _columns.Count; i++)
        {
            double d = Math.Abs(position.X - _columns[i].X);
            if (d < minDist)
            {
                minDist = d;
                nearest = i;
            }
        }

        if (nearest >= 0 && minDist <= 36)
        {
            _hoveredColumn = nearest;
            var col = _columns[nearest];
            string detail = string.Join(" · ", col.Values.Select(v =>
                string.IsNullOrEmpty(v.SeriesName) ? FormatValue(v.Value) : $"{v.SeriesName}: {FormatValue(v.Value)}"));
            SetHoverState(true, col.Label, detail, position);
        }
        else
        {
            _hoveredColumn = -1;
            SetHoverState(false, null, null, default);
        }
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseLeave()
    {
        _hoveredColumn = -1;
        base.HandleSurfaceMouseLeave();
    }

    private List<ChartSeries> ResolveSeries()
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
}
