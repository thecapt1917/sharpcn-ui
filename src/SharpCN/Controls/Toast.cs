using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Semantic visual variants for Sonner-style <see cref="ToastItem"/> notifications.
/// </summary>
public enum ToastVariant
{
    /// <summary>Neutral popover surface.</summary>
    Default,
    /// <summary>Positive success confirmation.</summary>
    Success,
    /// <summary>Informational notice.</summary>
    Info,
    /// <summary>Cautionary warning.</summary>
    Warning,
    /// <summary>Error / destructive notification.</summary>
    Destructive
}

/// <summary>
/// Corner or edge position where the <see cref="Toaster"/> stacks notifications.
/// </summary>
public enum ToastPosition
{
    /// <summary>Bottom-right corner (default).</summary>
    BottomRight,
    /// <summary>Bottom-left corner.</summary>
    BottomLeft,
    /// <summary>Bottom-center edge.</summary>
    BottomCenter,
    /// <summary>Top-right corner.</summary>
    TopRight,
    /// <summary>Top-left corner.</summary>
    TopLeft,
    /// <summary>Top-center edge.</summary>
    TopCenter
}

/// <summary>
/// Represents a single Sonner-style toast notification item.
/// </summary>
public sealed class ToastItem
{
    /// <summary>Initializes a new instance of the <see cref="ToastItem"/> class.</summary>
    public ToastItem(
        string title,
        string? description = null,
        ToastVariant variant = ToastVariant.Default,
        string? actionLabel = null,
        Action? onAction = null,
        int durationMs = 4000,
        bool isDismissible = true)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        Variant = variant;
        ActionLabel = actionLabel;
        OnAction = onAction;
        DurationMs = durationMs;
        IsDismissible = isDismissible;
    }

    /// <summary>Gets the unique identifier of this toast.</summary>
    public Guid Id { get; }

    /// <summary>Gets the toast headline.</summary>
    public string Title { get; }

    /// <summary>Gets the optional supporting description text.</summary>
    public string? Description { get; }

    /// <summary>Gets the semantic variant of this toast.</summary>
    public ToastVariant Variant { get; }

    /// <summary>Gets the optional action button text.</summary>
    public string? ActionLabel { get; }

    /// <summary>Gets the optional callback invoked when the action button is clicked.</summary>
    public Action? OnAction { get; }

    /// <summary>Gets the auto-dismiss duration in milliseconds (0 disables auto-dismiss).</summary>
    public int DurationMs { get; }

    /// <summary>Gets whether the user can manually dismiss this toast.</summary>
    public bool IsDismissible { get; }

    /// <summary>Gets whether an action button should be displayed.</summary>
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionLabel);

    /// <summary>Gets the resolved icon for <see cref="Variant"/>.</summary>
    public SharpIconKind IconKind => Variant switch
    {
        ToastVariant.Success => SharpIconKind.CheckCircle2,
        ToastVariant.Info => SharpIconKind.Info,
        ToastVariant.Warning => SharpIconKind.TriangleAlert,
        ToastVariant.Destructive => SharpIconKind.AlertCircle,
        _ => SharpIconKind.None
    };

    /// <summary>Gets whether this toast displays a semantic leading icon.</summary>
    public bool HasIcon => IconKind != SharpIconKind.None;
}

/// <summary>
/// Renders a single toast notification card with auto-dismiss timer and pause-on-hover behavior.
/// </summary>
[TemplatePart(Name = PartActionButton, Type = typeof(System.Windows.Controls.Primitives.ButtonBase))]
[TemplatePart(Name = PartCloseButton, Type = typeof(System.Windows.Controls.Primitives.ButtonBase))]
public class ToastCard : Control
{
    private const string PartActionButton = "PART_ActionButton";
    private const string PartCloseButton = "PART_CloseButton";

    private System.Windows.Controls.Primitives.ButtonBase? _actionButton;
    private System.Windows.Controls.Primitives.ButtonBase? _closeButton;
    private DispatcherTimer? _timer;
    private DateTime _timerStartedUtc;
    private TimeSpan _remaining;

