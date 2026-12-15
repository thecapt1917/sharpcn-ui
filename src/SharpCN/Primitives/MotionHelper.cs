using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SharpCN.Primitives;

/// <summary>
/// Centralizes motion timings, easing curves, transient GPU bitmap caching, and OS reduced-motion awareness
/// for SharpCN micro-interactions.
/// </summary>
public static class MotionHelper
{
    /// <summary>Exit transition duration (110ms) for snappy dismissals.</summary>
    public static readonly Duration DurationExit = new(TimeSpan.FromMilliseconds(110));

    /// <summary>Fast transition duration (120ms) for hovers, popups, and small state indicators.</summary>
    public static readonly Duration DurationFast = new(TimeSpan.FromMilliseconds(120));

    /// <summary>Standard transition duration (150ms) matching shadcn/ui default transitions.</summary>
    public static readonly Duration DurationNormal = new(TimeSpan.FromMilliseconds(150));

    /// <summary>Slightly slower duration (200ms) for modal, sheet, and drawer entrances.</summary>
    public static readonly Duration DurationSlow = new(TimeSpan.FromMilliseconds(200));

    /// <summary>Smooth hover fade-in duration (200ms) for silky interactive hover transitions.</summary>
    public static readonly Duration DurationHoverIn = new(TimeSpan.FromMilliseconds(200));

    /// <summary>Smooth hover fade-out duration (260ms) so hover color softly trails off on pointer leave.</summary>
    public static readonly Duration DurationHoverOut = new(TimeSpan.FromMilliseconds(260));

    /// <summary>Sonner-grade toast transition duration (400ms) for silky entrance, expand, and collapse.</summary>
    public static readonly Duration DurationToast = new(TimeSpan.FromMilliseconds(400));

    /// <summary>Zero duration used when reduced motion is active.</summary>
    public static readonly Duration DurationZero = new(TimeSpan.Zero);

    private static readonly SineEase DefaultEaseHoverInstance = CreateFrozenSineEase(EasingMode.EaseOut);
    private static readonly CubicEase DefaultEaseInInstance = CreateFrozenCubicEase(EasingMode.EaseIn);
    private static readonly CubicEase DefaultEaseOutInstance = CreateFrozenCubicEase(EasingMode.EaseOut);
    private static readonly CubicEase DefaultEaseInOutInstance = CreateFrozenCubicEase(EasingMode.EaseInOut);
    private static readonly QuarticEase DefaultEaseDecelInstance = CreateFrozenQuarticEase(EasingMode.EaseOut);
    private static readonly QuarticEase DefaultEaseSonnerInstance = CreateFrozenQuarticEase(EasingMode.EaseOut);
    private static readonly BitmapCache SharedBitmapCache = CreateFrozenBitmapCache();

    private static readonly DependencyProperty TransientCacheCountProperty =
        DependencyProperty.RegisterAttached(
            "TransientCacheCount",
            typeof(int),
            typeof(MotionHelper),
            new PropertyMetadata(0));

    /// <summary>
    /// Attached boolean property that smoothly fades a target overlay element's <see cref="UIElement.Opacity"/>
    /// between <c>0</c> and <see cref="HoverOpacityProperty"/> on the GPU composition thread while preserving
    /// <c>DynamicResource</c> brushes.
    /// </summary>
    public static readonly DependencyProperty IsHoverActiveProperty =
        DependencyProperty.RegisterAttached(
            "IsHoverActive",
            typeof(bool),
            typeof(MotionHelper),
            new PropertyMetadata(false, OnIsHoverActiveChanged));

    /// <summary>
    /// Attached target opacity (<c>0.0</c>–<c>1.0</c>, default <c>1.0</c>) reached when <see cref="IsHoverActiveProperty"/> is <see langword="true"/>.
    /// </summary>
    public static readonly DependencyProperty HoverOpacityProperty =
        DependencyProperty.RegisterAttached(
            "HoverOpacity",
            typeof(double),
            typeof(MotionHelper),
            new PropertyMetadata(1.0));

    /// <summary>
    /// Attached boolean property that applies a subtle tactile press scale (<c>0.98</c>) when active.
    /// </summary>
    public static readonly DependencyProperty IsPressedScaleActiveProperty =
        DependencyProperty.RegisterAttached(
            "IsPressedScaleActive",
            typeof(bool),
            typeof(MotionHelper),
            new PropertyMetadata(false, OnIsPressedScaleActiveChanged));

