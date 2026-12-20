using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Interop;

namespace SharpCN.Primitives;

/// <summary>
/// DPI-aware floating <see cref="Popup"/> supporting 12 shadcn-style placements,
/// monitor work-area collision flipping, and subtle fade-in transitions.
/// </summary>
public class SharpPopup : Popup
{
    private static readonly HwndSourceHook TransparentHitTestHook = OnClickThroughWndProc;

    private HwndSource? _hookedSource;

    /// <summary>Identifies the <see cref="EnableClickThroughProperty"/> attached property for standard WPF <see cref="ToolTip"/> instances.</summary>
    public static readonly DependencyProperty EnableClickThroughProperty =
        DependencyProperty.RegisterAttached(
            "EnableClickThrough",
            typeof(bool),
            typeof(SharpPopup),
            new PropertyMetadata(false, OnEnableClickThroughChanged));

    /// <summary>Gets whether Win32 click-through is enabled on a <see cref="ToolTip"/>.</summary>
    public static bool GetEnableClickThrough(DependencyObject element) => (bool)element.GetValue(EnableClickThroughProperty);

    /// <summary>Sets whether Win32 click-through is enabled on a <see cref="ToolTip"/>.</summary>
    public static void SetEnableClickThrough(DependencyObject element, bool value) => element.SetValue(EnableClickThroughProperty, value);

    /// <summary>Identifies the <see cref="PlacementMode"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementModeProperty =
        DependencyProperty.Register(
            nameof(PlacementMode),
            typeof(SharpPopupPlacement),
            typeof(SharpPopup),
            new FrameworkPropertyMetadata(SharpPopupPlacement.BottomStart));

    /// <summary>Identifies the <see cref="SideOffset"/> dependency property.</summary>
    public static readonly DependencyProperty SideOffsetProperty =
        DependencyProperty.Register(
            nameof(SideOffset),
            typeof(double),
            typeof(SharpPopup),
            new FrameworkPropertyMetadata(4.0));

    /// <summary>Identifies the <see cref="AlignOffset"/> dependency property.</summary>
    public static readonly DependencyProperty AlignOffsetProperty =
        DependencyProperty.Register(
            nameof(AlignOffset),
            typeof(double),
            typeof(SharpPopup),
            new FrameworkPropertyMetadata(0.0));

    /// <summary>Identifies the <see cref="IsClickThrough"/> dependency property.</summary>
    public static readonly DependencyProperty IsClickThroughProperty =
        DependencyProperty.Register(
            nameof(IsClickThrough),
            typeof(bool),
            typeof(SharpPopup),
            new FrameworkPropertyMetadata(false));

