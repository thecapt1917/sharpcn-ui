using System.Windows;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Zero-dependency vector donut or pie chart using frozen <see cref="StreamGeometry"/> arcs,
/// optional center total label, hover slice highlight, and interactive tooltips.
/// </summary>
public class DonutChart : ChartBase
{
    private readonly List<(double StartAngle, double EndAngle, string Label, double Value, double Percent)> _slices = [];
    private readonly List<ChartDataPoint> _positivePoints = [];
    private Brush? _cachedSepBrush;
    private Pen? _cachedSepPen;
    private Point _center;
    private double _outerRadius;
    private double _innerRadius;
    private int _hoveredSlice = -1;

    /// <summary>Identifies the <see cref="InnerRadiusRatio"/> dependency property.</summary>
    public static readonly DependencyProperty InnerRadiusRatioProperty =
        DependencyProperty.Register(
            nameof(InnerRadiusRatio),
            typeof(double),
            typeof(DonutChart),
            new FrameworkPropertyMetadata(0.62, (d, _) => (d as DonutChart)?.InvalidateChartSurface()));

    /// <summary>Identifies the <see cref="CenterLabel"/> dependency property.</summary>
    public static readonly DependencyProperty CenterLabelProperty =
        DependencyProperty.Register(
            nameof(CenterLabel),
            typeof(string),
            typeof(DonutChart),
            new FrameworkPropertyMetadata("Total", (d, _) => (d as DonutChart)?.InvalidateChartSurface()));

