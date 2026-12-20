using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SharpCN.Interop;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// High-contrast shadcn-style tooltip wrapper anchored to its <see cref="ContentControl.Content"/>
/// with configurable hover delay and 12 <see cref="SharpPopupPlacement"/> positions.
/// </summary>
[TemplatePart(Name = PartTriggerHost, Type = typeof(UIElement))]
public class Tooltip : ContentControl
{
    private const string PartTriggerHost = "PART_TriggerHost";

    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _hoverWatchTimer;
    private UIElement? _triggerHost;
    private Window? _hookedWindow;

    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(object),
            typeof(Tooltip),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(SharpPopupPlacement),
            typeof(Tooltip),
            new FrameworkPropertyMetadata(SharpPopupPlacement.TopCenter));

    /// <summary>Identifies the <see cref="DelayMs"/> dependency property.</summary>
    public static readonly DependencyProperty DelayMsProperty =
        DependencyProperty.Register(
            nameof(DelayMs),
            typeof(int),
            typeof(Tooltip),
            new FrameworkPropertyMetadata(250));

    /// <summary>Identifies the <see cref="SideOffset"/> dependency property.</summary>
    public static readonly DependencyProperty SideOffsetProperty =
        DependencyProperty.Register(
            nameof(SideOffset),
            typeof(double),
            typeof(Tooltip),
            new FrameworkPropertyMetadata(6.0));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Tooltip),
            new FrameworkPropertyMetadata(false, OnIsOpenChanged));

    static Tooltip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Tooltip),
            new FrameworkPropertyMetadata(typeof(Tooltip)));
        FocusableProperty.OverrideMetadata(
            typeof(Tooltip),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="Tooltip"/> class.</summary>
    public Tooltip()
    {
        Unloaded += OnUnloaded;
        IsVisibleChanged += OnIsVisibleChanged;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    /// <summary>Gets or sets the tooltip text or content shown in the floating pill.</summary>
    public object? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the placement of the tooltip relative to its child content (default TopCenter).</summary>
    public SharpPopupPlacement Placement
    {
        get => (SharpPopupPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Gets or sets the hover delay in milliseconds before opening (default 250).</summary>
    public int DelayMs
    {
        get => (int)GetValue(DelayMsProperty);
        set => SetValue(DelayMsProperty, value);
    }

    /// <summary>Gets or sets the gap in DIPs between the trigger and the tooltip (default 6).</summary>
    public double SideOffset
    {
        get => (double)GetValue(SideOffsetProperty);
        set => SetValue(SideOffsetProperty, value);
    }

    /// <summary>Gets or sets whether the tooltip is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachTriggerHost();
        base.OnApplyTemplate();

        _triggerHost = GetTemplateChild(PartTriggerHost) as UIElement;
        if (_triggerHost is not null)
        {
            _triggerHost.MouseEnter += OnTriggerMouseEnter;
            _triggerHost.MouseLeave += OnTriggerMouseLeave;
            _triggerHost.PreviewMouseDown += OnTriggerPreviewMouseDown;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (_triggerHost is null)
        {
            StartOpenDelay();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsCursorInsideTrigger())
        {
            CloseImmediately();
        }
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        CloseImmediately();
    }

    /// <inheritdoc />
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (!IsCursorInsideTrigger())
        {
            CloseImmediately();
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == VisibilityProperty && Visibility != Visibility.Visible)
        {
            CloseImmediately();
        }
    }

    private void OnTriggerMouseEnter(object sender, MouseEventArgs e) => StartOpenDelay();

    private void OnTriggerMouseLeave(object sender, MouseEventArgs e)
    {
        if (!IsCursorInsideTrigger())
        {
            CloseImmediately();
        }
    }

    private void OnTriggerPreviewMouseDown(object sender, MouseButtonEventArgs e) => CloseImmediately();

    private void StartOpenDelay()
    {
        if (IsOpen || Text is null || !IsVisible || !IsEnabled)
        {
            return;
        }

        if (DelayMs <= 0)
        {
            IsOpen = true;
            return;
        }

        if (_openTimer is null)
        {
            _openTimer = new DispatcherTimer();
            _openTimer.Tick += OnOpenTimerTick;
        }
        else
        {
            _openTimer.Stop();
        }

        _openTimer.Interval = TimeSpan.FromMilliseconds(DelayMs);
        _openTimer.Start();
    }

    private void CloseImmediately()
    {
        _openTimer?.Stop();
        _hoverWatchTimer?.Stop();
        if (IsOpen)
        {
            IsOpen = false;
        }
    }

    private bool IsCursorInsideTrigger()
    {
        UIElement target = _triggerHost ?? this;
        if (!target.IsVisible)
        {
            return false;
        }

        if (PresentationSource.FromVisual(target) is not null && NativeMethods.GetCursorPos(out NativeMethods.POINT cursor))
        {
            try
            {
                Size size = target.RenderSize;
                if (size.Width > 0 && size.Height > 0)
                {
                    Point topLeft = target.PointToScreen(new Point(0, 0));
                    Point bottomRight = target.PointToScreen(new Point(size.Width, size.Height));
                    return cursor.X >= topLeft.X && cursor.X <= bottomRight.X &&
                           cursor.Y >= topLeft.Y && cursor.Y <= bottomRight.Y;
                }
            }
            catch
            {
                // Visual may have detached mid-transition; fall back to WPF IsMouseOver.
            }
        }

        return target.IsMouseOver;
    }

    private void OnOpenTimerTick(object? sender, EventArgs e)
    {
        _openTimer?.Stop();
        if (IsCursorInsideTrigger() && IsVisible && IsEnabled)
        {
            IsOpen = true;
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Tooltip tooltip)
        {
            if ((bool)e.NewValue)
            {
                tooltip.AttachWindowHooks();
                // The window PreviewMouseMove hook is cheaper than a timer; polling is fallback only.
                if (tooltip._hookedWindow is null)
                {
                    tooltip.StartHoverWatch();
                }
            }
            else
            {
                tooltip._hoverWatchTimer?.Stop();
                tooltip.DetachWindowHooks();
            }
        }
    }

    private void StartHoverWatch()
    {
        if (_hoverWatchTimer is null)
        {
            _hoverWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _hoverWatchTimer.Tick += OnHoverWatchTick;
        }

        _hoverWatchTimer.Start();
    }

    private void OnHoverWatchTick(object? sender, EventArgs e)
    {
        if (!IsOpen || !IsVisible || !IsEnabled || !IsCursorInsideTrigger())
        {
            CloseImmediately();
        }
    }

    private void AttachWindowHooks()
    {
        DetachWindowHooks();
        Window? window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        _hookedWindow = window;
        _hookedWindow.PreviewMouseMove += OnHostWindowPreviewMouseMove;
        _hookedWindow.Deactivated += OnHostWindowDismiss;
        _hookedWindow.LocationChanged += OnHostWindowDismiss;
    }

    private void DetachWindowHooks()
    {
        if (_hookedWindow is not null)
        {
            _hookedWindow.PreviewMouseMove -= OnHostWindowPreviewMouseMove;
            _hookedWindow.Deactivated -= OnHostWindowDismiss;
            _hookedWindow.LocationChanged -= OnHostWindowDismiss;
            _hookedWindow = null;
        }
    }

    private void OnHostWindowPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!IsCursorInsideTrigger())
        {
            CloseImmediately();
        }
    }

    private void OnHostWindowDismiss(object? sender, EventArgs e) => CloseImmediately();

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible)
        {
            CloseImmediately();
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            CloseImmediately();
        }
    }

    private void DetachTriggerHost()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.MouseEnter -= OnTriggerMouseEnter;
            _triggerHost.MouseLeave -= OnTriggerMouseLeave;
            _triggerHost.PreviewMouseDown -= OnTriggerPreviewMouseDown;
            _triggerHost = null;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachWindowHooks();
        DisposeTimers();
        IsOpen = false;
    }

    private void DisposeTimers()
    {
        if (_openTimer is not null)
        {
            _openTimer.Stop();
            _openTimer.Tick -= OnOpenTimerTick;
            _openTimer = null;
        }

        if (_hoverWatchTimer is not null)
        {
            _hoverWatchTimer.Stop();
            _hoverWatchTimer.Tick -= OnHoverWatchTick;
            _hoverWatchTimer = null;
        }
    }
}
