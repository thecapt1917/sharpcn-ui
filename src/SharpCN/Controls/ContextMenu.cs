using System.Windows;
using System.Windows.Controls;
using SharpCN.Icons;

namespace SharpCN.Controls;

/// <summary>
/// A right-click context menu with full visual and feature parity with <see cref="DropdownMenu"/>.
/// Assign directly to any WPF element's <see cref="FrameworkElement.ContextMenu"/> property.
/// </summary>
public class ContextMenu : System.Windows.Controls.ContextMenu
{
    static ContextMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ContextMenu),
            new FrameworkPropertyMetadata(typeof(ContextMenu)));
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is MenuItem or ContextMenuLabel or ContextMenuSeparator or System.Windows.Controls.Separator;
}

/// <summary>
/// An interactive item inside a <see cref="ContextMenu"/> supporting leading Lucide icons,
/// shortcut hints, checkable state, destructive styling, and nested submenus.
/// </summary>
public class ContextMenuItem : MenuItem
{
    /// <summary>Identifies the <see cref="IconKind"/> dependency property.</summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(
            nameof(IconKind),
            typeof(SharpIconKind),
            typeof(ContextMenuItem),
            new FrameworkPropertyMetadata(SharpIconKind.None));

    /// <summary>Identifies the <see cref="Shortcut"/> dependency property.</summary>
    public static readonly DependencyProperty ShortcutProperty =
        DependencyProperty.Register(
            nameof(Shortcut),
            typeof(string),
            typeof(ContextMenuItem),
            new FrameworkPropertyMetadata(null, OnShortcutChanged));

    /// <summary>Identifies the <see cref="IsDestructive"/> dependency property.</summary>
    public static readonly DependencyProperty IsDestructiveProperty =
        DependencyProperty.Register(
            nameof(IsDestructive),
            typeof(bool),
            typeof(ContextMenuItem),
            new FrameworkPropertyMetadata(false));

    static ContextMenuItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ContextMenuItem),
            new FrameworkPropertyMetadata(typeof(ContextMenuItem)));
    }

    /// <summary>Gets or sets the optional leading Lucide icon.</summary>
    public SharpIconKind IconKind
    {
        get => (SharpIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>Gets or sets the right-aligned keyboard shortcut label (also mirrors <see cref="MenuItem.InputGestureText"/>).</summary>
    public string? Shortcut
    {
        get => (string?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>Gets or sets whether this item uses the destructive accent foreground.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <inheritdoc />
    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is MenuItem or ContextMenuLabel or ContextMenuSeparator or System.Windows.Controls.Separator;

    private static void OnShortcutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ContextMenuItem item)
        {
            item.InputGestureText = e.NewValue as string ?? string.Empty;
        }
    }
}

/// <summary>
/// A non-interactive section heading inside a <see cref="ContextMenu"/>.
/// </summary>
public class ContextMenuLabel : ContentControl
{
    static ContextMenuLabel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ContextMenuLabel), new FrameworkPropertyMetadata(typeof(ContextMenuLabel)));
        FocusableProperty.OverrideMetadata(typeof(ContextMenuLabel), new FrameworkPropertyMetadata(false));
    }
}

/// <summary>
/// A 1px horizontal divider inside a <see cref="ContextMenu"/>.
/// </summary>
public class ContextMenuSeparator : Control
{
    static ContextMenuSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ContextMenuSeparator), new FrameworkPropertyMetadata(typeof(ContextMenuSeparator)));
        FocusableProperty.OverrideMetadata(typeof(ContextMenuSeparator), new FrameworkPropertyMetadata(false));
    }
}