    /// <summary>Identifies the <see cref="Item"/> dependency property.</summary>
    public static readonly DependencyProperty ItemProperty =
        DependencyProperty.Register(
            nameof(Item),
            typeof(ToastItem),
            typeof(ToastCard),
            new FrameworkPropertyMetadata(null, OnItemChanged));

    static ToastCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToastCard),
            new FrameworkPropertyMetadata(typeof(ToastCard)));
    }

    /// <summary>Initializes a new instance of the <see cref="ToastCard"/> class.</summary>
    public ToastCard()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the <see cref="ToastItem"/> rendered by this card.</summary>
    public ToastItem? Item
    {
        get => (ToastItem?)GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachButtons();
        base.OnApplyTemplate();

        _actionButton = GetTemplateChild(PartActionButton) as System.Windows.Controls.Primitives.ButtonBase;
        _closeButton = GetTemplateChild(PartCloseButton) as System.Windows.Controls.Primitives.ButtonBase;
        AttachButtons();
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        PauseTimer();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsParentToasterExpanded())
        {
            ResumeTimer();
        }
    }

    private bool IsParentToasterExpanded()
    {
        DependencyObject? current = System.Windows.Media.VisualTreeHelper.GetParent(this);
        while (current is not null)
        {
            if (current is Toaster toaster)
            {
                return toaster.IsExpanded;
            }

            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private static void OnItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToastCard card && card.IsLoaded)
        {
            card.StartTimer();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachButtons();
        StartTimer();
        AnimateEntrance();
    }

    private void AttachButtons()
    {
        if (_actionButton is not null)
        {
            _actionButton.Click -= OnActionClick;
            _actionButton.Click += OnActionClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
            _closeButton.Click += OnCloseClick;
        }
    }

    private void AnimateEntrance()
    {
        if (MotionHelper.IsReducedMotionEnabled)
        {
            return;
        }

        bool isTop = IsParentToasterTop();
        double startY = isTop ? -56.0 : 56.0;
        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationToast);
        var translate = new System.Windows.Media.TranslateTransform(0, startY);
        RenderTransform = translate;
        Opacity = 0;

        var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0, 1, duration)
        {
            EasingFunction = MotionHelper.EaseSonner
        };
        MotionHelper.AttachTransientCache(this, opacityAnim);
        BeginAnimation(OpacityProperty, opacityAnim);
        translate.BeginAnimation(
            System.Windows.Media.TranslateTransform.YProperty,
            new System.Windows.Media.Animation.DoubleAnimation(startY, 0, duration)
            {
                EasingFunction = MotionHelper.EaseSonner
            });
    }

    private bool IsParentToasterTop()
    {
        DependencyObject? current = System.Windows.Media.VisualTreeHelper.GetParent(this);
        while (current is not null)
        {
            if (current is Toaster toaster)
            {
                return toaster.Position is ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight;
            }

            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopTimer();
        DetachButtons();
    }

    private void StartTimer()
    {
        if (Item is null || Item.DurationMs <= 0)
        {
            _timer?.Stop();
            return;
        }

        _remaining = TimeSpan.FromMilliseconds(Item.DurationMs);
        _timerStartedUtc = DateTime.UtcNow;
        if (_timer is null)
        {
            _timer = new DispatcherTimer();
            _timer.Tick += OnTimerTick;
        }
        else
        {
            _timer.Stop();
        }

        _timer.Interval = _remaining;
        _timer.Start();
    }

    internal void PauseTimer()
    {
        if (_timer is null || !_timer.IsEnabled)
        {
            return;
        }

        _timer.Stop();
        TimeSpan elapsed = DateTime.UtcNow - _timerStartedUtc;
        _remaining = _remaining > elapsed ? _remaining - elapsed : TimeSpan.FromMilliseconds(250);
    }

    internal void ResumeTimer()
    {
        if (_timer is null || _timer.IsEnabled || _remaining <= TimeSpan.Zero)
        {
            return;
        }

        _timer.Interval = _remaining;
        _timerStartedUtc = DateTime.UtcNow;
        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer is not null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }
    }

    private bool _isDismissing;

    private void OnTimerTick(object? sender, EventArgs e)
    {
        StopTimer();
        DismissWithAnimation();
    }

    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (Item is not null)
        {
            Item.OnAction?.Invoke();
            DismissWithAnimation();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        DismissWithAnimation();
    }

    private void DismissWithAnimation()
    {
        if (_isDismissing || Item is null)
        {
            return;
        }

        _isDismissing = true;
        StopTimer();
        Guid id = Item.Id;

        if (!IsLoaded || MotionHelper.IsReducedMotionEnabled)
        {
            ToastService.Dismiss(id);
            return;
        }

        IsHitTestVisible = false;
        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationExit);
        if (RenderTransform is not System.Windows.Media.TranslateTransform translate || translate.IsFrozen)
        {
            translate = new System.Windows.Media.TranslateTransform();
            RenderTransform = translate;
        }

        var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0, duration)
        {
            EasingFunction = MotionHelper.EaseIn
        };
        opacityAnim.Completed += (_, _) => ToastService.Dismiss(id);
        MotionHelper.AttachTransientCache(this, opacityAnim);

        BeginAnimation(OpacityProperty, opacityAnim);
        translate.BeginAnimation(
            System.Windows.Media.TranslateTransform.XProperty,
            new System.Windows.Media.Animation.DoubleAnimation(24, duration)
            {
                EasingFunction = MotionHelper.EaseIn
            });
    }

    private void DetachButtons()
    {
        if (_actionButton is not null)
        {
            _actionButton.Click -= OnActionClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }
    }
}

