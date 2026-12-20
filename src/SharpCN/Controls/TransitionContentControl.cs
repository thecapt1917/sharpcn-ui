using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Specifies the entrance transition style used by <see cref="TransitionContentControl"/> when its content changes.
/// </summary>
public enum ContentTransitionKind
{
    /// <summary>Replaces content immediately without animation.</summary>
    None,

    /// <summary>Smoothly fades the incoming content from transparent to opaque.</summary>
    Fade,

    /// <summary>Fades in while gliding subtly upward (modern desktop / shadcn entrance).</summary>
    SlideUp,

    /// <summary>Fades in while gliding subtly downward.</summary>
    SlideDown,

    /// <summary>Fades in while gliding subtly from right to left.</summary>
    SlideLeft,

    /// <summary>Fades in while gliding subtly from left to right.</summary>
    SlideRight,

    /// <summary>Fades in while scaling subtly from 98% to 100%.</summary>
    ScaleFade
}

/// <summary>
/// A lightweight <see cref="ContentControl"/> that animates incoming content transitions on the GPU
/// using <see cref="MotionHelper"/> timings, respects OS reduced-motion settings, defers animation start
/// until after the first layout pass so heavy pages never stutter, and optionally resets an ancestor
/// <see cref="ScrollViewer"/> to the top on navigation.
/// </summary>
[TemplatePart(Name = PartContentPresenter, Type = typeof(ContentPresenter))]
public class TransitionContentControl : ContentControl
{
    private const string PartContentPresenter = "PART_ContentPresenter";
    private const double MaxCachedDimension = 2048.0;

    private ContentPresenter? _presenter;
    private TranslateTransform? _translateTransform;
    private ScaleTransform? _scaleTransform;
    private bool _hasRenderedInitialContent;
    private bool _firstLoadTransitionPending;
    private int _transitionVersion;

    /// <summary>Identifies the <see cref="Transition"/> dependency property.</summary>
    public static readonly DependencyProperty TransitionProperty =
        DependencyProperty.Register(
            nameof(Transition),
            typeof(ContentTransitionKind),
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(ContentTransitionKind.SlideUp));

    /// <summary>Identifies the <see cref="Duration"/> dependency property.</summary>
    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.Register(
            nameof(Duration),
            typeof(Duration),
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(MotionHelper.DurationSlow));

    /// <summary>Identifies the <see cref="SlideDistance"/> dependency property.</summary>
    public static readonly DependencyProperty SlideDistanceProperty =
        DependencyProperty.Register(
            nameof(SlideDistance),
            typeof(double),
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(12.0));

