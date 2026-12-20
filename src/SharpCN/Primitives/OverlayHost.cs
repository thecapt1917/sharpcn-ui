using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Theming;

namespace SharpCN.Primitives;

/// <summary>
/// Root container placed inside a <see cref="SharpCN.Controls.SharpWindow"/> to host
/// stacked in-window modal overlays (Dialogs, AlertDialogs, Sheets, Drawers) and a toast notification layer.
/// Supports backdrop dimming, Escape-key dismissal, keyboard focus trapping, and focus restoration.
/// </summary>
[TemplatePart(Name = PartModalLayer, Type = typeof(Grid))]
[TemplatePart(Name = PartToastLayer, Type = typeof(Grid))]
public class OverlayHost : ContentControl
{
    private const string PartModalLayer = "PART_ModalLayer";
    private const string PartToastLayer = "PART_ToastLayer";

    private static readonly List<WeakReference<OverlayHost>> RegisteredHosts = [];
    private static readonly object HostLock = new();

    private readonly List<OverlayEntry> _stack = [];
    private Grid? _modalLayer;

    private static readonly DependencyPropertyKey HasActiveOverlayPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasActiveOverlay),
            typeof(bool),
            typeof(OverlayHost),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasActiveOverlay"/> read-only dependency property.</summary>
    public static readonly DependencyProperty HasActiveOverlayProperty = HasActiveOverlayPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ActiveOverlayCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ActiveOverlayCount),
            typeof(int),
            typeof(OverlayHost),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="ActiveOverlayCount"/> read-only dependency property.</summary>
    public static readonly DependencyProperty ActiveOverlayCountProperty = ActiveOverlayCountPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="ToastLayerContent"/> dependency property.</summary>
    public static readonly DependencyProperty ToastLayerContentProperty =
        DependencyProperty.Register(
            nameof(ToastLayerContent),
            typeof(object),
            typeof(OverlayHost),
            new FrameworkPropertyMetadata(null));

    static OverlayHost()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(OverlayHost),
            new FrameworkPropertyMetadata(typeof(OverlayHost)));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OverlayHost"/> class.
    /// </summary>
    public OverlayHost()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>Gets whether at least one modal overlay is currently open.</summary>
    public bool HasActiveOverlay => (bool)GetValue(HasActiveOverlayProperty);

    /// <summary>Gets the number of currently stacked modal overlays.</summary>
    public int ActiveOverlayCount => (int)GetValue(ActiveOverlayCountProperty);

    /// <summary>Gets or sets the content displayed in the top-level toast notification layer.</summary>
    public object? ToastLayerContent
    {
        get => GetValue(ToastLayerContentProperty);
        set => SetValue(ToastLayerContentProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _modalLayer = GetTemplateChild(PartModalLayer) as Grid;
        RebuildModalVisuals();
    }

    /// <summary>
    /// Finds the nearest ancestor <see cref="OverlayHost"/> for the specified visual,
    /// or returns the active default host if none is found in the visual tree.
    /// </summary>
    public static OverlayHost? GetFor(DependencyObject? element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is OverlayHost host)
            {
                return host;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return GetDefault();
    }

    /// <summary>
    /// Returns the most recently loaded <see cref="OverlayHost"/> in the application, if any.
    /// </summary>
    public static OverlayHost? GetDefault()
    {
        lock (HostLock)
        {
            PruneDeadHosts();
            OverlayHost? fallback = null;
            for (int i = RegisteredHosts.Count - 1; i >= 0; i--)
            {
                if (RegisteredHosts[i].TryGetTarget(out var host))
                {
                    if (!host.CheckAccess())
                    {
                        continue;
                    }

                    fallback ??= host;
                    if (Window.GetWindow(host)?.IsActive == true)
                    {
                        return host;
                    }
                }
            }

            return fallback;
        }
    }

    /// <summary>
    /// Shows a modal overlay entry on top of the current stack and returns a task that completes when it closes.
    /// </summary>
    public Task<object?> ShowAsync(OverlayEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!string.IsNullOrEmpty(entry.Key))
        {
            OverlayEntry? existingByKey = _stack.FirstOrDefault(e => string.Equals(e.Key, entry.Key, StringComparison.Ordinal));
            if (existingByKey is not null)
            {
                Close(existingByKey, null);
                entry.Completion.TrySetResult(null);
                return entry.ClosedTask;
            }
        }

        OverlayEntry? existingSameContent = _stack.FirstOrDefault(e => ReferenceEquals(e.Content, entry.Content));
        if (existingSameContent is not null)
        {
            return existingSameContent.ClosedTask;
        }

        entry.Host = this;
        entry.PreviousFocus = Keyboard.FocusedElement;
        _stack.Add(entry);
        UpdateOverlayState();

        if (_modalLayer is not null)
        {
            var layerContainer = CreateEntryContainer(entry);
            entry.ContainerElement = layerContainer;
            _modalLayer.Children.Add(layerContainer);
            UpdateBackdropBrushes();
            AnimateEntrance(entry, layerContainer);
            FocusEntry(layerContainer);
        }

        return entry.ClosedTask;
    }

    /// <summary>
    /// Convenience overload to show arbitrary content as a centered modal overlay.
    /// </summary>
    public Task<object?> ShowAsync(
        object content,
        bool closeOnBackdropClick = true,
        bool closeOnEscape = true,
        OverlayAnimationStyle animationStyle = OverlayAnimationStyle.FadeScale)
    {
        var entry = new OverlayEntry(content)
        {
            CloseOnBackdropClick = closeOnBackdropClick,
            CloseOnEscape = closeOnEscape,
            AnimationStyle = animationStyle
        };
        return ShowAsync(entry);
    }

    /// <summary>
    /// Closes the specified overlay entry and restores focus to the element focused before it opened.
    /// </summary>
    public bool Close(OverlayEntry entry, object? result = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!_stack.Remove(entry))
        {
            return false;
        }

        if (_modalLayer is not null && entry.ContainerElement is Grid layerContainer)
        {
            AnimateExitAndRemove(entry, layerContainer);
        }
        else if (_modalLayer is not null && entry.ContainerElement is not null)
        {
            _modalLayer.Children.Remove(entry.ContainerElement);
        }

        entry.ContainerElement = null;
        entry.BackdropElement = null;
        entry.Host = null;
        UpdateOverlayState();
        UpdateBackdropBrushes();

        // Restore focus to either the next top overlay or the element focused before this entry opened.
        if (_stack.Count > 0 && _stack[^1].ContainerElement is { } nextTop)
        {
            FocusEntry(nextTop);
        }
        else if (entry.PreviousFocus is UIElement { IsVisible: true, IsEnabled: true } prevFocus)
        {
            Dispatcher.BeginInvoke(() => Keyboard.Focus(prevFocus));
        }

        entry.Completion.TrySetResult(result);
        return true;
    }

    /// <summary>
    /// Closes the topmost modal overlay, if any.
    /// </summary>
    public bool CloseTop(object? result = null)
    {
        if (_stack.Count == 0)
        {
            return false;
        }

        return Close(_stack[^1], result);
    }

    /// <summary>
    /// Closes all currently open modal overlays.
    /// </summary>
    public void CloseAll()
    {
        while (_stack.Count > 0)
        {
            Close(_stack[^1], null);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        lock (HostLock)
        {
            PruneDeadHosts();
            if (!RegisteredHosts.Any(wr => wr.TryGetTarget(out var h) && ReferenceEquals(h, this)))
            {
                RegisteredHosts.Add(new WeakReference<OverlayHost>(this));
            }
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        lock (HostLock)
        {
            RegisteredHosts.RemoveAll(wr => !wr.TryGetTarget(out var h) || ReferenceEquals(h, this));
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _stack.Count > 0)
        {
            OverlayEntry top = _stack[^1];
            if (top.CloseOnEscape)
            {
                Close(top, null);
                e.Handled = true;
            }
        }
    }

    private void UpdateOverlayState()
    {
        SetValue(ActiveOverlayCountPropertyKey, _stack.Count);
        SetValue(HasActiveOverlayPropertyKey, _stack.Count > 0);
    }

    private void RebuildModalVisuals()
    {
        if (_modalLayer is null)
        {
            return;
        }

        _modalLayer.Children.Clear();
        foreach (OverlayEntry entry in _stack)
        {
            var container = CreateEntryContainer(entry);
            entry.ContainerElement = container;
            _modalLayer.Children.Add(container);
        }

        UpdateBackdropBrushes();
    }

    private void UpdateBackdropBrushes()
    {
        int topIndex = _stack.Count - 1;
        for (int i = 0; i < _stack.Count; i++)
        {
            OverlayEntry entry = _stack[i];
            if (entry.BackdropElement is not { } backdrop)
            {
                continue;
            }

            if (i == topIndex)
            {
                if (entry.BackdropBrush is not null)
                {
                    backdrop.Background = entry.BackdropBrush;
                }
                else
                {
                    backdrop.SetResourceReference(Border.BackgroundProperty, ThemeResourceKeys.BrushBackdrop);
                }
            }
            else
            {
                // Keep lower stacked backdrops hit-testable without compounding dimming opacity.
                backdrop.Background = Brushes.Transparent;
            }
        }
    }

    private Grid CreateEntryContainer(OverlayEntry entry)
    {
        var layerGrid = new Grid
        {
            SnapsToDevicePixels = true,
            UseLayoutRounding = true
        };

        // Trap Tab/Directional focus inside this modal layer.
        KeyboardNavigation.SetTabNavigation(layerGrid, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(layerGrid, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(layerGrid, KeyboardNavigationMode.Cycle);

        var backdrop = new Border();
        entry.BackdropElement = backdrop;
        if (entry.BackdropBrush is not null)
        {
            backdrop.Background = entry.BackdropBrush;
        }
        else
        {
            backdrop.SetResourceReference(Border.BackgroundProperty, ThemeResourceKeys.BrushBackdrop);
        }

        backdrop.MouseLeftButtonDown += (_, args) =>
        {
            if (entry.CloseOnBackdropClick && ReferenceEquals(args.OriginalSource, backdrop))
            {
                Close(entry, null);
                args.Handled = true;
            }
        };

        var presenterHost = new ContentPresenter
        {
            Content = entry.Content,
            HorizontalAlignment = entry.HorizontalAlignment,
            VerticalAlignment = entry.VerticalAlignment,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };

        layerGrid.Children.Add(backdrop);
        layerGrid.Children.Add(presenterHost);
        return layerGrid;
    }

    private static void AnimateEntrance(OverlayEntry entry, Grid layerContainer)
    {
        if (entry.AnimationStyle == OverlayAnimationStyle.None || MotionHelper.IsReducedMotionEnabled)
        {
            return;
        }

        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationNormal);
        IEasingFunction ease = MotionHelper.EaseDecel;

        if (layerContainer.Children[0] is Border backdrop)
        {
            backdrop.Opacity = 0;
            backdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = MotionHelper.EaseOut });
        }

        if (layerContainer.Children[1] is ContentPresenter content)
        {
            content.Opacity = 0;
            var opacityAnim = new DoubleAnimation(0, 1, duration) { EasingFunction = ease };
            MotionHelper.AttachTransientCache(content, opacityAnim);
            content.BeginAnimation(OpacityProperty, opacityAnim);

            switch (entry.AnimationStyle)
            {
                case OverlayAnimationStyle.FadeScale:
                    var scale = new ScaleTransform(0.96, 0.96);
                    content.RenderTransform = scale;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1.0, duration) { EasingFunction = ease });
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1.0, duration) { EasingFunction = ease });
                    break;

                case OverlayAnimationStyle.SlideRight:
                    AnimateSlide(content, 24, 0, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideLeft:
                    AnimateSlide(content, -24, 0, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideTop:
                    AnimateSlide(content, 0, -24, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideBottom:
                    AnimateSlide(content, 0, 24, duration, ease);
                    break;
            }
        }
    }

    private void AnimateExitAndRemove(OverlayEntry entry, Grid layerContainer)
    {
        if (_modalLayer is null)
        {
            return;
        }

        if (entry.AnimationStyle == OverlayAnimationStyle.None || MotionHelper.IsReducedMotionEnabled || !IsLoaded)
        {
            _modalLayer.Children.Remove(layerContainer);
            return;
        }

        layerContainer.IsHitTestVisible = false;
        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationExit);
        IEasingFunction ease = MotionHelper.EaseIn;

        Panel modalLayer = _modalLayer;
        void RemoveLayer(object? _, EventArgs __) => modalLayer.Children.Remove(layerContainer);

        if (layerContainer.Children.Count > 0 && layerContainer.Children[0] is Border backdrop)
        {
            backdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(0, duration) { EasingFunction = ease });
        }

        if (layerContainer.Children.Count > 1 && layerContainer.Children[1] is ContentPresenter content)
        {
            var opacityAnim = new DoubleAnimation(0, duration) { EasingFunction = ease };
            opacityAnim.Completed += RemoveLayer;
            MotionHelper.AttachTransientCache(content, opacityAnim);
            content.BeginAnimation(OpacityProperty, opacityAnim);

            switch (entry.AnimationStyle)
            {
                case OverlayAnimationStyle.FadeScale:
                    var scale = content.RenderTransform as ScaleTransform;
                    if (scale is null || scale.IsFrozen)
                    {
                        scale = new ScaleTransform(1.0, 1.0);
                        content.RenderTransform = scale;
                    }

                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, duration) { EasingFunction = ease });
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, duration) { EasingFunction = ease });
                    break;

                case OverlayAnimationStyle.SlideRight:
                    AnimateSlideOut(content, 24, 0, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideLeft:
                    AnimateSlideOut(content, -24, 0, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideTop:
                    AnimateSlideOut(content, 0, -24, duration, ease);
                    break;

                case OverlayAnimationStyle.SlideBottom:
                    AnimateSlideOut(content, 0, 24, duration, ease);
                    break;
            }
        }
        else
        {
            modalLayer.Children.Remove(layerContainer);
        }
    }

    private static void AnimateSlideOut(UIElement element, double toX, double toY, Duration duration, IEasingFunction ease)
    {
        if (element.RenderTransform is not TranslateTransform translate || translate.IsFrozen)
        {
            translate = new TranslateTransform();
            element.RenderTransform = translate;
        }

        if (toX != 0)
        {
            translate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(toX, duration) { EasingFunction = ease });
        }

        if (toY != 0)
        {
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(toY, duration) { EasingFunction = ease });
        }
    }

    private static void AnimateSlide(UIElement element, double fromX, double fromY, Duration duration, IEasingFunction ease)
    {
        var translate = new TranslateTransform(fromX, fromY);
        element.RenderTransform = translate;
        if (fromX != 0)
        {
            translate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(fromX, 0, duration) { EasingFunction = ease });
        }

        if (fromY != 0)
        {
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(fromY, 0, duration) { EasingFunction = ease });
        }
    }

    private void FocusEntry(FrameworkElement container)
    {
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () =>
        {
            container.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        });
    }

    private static void PruneDeadHosts()
    {
        RegisteredHosts.RemoveAll(wr => !wr.TryGetTarget(out _));
    }
}
