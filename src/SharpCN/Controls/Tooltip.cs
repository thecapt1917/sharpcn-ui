using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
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
            new FrameworkPropertyMetadata(false));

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
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (Text is null)
        {
            return;
        }

        if (DelayMs <= 0)
        {
            IsOpen = true;
            return;
        }

        StopTimer();
        _openTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(DelayMs) };
        _openTimer.Tick += OnOpenTimerTick;
        _openTimer.Start();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        StopTimer();
        IsOpen = false;
    }

    /// <inheritdoc />
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        StopTimer();
        IsOpen = false;
    }

    private void OnOpenTimerTick(object? sender, EventArgs e)
    {
        StopTimer();
        if (IsMouseOver)
        {
            IsOpen = true;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopTimer();
        IsOpen = false;
    }

    private void StopTimer()
    {
        if (_openTimer is not null)
        {
            _openTimer.Stop();
            _openTimer.Tick -= OnOpenTimerTick;
            _openTimer = null;
        }
    }
}