    static DonutChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DonutChart),
            new FrameworkPropertyMetadata(typeof(DonutChart)));
    }

    /// <summary>Gets or sets the inner cutout radius ratio (<c>0.0</c> = full pie, <c>0.62</c> = donut).</summary>
    public double InnerRadiusRatio
    {
        get => (double)GetValue(InnerRadiusRatioProperty);
        set => SetValue(InnerRadiusRatioProperty, value);
    }

    /// <summary>Gets or sets the caption displayed below the total inside the donut hole.</summary>
    public string? CenterLabel
    {
        get => (string?)GetValue(CenterLabelProperty);
        set => SetValue(CenterLabelProperty, value);
    }

    /// <inheritdoc />
    protected override void RebuildLegend()
    {
        LegendItems.Clear();
        if (Points is null)
        {
            return;
        }

        int idx = 0;
        foreach (ChartDataPoint pt in Points)
        {
            LegendItems.Add(new ChartLegendItem(pt.Label, ResolvePaletteBrush(idx++, pt.Brush)));
        }
    }

    /// <inheritdoc />
    protected internal override void RenderChart(DrawingContext dc, Size size)
    {
        _slices.Clear();
        _positivePoints.Clear();
        if (Points is null)
        {
            return;
        }

        double total = 0;
        foreach (ChartDataPoint pt in Points)
        {
            if (pt.Value > 0)
            {
                _positivePoints.Add(pt);
                total += pt.Value;
            }
        }

        if (_positivePoints.Count == 0 || total <= 0)
        {
            return;
        }

        _center = new Point(size.Width / 2, size.Height / 2);
        _outerRadius = Math.Max(12, (Math.Min(size.Width, size.Height) / 2) - 10);
        double clampedRatio = Math.Clamp(InnerRadiusRatio, 0.0, 0.85);
        _innerRadius = _outerRadius * clampedRatio;

        Brush sepBrush = ResolveThemeBrush("Sh.Brush.Card", Colors.White);
        if (!ReferenceEquals(_cachedSepBrush, sepBrush) || _cachedSepPen is null)
        {
            _cachedSepBrush = sepBrush;
            var pen = new Pen(sepBrush, 2);
            pen.Freeze();
            _cachedSepPen = pen;
        }

        Pen sepPen = _cachedSepPen;

        double currentAngle = -90.0;
        for (int i = 0; i < _positivePoints.Count; i++)
        {
            ChartDataPoint pt = _positivePoints[i];
            double sweep = (pt.Value / total) * 360.0;
            double endAngle = currentAngle + sweep;
            double pct = (pt.Value / total) * 100.0;
            _slices.Add((currentAngle, endAngle, pt.Label, pt.Value, pct));

            Brush fill = ResolvePaletteBrush(i, pt.Brush);
            double rOut = i == _hoveredSlice ? _outerRadius + 4 : _outerRadius;
            Geometry sliceGeo = CreateArcSliceGeometry(_center, rOut, _innerRadius, currentAngle, sweep);

            if (_hoveredSlice >= 0 && _hoveredSlice != i)
            {
                dc.PushOpacity(0.55);
                dc.DrawGeometry(fill, sepPen, sliceGeo);
                dc.Pop();
            }
            else
            {
                dc.DrawGeometry(fill, sepPen, sliceGeo);
            }

            currentAngle = endAngle;
        }

        if (_innerRadius >= 24)
        {
            Brush fg = ResolveThemeBrush("Sh.Brush.Foreground", Colors.Black);
            Brush muted = ResolveThemeBrush("Sh.Brush.MutedForeground", Colors.Gray);
            FormattedText totalText = CreateText(FormatValue(total), 18, fg, FontWeights.Bold);
            FormattedText? subText = string.IsNullOrEmpty(CenterLabel) ? null : CreateText(CenterLabel, 11, muted);

            double totalH = totalText.Height + (subText?.Height ?? 0);
            double startY = _center.Y - (totalH / 2);
            dc.DrawText(totalText, new Point(_center.X - (totalText.Width / 2), startY));
            if (subText is not null)
            {
                dc.DrawText(subText, new Point(_center.X - (subText.Width / 2), startY + totalText.Height));
            }
        }

        DrawHoverTooltip(dc, size);
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseMove(Point position, Size size)
    {
        double dx = position.X - _center.X;
        double dy = position.Y - _center.Y;
        double dist = Math.Sqrt((dx * dx) + (dy * dy));

        int found = -1;
        if (dist >= _innerRadius && dist <= _outerRadius + 4)
        {
            double angle = Math.Atan2(dy, dx) * (180.0 / Math.PI);
            if (angle < -90.0)
            {
                angle += 360.0;
            }

            for (int i = 0; i < _slices.Count; i++)
            {
                if (angle >= _slices[i].StartAngle && angle <= _slices[i].EndAngle)
                {
                    found = i;
                    break;
                }
            }
        }

        _hoveredSlice = found;
        if (found >= 0)
        {
            var s = _slices[found];
            SetHoverState(true, s.Label, $"{FormatValue(s.Value)} ({s.Percent:0.#}%)", position);
        }
        else
        {
            SetHoverState(false, null, null, default);
        }
    }

    /// <inheritdoc />
    protected internal override void HandleSurfaceMouseLeave()
    {
        _hoveredSlice = -1;
        base.HandleSurfaceMouseLeave();
    }

    private static StreamGeometry CreateArcSliceGeometry(Point center, double outerR, double innerR, double startDeg, double sweepDeg)
    {
        // Guard full 360-degree single-slice circles so ArcTo does not collapse start == end.
        double effectiveSweep = Math.Min(sweepDeg, 359.95);
        double startRad = startDeg * (Math.PI / 180.0);
        double endRad = (startDeg + effectiveSweep) * (Math.PI / 180.0);
        bool isLargeArc = effectiveSweep > 180.0;

        Point outerStart = new(center.X + (outerR * Math.Cos(startRad)), center.Y + (outerR * Math.Sin(startRad)));
        Point outerEnd = new(center.X + (outerR * Math.Cos(endRad)), center.Y + (outerR * Math.Sin(endRad)));

        var geo = new StreamGeometry();
        using (StreamGeometryContext ctx = geo.Open())
        {
            if (innerR <= 0.5)
            {
                ctx.BeginFigure(center, isFilled: true, isClosed: true);
                ctx.LineTo(outerStart, isStroked: true, isSmoothJoin: false);
                ctx.ArcTo(outerEnd, new Size(outerR, outerR), 0, isLargeArc, SweepDirection.Clockwise, true, false);
            }
            else
            {
                Point innerStart = new(center.X + (innerR * Math.Cos(startRad)), center.Y + (innerR * Math.Sin(startRad)));
                Point innerEnd = new(center.X + (innerR * Math.Cos(endRad)), center.Y + (innerR * Math.Sin(endRad)));

                ctx.BeginFigure(outerStart, isFilled: true, isClosed: true);
                ctx.ArcTo(outerEnd, new Size(outerR, outerR), 0, isLargeArc, SweepDirection.Clockwise, true, false);
                ctx.LineTo(innerEnd, isStroked: true, isSmoothJoin: false);
                ctx.ArcTo(innerStart, new Size(innerR, innerR), 0, isLargeArc, SweepDirection.Counterclockwise, true, false);
            }
        }

        geo.Freeze();
        return geo;
    }
}
