using System.Windows.Controls;
using System.Windows.Media;
using SharpCN.Theming;

namespace SharpCN.Gallery.Pages;

public partial class ColorsPage : UserControl
{
    public sealed record TokenItem(string Name, string Hex, SolidColorBrush SwatchBrush);

    public ColorsPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            RefreshTokens();
        };
        Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => RefreshTokens();

    private void RefreshTokens()
    {
        var t = ThemeManager.ActiveTokens;
        TokenItem[] items =
        [
            Make("Background", t.Background),
            Make("Foreground", t.Foreground),
            Make("Card", t.Card),
            Make("CardForeground", t.CardForeground),
            Make("Popover", t.Popover),
            Make("PopoverForeground", t.PopoverForeground),
            Make("Primary", t.Primary),
            Make("PrimaryForeground", t.PrimaryForeground),
            Make("Secondary", t.Secondary),
            Make("SecondaryForeground", t.SecondaryForeground),
            Make("Muted", t.Muted),
            Make("MutedForeground", t.MutedForeground),
            Make("Accent", t.Accent),
            Make("AccentForeground", t.AccentForeground),
            Make("Destructive", t.Destructive),
            Make("DestructiveForeground", t.DestructiveForeground),
            Make("Border", t.Border),
            Make("Input", t.Input),
            Make("Ring", t.Ring),
            Make("Sidebar", t.Sidebar),
            Make("SidebarForeground", t.SidebarForeground),
            Make("SidebarPrimary", t.SidebarPrimary),
            Make("SidebarAccent", t.SidebarAccent),
            Make("SidebarBorder", t.SidebarBorder),
            Make("Chart1", t.Chart1),
            Make("Chart2", t.Chart2),
            Make("Chart3", t.Chart3),
            Make("Chart4", t.Chart4),
            Make("Chart5", t.Chart5)
        ];

        TokenList.ItemsSource = items;
    }

    private static TokenItem Make(string name, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return new TokenItem(name, ColorMath.ToHex(color), brush);
    }
}
