using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A loading placeholder with subtle pulse animation and configurable <see cref="CornerRadius"/>.
/// </summary>
[TemplatePart(Name = PartPulse, Type = typeof(Border))]
public class Skeleton : Control
{
    private const string PartPulse = "PART_Pulse";

    private Border? _pulseBorder;

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(Skeleton),
            new FrameworkPropertyMetadata(new CornerRadius(6)));

    /// <summary>Identifies the <see cref="IsAnimated"/> dependency property.</summary>
    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(
            nameof(IsAnimated),
            typeof(bool),
            typeof(Skeleton),
            new FrameworkPropertyMetadata(true, OnIsAnimatedChanged));

    static Skeleton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Skeleton),
            new FrameworkPropertyMetadata(typeof(Skeleton)));
        FocusableProperty.OverrideMetadata(
            typeof(Skeleton),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Skeleton"/> class.</summary>
    public Skeleton()
    {
        Loaded += (_, _) => UpdatePulseAnimation();
        Unloaded += (_, _) => StopPulseAnimation();
    }

    /// <summary>Gets or sets the corner radius of the skeleton placeholder.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets whether the pulse animation is active (automatically suppressed when OS reduced motion is enabled).</summary>
    public bool IsAnimated
    {
        get => (bool)GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _pulseBorder = GetTemplateChild(PartPulse) as Border;
        UpdatePulseAnimation();
    }

    private static void OnIsAnimatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Skeleton skeleton)
        {
            skeleton.UpdatePulseAnimation();
        }
    }

    private void UpdatePulseAnimation()
    {
        if (_pulseBorder is null)
        {
            return;
        }

        if (!IsAnimated || !IsLoaded || MotionHelper.IsReducedMotionEnabled)
        {
            StopPulseAnimation();
            return;
        }

        var animation = new DoubleAnimation
        {
            From = 1.0,
            To = 0.45,
            Duration = TimeSpan.FromMilliseconds(950),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = MotionHelper.EaseInOut
        };
        _pulseBorder.BeginAnimation(OpacityProperty, animation);
    }

    private void StopPulseAnimation()
    {
        if (_pulseBorder is not null)
        {
            _pulseBorder.BeginAnimation(OpacityProperty, null);
            _pulseBorder.Opacity = 0.75;
        }
    }
}
