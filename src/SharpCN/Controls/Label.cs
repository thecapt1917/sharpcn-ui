using System.Windows;

namespace SharpCN.Controls;

/// <summary>
/// A form field label that automatically synchronizes disabled visual state with its <see cref="System.Windows.Controls.Label.Target"/>.
/// </summary>
public class Label : System.Windows.Controls.Label
{
    private static readonly DependencyPropertyKey IsTargetDisabledPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsTargetDisabled),
            typeof(bool),
            typeof(Label),
            new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsTargetDisabled"/> read-only dependency property.</summary>
    public static readonly DependencyProperty IsTargetDisabledProperty = IsTargetDisabledPropertyKey.DependencyProperty;

    private UIElement? _subscribedTarget;

    static Label()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Label),
            new FrameworkPropertyMetadata(typeof(Label)));
        TargetProperty.OverrideMetadata(
            typeof(Label),
            new FrameworkPropertyMetadata(null, OnTargetChanged));
    }

    /// <summary>Initializes a new instance of the <see cref="Label"/> class.</summary>
    public Label()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets whether the associated <see cref="System.Windows.Controls.Label.Target"/> element is currently disabled.</summary>
    public bool IsTargetDisabled => (bool)GetValue(IsTargetDisabledProperty);

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Label label)
        {
            label.AttachTarget(e.NewValue as UIElement);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachTarget(Target);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachTarget();
    }

    private void AttachTarget(UIElement? target)
    {
        DetachTarget();
        if (target is not null && IsLoaded)
        {
            _subscribedTarget = target;
            _subscribedTarget.IsEnabledChanged += OnTargetIsEnabledChanged;
        }
        else if (target is not null && !IsLoaded)
        {
            // Still compute initial state without leaking subscription before Loaded
        }

        UpdateTargetDisabledState(target);
    }

    private void DetachTarget()
    {
        if (_subscribedTarget is not null)
        {
            _subscribedTarget.IsEnabledChanged -= OnTargetIsEnabledChanged;
            _subscribedTarget = null;
        }
    }

    private void OnTargetIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateTargetDisabledState(Target);
    }

    private void UpdateTargetDisabledState(UIElement? target)
    {
        SetValue(IsTargetDisabledPropertyKey, target is not null && !target.IsEnabled);
    }
}
