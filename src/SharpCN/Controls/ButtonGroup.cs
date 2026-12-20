using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// Computed chrome adjustments for an item inside a <see cref="ButtonGroup"/>.
/// </summary>
/// <param name="CornerRadius">Merged corner radius preserving only outer corners.</param>
/// <param name="Margin">Overlap margin to prevent double 1px borders between adjacent items.</param>
public readonly record struct ButtonGroupItemChrome(CornerRadius CornerRadius, Thickness Margin);

/// <summary>
/// Groups adjacent <see cref="Button"/> controls with merged borders and unified outer corner radii.
/// </summary>
public class ButtonGroup : ItemsControl
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(ButtonGroup),
            new FrameworkPropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    static ButtonGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ButtonGroup),
            new FrameworkPropertyMetadata(typeof(ButtonGroup)));
        FocusableProperty.OverrideMetadata(
            typeof(ButtonGroup),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Initializes a new instance of the <see cref="ButtonGroup"/> class.</summary>
    public ButtonGroup()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the layout orientation of the grouped buttons.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// Computes the corner radius and overlap margin for a child at <paramref name="index"/> out of <paramref name="count"/> items.
    /// </summary>
    public static ButtonGroupItemChrome ComputeItemChrome(
        int index,
        int count,
        Orientation orientation,
        CornerRadius baseRadius,
        bool hasBorder)
    {
        if (count <= 1 || index < 0 || index >= count)
        {
            return new ButtonGroupItemChrome(baseRadius, new Thickness(0));
        }

        bool isFirst = index == 0;
        bool isLast = index == count - 1;

        CornerRadius radius = orientation == Orientation.Horizontal
            ? new CornerRadius(
                isFirst ? baseRadius.TopLeft : 0,
                isLast ? baseRadius.TopRight : 0,
                isLast ? baseRadius.BottomRight : 0,
                isFirst ? baseRadius.BottomLeft : 0)
            : new CornerRadius(
                isFirst ? baseRadius.TopLeft : 0,
                isFirst ? baseRadius.TopRight : 0,
                isLast ? baseRadius.BottomRight : 0,
                isLast ? baseRadius.BottomLeft : 0);

        Thickness margin = isFirst || !hasBorder
            ? new Thickness(0)
            : orientation == Orientation.Horizontal
                ? new Thickness(-1, 0, 0, 0)
                : new Thickness(0, -1, 0, 0);

        return new ButtonGroupItemChrome(radius, margin);
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is Button;

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        UpdateGroupChrome();
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonGroup group)
        {
            group.UpdateGroupChrome();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;
        UpdateGroupChrome();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        UpdateGroupChrome();
    }

    private void UpdateGroupChrome()
    {
        int count = Items.Count;
        if (count == 0)
        {
            return;
        }

        var baseRadius = TryFindResource(ThemeResourceKeys.RadiusSm) is CornerRadius r
            ? r
            : new CornerRadius(8);

        for (int i = 0; i < count; i++)
        {
            if (Items[i] is Button button)
            {
                bool hasBorder = button.BorderThickness.Left > 0 ||
                                 button.BorderThickness.Top > 0 ||
                                 button.Variant == ButtonVariant.Outline;
                ButtonGroupItemChrome chrome = ComputeItemChrome(i, count, Orientation, baseRadius, hasBorder);
                button.CornerRadius = chrome.CornerRadius;
                button.Margin = chrome.Margin;
            }
        }
    }
}
