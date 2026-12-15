using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled hierarchical tree view for desktop file explorers, outlines, and nested navigation.
/// </summary>
public class TreeView : System.Windows.Controls.TreeView
{
    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TreeView),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    /// <summary>Identifies the <see cref="IndentSize"/> dependency property.</summary>
    public static readonly DependencyProperty IndentSizeProperty =
        DependencyProperty.Register(
            nameof(IndentSize),
            typeof(double),
            typeof(TreeView),
            new FrameworkPropertyMetadata(16.0));

    static TreeView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TreeView),
            new FrameworkPropertyMetadata(typeof(TreeView)));
    }

    /// <summary>Gets or sets the corner radius of the tree container border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets the horizontal indentation per nesting level in DIPs.</summary>
    public double IndentSize
    {
        get => (double)GetValue(IndentSizeProperty);
        set => SetValue(IndentSizeProperty, value);
    }

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new TreeViewItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeViewItem;
}

/// <summary>
/// An individual expandable node inside a <see cref="TreeView"/> supporting Lucide icons,
/// optional badge text, smooth chevron rotation, and GPU hover transitions.
/// </summary>
[TemplatePart(Name = PartChevron, Type = typeof(FrameworkElement))]
public class TreeViewItem : System.Windows.Controls.TreeViewItem
{
    private const string PartChevron = "PART_Chevron";
    private FrameworkElement? _chevron;

    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="ExpandedIconKind"/> dependency property.</summary>
    public static readonly DependencyProperty ExpandedIconKindProperty =
        DependencyProperty.Register(
            nameof(ExpandedIconKind),
            typeof(SharpIconKind),
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="BadgeText"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(null));

    static TreeViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(typeof(TreeViewItem)));
    }

    /// <summary>Gets or sets the optional Lucide icon displayed next to the node header.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>
    /// Gets or sets an alternate Lucide icon shown while <see cref="System.Windows.Controls.TreeViewItem.IsExpanded"/>
    /// is <see langword="true"/> (for example, <see cref="SharpIconKind.FolderOpen"/>).
    /// </summary>
    public SharpIconKind ExpandedIconKind
    {
        get => (SharpIconKind)GetValue(ExpandedIconKindProperty);
        set => SetValue(ExpandedIconKindProperty, value);
    }

    /// <summary>Gets or sets optional trailing metadata or count badge text.</summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _chevron = GetTemplateChild(PartChevron) as FrameworkElement;
        UpdateChevronRotation(animate: false);
    }

    /// <inheritdoc />
    protected override void OnExpanded(RoutedEventArgs e)
    {
        base.OnExpanded(e);
        if (ReferenceEquals(e.OriginalSource, this))
        {
            UpdateChevronRotation(animate: true);
        }
    }

    /// <inheritdoc />
    protected override void OnCollapsed(RoutedEventArgs e)
    {
        base.OnCollapsed(e);
        if (ReferenceEquals(e.OriginalSource, this))
        {
            UpdateChevronRotation(animate: true);
        }
    }

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new TreeViewItem();

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TreeViewItem;

    private void UpdateChevronRotation(bool animate)
    {
        if (_chevron is null)
        {
            return;
        }

        if (_chevron.RenderTransform is not RotateTransform rotate || rotate.IsFrozen)
        {
            rotate = new RotateTransform(0);
            _chevron.RenderTransformOrigin = new Point(0.5, 0.5);
            _chevron.RenderTransform = rotate;
        }

        double targetAngle = IsExpanded ? 90.0 : 0.0;
        if (!animate || !IsLoaded || MotionHelper.IsReducedMotionEnabled)
        {
            rotate.BeginAnimation(RotateTransform.AngleProperty, null);
            rotate.Angle = targetAngle;
            return;
        }

        var anim = new DoubleAnimation(targetAngle, MotionHelper.EffectiveDuration(MotionHelper.DurationFast))
        {
            EasingFunction = MotionHelper.EaseDecel
        };
        rotate.BeginAnimation(RotateTransform.AngleProperty, anim);
    }
}
