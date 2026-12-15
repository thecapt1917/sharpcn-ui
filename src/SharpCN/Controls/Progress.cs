using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled horizontal progress bar supporting smooth value transitions and indeterminate mode.
/// </summary>
[TemplatePart(Name = PartTrack, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartIndicator, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartIndeterminateBar, Type = typeof(FrameworkElement))]
public class Progress : ProgressBar
{
    private const string PartTrack = "PART_Track";
    private const string PartIndicator = "PART_Indicator";
    private const string PartIndeterminateBar = "PART_IndeterminateBar";

    private FrameworkElement? _track;
    private FrameworkElement? _indicator;
    private FrameworkElement? _indeterminateBar;

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Progress),
            new FrameworkPropertyMetadata(new CornerRadius(4)));

    static Progress()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Progress),
            new FrameworkPropertyMetadata(typeof(Progress)));
        IsIndeterminateProperty.OverrideMetadata(
            typeof(Progress),
            new FrameworkPropertyMetadata(false, OnIsIndeterminateChanged));
    }

    /// <summary>Gets or sets the corner radius of the progress track and indicator.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// Computes the normalized progress fraction in [0, 1] for the given <paramref name="value"/>,
    /// <paramref name="minimum"/>, and <paramref name="maximum"/>.
    /// </summary>
    public static double ComputeFraction(double value, double minimum, double maximum)
    {
        double span = maximum - minimum;
        if (span <= 0 || double.IsNaN(value) || double.IsInfinity(value))
        {
            return 0.0;
        }

        return Math.Clamp((value - minimum) / span, 0.0, 1.0);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_track is not null)
        {
            _track.SizeChanged -= OnTrackSizeChanged;
        }

        base.OnApplyTemplate();

        _track = GetTemplateChild(PartTrack) as FrameworkElement;
        _indicator = GetTemplateChild(PartIndicator) as FrameworkElement;
        _indeterminateBar = GetTemplateChild(PartIndeterminateBar) as FrameworkElement;

        if (_track is not null)
        {
            _track.SizeChanged += OnTrackSizeChanged;
        }

        UpdateIndicator(animate: false);
        UpdateIndeterminateAnimation();
    }

    /// <inheritdoc />
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateIndicator(animate: true);
    }

    /// <inheritdoc />
    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        UpdateIndicator(animate: false);
    }

    /// <inheritdoc />
    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        UpdateIndicator(animate: false);
    }

    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Progress progress)
        {
            progress.UpdateIndicator(animate: false);
            progress.UpdateIndeterminateAnimation();
        }
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateIndicator(animate: false);
        UpdateIndeterminateAnimation();
    }

    private void UpdateIndicator(bool animate)
    {
        if (_track is null || _indicator is null || IsIndeterminate)
        {
            return;
        }

        double targetWidth = _track.ActualWidth * ComputeFraction(Value, Minimum, Maximum);

        if (!animate || MotionHelper.IsReducedMotionEnabled)
        {
            _indicator.BeginAnimation(WidthProperty, null);
            _indicator.Width = targetWidth;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetWidth,
            Duration = MotionHelper.DurationSlow,
            EasingFunction = MotionHelper.EaseDecel
        };
        _indicator.BeginAnimation(WidthProperty, animation);
    }

    private void UpdateIndeterminateAnimation()
    {
        if (_track is null || _indeterminateBar is null)
        {
            return;
        }

        if (_indeterminateBar.RenderTransform is not TranslateTransform transform)
        {
            transform = new TranslateTransform();
            _indeterminateBar.RenderTransform = transform;
        }

        if (!IsIndeterminate || _track.ActualWidth <= 0)
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.X = 0;
            return;
        }

        double barWidth = Math.Max(48, _track.ActualWidth * 0.35);
        _indeterminateBar.Width = barWidth;

        if (MotionHelper.IsReducedMotionEnabled)
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.X = (_track.ActualWidth - barWidth) / 2.0;
            return;
        }

        var animation = new DoubleAnimation
        {
            From = -barWidth,
            To = _track.ActualWidth,
            Duration = TimeSpan.FromMilliseconds(1250),
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = MotionHelper.EaseInOut
        };
        transform.BeginAnimation(TranslateTransform.XProperty, animation);
    }
}
