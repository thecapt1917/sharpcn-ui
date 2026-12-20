using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A non-modal loading scrim wrapper that overlays a spinning indicator and optional message
/// over its <see cref="ContentControl.Content"/> while blocking pointer interaction.
/// </summary>
[TemplatePart(Name = PartOverlay, Type = typeof(UIElement))]
public class LoadingOverlay : ContentControl
{
    private const string PartOverlay = "PART_Overlay";
    private UIElement? _overlay;

    /// <summary>Identifies the <see cref="IsLoading"/> dependency property.</summary>
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(
            nameof(IsLoading),
            typeof(bool),
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(false, OnIsLoadingChanged));

    /// <summary>Identifies the <see cref="Message"/> dependency property.</summary>
    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(
            nameof(Message),
            typeof(string),
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="SpinnerSize"/> dependency property.</summary>
    public static readonly DependencyProperty SpinnerSizeProperty =
        DependencyProperty.Register(
            nameof(SpinnerSize),
            typeof(double),
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(22.0));

    /// <summary>Identifies the <see cref="ScrimOpacity"/> dependency property.</summary>
    public static readonly DependencyProperty ScrimOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrimOpacity),
            typeof(double),
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(0.78));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    static LoadingOverlay()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(LoadingOverlay),
            new FrameworkPropertyMetadata(typeof(LoadingOverlay)));
    }

    /// <summary>Gets or sets whether the loading overlay is active.</summary>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>Gets or sets an optional status message shown below the spinner.</summary>
    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>Gets or sets the spinner icon size in DIPs (default 22).</summary>
    public double SpinnerSize
    {
        get => (double)GetValue(SpinnerSizeProperty);
        set => SetValue(SpinnerSizeProperty, value);
    }

    /// <summary>Gets or sets the background scrim opacity when loading (default 0.78).</summary>
    public double ScrimOpacity
    {
        get => (double)GetValue(ScrimOpacityProperty);
        set => SetValue(ScrimOpacityProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the scrim overlay.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _overlay = GetTemplateChild(PartOverlay) as UIElement;
        UpdateOverlayState(animate: false);
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay control)
        {
            control.UpdateOverlayState(animate: control.IsLoaded);
        }
    }

    private void UpdateOverlayState(bool animate)
    {
        if (_overlay is null)
        {
            return;
        }

        if (IsLoading)
        {
            _overlay.Visibility = Visibility.Visible;
            if (!animate || MotionHelper.IsReducedMotionEnabled)
            {
                _overlay.BeginAnimation(OpacityProperty, null);
                _overlay.Opacity = 1.0;
            }
            else
            {
                var fadeIn = new DoubleAnimation(1.0, MotionHelper.EffectiveDuration(MotionHelper.DurationFast))
                {
                    EasingFunction = MotionHelper.EaseOut
                };
                _overlay.BeginAnimation(OpacityProperty, fadeIn);
            }
        }
        else
        {
            if (!animate || MotionHelper.IsReducedMotionEnabled)
            {
                _overlay.BeginAnimation(OpacityProperty, null);
                _overlay.Opacity = 0.0;
                _overlay.Visibility = Visibility.Collapsed;
            }
            else
            {
                var fadeOut = new DoubleAnimation(0.0, MotionHelper.EffectiveDuration(MotionHelper.DurationExit))
                {
                    EasingFunction = MotionHelper.EaseIn
                };
                fadeOut.Completed += (_, _) =>
                {
                    if (!IsLoading && _overlay is not null)
                    {
                        _overlay.Visibility = Visibility.Collapsed;
                    }
                };
                _overlay.BeginAnimation(OpacityProperty, fadeOut);
            }
        }
    }
}