    static SharpPopup()
    {
        // Default to non-persistent popups (close on outside click) at metadata level so a
        // template can override it with StaysOpen="True" (e.g. the Tooltip wrapper). Setting
        // StaysOpen in the constructor would create a local value that always wins over templates.
        StaysOpenProperty.OverrideMetadata(
            typeof(SharpPopup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SharpPopup"/> class.
    /// </summary>
    public SharpPopup()
    {
        AllowsTransparency = true;
        PopupAnimation = PopupAnimation.None;
        Placement = System.Windows.Controls.Primitives.PlacementMode.Custom;
        CustomPopupPlacementCallback = OnCustomPopupPlacement;
        Opened += OnPopupOpened;
        Closed += OnPopupClosed;
        Unloaded += OnPopupUnloaded;
    }

    /// <summary>Gets or sets the preferred placement side and alignment relative to <see cref="Popup.PlacementTarget"/>.</summary>
    public SharpPopupPlacement PlacementMode
    {
        get => (SharpPopupPlacement)GetValue(PlacementModeProperty);
        set => SetValue(PlacementModeProperty, value);
    }

    /// <summary>Gets or sets the gap in DIPs between the target and the popup (default 4).</summary>
    public double SideOffset
    {
        get => (double)GetValue(SideOffsetProperty);
        set => SetValue(SideOffsetProperty, value);
    }

    /// <summary>Gets or sets the cross-axis alignment offset in DIPs (default 0).</summary>
    public double AlignOffset
    {
        get => (double)GetValue(AlignOffsetProperty);
        set => SetValue(AlignOffsetProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the popup HWND is marked Win32 click-through (<c>WS_EX_TRANSPARENT | WS_EX_NOACTIVATE</c>)
    /// so pointer events pass directly to the underlying control without causing hover flicker.
    /// </summary>
    public bool IsClickThrough
    {
        get => (bool)GetValue(IsClickThroughProperty);
        set => SetValue(IsClickThroughProperty, value);
    }

    private CustomPopupPlacement[] OnCustomPopupPlacement(Size popupSize, Size targetSize, Point offset)
    {
        // Note: CustomPopupPlacement receives popupSize & targetSize in physical pixels in WPF;
        // convert to DIPs for consistent sideOffset/alignOffset and workArea math, then convert back.
        double dpiScaleX = 1.0;
        double dpiScaleY = 1.0;
        Point targetScreenDip = new(0, 0);
        Rect workAreaDip = Rect.Empty;

        if (PlacementTarget is Visual targetVisual)
        {
            PresentationSource? source = PresentationSource.FromVisual(targetVisual);
            if (source?.CompositionTarget is not null)
            {
                Matrix toDevice = source.CompositionTarget.TransformToDevice;
                dpiScaleX = toDevice.M11 > 0 ? toDevice.M11 : 1.0;
                dpiScaleY = toDevice.M22 > 0 ? toDevice.M22 : 1.0;
            }

            try
            {
                Point screenPhys = targetVisual.PointToScreen(new Point(0, 0));
                targetScreenDip = new Point(screenPhys.X / dpiScaleX, screenPhys.Y / dpiScaleY);
                workAreaDip = GetMonitorWorkAreaDip(screenPhys, dpiScaleX, dpiScaleY);
            }
            catch
            {
                // Visual might not yet be connected to a presentation source.
            }
        }

        Size popupDip = new(popupSize.Width / dpiScaleX, popupSize.Height / dpiScaleY);
        Size targetDip = new(targetSize.Width / dpiScaleX, targetSize.Height / dpiScaleY);

        Point relDip = PopupPlacementHelper.ComputeRelativeOffset(
            popupDip,
            targetDip,
            targetScreenDip,
            workAreaDip,
            PlacementMode,
            SideOffset,
            AlignOffset);

        Point relPhys = new(relDip.X * dpiScaleX, relDip.Y * dpiScaleY);
        return [new CustomPopupPlacement(relPhys, PopupPrimaryAxis.Vertical)];
    }

    private static Rect GetMonitorWorkAreaDip(Point screenPhysicalPoint, double dpiScaleX, double dpiScaleY)
    {
        var pt = new NativeMethods.POINT
        {
            X = (int)Math.Round(screenPhysicalPoint.X),
            Y = (int)Math.Round(screenPhysicalPoint.Y)
        };

        nint hMonitor = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
        if (hMonitor == nint.Zero)
        {
            return SystemParameters.WorkArea;
        }

        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
        {
            return SystemParameters.WorkArea;
        }

        double left = info.rcWork.Left / dpiScaleX;
        double top = info.rcWork.Top / dpiScaleY;
        double right = info.rcWork.Right / dpiScaleX;
        double bottom = info.rcWork.Bottom / dpiScaleY;
        return new Rect(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        if (IsClickThrough && Child is not null && PresentationSource.FromVisual(Child) is HwndSource hwndSource)
        {
            AttachClickThrough(hwndSource, PlacementTarget);
        }

        if (Child is null || MotionHelper.IsReducedMotionEnabled)
        {
            return;
        }

        Duration duration = MotionHelper.EffectiveDuration(MotionHelper.DurationFast);
        IEasingFunction ease = MotionHelper.EaseDecel;

        (double offsetX, double offsetY) = PlacementMode switch
        {
            SharpPopupPlacement.TopStart or SharpPopupPlacement.TopCenter or SharpPopupPlacement.TopEnd => (0.0, 4.0),
            SharpPopupPlacement.RightStart or SharpPopupPlacement.RightCenter or SharpPopupPlacement.RightEnd => (-4.0, 0.0),
            SharpPopupPlacement.LeftStart or SharpPopupPlacement.LeftCenter or SharpPopupPlacement.LeftEnd => (4.0, 0.0),
            _ => (0.0, -4.0)
        };

        var scale = new ScaleTransform(0.96, 0.96);
        var translate = new TranslateTransform(offsetX, offsetY);
        var group = new TransformGroup();
        group.Children.Add(scale);
        group.Children.Add(translate);

        Child.RenderTransformOrigin = new Point(0.5, 0.5);
        Child.RenderTransform = group;
        Child.Opacity = 0;

        var opacityAnim = new DoubleAnimation(0, 1, duration) { EasingFunction = ease };
        MotionHelper.AttachTransientCache(Child, opacityAnim);

        Child.BeginAnimation(OpacityProperty, opacityAnim);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1.0, duration) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1.0, duration) { EasingFunction = ease });

        if (offsetX != 0)
        {
            translate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(offsetX, 0, duration) { EasingFunction = ease });
        }

        if (offsetY != 0)
        {
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, 0, duration) { EasingFunction = ease });
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e) => DetachClickThrough();

    private void OnPopupUnloaded(object sender, RoutedEventArgs e) => DetachClickThrough();

    private void AttachClickThrough(HwndSource source, UIElement? target)
    {
        if (!ReferenceEquals(_hookedSource, source))
        {
            DetachClickThrough();
            _hookedSource = source;
            _hookedSource.AddHook(TransparentHitTestHook);
        }

        NativeMethods.TrySetClickThrough(source.Handle);

        if (target is null || !target.IsMouseOver)
        {
            Mouse.Synchronize();
        }
    }

    private void DetachClickThrough()
    {
        if (_hookedSource is not null)
        {
            _hookedSource.RemoveHook(TransparentHitTestHook);
            _hookedSource = null;
        }
    }

    private static void OnEnableClickThroughChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ToolTip toolTip)
        {
            return;
        }

