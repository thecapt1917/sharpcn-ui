using System.Windows.Media;

namespace SharpCN.Theming;

/// <summary>
/// Holds the complete set of semantic colors for one theme mode (Light or Dark).
/// </summary>
public sealed record SharpColorTokens
{
    /// <summary>Gets or sets the primary window/page background color.</summary>
    public required Color Background { get; init; }
    /// <summary>Gets or sets the primary text/foreground color.</summary>
    public required Color Foreground { get; init; }
    /// <summary>Gets or sets the card surface background color.</summary>
    public required Color Card { get; init; }
    /// <summary>Gets or sets the card foreground color.</summary>
    public required Color CardForeground { get; init; }
    /// <summary>Gets or sets the popover/menu surface background color.</summary>
    public required Color Popover { get; init; }
    /// <summary>Gets or sets the popover/menu foreground color.</summary>
    public required Color PopoverForeground { get; init; }
    /// <summary>Gets or sets the primary action fill color.</summary>
    public required Color Primary { get; init; }
    /// <summary>Gets or sets the text/icon color on primary surfaces.</summary>
    public required Color PrimaryForeground { get; init; }
    /// <summary>Gets or sets the secondary action fill color.</summary>
    public required Color Secondary { get; init; }
    /// <summary>Gets or sets the text/icon color on secondary surfaces.</summary>
    public required Color SecondaryForeground { get; init; }
    /// <summary>Gets or sets the muted surface color.</summary>
    public required Color Muted { get; init; }
    /// <summary>Gets or sets the muted/subtle text color.</summary>
    public required Color MutedForeground { get; init; }
    /// <summary>Gets or sets the interactive hover/accent surface color.</summary>
    public required Color Accent { get; init; }
    /// <summary>Gets or sets the text/icon color on accent surfaces.</summary>
    public required Color AccentForeground { get; init; }
    /// <summary>Gets or sets the destructive/danger color.</summary>
    public required Color Destructive { get; init; }
    /// <summary>Gets or sets the text/icon color on destructive surfaces.</summary>
    public required Color DestructiveForeground { get; init; }
    /// <summary>Gets or sets the default border color.</summary>
    public required Color Border { get; init; }
    /// <summary>Gets or sets the form input border color.</summary>
    public required Color Input { get; init; }
    /// <summary>Gets or sets the focus ring base color.</summary>
    public required Color Ring { get; init; }

    /// <summary>Gets or sets the sidebar background color.</summary>
    public required Color Sidebar { get; init; }
    /// <summary>Gets or sets the sidebar foreground color.</summary>
    public required Color SidebarForeground { get; init; }
    /// <summary>Gets or sets the sidebar primary fill color.</summary>
    public required Color SidebarPrimary { get; init; }
    /// <summary>Gets or sets the sidebar primary foreground color.</summary>
    public required Color SidebarPrimaryForeground { get; init; }
    /// <summary>Gets or sets the sidebar hover/accent fill color.</summary>
    public required Color SidebarAccent { get; init; }
    /// <summary>Gets or sets the sidebar accent foreground color.</summary>
    public required Color SidebarAccentForeground { get; init; }
    /// <summary>Gets or sets the sidebar border color.</summary>
    public required Color SidebarBorder { get; init; }
    /// <summary>Gets or sets the sidebar focus ring color.</summary>
    public required Color SidebarRing { get; init; }

    /// <summary>Gets or sets the chart series 1 color.</summary>
    public required Color Chart1 { get; init; }
    /// <summary>Gets or sets the chart series 2 color.</summary>
    public required Color Chart2 { get; init; }
    /// <summary>Gets or sets the chart series 3 color.</summary>
    public required Color Chart3 { get; init; }
    /// <summary>Gets or sets the chart series 4 color.</summary>
    public required Color Chart4 { get; init; }
    /// <summary>Gets or sets the chart series 5 color.</summary>
    public required Color Chart5 { get; init; }
}
