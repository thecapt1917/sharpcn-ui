using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SharpCN.Primitives;

/// <summary>
/// Clips a <see cref="Border"/>'s <see cref="Decorator.Child"/> to the border's exact inner rounded geometry
/// so child backgrounds and hover overlays never bleed out as square 90-degree corners.
/// </summary>
public static class RoundedClipHelper
{
    private readonly record struct ClipKey(double Width, double Height, double Tl, double Tr, double Br, double Bl);

    private static readonly DependencyProperty LastClipKeyProperty =
        DependencyProperty.RegisterAttached(
            "LastClipKey",
            typeof(ClipKey?),
            typeof(RoundedClipHelper),
            new PropertyMetadata(null));

    /// <summary>
    /// Attached boolean property that enables rounded-corner clipping on a <see cref="Border"/>'s child element.
    /// </summary>
    public static readonly DependencyProperty ClipToRoundedCornersProperty =
        DependencyProperty.RegisterAttached(
            "ClipToRoundedCorners",
            typeof(bool),
            typeof(RoundedClipHelper),
            new PropertyMetadata(false, OnClipToRoundedCornersChanged));

    /// <summary>Gets whether rounded-corner clipping is enabled on <paramref name="element"/>.</summary>
    public static bool GetClipToRoundedCorners(DependencyObject element) =>
        (bool)element.GetValue(ClipToRoundedCornersProperty);

    /// <summary>Sets whether rounded-corner clipping is enabled on <paramref name="element"/>.</summary>
    public static void SetClipToRoundedCorners(DependencyObject element, bool value) =>
        element.SetValue(ClipToRoundedCornersProperty, value);

