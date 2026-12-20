using System.Windows;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Zero-dependency vertical bar chart supporting single-series (<see cref="ChartBase.Points"/>)
/// or grouped multi-series (<see cref="ChartBase.Series"/>) datasets with rounded bar tops and hover tooltips.
/// </summary>
public class BarChart : ChartBase
{
    private readonly List<(Rect Bounds, string Label, string SeriesName, double Value)> _hitBars = [];
    private int _hoveredIndex = -1;

    /// <summary>Identifies the <see cref="BarCornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty BarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(BarCornerRadius),
            typeof(double),
            typeof(BarChart),
            new FrameworkPropertyMetadata(5.0, (d, _) => (d as BarChart)?.InvalidateChartSurface()));

    static BarChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BarChart),
            new FrameworkPropertyMetadata(typeof(BarChart)));
    }

    /// <summary>Gets or sets the top corner radius of each bar in DIPs (default 5).</summary>
    public double BarCornerRadius
    {
        get => (double)GetValue(BarCornerRadiusProperty);
        set => SetValue(BarCornerRadiusProperty, value);
    }

    /// <inheritdoc />
    protected override void RebuildLegend()
    {
        LegendItems.Clear();
        List<ChartSeries> seriesList = ResolveSeries();
        if (seriesList.Count <= 1 && Points is not null)
        {
            int idx = 0;
            foreach (ChartDataPoint pt in Points)
            {
                LegendItems.Add(new ChartLegendItem(pt.Label, ResolvePaletteBrush(idx++, pt.Brush)));
            }

            return;
        }

        for (int i = 0; i < seriesList.Count; i++)
        {
            LegendItems.Add(new ChartLegendItem(seriesList[i].Name, ResolvePaletteBrush(i, seriesList[i].Brush)));
        }
    }

    /// <inheritdoc />
    protected internal override void RenderChart(DrawingContext dc, Size size)
    {
        _hitBars.Clear();
        List<ChartSeries> seriesList = ResolveSeries();
        if (seriesList.Count == 0)
        {
            return;
        }

        int categoryCount = 0;
        double maxVal = 0;
        for (int s = 0; s < seriesList.Count; s++)
        {
            var pts = seriesList[s].Points;
            if (pts.Count > categoryCount)
            {
                categoryCount = pts.Count;
            }

            for (int p = 0; p < pts.Count; p++)
            {
                if (pts[p].Value > maxVal)
                {
                    maxVal = pts[p].Value;
                }
            }
        }

        if (categoryCount == 0)
        {
            return;
        }

        double niceMax = ComputeNiceMax(maxVal);

        const double padLeft = 44;
        const double padRight = 12;
        const double padTop = 12;
        const double padBottom = 26;
        double plotW = Math.Max(10, size.Width - padLeft - padRight);
        double plotH = Math.Max(10, size.Height - padTop - padBottom);

        Brush labelBrush = ResolveThemeBrush("Sh.Brush.MutedForeground", Colors.Gray);
        Pen gridPen = GetGridPen();

        const int gridSteps = 4;
        for (int i = 0; i <= gridSteps; i++)
        {
            double ratio = (double)i / gridSteps;
            double y = padTop + plotH - (ratio * plotH);
            if (ShowGridLines)
            {
                dc.DrawLine(gridPen, new Point(padLeft, y), new Point(padLeft + plotW, y));
            }

            FormattedText yLabel = CreateText(FormatValue(niceMax * ratio), 10.5, labelBrush);
            dc.DrawText(yLabel, new Point(Math.Max(0, padLeft - yLabel.Width - 6), y - (yLabel.Height / 2)));
        }

        double groupSlotW = plotW / categoryCount;
        double groupPad = Math.Min(16, groupSlotW * 0.22);
        double usableGroupW = Math.Max(4, groupSlotW - groupPad);
        double innerGap = seriesList.Count > 1 ? 4 : 0;
        double barW = Math.Max(3, (usableGroupW - (innerGap * (seriesList.Count - 1))) / seriesList.Count);
        double radius = Math.Min(BarCornerRadius, barW / 2);

        bool singleSeriesColorful = seriesList.Count == 1 && Points is not null;

        for (int c = 0; c < categoryCount; c++)
        {
            double groupX = padLeft + (c * groupSlotW) + (groupPad / 2);
            string categoryLabel = c < seriesList[0].Points.Count ? seriesList[0].Points[c].Label : string.Empty;

            for (int sIdx = 0; sIdx < seriesList.Count; sIdx++)
            {
                ChartSeries series = seriesList[sIdx];
                if (c >= series.Points.Count)
                {
                    continue;
                }

                ChartDataPoint pt = series.Points[c];
                double val = Math.Max(0, pt.Value);
                double barH = (val / niceMax) * plotH;
                double x = groupX + (sIdx * (barW + innerGap));
                double y = padTop + plotH - barH;
                var rect = new Rect(x, y, barW, barH);

                int hitIndex = _hitBars.Count;
                _hitBars.Add((rect, pt.Label, series.Name, pt.Value));

                Brush fill = singleSeriesColorful
                    ? ResolvePaletteBrush(c, pt.Brush)
                    : ResolvePaletteBrush(sIdx, series.Brush ?? pt.Brush);

                if (_hoveredIndex >= 0 && _hoveredIndex != hitIndex)
                {
                    dc.PushOpacity(0.55);
                    DrawTopRoundedBar(dc, fill, rect, radius);
                    dc.Pop();
                }
                else
                {
                    DrawTopRoundedBar(dc, fill, rect, radius);
                }
            }

            if (!string.IsNullOrEmpty(categoryLabel))
            {
                FormattedText xLabel = CreateText(categoryLabel, 11, labelBrush);
                double labelX = padLeft + (c * groupSlotW) + ((groupSlotW - xLabel.Width) / 2);
                dc.DrawText(xLabel, new Point(labelX, padTop + plotH + 6));
            }
        }

        DrawHoverTooltip(dc, size);
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseMove(Point position, Size size)
    {
        int found = -1;
        for (int i = 0; i < _hitBars.Count; i++)
        {
            if (_hitBars[i].Bounds.Contains(position))
            {
                found = i;
                break;
            }
        }

        if (found != _hoveredIndex)
        {
            _hoveredIndex = found;
        }

        if (found >= 0)
        {
            var bar = _hitBars[found];
            string detail = string.IsNullOrEmpty(bar.SeriesName)
                ? FormatValue(bar.Value)
                : $"{bar.SeriesName}: {FormatValue(bar.Value)}";
            SetHoverState(true, bar.Label, detail, position);
        }
        else
        {
            SetHoverState(false, null, null, default);
        }
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseLeave()
    {
        _hoveredIndex = -1;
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

    private static void DrawTopRoundedBar(DrawingContext dc, Brush brush, Rect rect, double radius)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        double r = Math.Min(radius, Math.Min(rect.Width / 2, rect.Height));
        if (r <= 0.5)
        {
            dc.DrawRectangle(brush, null, rect);
            return;
        }

        var geo = new StreamGeometry();
        using (StreamGeometryContext ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(rect.Left, rect.Bottom), isFilled: true, isClosed: true);
            ctx.LineTo(new Point(rect.Left, rect.Top + r), isStroked: false, isSmoothJoin: false);
            ctx.ArcTo(new Point(rect.Left + r, rect.Top), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
            ctx.LineTo(new Point(rect.Right - r, rect.Top), isStroked: false, isSmoothJoin: false);
            ctx.ArcTo(new Point(rect.Right, rect.Top + r), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
            ctx.LineTo(new Point(rect.Right, rect.Bottom), isStroked: false, isSmoothJoin: false);
        }

        geo.Freeze();
        dc.DrawGeometry(brush, null, geo);
    }
}