        toolTip.Opened -= OnToolTipOpened;
        toolTip.Closed -= OnToolTipClosed;
        toolTip.Unloaded -= OnToolTipUnloaded;

        if ((bool)e.NewValue)
        {
            toolTip.Opened += OnToolTipOpened;
            toolTip.Closed += OnToolTipClosed;
            toolTip.Unloaded += OnToolTipUnloaded;
        }
    }

    private static void OnToolTipOpened(object sender, RoutedEventArgs e)
    {
        if (sender is not ToolTip toolTip || PresentationSource.FromVisual(toolTip) is not HwndSource source)
        {
            return;
        }

        source.RemoveHook(TransparentHitTestHook);
        source.AddHook(TransparentHitTestHook);
        NativeMethods.TrySetClickThrough(source.Handle);

        if (toolTip.PlacementTarget is not UIElement target || !target.IsMouseOver)
        {
            Mouse.Synchronize();
        }
    }

    private static void OnToolTipClosed(object sender, RoutedEventArgs e) => DetachToolTipHook(sender);

    private static void OnToolTipUnloaded(object sender, RoutedEventArgs e) => DetachToolTipHook(sender);

    private static void DetachToolTipHook(object sender)
    {
        if (sender is ToolTip toolTip && PresentationSource.FromVisual(toolTip) is HwndSource source)
        {
            source.RemoveHook(TransparentHitTestHook);
        }
    }

    private static nint OnClickThroughWndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_NCHITTEST)
        {
            handled = true;
            return NativeMethods.HTTRANSPARENT;
        }

        return nint.Zero;
    }
}
