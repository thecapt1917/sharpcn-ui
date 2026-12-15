using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled slider supporting both single-value and dual-thumb range selection.
/// </summary>
[TemplatePart(Name = PartRangeTrack, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartRangeFill, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartStartThumb, Type = typeof(Thumb))]
[TemplatePart(Name = PartEndThumb, Type = typeof(Thumb))]
public class Slider : System.Windows.Controls.Slider
{
    private const string PartRangeTrack = "PART_RangeTrack";
    private const string PartRangeFill = "PART_RangeFill";
    private const string PartStartThumb = "PART_StartThumb";
    private const string PartEndThumb = "PART_EndThumb";

    private FrameworkElement? _rangeTrack;
    private FrameworkElement? _rangeFill;
    private Thumb? _startThumb;
    private Thumb? _endThumb;
    private bool _isUpdatingRange;

    /// <summary>Identifies the <see cref="IsRange"/> dependency property.</summary>
    public static readonly DependencyProperty IsRangeProperty =
        DependencyProperty.Register(
            nameof(IsRange),
            typeof(bool),
            typeof(Slider),
            new FrameworkPropertyMetadata(false, OnRangePropertyChanged));

    /// <summary>Identifies the <see cref="RangeStart"/> dependency property.</summary>
    public static readonly DependencyProperty RangeStartProperty =
        DependencyProperty.Register(
            nameof(RangeStart),
            typeof(double),
            typeof(Slider),
            new FrameworkPropertyMetadata(
                25.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnRangePropertyChanged));

    /// <summary>Identifies the <see cref="RangeEnd"/> dependency property.</summary>
    public static readonly DependencyProperty RangeEndProperty =
        DependencyProperty.Register(
            nameof(RangeEnd),
            typeof(double),
            typeof(Slider),
            new FrameworkPropertyMetadata(
                75.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnRangePropertyChanged));

    /// <summary>Identifies the <see cref="RangeChanged"/> routed event.</summary>
    public static readonly RoutedEvent RangeChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(RangeChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(Slider));