    /// <summary>
    /// Attached boolean property that smoothly translates the target element down by <c>2px</c> along the Y-axis
    /// when pressed and returns it to <c>0px</c> on release without altering layout dimensions.
    /// </summary>
    public static readonly DependencyProperty IsPressedTranslateActiveProperty =
        DependencyProperty.RegisterAttached(
            "IsPressedTranslateActive",
            typeof(bool),
            typeof(MotionHelper),
            new PropertyMetadata(false, OnIsPressedTranslateActiveChanged));

    /// <summary>
    /// Attached boolean property that plays a subtle scale-and-fade pop-in when set to <see langword="true"/>.
    /// </summary>
    public static readonly DependencyProperty IsScalePopActiveProperty =
        DependencyProperty.RegisterAttached(
            "IsScalePopActive",
            typeof(bool),
            typeof(MotionHelper),
            new PropertyMetadata(false, OnIsScalePopActiveChanged));

    /// <summary>Gets the value of the <see cref="IsHoverActiveProperty"/> attached property.</summary>
    public static bool GetIsHoverActive(DependencyObject element) => (bool)element.GetValue(IsHoverActiveProperty);

    /// <summary>Sets the value of the <see cref="IsHoverActiveProperty"/> attached property.</summary>
    public static void SetIsHoverActive(DependencyObject element, bool value) => element.SetValue(IsHoverActiveProperty, value);

    /// <summary>Gets the target opacity of the <see cref="HoverOpacityProperty"/> attached property.</summary>
    public static double GetHoverOpacity(DependencyObject element) => (double)element.GetValue(HoverOpacityProperty);

    /// <summary>Sets the target opacity of the <see cref="HoverOpacityProperty"/> attached property.</summary>
    public static void SetHoverOpacity(DependencyObject element, double value) => element.SetValue(HoverOpacityProperty, value);

    /// <summary>Gets the value of the <see cref="IsPressedScaleActiveProperty"/> attached property.</summary>
    public static bool GetIsPressedScaleActive(DependencyObject element) => (bool)element.GetValue(IsPressedScaleActiveProperty);

    /// <summary>Sets the value of the <see cref="IsPressedScaleActiveProperty"/> attached property.</summary>
    public static void SetIsPressedScaleActive(DependencyObject element, bool value) => element.SetValue(IsPressedScaleActiveProperty, value);

    /// <summary>Gets the value of the <see cref="IsPressedTranslateActiveProperty"/> attached property.</summary>
    public static bool GetIsPressedTranslateActive(DependencyObject element) => (bool)element.GetValue(IsPressedTranslateActiveProperty);

    /// <summary>Sets the value of the <see cref="IsPressedTranslateActiveProperty"/> attached property.</summary>
    public static void SetIsPressedTranslateActive(DependencyObject element, bool value) => element.SetValue(IsPressedTranslateActiveProperty, value);

    /// <summary>Gets the value of the <see cref="IsScalePopActiveProperty"/> attached property.</summary>
    public static bool GetIsScalePopActive(DependencyObject element) => (bool)element.GetValue(IsScalePopActiveProperty);

    /// <summary>Sets the value of the <see cref="IsScalePopActiveProperty"/> attached property.</summary>
    public static void SetIsScalePopActive(DependencyObject element, bool value) => element.SetValue(IsScalePopActiveProperty, value);

    /// <summary>
    /// Gets whether the operating system has animations disabled (Reduced Motion).
    /// </summary>
    public static bool IsReducedMotionEnabled => !SystemParameters.ClientAreaAnimation;

    /// <summary>
    /// Gets a frozen <see cref="SineEase"/> with <see cref="EasingMode.EaseOut"/> for smooth hover color fade-in/out.
    /// </summary>
    public static IEasingFunction EaseHover => DefaultEaseHoverInstance;

    /// <summary>
    /// Gets a frozen <see cref="CubicEase"/> with <see cref="EasingMode.EaseIn"/>.
    /// </summary>
    public static IEasingFunction EaseIn => DefaultEaseInInstance;

    /// <summary>
    /// Gets a frozen <see cref="CubicEase"/> with <see cref="EasingMode.EaseOut"/>.
    /// </summary>
    public static IEasingFunction EaseOut => DefaultEaseOutInstance;

    /// <summary>
    /// Gets a frozen <see cref="CubicEase"/> with <see cref="EasingMode.EaseInOut"/>.
    /// </summary>
    public static IEasingFunction EaseInOut => DefaultEaseInOutInstance;

    /// <summary>
    /// Gets a frozen <see cref="QuarticEase"/> with <see cref="EasingMode.EaseOut"/> for crisp shadcn/ui entrances.
    /// </summary>
    public static IEasingFunction EaseDecel => DefaultEaseDecelInstance;

