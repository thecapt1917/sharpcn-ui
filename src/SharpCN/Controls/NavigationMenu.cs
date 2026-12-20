using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Primitives;

namespace SharpCN.Controls;

/// <summary>
/// A horizontal navigation bar hosting <see cref="NavigationMenuItem"/> triggers and animated dropdown viewports.
/// </summary>
public class NavigationMenu : ItemsControl
{
    static NavigationMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NavigationMenu),
            new FrameworkPropertyMetadata(typeof(NavigationMenu)));
        FocusableProperty.OverrideMetadata(
            typeof(NavigationMenu),
            new FrameworkPropertyMetadata(false));
    }

    internal void CloseOtherItems(NavigationMenuItem active)
    {
        foreach (object? obj in Items)
        {
            if (obj is NavigationMenuItem other && !ReferenceEquals(other, active) && other.IsSubmenuOpen)
            {
                other.IsSubmenuOpen = false;
            }
        }
    }

    internal static NavigationMenu? FindParentMenu(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current is NavigationMenu menu)
            {
                return menu;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) => item is NavigationMenuItem;

    /// <inheritdoc />
    protected override DependencyObject GetContainerForItemOverride() => new NavigationMenuItem();

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is NavigationMenuItem menuItem && !ReferenceEquals(menuItem, item))
        {
            menuItem.Header = item;
        }
    }
}

/// <summary>
/// A single top-level item inside a <see cref="NavigationMenu"/>. Acts as a direct link when <see cref="ContentControl.Content"/>
/// is null, or opens a dropdown viewport via <see cref="SharpPopup"/> when content is provided.
/// </summary>
[TemplatePart(Name = PartTriggerButton, Type = typeof(ButtonBase))]
[TemplatePart(Name = PartPopup, Type = typeof(SharpPopup))]
public class NavigationMenuItem : HeaderedContentControl
{
    private const string PartTriggerButton = "PART_TriggerButton";
    private const string PartPopup = "PART_Popup";

    private ButtonBase? _triggerButton;
    private SharpPopup? _popup;
    private DateTime _lastClosedUtc;

    /// <summary>Identifies the <see cref="Click"/> routed event.</summary>
    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Click),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(NavigationMenuItem));

    /// <summary>Identifies the <see cref="IsSubmenuOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsSubmenuOpenProperty =
        DependencyProperty.Register(
            nameof(IsSubmenuOpen),
            typeof(bool),
            typeof(NavigationMenuItem),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsSubmenuOpenChanged));

    /// <summary>Identifies the <see cref="ViewportWidth"/> dependency property.</summary>
    public static readonly DependencyProperty ViewportWidthProperty =
        DependencyProperty.Register(
            nameof(ViewportWidth),
            typeof(double),
            typeof(NavigationMenuItem),
            new FrameworkPropertyMetadata(360.0));

    static NavigationMenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NavigationMenuItem),
            new FrameworkPropertyMetadata(typeof(NavigationMenuItem)));
        FocusableProperty.OverrideMetadata(
            typeof(NavigationMenuItem),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Occurs when a leaf navigation item (without dropdown content) is clicked.</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets whether this item's dropdown viewport is currently open.</summary>
    public bool IsSubmenuOpen
    {
        get => (bool)GetValue(IsSubmenuOpenProperty);
        set => SetValue(IsSubmenuOpenProperty, value);
    }

    /// <summary>Gets or sets the width of the dropdown viewport in DIPs (default 360).</summary>
    public double ViewportWidth
    {
        get => (double)GetValue(ViewportWidthProperty);
        set => SetValue(ViewportWidthProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_triggerButton is not null)
        {
            _triggerButton.Click -= OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup.PreviewKeyDown -= OnPopupKeyDown;
        }

        base.OnApplyTemplate();

        _triggerButton = GetTemplateChild(PartTriggerButton) as ButtonBase;
        _popup = GetTemplateChild(PartPopup) as SharpPopup;

        if (_triggerButton is not null)
        {
            _triggerButton.Click += OnTriggerClick;
        }

        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
            _popup.PreviewKeyDown += OnPopupKeyDown;
        }
    }

    private static void OnIsSubmenuOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NavigationMenuItem item && (bool)e.NewValue)
        {
            NavigationMenu.FindParentMenu(item)?.CloseOtherItems(item);
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _lastClosedUtc = DateTime.UtcNow;
    }

    private void OnPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsSubmenuOpen)
        {
            IsSubmenuOpen = false;
            e.Handled = true;
        }
    }

    private void OnTriggerClick(object sender, RoutedEventArgs e)
    {
        if (!HasContent)
        {
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
            return;
        }

        if (!IsSubmenuOpen && (DateTime.UtcNow - _lastClosedUtc).TotalMilliseconds < 180)
        {
            return;
        }

        IsSubmenuOpen = !IsSubmenuOpen;
    }
}

/// <summary>
/// A rich title + description link item displayed inside a <see cref="NavigationMenuItem"/> dropdown viewport.
/// </summary>
public class NavigationMenuLink : ButtonBase
{
    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(NavigationMenuLink),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Description"/> dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(NavigationMenuLink),
            new FrameworkPropertyMetadata(null));

    static NavigationMenuLink()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NavigationMenuLink),
            new FrameworkPropertyMetadata(typeof(NavigationMenuLink)));
    }

    /// <summary>Gets or sets the link headline.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the supporting link description.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <inheritdoc />
    protected override void OnClick()
    {
        base.OnClick();
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is NavigationMenuItem item)
            {
                item.IsSubmenuOpen = false;
                break;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }
    }
}