    /// <summary>Identifies the <see cref="ResetScrollOnTransition"/> dependency property.</summary>
    public static readonly DependencyProperty ResetScrollOnTransitionProperty =
        DependencyProperty.Register(
            nameof(ResetScrollOnTransition),
            typeof(bool),
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="AnimateOnFirstLoad"/> dependency property.</summary>
    public static readonly DependencyProperty AnimateOnFirstLoadProperty =
        DependencyProperty.Register(
            nameof(AnimateOnFirstLoad),
            typeof(bool),
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(false));

    static TransitionContentControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TransitionContentControl),
            new FrameworkPropertyMetadata(typeof(TransitionContentControl)));
    }

    /// <summary>
    /// Gets or sets the entrance animation style applied when <see cref="ContentControl.Content"/> changes.
    /// Defaults to <see cref="ContentTransitionKind.SlideUp"/>.
    /// </summary>
    public ContentTransitionKind Transition
    {
        get => (ContentTransitionKind)GetValue(TransitionProperty);
        set => SetValue(TransitionProperty, value);
    }

    /// <summary>
    /// Gets or sets the duration of the entrance transition. Defaults to 200ms (<see cref="MotionHelper.DurationSlow"/>).
    /// </summary>
    public Duration Duration
    {
        get => (Duration)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>
    /// Gets or sets the pixel travel distance used by slide transitions. Defaults to <c>12.0</c>.
    /// </summary>
    public double SlideDistance
    {
        get => (double)GetValue(SlideDistanceProperty);
        set => SetValue(SlideDistanceProperty, value);
    }

    /// <summary>
    /// Gets or sets whether an ancestor <see cref="ScrollViewer"/> is automatically scrolled back to the top
    /// when <see cref="ContentControl.Content"/> changes. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ResetScrollOnTransition
    {
        get => (bool)GetValue(ResetScrollOnTransitionProperty);
        set => SetValue(ResetScrollOnTransitionProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the very first content assignment animates on load. Defaults to <see langword="false"/>.
    /// </summary>
    public bool AnimateOnFirstLoad
    {
        get => (bool)GetValue(AnimateOnFirstLoadProperty);
        set => SetValue(AnimateOnFirstLoadProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _presenter = GetTemplateChild(PartContentPresenter) as ContentPresenter;
        EnsureTransforms();

        if (Content is not null && !_hasRenderedInitialContent)
        {
            // Template applied after content was assigned (common XAML pattern): honor AnimateOnFirstLoad.
            _hasRenderedInitialContent = true;
            if (AnimateOnFirstLoad || _firstLoadTransitionPending)
            {
                _firstLoadTransitionPending = false;
                BeginEntranceTransition();
            }
            else
            {
                ResetPresenterVisuals();
            }
        }
        else if (_firstLoadTransitionPending)
        {
            _firstLoadTransitionPending = false;
            BeginEntranceTransition();
        }
    }

    /// <inheritdoc />
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        if (newContent is null)
        {
            _transitionVersion++;
            ResetPresenterVisuals();
            return;
        }

        if (ResetScrollOnTransition)
        {
            ResetAncestorScrollViewer();
        }

        if (!_hasRenderedInitialContent)
        {
            _hasRenderedInitialContent = true;
            if (AnimateOnFirstLoad)
            {
                if (_presenter is not null)
                {
                    BeginEntranceTransition();
                }
                else
                {
                    // Template not applied yet; defer the first-load animation until OnApplyTemplate.
                    _firstLoadTransitionPending = true;
                }
            }
            else
            {
                ResetPresenterVisuals();
            }

            return;
        }

        BeginEntranceTransition();
    }

    private void EnsureTransforms()
    {
        if (_presenter is null)
        {
            return;
        }

        _translateTransform = new TranslateTransform(0.0, 0.0);
        _scaleTransform = new ScaleTransform(1.0, 1.0);

        var group = new TransformGroup();
        group.Children.Add(_scaleTransform);
        group.Children.Add(_translateTransform);

        _presenter.RenderTransformOrigin = new Point(0.5, 0.5);
        _presenter.RenderTransform = group;
    }

    private void ResetPresenterVisuals()
    {
        if (_presenter is null)
        {
            return;
        }

        _presenter.BeginAnimation(OpacityProperty, null);
        _presenter.Opacity = 1.0;

        if (_translateTransform is not null)
        {
            _translateTransform.BeginAnimation(TranslateTransform.XProperty, null);
            _translateTransform.BeginAnimation(TranslateTransform.YProperty, null);
            _translateTransform.X = 0.0;
            _translateTransform.Y = 0.0;
        }

        if (_scaleTransform is not null)
        {
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _scaleTransform.ScaleX = 1.0;
            _scaleTransform.ScaleY = 1.0;
        }
    }

    private void BeginEntranceTransition()
    {
        int version = ++_transitionVersion;

        if (_presenter is null || _translateTransform is null || _scaleTransform is null)
        {
            return;
        }

        ContentTransitionKind kind = Transition;
        Duration rawDuration = Duration;
        Duration effectiveDuration = MotionHelper.EffectiveDuration(rawDuration);

        if (kind == ContentTransitionKind.None ||
            !effectiveDuration.HasTimeSpan ||
            effectiveDuration.TimeSpan <= TimeSpan.Zero)
        {
            ResetPresenterVisuals();
            return;
        }

        double distance = Math.Max(0.0, SlideDistance);
        double startX = kind switch
        {
            ContentTransitionKind.SlideLeft => distance,
            ContentTransitionKind.SlideRight => -distance,
            _ => 0.0
        };
        double startY = kind switch
        {
            ContentTransitionKind.SlideUp => distance,
            ContentTransitionKind.SlideDown => -distance,
            _ => 0.0
        };
        double startScale = kind == ContentTransitionKind.ScaleFade ? 0.98 : 1.0;

        // Apply initial frame state synchronously so the incoming page never flashes at full opacity before animating.
        _presenter.BeginAnimation(OpacityProperty, null);
        _presenter.Opacity = 0.0;

        _translateTransform.BeginAnimation(TranslateTransform.XProperty, null);
        _translateTransform.BeginAnimation(TranslateTransform.YProperty, null);
        _translateTransform.X = startX;
        _translateTransform.Y = startY;

        _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        _scaleTransform.ScaleX = startScale;
        _scaleTransform.ScaleY = startScale;

        // Defer starting the animation clocks until after WPF finishes the new page's initial Measure/Arrange pass
        // so heavy pages animate smoothly from t=0 instead of skipping past the first frames.
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (version != _transitionVersion || _presenter is null || _translateTransform is null || _scaleTransform is null)
            {
                return;
            }

            IEasingFunction ease = MotionHelper.EaseDecel;

            var opacityAnim = new DoubleAnimation(0.0, 1.0, effectiveDuration)
            {
                EasingFunction = ease,
                FillBehavior = FillBehavior.HoldEnd
            };

            if (_presenter.ActualWidth > 0 &&
                _presenter.ActualHeight > 0 &&
                _presenter.ActualWidth <= MaxCachedDimension &&
                _presenter.ActualHeight <= MaxCachedDimension)
            {
                MotionHelper.AttachTransientCache(_presenter, opacityAnim);
            }

            opacityAnim.Completed += (_, _) =>
            {
                if (version == _transitionVersion)
                {
                    ResetPresenterVisuals();
                }
            };

            _presenter.BeginAnimation(OpacityProperty, opacityAnim);

            if (startX != 0.0)
            {
                _translateTransform.BeginAnimation(
                    TranslateTransform.XProperty,
                    new DoubleAnimation(startX, 0.0, effectiveDuration) { EasingFunction = ease });
            }

            if (startY != 0.0)
            {
                _translateTransform.BeginAnimation(
                    TranslateTransform.YProperty,
                    new DoubleAnimation(startY, 0.0, effectiveDuration) { EasingFunction = ease });
            }

            if (startScale != 1.0)
            {
                _scaleTransform.BeginAnimation(
                    ScaleTransform.ScaleXProperty,
                    new DoubleAnimation(startScale, 1.0, effectiveDuration) { EasingFunction = ease });
                _scaleTransform.BeginAnimation(
                    ScaleTransform.ScaleYProperty,
                    new DoubleAnimation(startScale, 1.0, effectiveDuration) { EasingFunction = ease });
            }
        });
    }

    private void ResetAncestorScrollViewer()
    {
        DependencyObject? current = VisualTreeHelper.GetParent(this) ?? LogicalTreeHelper.GetParent(this);
        while (current is not null)
        {
            if (current is ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToVerticalOffset(0.0);
                return;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }
    }
}