/// <summary>
/// Container control hosted inside <see cref="OverlayHost.ToastLayerContent"/> that stacks active
/// <see cref="ToastItem"/> notifications as a Sonner-style depth deck and smoothly expands them on hover.
/// </summary>
public class Toaster : ItemsControl
{
    private const double CollapsedStepOffset = 12.0;
    private const double CollapsedScaleStep = 0.06;
    private const double ExpandedGap = 10.0;
    private const int MaxCollapsedPeek = 3;

    private static readonly DependencyPropertyKey IsExpandedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsExpanded),
            typeof(bool),
            typeof(Toaster),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsExpanded"/> read-only dependency property.</summary>
    public static readonly DependencyProperty IsExpandedProperty = IsExpandedPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="Position"/> dependency property.</summary>
    public static readonly DependencyProperty PositionProperty =
        DependencyProperty.Register(
            nameof(Position),
            typeof(ToastPosition),
            typeof(Toaster),
            new FrameworkPropertyMetadata(ToastPosition.BottomRight, OnPositionChanged));

    static Toaster()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Toaster),
            new FrameworkPropertyMetadata(typeof(Toaster)));
        FocusableProperty.OverrideMetadata(
            typeof(Toaster),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Toaster"/> class.</summary>
    public Toaster()
    {
        UpdateAlignment();
        ItemContainerGenerator.StatusChanged += OnContainerStatusChanged;
        Loaded += (_, _) => UpdateStackLayout(animate: false);
    }

    /// <summary>Gets or sets the corner or edge where toasts are anchored.</summary>
    public ToastPosition Position
    {
        get => (ToastPosition)GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Gets whether the toast deck is currently expanded (hovered).</summary>
    public bool IsExpanded => (bool)GetValue(IsExpandedProperty);

    /// <inheritdoc />
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (Items.Count == 0 && IsExpanded)
        {
            SetValue(IsExpandedPropertyKey, false);
        }

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            () => UpdateStackLayout(animate: true));
    }

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is FrameworkElement container)
        {
            container.SizeChanged -= OnContainerSizeChanged;
            container.SizeChanged += OnContainerSizeChanged;
            EnsureContainerTransforms(container);
        }
    }

    /// <inheritdoc />
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is FrameworkElement container)
        {
            container.SizeChanged -= OnContainerSizeChanged;
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (Items.Count > 0)
        {
            SetExpanded(true);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsMouseOver)
        {
            SetExpanded(false);
        }
    }

    private void SetExpanded(bool expanded)
    {
        if (IsExpanded == expanded)
        {
            return;
        }

        SetValue(IsExpandedPropertyKey, expanded);
        SetAllTimersPaused(expanded);
        UpdateStackLayout(animate: true);
    }

    private void SetAllTimersPaused(bool pause)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is DependencyObject container
                && FindToastCard(container) is { } card)
            {
                if (pause)
                {
                    card.PauseTimer();
                }
                else
                {
                    card.ResumeTimer();
                }
            }
        }
    }

    private static ToastCard? FindToastCard(DependencyObject root)
    {
        if (root is ToastCard card)
        {
            return card;
        }

        int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (FindToastCard(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void OnContainerStatusChanged(object? sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status == System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated)
        {
            Dispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                () => UpdateStackLayout(animate: true));
        }
    }

    private void OnContainerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (Math.Abs(e.NewSize.Height - e.PreviousSize.Height) > 0.5)
        {
            UpdateStackLayout(animate: IsLoaded);
        }
    }

    private static (System.Windows.Media.ScaleTransform Scale, System.Windows.Media.TranslateTransform Translate) EnsureContainerTransforms(FrameworkElement container)
    {
        if (container.RenderTransform is System.Windows.Media.TransformGroup group
            && !group.IsFrozen
            && group.Children.Count == 2
            && group.Children[0] is System.Windows.Media.ScaleTransform existingScale
            && group.Children[1] is System.Windows.Media.TranslateTransform existingTranslate)
        {
            return (existingScale, existingTranslate);
        }

        var scale = new System.Windows.Media.ScaleTransform(1.0, 1.0);
        var translate = new System.Windows.Media.TranslateTransform(0.0, 0.0);
        var newGroup = new System.Windows.Media.TransformGroup();
        newGroup.Children.Add(scale);
        newGroup.Children.Add(translate);
        container.RenderTransform = newGroup;
        return (scale, translate);
    }

    private void UpdateStackLayout(bool animate)
    {
        int count = Items.Count;
        if (count == 0)
        {
            MinHeight = 0;
            IsHitTestVisible = false;
            return;
        }

        IsHitTestVisible = true;
        bool isTop = Position is ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight;
        double direction = isTop ? 1.0 : -1.0;
        Point transformOrigin = isTop ? new Point(0.5, 1.0) : new Point(0.5, 0.0);
        VerticalAlignment itemVerticalAlignment = isTop ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        bool shouldAnimate = animate && IsLoaded && !MotionHelper.IsReducedMotionEnabled;
        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationToast);

        // Collect containers from newest (depth 0) to oldest (depth count - 1).
        var containers = new List<FrameworkElement>(count);
        for (int i = count - 1; i >= 0; i--)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement container)
            {
                containers.Add(container);
            }
        }

        if (containers.Count == 0)
        {
            return;
        }

        double cumulativeExpandedOffset = 0.0;
        double frontHeight = GetEffectiveHeight(containers[0]);

        for (int depth = 0; depth < containers.Count; depth++)
        {
            FrameworkElement container = containers[depth];
            container.VerticalAlignment = itemVerticalAlignment;
            container.HorizontalAlignment = HorizontalAlignment.Center;
            container.RenderTransformOrigin = transformOrigin;
            Panel.SetZIndex(container, 100 - depth);

            double targetScale;
            double targetY;
            double targetOpacity;
            bool hitTestable;

            if (IsExpanded)
            {
                targetScale = 1.0;
                targetY = direction * cumulativeExpandedOffset;
                targetOpacity = 1.0;
                hitTestable = true;
                cumulativeExpandedOffset += GetEffectiveHeight(container) + ExpandedGap;
            }
            else
            {
                if (depth < MaxCollapsedPeek)
                {
                    targetScale = Math.Max(0.80, 1.0 - (depth * CollapsedScaleStep));
                    targetY = direction * (depth * CollapsedStepOffset);
                    targetOpacity = depth switch
                    {
                        0 => 1.0,
                        1 => 0.92,
                        _ => 0.78
                    };
                    hitTestable = depth == 0;
                }
                else
                {
                    targetScale = 0.82;
                    targetY = direction * ((MaxCollapsedPeek - 1) * CollapsedStepOffset + 6.0);
                    targetOpacity = 0.0;
                    hitTestable = false;
                }
            }

            container.IsHitTestVisible = hitTestable;
            var (scale, translate) = EnsureContainerTransforms(container);

            if (shouldAnimate)
            {
                var translateAnim = new System.Windows.Media.Animation.DoubleAnimation(targetY, duration)
                {
                    EasingFunction = MotionHelper.EaseSonner
                };
                MotionHelper.AttachTransientCache(container, translateAnim);

                scale.BeginAnimation(
                    System.Windows.Media.ScaleTransform.ScaleXProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(targetScale, duration) { EasingFunction = MotionHelper.EaseSonner });
                scale.BeginAnimation(
                    System.Windows.Media.ScaleTransform.ScaleYProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(targetScale, duration) { EasingFunction = MotionHelper.EaseSonner });
                translate.BeginAnimation(
                    System.Windows.Media.TranslateTransform.YProperty,
                    translateAnim);
                container.BeginAnimation(
                    OpacityProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(targetOpacity, duration) { EasingFunction = MotionHelper.EaseSonner });
            }
            else
            {
                scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, null);
                translate.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, null);
                container.BeginAnimation(OpacityProperty, null);
                scale.ScaleX = targetScale;
                scale.ScaleY = targetScale;
                translate.Y = targetY;
                container.Opacity = targetOpacity;
            }
        }

        // Size the transparent hit-test envelope so hovering gaps between expanded toasts never flickers.
        if (IsExpanded)
        {
            MinHeight = Math.Max(frontHeight, cumulativeExpandedOffset - ExpandedGap);
        }
        else
        {
            int visiblePeekCount = Math.Min(containers.Count, MaxCollapsedPeek);
            MinHeight = frontHeight + ((visiblePeekCount - 1) * CollapsedStepOffset);
        }
    }

    private static double GetEffectiveHeight(FrameworkElement element)
    {
        if (element.ActualHeight > 1.0)
        {
            return element.ActualHeight;
        }

        if (element.DesiredSize.Height > 1.0)
        {
            return element.DesiredSize.Height;
        }

        return 66.0;
    }

    private static void OnPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Toaster toaster)
        {
            toaster.UpdateAlignment();
            toaster.UpdateStackLayout(animate: false);
        }
    }

    private void UpdateAlignment()
    {
        HorizontalAlignment = Position switch
        {
            ToastPosition.TopLeft or ToastPosition.BottomLeft => HorizontalAlignment.Left,
            ToastPosition.TopCenter or ToastPosition.BottomCenter => HorizontalAlignment.Center,
            _ => HorizontalAlignment.Right
        };

        VerticalAlignment = Position switch
        {
            ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight => VerticalAlignment.Top,
            _ => VerticalAlignment.Bottom
        };
    }
}

