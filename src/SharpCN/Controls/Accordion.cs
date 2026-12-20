using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Controls whether an <see cref="Accordion"/> allows one or multiple items to be expanded simultaneously.
/// </summary>
public enum AccordionSelectionMode
{
    /// <summary>Only one item can be expanded at a time (default).</summary>
    Single,
    /// <summary>Multiple items can be expanded independently.</summary>
    Multiple
}

/// <summary>
/// A vertically stacked set of interactive headings (<see cref="AccordionItem"/>) that reveal or hide content sections.
/// </summary>
public class Accordion : ItemsControl
{
    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            nameof(SelectionMode),
            typeof(AccordionSelectionMode),
            typeof(Accordion),
            new FrameworkPropertyMetadata(AccordionSelectionMode.Single));

    /// <summary>Identifies the <see cref="IsCollapsible"/> dependency property.</summary>
    public static readonly DependencyProperty IsCollapsibleProperty =
        DependencyProperty.Register(
            nameof(IsCollapsible),
            typeof(bool),
            typeof(Accordion),
            new FrameworkPropertyMetadata(true));

    static Accordion()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(Accordion),
            new FrameworkPropertyMetadata(typeof(Accordion)));
        FocusableProperty.OverrideMetadata(
            typeof(Accordion),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether one (<see cref="AccordionSelectionMode.Single"/>) or multiple items can stay open.</summary>
    public AccordionSelectionMode SelectionMode
    {
        get => (AccordionSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>Gets or sets whether an already expanded item can be collapsed in <see cref="AccordionSelectionMode.Single"/> mode (default true).</summary>
    public bool IsCollapsible
    {
        get => (bool)GetValue(IsCollapsibleProperty);
        set => SetValue(IsCollapsibleProperty, value);
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is AccordionItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new AccordionItem();

    internal void HandleItemToggleRequest(AccordionItem item)
    {
        if (item.IsExpanded)
        {
            if (SelectionMode == AccordionSelectionMode.Multiple || IsCollapsible)
            {
                item.IsExpanded = false;
            }

            return;
        }

        if (SelectionMode == AccordionSelectionMode.Single)
        {
            foreach (object? obj in Items)
            {
                AccordionItem? other = obj as AccordionItem ?? (obj is not null ? ItemContainerGenerator.ContainerFromItem(obj) as AccordionItem : null);
                if (other is not null && !ReferenceEquals(other, item) && other.IsExpanded)
                {
                    other.IsExpanded = false;
                }
            }
        }

        item.IsExpanded = true;
    }

    internal static Accordion? FindParentAccordion(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is Accordion acc)
            {
                return acc;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}

/// <summary>
/// A single expandable/collapsible section inside an <see cref="Accordion"/>.
/// </summary>
[TemplatePart(Name = PartHeaderButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartContent, Type = typeof(UIElement))]
public class AccordionItem : HeaderedContentControl
{
    private const string PartHeaderButton = "PART_HeaderButton";
    private const string PartContent = "PART_Content";

    private ButtonBase? _headerButton;
    private UIElement? _contentHost;

    /// <summary>Identifies the <see cref="IsExpanded"/> dependency property.</summary>
    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            nameof(IsExpanded),
            typeof(bool),
            typeof(AccordionItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

    static AccordionItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(AccordionItem),
            new FrameworkPropertyMetadata(typeof(AccordionItem)));
        FocusableProperty.OverrideMetadata(
            typeof(AccordionItem),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets whether this accordion item's content is currently expanded.</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>Toggles this item's expanded state respecting the parent <see cref="Accordion"/> rules.</summary>
    public void Toggle()
    {
        Accordion? parent = Accordion.FindParentAccordion(this);
        if (parent is not null)
        {
            parent.HandleItemToggleRequest(this);
        }
        else
        {
            IsExpanded = !IsExpanded;
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_headerButton is not null)
        {
            _headerButton.Click -= OnHeaderClick;
        }

        base.OnApplyTemplate();

        _headerButton = GetTemplateChild(PartHeaderButton) as ButtonBase;
        _contentHost = GetTemplateChild(PartContent) as UIElement;
        if (_headerButton is not null)
        {
            _headerButton.Click += OnHeaderClick;
        }
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AccordionItem item && (bool)e.NewValue)
        {
            item.AnimateContentReveal();
        }
    }

    private void AnimateContentReveal()
    {
        if (_contentHost is null || Primitives.MotionHelper.IsReducedMotionEnabled)
        {
            return;
        }

        Duration duration = Primitives.MotionHelper.EffectiveDuration(Primitives.MotionHelper.DurationNormal);
        var translate = new TranslateTransform(0, -6);
        _contentHost.RenderTransform = translate;
        _contentHost.Opacity = 0;

        var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0, 1, duration)
        {
            EasingFunction = Primitives.MotionHelper.EaseDecel
        };
        Primitives.MotionHelper.AttachTransientCache(_contentHost, opacityAnim);
        _contentHost.BeginAnimation(OpacityProperty, opacityAnim);
        translate.BeginAnimation(
            TranslateTransform.YProperty,
            new System.Windows.Media.Animation.DoubleAnimation(-6, 0, duration)
            {
                EasingFunction = Primitives.MotionHelper.EaseDecel
            });
    }

    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        Toggle();
    }
}
