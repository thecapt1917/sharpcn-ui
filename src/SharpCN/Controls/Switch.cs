using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// Size presets for <see cref="Switch"/>.
/// </summary>
public enum SwitchSize
{
    /// <summary>Standard switch (36x20 track, 16x16 thumb).</summary>
    Default,
    /// <summary>Compact small switch (28x16 track, 12x12 thumb).</summary>
    Sm
}

/// <summary>
/// A shadcn/ui styled toggle switch with smooth 150ms thumb slide animation and reduced-motion awareness.
/// </summary>
[TemplatePart(Name = PartThumbTransform, Type = typeof(TranslateTransform))]
public class Switch : ToggleButton
{
    private const string PartThumbTransform = "PART_ThumbTransform";

    private TranslateTransform? _thumbTransform;

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(SwitchSize),
            typeof(Switch),
            new FrameworkPropertyMetadata(SwitchSize.Default, OnSizeChanged));

    static Switch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Switch),
            new FrameworkPropertyMetadata(typeof(Switch)));
    }

    /// <summary>Gets or sets the size preset of the switch.</summary>
    public SwitchSize Size
    {
        get => (SwitchSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _thumbTransform = GetTemplateChild(PartThumbTransform) as TranslateTransform;
        UpdateThumbPosition(animate: false);
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        UpdateThumbPosition(animate: true);
    }

    /// <inheritdoc />
    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        UpdateThumbPosition(animate: true);
    }

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Switch sw)
        {
            sw.UpdateThumbPosition(animate: false);
        }
    }

    private void UpdateThumbPosition(bool animate)
    {
        if (_thumbTransform is null)
        {
            return;
        }

        double checkedOffset = Size == SwitchSize.Sm ? 12.0 : 16.0;
        double targetX = IsChecked == true ? checkedOffset : 0.0;

        if (!animate || MotionHelper.IsReducedMotionEnabled)
        {
            _thumbTransform.BeginAnimation(TranslateTransform.XProperty, null);
            _thumbTransform.X = targetX;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetX,
            Duration = MotionHelper.DurationNormal,
            EasingFunction = MotionHelper.EaseDecel
        };
        _thumbTransform.BeginAnimation(TranslateTransform.XProperty, animation);
    }
}