/// <summary>
/// Application-wide Sonner-style toast notification service that automatically attaches a <see cref="Toaster"/>
/// to the active <see cref="OverlayHost"/>.
/// </summary>
public static class ToastService
{
    private static readonly object SyncLock = new();
    private static readonly ObservableCollection<ToastItem> ItemsInternal = [];
    private static ToastPosition _position = ToastPosition.BottomRight;
    private static int _maxVisible = 5;

    static ToastService()
    {
        System.Windows.Data.BindingOperations.EnableCollectionSynchronization(ItemsInternal, SyncLock);
        System.Windows.Data.BindingOperations.EnableCollectionSynchronization(ActiveToasts, SyncLock);
    }

    /// <summary>Gets the read-only observable collection of currently active toasts.</summary>
    public static ReadOnlyObservableCollection<ToastItem> ActiveToasts { get; } = new(ItemsInternal);

    /// <summary>Gets or sets the screen position used for the <see cref="Toaster"/>.</summary>
    public static ToastPosition Position
    {
        get
        {
            lock (SyncLock)
            {
                return _position;
            }
        }
        set
        {
            lock (SyncLock)
            {
                _position = value;
            }

            var toaster = OverlayHost.GetDefault()?.ToastLayerContent as Toaster;
            if (toaster is not null)
            {
                toaster.Dispatcher.BeginInvoke(new Action(() => toaster.Position = value));
            }
        }
    }

