using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Displays a rich preview card when hovering over a <see cref="Trigger"/> element,
/// with configurable open/close delays and pointer handoff into the card surface.
/// </summary>
[TemplatePart(Name = PartTriggerHost, Type = typeof(UIElement))]
[TemplatePart(Name = PartCardSurface, Type = typeof(UIElement))]
public class HoverCard : ContentControl
{
    private const string PartTriggerHost = "PART_TriggerHost";
    private const string PartCardSurface = "PART_CardSurface";

    private UIElement? _triggerHost;
    private UIElement? _cardSurface;
    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _closeTimer;

    /// <summary>Identifies the <see cref="Trigger"/> dependency property.</summary>
    public static readonly DependencyProperty TriggerProperty =
        DependencyProperty.Register(
            nameof(Trigger),
            typeof(object),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="OpenDelayMs"/> dependency property.</summary>
    public static readonly DependencyProperty OpenDelayMsProperty =
        DependencyProperty.Register(
            nameof(OpenDelayMs),
            typeof(int),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(350));

    /// <summary>Identifies the <see cref="CloseDelayMs"/> dependency property.</summary>
    public static readonly DependencyProperty CloseDelayMsProperty =
        DependencyProperty.Register(
            nameof(CloseDelayMs),
            typeof(int),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(200));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(SharpPopupPlacement),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(SharpPopupPlacement.BottomStart));

    /// <summary>Identifies the <see cref="SideOffset"/> dependency property.</summary>
    public static readonly DependencyProperty SideOffsetProperty =
        DependencyProperty.Register(
            nameof(SideOffset),
            typeof(double),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(2.0));

    /// <summary>Identifies the <see cref="CardWidth"/> dependency property.</summary>
    public static readonly DependencyProperty CardWidthProperty =
        DependencyProperty.Register(
            nameof(CardWidth),
            typeof(double),
            typeof(HoverCard),
            new FrameworkPropertyMetadata(300.0));

    static HoverCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(HoverCard),
            new FrameworkPropertyMetadata(typeof(HoverCard)));
        FocusableProperty.OverrideMetadata(
            typeof(HoverCard),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="HoverCard"/> class.</summary>
    public HoverCard()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the element that triggers the hover card preview.</summary>
    public object? Trigger
    {
        get => GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>Gets or sets whether the hover card is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the hover delay before opening in milliseconds (default 350).</summary>
    public int OpenDelayMs
    {
        get => (int)GetValue(OpenDelayMsProperty);
        set => SetValue(OpenDelayMsProperty, value);
    }

    /// <summary>Gets or sets the delay after pointer leave before closing in milliseconds (default 200).</summary>
    public int CloseDelayMs
    {
        get => (int)GetValue(CloseDelayMsProperty);
        set => SetValue(CloseDelayMsProperty, value);
    }

    /// <summary>Gets or sets the placement relative to <see cref="Trigger"/> (default BottomStart).</summary>
    public SharpPopupPlacement Placement
    {
        get => (SharpPopupPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Gets or sets the gap in DIPs between trigger and card (default 6).</summary>
    public double SideOffset
    {
        get => (double)GetValue(SideOffsetProperty);
        set => SetValue(SideOffsetProperty, value);
    }

    /// <summary>Gets or sets the width of the preview card in DIPs (default 300).</summary>
    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();
        base.OnApplyTemplate();

        _triggerHost = GetTemplateChild(PartTriggerHost) as UIElement;
        _cardSurface = GetTemplateChild(PartCardSurface) as UIElement;

        if (_triggerHost is not null)
        {
            _triggerHost.MouseEnter += OnHoverEnter;
            _triggerHost.MouseLeave += OnHoverLeave;
        }

        if (_cardSurface is not null)
        {
            _cardSurface.MouseEnter += OnHoverEnter;
            _cardSurface.MouseLeave += OnHoverLeave;
        }
    }

    /// <summary>
    /// Re-attaches template part handlers after the control is reloaded into the visual tree.
    /// </summary>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachParts();
    }

    private void AttachParts()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.MouseEnter -= OnHoverEnter;
            _triggerHost.MouseEnter += OnHoverEnter;
            _triggerHost.MouseLeave -= OnHoverLeave;
            _triggerHost.MouseLeave += OnHoverLeave;
        }

        if (_cardSurface is not null)
        {
            _cardSurface.MouseEnter -= OnHoverEnter;
            _cardSurface.MouseEnter += OnHoverEnter;
            _cardSurface.MouseLeave -= OnHoverLeave;
            _cardSurface.MouseLeave += OnHoverLeave;
        }
    }

    private void OnHoverEnter(object sender, MouseEventArgs e)
    {
        _closeTimer?.Stop();
        if (IsOpen)
        {
            return;
        }

        if (OpenDelayMs <= 0)
        {
            IsOpen = true;
            return;
        }

        if (_openTimer is { IsEnabled: true })
        {
            return;
        }

        if (_openTimer is null)
        {
            _openTimer = new DispatcherTimer();
            _openTimer.Tick += OnOpenTimerTick;
        }

        _openTimer.Interval = TimeSpan.FromMilliseconds(OpenDelayMs);
        _openTimer.Start();
    }

    private void OnHoverLeave(object sender, MouseEventArgs e)
    {
        if (IsPointerInside())
        {
            return;
        }

        _openTimer?.Stop();
        if (!IsOpen)
        {
            return;
        }

        if (CloseDelayMs <= 0)
        {
            IsOpen = false;
            return;
        }

        if (_closeTimer is null)
        {
            _closeTimer = new DispatcherTimer();
            _closeTimer.Tick += OnCloseTimerTick;
        }
        else
        {
            _closeTimer.Stop();
        }

        _closeTimer.Interval = TimeSpan.FromMilliseconds(CloseDelayMs);
        _closeTimer.Start();
    }

    private void OnOpenTimerTick(object? sender, EventArgs e)
    {
        _openTimer?.Stop();
        if (IsPointerInside())
        {
            IsOpen = true;
        }
    }

    private void OnCloseTimerTick(object? sender, EventArgs e)
    {
        _closeTimer?.Stop();
        if (!IsPointerInside())
        {
            IsOpen = false;
        }
    }

    private bool IsPointerInside() =>
        IsMouseOver || _triggerHost?.IsMouseOver == true || _cardSurface?.IsMouseOver == true;

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopOpenTimer();
        StopCloseTimer();
        DetachParts();
        IsOpen = false;
    }

    private void DetachParts()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.MouseEnter -= OnHoverEnter;
            _triggerHost.MouseLeave -= OnHoverLeave;
        }

        if (_cardSurface is not null)
        {
            _cardSurface.MouseEnter -= OnHoverEnter;
            _cardSurface.MouseLeave -= OnHoverLeave;
        }
    }

    private void StopOpenTimer()
    {
        if (_openTimer is not null)
        {
            _openTimer.Stop();
            _openTimer.Tick -= OnOpenTimerTick;
            _openTimer = null;
        }
    }

    private void StopCloseTimer()
    {
        if (_closeTimer is not null)
        {
            _closeTimer.Stop();
            _closeTimer.Tick -= OnCloseTimerTick;
            _closeTimer = null;
        }
    }
}
