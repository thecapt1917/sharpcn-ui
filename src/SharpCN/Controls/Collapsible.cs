using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SharpCN.Controls;

/// <summary>
/// An interactive component that expands or collapses a single content panel.
/// </summary>
[TemplatePart(Name = PartTriggerHost, Type = typeof(UIElement))]
[TemplatePart(Name = PartContent, Type = typeof(UIElement))]
public class Collapsible : HeaderedContentControl
{
    private const string PartTriggerHost = "PART_TriggerHost";
    private const string PartContent = "PART_Content";
    private UIElement? _triggerHost;
    private UIElement? _contentHost;

    /// <summary>Identifies the <see cref="IsExpanded"/> dependency property.</summary>
    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            nameof(IsExpanded),
            typeof(bool),
            typeof(Collapsible),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

    static Collapsible()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Collapsible),
            new FrameworkPropertyMetadata(typeof(Collapsible)));
        FocusableProperty.OverrideMetadata(
            typeof(Collapsible),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether the collapsible body content is visible.</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp -= OnTriggerClick;
        }

        base.OnApplyTemplate();

        _triggerHost = GetTemplateChild(PartTriggerHost) as UIElement;
        _contentHost = GetTemplateChild(PartContent) as UIElement;
        if (_triggerHost is not null)
        {
            _triggerHost.PreviewMouseLeftButtonUp += OnTriggerClick;
        }
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Collapsible collapsible && (bool)e.NewValue)
        {
            collapsible.AnimateContentReveal();
        }
    }

    private void AnimateContentReveal()
    {
        if (_contentHost is null || Primitives.MotionHelper.IsReducedMotionEnabled)
        {
            return;
        }

        Duration duration = Primitives.MotionHelper.EffectiveDuration(Primitives.MotionHelper.DurationNormal);
        var translate = new System.Windows.Media.TranslateTransform(0, -6);
        _contentHost.RenderTransform = translate;
        _contentHost.Opacity = 0;

        var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0, 1, duration)
        {
            EasingFunction = Primitives.MotionHelper.EaseDecel
        };
        Primitives.MotionHelper.AttachTransientCache(_contentHost, opacityAnim);
        _contentHost.BeginAnimation(OpacityProperty, opacityAnim);
        translate.BeginAnimation(
            System.Windows.Media.TranslateTransform.YProperty,
            new System.Windows.Media.Animation.DoubleAnimation(-6, 0, duration)
            {
                EasingFunction = Primitives.MotionHelper.EaseDecel
            });
    }

    private void OnTriggerClick(object sender, MouseButtonEventArgs e)
    {
        IsExpanded = !IsExpanded;
    }
}