    /// <summary>Gets or sets the maximum number of simultaneous visible toasts (default 5).</summary>
    public static int MaxVisible
    {
        get
        {
            lock (SyncLock)
            {
                return _maxVisible;
            }
        }
        set
        {
            lock (SyncLock)
            {
                _maxVisible = Math.Max(1, value);
            }
        }
    }

    /// <summary>Displays a new toast notification and returns its unique identifier.</summary>
    public static Guid Show(
        string title,
        string? description = null,
        ToastVariant variant = ToastVariant.Default,
        string? actionLabel = null,
        Action? onAction = null,
        int durationMs = 4000,
        DependencyObject? owner = null)
    {
        var item = new ToastItem(title, description, variant, actionLabel, onAction, durationMs);
        EnsureToasterAttached(owner);

        lock (SyncLock)
        {
            while (ItemsInternal.Count >= _maxVisible)
            {
                ItemsInternal.RemoveAt(0);
            }

            ItemsInternal.Add(item);
        }
        return item.Id;
    }

    /// <summary>Displays a success toast notification.</summary>
    public static Guid Success(string title, string? description = null, string? actionLabel = null, Action? onAction = null, int durationMs = 4000, DependencyObject? owner = null) =>
        Show(title, description, ToastVariant.Success, actionLabel, onAction, durationMs, owner);