    static Slider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Slider),
            new FrameworkPropertyMetadata(typeof(Slider)));
        MaximumProperty.OverrideMetadata(
            typeof(Slider),
            new FrameworkPropertyMetadata(100.0, OnRangePropertyChanged));
        MinimumProperty.OverrideMetadata(
            typeof(Slider),
            new FrameworkPropertyMetadata(0.0, OnRangePropertyChanged));
    }

    /// <summary>Occurs when <see cref="RangeStart"/> or <see cref="RangeEnd"/> changes in range mode.</summary>
    public event RoutedEventHandler RangeChanged
    {
        add => AddHandler(RangeChangedEvent, value);
        remove => RemoveHandler(RangeChangedEvent, value);
    }

    /// <summary>Gets or sets whether the slider displays two thumbs for range selection.</summary>
    public bool IsRange
    {
        get => (bool)GetValue(IsRangeProperty);
        set => SetValue(IsRangeProperty, value);
    }

    /// <summary>Gets or sets the lower bound value when <see cref="IsRange"/> is true.</summary>
    public double RangeStart
    {
        get => (double)GetValue(RangeStartProperty);
        set => SetValue(RangeStartProperty, value);
    }

    /// <summary>Gets or sets the upper bound value when <see cref="IsRange"/> is true.</summary>
    public double RangeEnd
    {
        get => (double)GetValue(RangeEndProperty);
        set => SetValue(RangeEndProperty, value);
    }

    /// <summary>
    /// Clamps and orders a range pair within [<paramref name="minimum"/>, <paramref name="maximum"/>],
    /// optionally snapping to <paramref name="step"/> when positive.
    /// </summary>
    public static (double Start, double End) ClampRange(
        double start,
        double end,
        double minimum,
        double maximum,
        double step = 0)
    {
        if (maximum < minimum)
        {
            (minimum, maximum) = (maximum, minimum);
        }

        double clampedStart = Math.Clamp(start, minimum, maximum);
        double clampedEnd = Math.Clamp(end, minimum, maximum);

        if (step > 0 && !double.IsNaN(step) && !double.IsInfinity(step))
        {
            clampedStart = Math.Clamp(minimum + Math.Round((clampedStart - minimum) / step) * step, minimum, maximum);
            clampedEnd = Math.Clamp(minimum + Math.Round((clampedEnd - minimum) / step) * step, minimum, maximum);
        }

        if (clampedStart > clampedEnd)
        {
            (clampedStart, clampedEnd) = (clampedEnd, clampedStart);
        }

        return (clampedStart, clampedEnd);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachRangeHandlers();
        base.OnApplyTemplate();

        _rangeTrack = GetTemplateChild(PartRangeTrack) as FrameworkElement;
        _rangeFill = GetTemplateChild(PartRangeFill) as FrameworkElement;
        _startThumb = GetTemplateChild(PartStartThumb) as Thumb;
        _endThumb = GetTemplateChild(PartEndThumb) as Thumb;

        if (_rangeTrack is not null)
        {
            _rangeTrack.SizeChanged += OnRangeTrackSizeChanged;
        }

        if (_startThumb is not null)
        {
            _startThumb.DragDelta += OnStartThumbDragDelta;
            _startThumb.KeyDown += OnStartThumbKeyDown;
        }

        if (_endThumb is not null)
        {
            _endThumb.DragDelta += OnEndThumbDragDelta;
            _endThumb.KeyDown += OnEndThumbKeyDown;
        }

        UpdateRangeVisuals();
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (IsRange)
        {
            // Do not let base Slider.OnPreviewMouseLeftButtonDown swallow thumb drags in range mode.
            if (e.OriginalSource is DependencyObject src &&
                (IsDescendantOf(src, _startThumb) || IsDescendantOf(src, _endThumb)))
            {
                return;
            }

            if (_rangeTrack is not null && _rangeTrack.ActualWidth > 0 && Maximum > Minimum)
            {
                Point pos = e.GetPosition(_rangeTrack);
                double ratio = Math.Clamp(pos.X / _rangeTrack.ActualWidth, 0.0, 1.0);
                double targetValue = Minimum + ratio * (Maximum - Minimum);
                double step = IsSnapToTickEnabled && TickFrequency > 0 ? TickFrequency : 0;

                if (Math.Abs(targetValue - RangeStart) <= Math.Abs(targetValue - RangeEnd))
                {
                    (double start, _) = ClampRange(Math.Min(targetValue, RangeEnd), RangeEnd, Minimum, Maximum, step);
                    SetRangeValues(start, RangeEnd);
                }
                else
                {
                    (_, double end) = ClampRange(RangeStart, Math.Max(targetValue, RangeStart), Minimum, Maximum, step);
                    SetRangeValues(RangeStart, end);
                }

                e.Handled = true;
            }

            return;
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }

    private void DetachRangeHandlers()
    {
        if (_rangeTrack is not null)
        {
            _rangeTrack.SizeChanged -= OnRangeTrackSizeChanged;
        }

        if (_startThumb is not null)
        {
            _startThumb.DragDelta -= OnStartThumbDragDelta;
            _startThumb.KeyDown -= OnStartThumbKeyDown;
        }

        if (_endThumb is not null)
        {
            _endThumb.DragDelta -= OnEndThumbDragDelta;
            _endThumb.KeyDown -= OnEndThumbKeyDown;
        }
    }

    private static bool IsDescendantOf(DependencyObject? child, DependencyObject? ancestor)
    {
        if (child is null || ancestor is null)
        {
            return false;
        }

        DependencyObject? current = child;
        while (current is not null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private static void OnRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Slider slider && !slider._isUpdatingRange)
        {
            slider.UpdateRangeVisuals();
        }
    }

    private void OnRangeTrackSizeChanged(object sender, SizeChangedEventArgs e) => UpdateRangeVisuals();

    private void OnStartThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_rangeTrack is null || _rangeTrack.ActualWidth <= 0 || Maximum <= Minimum)
        {
            return;
        }

        double deltaValue = (e.HorizontalChange / _rangeTrack.ActualWidth) * (Maximum - Minimum);
        double step = IsSnapToTickEnabled && TickFrequency > 0 ? TickFrequency : 0;
        double candidate = Math.Min(RangeStart + deltaValue, RangeEnd);
        (double start, _) = ClampRange(candidate, RangeEnd, Minimum, Maximum, step);
        SetRangeValues(start, RangeEnd);
        e.Handled = true;
    }

    private void OnEndThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_rangeTrack is null || _rangeTrack.ActualWidth <= 0 || Maximum <= Minimum)
        {
            return;
        }

        double deltaValue = (e.HorizontalChange / _rangeTrack.ActualWidth) * (Maximum - Minimum);
        double step = IsSnapToTickEnabled && TickFrequency > 0 ? TickFrequency : 0;
        double candidate = Math.Max(RangeEnd + deltaValue, RangeStart);
        (_, double end) = ClampRange(RangeStart, candidate, Minimum, Maximum, step);
        SetRangeValues(RangeStart, end);
        e.Handled = true;
    }

    private void OnStartThumbKeyDown(object sender, KeyEventArgs e)
    {
        double step = SmallChange > 0 ? SmallChange : 1.0;
        double delta = e.Key switch
        {
            Key.Left or Key.Down => -step,
            Key.Right or Key.Up => step,
            _ => 0
        };

        if (delta == 0)
        {
            return;
        }

        (double start, _) = ClampRange(Math.Min(RangeStart + delta, RangeEnd), RangeEnd, Minimum, Maximum);
        SetRangeValues(start, RangeEnd);
        e.Handled = true;
    }

    private void OnEndThumbKeyDown(object sender, KeyEventArgs e)
    {
        double step = SmallChange > 0 ? SmallChange : 1.0;
        double delta = e.Key switch
        {
            Key.Left or Key.Down => -step,
            Key.Right or Key.Up => step,
            _ => 0
        };

        if (delta == 0)
        {
            return;
        }

        (_, double end) = ClampRange(RangeStart, Math.Max(RangeEnd + delta, RangeStart), Minimum, Maximum);
        SetRangeValues(RangeStart, end);
        e.Handled = true;
    }

    private void SetRangeValues(double start, double end)
    {
        bool changed = Math.Abs(RangeStart - start) > double.Epsilon || Math.Abs(RangeEnd - end) > double.Epsilon;
        _isUpdatingRange = true;
        try
        {
            RangeStart = start;
            RangeEnd = end;
        }
        finally
        {
            _isUpdatingRange = false;
        }

        UpdateRangeVisuals();
        if (changed)
        {
            RaiseEvent(new RoutedEventArgs(RangeChangedEvent, this));
        }
    }

    private void UpdateRangeVisuals()
    {
        if (!IsRange || _rangeTrack is null || _rangeFill is null || _startThumb is null || _endThumb is null)
        {
            return;
        }

        double trackWidth = _rangeTrack.ActualWidth;
        double span = Maximum - Minimum;
        if (trackWidth <= 0 || span <= 0)
        {
            return;
        }

        (double start, double end) = ClampRange(RangeStart, RangeEnd, Minimum, Maximum);
        double startRatio = (start - Minimum) / span;
        double endRatio = (end - Minimum) / span;

        double thumbHalf = _startThumb.ActualWidth > 0 ? _startThumb.ActualWidth / 2.0 : 8.0;
        double startX = startRatio * trackWidth;
        double endX = endRatio * trackWidth;

        Canvas.SetLeft(_startThumb, startX - thumbHalf);
        Canvas.SetLeft(_endThumb, endX - thumbHalf);

        Canvas.SetLeft(_rangeFill, startX);
        _rangeFill.Width = Math.Max(0, endX - startX);
    }
}