    /// <summary>
    /// Gets a frozen <see cref="QuarticEase"/> with <see cref="EasingMode.EaseOut"/> matching Sonner's smooth deceleration curve.
    /// </summary>
    public static IEasingFunction EaseSonner => DefaultEaseSonnerInstance;

    /// <summary>
    /// Returns <see cref="DurationZero"/> when reduced motion is enabled; otherwise <paramref name="normalDuration"/>.
    /// </summary>
    public static Duration EffectiveDuration(Duration normalDuration) =>
        IsReducedMotionEnabled ? DurationZero : normalDuration;

    /// <summary>
    /// Enables a transient <see cref="BitmapCache"/> on <paramref name="element"/> for the duration of
    /// <paramref name="animation"/> so complex subtrees animate smoothly on the GPU without keeping permanent
    /// VRAM allocations or softening ClearType text at rest. Safe for overlapping animations via ref-counting.
    /// </summary>
    public static void AttachTransientCache(UIElement element, Timeline animation)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(animation);

        if (IsReducedMotionEnabled)
        {
            return;
        }

        int count = (int)element.GetValue(TransientCacheCountProperty);
        if (count == 0 && element.CacheMode is null)
        {
            element.CacheMode = SharedBitmapCache;
        }

        element.SetValue(TransientCacheCountProperty, count + 1);

        EventHandler? onCompleted = null;
        onCompleted = (_, _) =>
        {
            animation.Completed -= onCompleted;
            int remaining = Math.Max(0, (int)element.GetValue(TransientCacheCountProperty) - 1);
            element.SetValue(TransientCacheCountProperty, remaining);
            if (remaining == 0 && element.CacheMode is BitmapCache)
            {
                element.CacheMode = null;
            }
        };
        animation.Completed += onCompleted;
    }

    private static void OnIsHoverActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        bool active = (bool)e.NewValue;
        double target = active ? Math.Clamp(GetHoverOpacity(element), 0.0, 1.0) : 0.0;

        if (IsReducedMotionEnabled)
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = target;
            return;
        }

        var anim = new DoubleAnimation(target, active ? DurationHoverIn : DurationHoverOut)
        {
            EasingFunction = EaseHover
        };
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    private static void OnIsPressedScaleActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        bool pressed = (bool)e.NewValue;
        double targetScale = pressed ? 0.98 : 1.0;

        if (element.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
        {
            scale = new ScaleTransform(1.0, 1.0);
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = scale;
        }

        if (IsReducedMotionEnabled)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = targetScale;
            scale.ScaleY = targetScale;
            return;
        }

        Duration dur = pressed ? new Duration(TimeSpan.FromMilliseconds(80)) : DurationExit;
        IEasingFunction ease = pressed ? EaseOut : EaseDecel;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(targetScale, dur) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(targetScale, dur) { EasingFunction = ease });
    }

    private static void OnIsPressedTranslateActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        bool pressed = (bool)e.NewValue;
        double targetY = pressed ? 2.0 : 0.0;

        if (element.RenderTransform is not TranslateTransform translate || translate.IsFrozen)
        {
            translate = new TranslateTransform(0.0, 0.0);
            element.RenderTransform = translate;
        }

        if (IsReducedMotionEnabled)
        {
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            translate.Y = targetY;
            return;
        }

        Duration dur = pressed ? new Duration(TimeSpan.FromMilliseconds(80)) : DurationExit;
        IEasingFunction ease = pressed ? EaseOut : EaseDecel;
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(targetY, dur) { EasingFunction = ease });
    }

    private static void OnIsScalePopActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        bool active = (bool)e.NewValue;
        if (!active || IsReducedMotionEnabled)
        {
            return;
        }

        if (element.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
        {
            scale = new ScaleTransform(1.0, 1.0);
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = scale;
        }

        Duration dur = EffectiveDuration(DurationFast);
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, dur) { EasingFunction = EaseDecel });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.55, 1.0, dur) { EasingFunction = EaseDecel });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.55, 1.0, dur) { EasingFunction = EaseDecel });
    }

    private static SineEase CreateFrozenSineEase(EasingMode mode)
    {
        var ease = new SineEase { EasingMode = mode };
        ease.Freeze();
        return ease;
    }

    private static CubicEase CreateFrozenCubicEase(EasingMode mode)
    {
        var ease = new CubicEase { EasingMode = mode };
        ease.Freeze();
        return ease;
    }

    private static QuarticEase CreateFrozenQuarticEase(EasingMode mode)
    {
        var ease = new QuarticEase { EasingMode = mode };
        ease.Freeze();
        return ease;
    }

    private static BitmapCache CreateFrozenBitmapCache()
    {
        var cache = new BitmapCache { EnableClearType = true };
        cache.Freeze();
        return cache;
    }
}