    /// <summary>Displays an informational toast notification.</summary>
    public static Guid Info(string title, string? description = null, string? actionLabel = null, Action? onAction = null, int durationMs = 4000, DependencyObject? owner = null) =>
        Show(title, description, ToastVariant.Info, actionLabel, onAction, durationMs, owner);

    /// <summary>Displays a warning toast notification.</summary>
    public static Guid Warning(string title, string? description = null, string? actionLabel = null, Action? onAction = null, int durationMs = 4500, DependencyObject? owner = null) =>
        Show(title, description, ToastVariant.Warning, actionLabel, onAction, durationMs, owner);

    /// <summary>Displays an error / destructive toast notification.</summary>
    public static Guid Error(string title, string? description = null, string? actionLabel = null, Action? onAction = null, int durationMs = 5000, DependencyObject? owner = null) =>
        Show(title, description, ToastVariant.Destructive, actionLabel, onAction, durationMs, owner);

    /// <summary>Dismisses the toast with the specified <paramref name="id"/>.</summary>
    public static bool Dismiss(Guid id)
    {
        lock (SyncLock)
        {
            for (int i = 0; i < ItemsInternal.Count; i++)
            {
                if (ItemsInternal[i].Id == id)
                {
                    ItemsInternal.RemoveAt(i);
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Dismisses all active toast notifications.</summary>
    public static void DismissAll()
    {
        lock (SyncLock)
        {
            ItemsInternal.Clear();
        }
    }

    private static void EnsureToasterAttached(DependencyObject? owner)
    {
        OverlayHost? host = OverlayHost.GetFor(owner);
        if (host is null)
        {
            return;
        }

        if (!host.CheckAccess())
        {
            host.Dispatcher.BeginInvoke(new Action(() => EnsureToasterAttached(owner)));
            return;
        }

        if (host.ToastLayerContent is Toaster existing)
        {
            existing.Position = Position;
            return;
        }

        host.ToastLayerContent = new Toaster
        {
            ItemsSource = ActiveToasts,
            Position = Position
        };
    }
}
