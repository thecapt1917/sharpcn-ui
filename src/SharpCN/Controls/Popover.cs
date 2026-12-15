using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Displays interactive floating content anchored to a <see cref="Trigger"/> element via <see cref="SharpPopup"/>.
/// </summary>
[TemplatePart(Name = PartTriggerHost, Type = typeof(UIElement))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
public class Popover : ContentControl
{
    private const string PartTriggerHost = "PART_TriggerHost";
    private const string PartPopup = "PART_Popup";

    private UIElement? _triggerHost;
    private SharpPopup? _popup;
    private DateTime _lastClosedUtc;

    /// <summary>Identifies the <see cref="Trigger"/> dependency property.</summary>
    public static readonly DependencyProperty TriggerProperty =
        DependencyProperty.Register(
            nameof(Trigger),
            typeof(object),
            typeof(Popover),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(Popover),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(
            nameof(Placement),
            typeof(SharpPopupPlacement),
            typeof(Popover),
            new FrameworkPropertyMetadata(SharpPopupPlacement.BottomCenter));

    /// <summary>Identifies the <see cref="SideOffset"/> dependency property.</summary>
    public static readonly DependencyProperty SideOffsetProperty =
        DependencyProperty.Register(
            nameof(SideOffset),
            typeof(double),
            typeof(Popover),
            new FrameworkPropertyMetadata(6.0));

    /// <summary>Identifies the <see cref="AlignOffset"/> dependency property.</summary>
    public static readonly DependencyProperty AlignOffsetProperty =
        DependencyProperty.Register(
            nameof(AlignOffset),
            typeof(double),
            typeof(Popover),
            new FrameworkPropertyMetadata(0.0));

    /// <summary>Identifies the <see cref="PopoverWidth"/> dependency property.</summary>
    public static readonly DependencyProperty PopoverWidthProperty =
        DependencyProperty.Register(
            nameof(PopoverWidth),
            typeof(double),
            typeof(Popover),
            new FrameworkPropertyMetadata(double.NaN));

    static Popover()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Popover),
            new FrameworkPropertyMetadata(typeof(Popover)));
        FocusableProperty.OverrideMetadata(
            typeof(Popover),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the anchor trigger element that toggles the popover when clicked.</summary>
    public object? Trigger
    {
        get => GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>Gets or sets whether the floating popover is currently open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the preferred placement side and alignment relative to <see cref="Trigger"/>.</summary>
    public SharpPopupPlacement Placement
    {
        get => (SharpPopupPlacement)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Gets or sets the gap in DIPs between the trigger and the popover (default 6).</summary>
    public double SideOffset
    {
        get => (double)GetValue(SideOffsetProperty);
        set => SetValue(SideOffsetProperty, value);
    }

    /// <summary>Gets or sets the cross-axis alignment offset in DIPs.</summary>
    public double AlignOffset
    {
        get => (double)GetValue(AlignOffsetProperty);
        set => SetValue(AlignOffsetProperty, value);
    }

    /// <summary>Gets or sets an optional explicit width for the floating popover container.</summary>
    public double PopoverWidth
    {
        get => (double)GetValue(PopoverWidthProperty);
        set => SetValue(PopoverWidthProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp -= OnTriggerMouseUp;
        }

        if (_popup is not null)
        {
            _popup.PreviewKeyDown -= OnPopupKeyDown;
            _popup.Closed -= OnPopupClosed;
        }

        base.OnApplyTemplate();

        _triggerHost = GetTemplateChild(PartTriggerHost) as UIElement;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;

        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp += OnTriggerMouseUp;
        }

        if (_popup is not null)
        {
            _popup.PreviewKeyDown += OnPopupKeyDown;
            _popup.Closed += OnPopupClosed;
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
    }

    private void OnTriggerMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsOpen = !IsOpen;
    }

    private void OnPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsOpen)
        {
            IsOpen = false;
            e.Handled = true;
        }
    }
}