    private static void OnClipToRoundedCornersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Border border)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            border.Loaded += OnBorderLayoutTrigger;
            border.Unloaded += OnBorderUnloadedTrigger;
            border.SizeChanged += OnBorderSizeChanged;
            SubscribePropertyChanges(border);
            UpdateClip(border);
        }
        else
        {
            border.Loaded -= OnBorderLayoutTrigger;
            border.Unloaded -= OnBorderUnloadedTrigger;
            border.SizeChanged -= OnBorderSizeChanged;
            UnsubscribePropertyChanges(border);
            border.ClearValue(LastClipKeyProperty);
            if (border.Child is not null)
            {
                border.Child.Clip = null;
            }
        }
    }

    private static void SubscribePropertyChanges(Border border)
    {
        DependencyPropertyDescriptor.FromProperty(Border.CornerRadiusProperty, typeof(Border))?.AddValueChanged(border, OnBorderCornerRadiusChanged);
        DependencyPropertyDescriptor.FromProperty(Border.BorderThicknessProperty, typeof(Border))?.AddValueChanged(border, OnBorderThicknessChanged);
        DependencyPropertyDescriptor.FromProperty(Border.PaddingProperty, typeof(Border))?.AddValueChanged(border, OnBorderPaddingChanged);
    }

    private static void UnsubscribePropertyChanges(Border border)
    {
        DependencyPropertyDescriptor.FromProperty(Border.CornerRadiusProperty, typeof(Border))?.RemoveValueChanged(border, OnBorderCornerRadiusChanged);
        DependencyPropertyDescriptor.FromProperty(Border.BorderThicknessProperty, typeof(Border))?.RemoveValueChanged(border, OnBorderThicknessChanged);
        DependencyPropertyDescriptor.FromProperty(Border.PaddingProperty, typeof(Border))?.RemoveValueChanged(border, OnBorderPaddingChanged);
    }

    private static void OnBorderLayoutTrigger(object sender, RoutedEventArgs e)
    {
        if (sender is Border border)
        {
            // Re-subscribe after reload so unloaded borders do not retain DPD value-changed handlers.
            UnsubscribePropertyChanges(border);
            SubscribePropertyChanges(border);
            UpdateClip(border);
        }
    }

    private static void OnBorderUnloadedTrigger(object sender, RoutedEventArgs e)
    {
        if (sender is Border border)
        {
            UnsubscribePropertyChanges(border);
        }
    }

    private static void OnBorderSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is Border border)
        {
            UpdateClip(border);
        }
    }

    private static void OnBorderCornerRadiusChanged(object? sender, EventArgs e)
    {
        if (sender is Border border)
        {
            UpdateClip(border);
        }
    }

    private static void OnBorderThicknessChanged(object? sender, EventArgs e)
    {
        if (sender is Border border)
        {
            UpdateClip(border);
        }
    }

    private static void OnBorderPaddingChanged(object? sender, EventArgs e)
    {
        if (sender is Border border)
        {
            UpdateClip(border);
        }
    }

    private static void UpdateClip(Border border)
    {
        UIElement? child = border.Child;
        if (child is null)
        {
            return;
        }

        Thickness bt = border.BorderThickness;
        Thickness pad = border.Padding;
        double width = Math.Max(0.0, border.ActualWidth - bt.Left - bt.Right - pad.Left - pad.Right);
        double height = Math.Max(0.0, border.ActualHeight - bt.Top - bt.Bottom - pad.Top - pad.Bottom);

        if (width <= 0.0 || height <= 0.0)
        {
            return;
        }

        CornerRadius cr = border.CornerRadius;
        double maxRadius = Math.Min(width, height) * 0.5;

        double tl = Math.Clamp(cr.TopLeft - Math.Max(bt.Left, bt.Top), 0.0, maxRadius);
        double tr = Math.Clamp(cr.TopRight - Math.Max(bt.Right, bt.Top), 0.0, maxRadius);
        double br = Math.Clamp(cr.BottomRight - Math.Max(bt.Right, bt.Bottom), 0.0, maxRadius);
        double bl = Math.Clamp(cr.BottomLeft - Math.Max(bt.Left, bt.Bottom), 0.0, maxRadius);

        var key = new ClipKey(width, height, tl, tr, br, bl);
        if (border.GetValue(LastClipKeyProperty) is ClipKey previous && previous == key)
        {
            return;
        }

        border.SetValue(LastClipKeyProperty, key);

        if (tl <= 0.0 && tr <= 0.0 && br <= 0.0 && bl <= 0.0)
        {
            child.Clip = null;
            return;
        }

        if (Math.Abs(tl - tr) < 0.01 && Math.Abs(tl - br) < 0.01 && Math.Abs(tl - bl) < 0.01)
        {
            var rectClip = new RectangleGeometry(new Rect(0.0, 0.0, width, height), tl, tl);
            rectClip.Freeze();
            child.Clip = rectClip;
            return;
        }

        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(tl, 0.0), isFilled: true, isClosed: true);

            ctx.LineTo(new Point(width - tr, 0.0), isStroked: false, isSmoothJoin: false);
            if (tr > 0.0)
            {
                ctx.ArcTo(new Point(width, tr), new Size(tr, tr), 0.0, false, SweepDirection.Clockwise, false, false);
            }

            ctx.LineTo(new Point(width, height - br), isStroked: false, isSmoothJoin: false);
            if (br > 0.0)
            {
                ctx.ArcTo(new Point(width - br, height), new Size(br, br), 0.0, false, SweepDirection.Clockwise, false, false);
            }

            ctx.LineTo(new Point(bl, height), isStroked: false, isSmoothJoin: false);
            if (bl > 0.0)
            {
                ctx.ArcTo(new Point(0.0, height - bl), new Size(bl, bl), 0.0, false, SweepDirection.Clockwise, false, false);
            }

            ctx.LineTo(new Point(0.0, tl), isStroked: false, isSmoothJoin: false);
            if (tl > 0.0)
            {
                ctx.ArcTo(new Point(tl, 0.0), new Size(tl, tl), 0.0, false, SweepDirection.Clockwise, false, false);
            }
        }

        geometry.Freeze();
        child.Clip = geometry;
    }
}
