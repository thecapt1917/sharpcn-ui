using System.Windows.Media;

namespace SharpCN.Theming;

/// <summary>
/// Provides the built-in shadcn/ui Tailwind v4 (OKLCH) base palettes and accent presets.
/// </summary>
public static class BuiltInThemes
{
    /// <summary>
    /// Creates a <see cref="SharpTheme"/> by combining a base palette, an accent preset, and a base corner radius.
    /// </summary>
    /// <param name="baseColor">The neutral base palette.</param>
    /// <param name="accentColor">The primary accent color preset.</param>
    /// <param name="baseRadius">The base corner radius in DIPs (default 10.0).</param>
    /// <returns>A complete <see cref="SharpTheme"/> instance.</returns>
    public static SharpTheme GetTheme(
        BaseColorPreset baseColor = BaseColorPreset.Neutral,
        AccentColorPreset accentColor = AccentColorPreset.Default,
        double baseRadius = 10.0)
    {
        var (light, dark) = GetBaseTokens(baseColor);

        if (accentColor != AccentColorPreset.Default)
        {
            (light, dark) = ApplyAccent(light, dark, accentColor);
        }

        string name = accentColor == AccentColorPreset.Default
            ? baseColor.ToString()
            : $"{baseColor} / {accentColor}";

        return new SharpTheme(name, light, dark, baseRadius);
    }

    private static (SharpColorTokens Light, SharpColorTokens Dark) GetBaseTokens(BaseColorPreset preset) =>
        preset switch
        {
            BaseColorPreset.Zinc => (CreateZincLight(), CreateZincDark()),
            BaseColorPreset.Slate => (CreateSlateLight(), CreateSlateDark()),
            BaseColorPreset.Stone => (CreateStoneLight(), CreateStoneDark()),
            BaseColorPreset.Gray => (CreateGrayLight(), CreateGrayDark()),
            _ => (CreateNeutralLight(), CreateNeutralDark())
        };

    private static Color Ok(double l, double c, double h, double a = 1.0) => ColorMath.FromOklch(l, c, h, a);

    private static SharpColorTokens CreateNeutralLight() => new()
    {
        Background = Ok(1.0, 0, 0),
        Foreground = Ok(0.145, 0, 0),
        Card = Ok(1.0, 0, 0),
        CardForeground = Ok(0.145, 0, 0),
        Popover = Ok(1.0, 0, 0),
        PopoverForeground = Ok(0.145, 0, 0),
        Primary = Ok(0.205, 0, 0),
        PrimaryForeground = Ok(0.985, 0, 0),
        Secondary = Ok(0.97, 0, 0),
        SecondaryForeground = Ok(0.205, 0, 0),
        Muted = Ok(0.97, 0, 0),
        MutedForeground = Ok(0.556, 0, 0),
        Accent = Ok(0.97, 0, 0),
        AccentForeground = Ok(0.205, 0, 0),
        Destructive = Ok(0.577, 0.245, 27.325),
        DestructiveForeground = Ok(0.985, 0, 0),
        Border = Ok(0.922, 0, 0),
        Input = Ok(0.922, 0, 0),
        Ring = Ok(0.708, 0, 0),
        Sidebar = Ok(0.985, 0, 0),
        SidebarForeground = Ok(0.145, 0, 0),
        SidebarPrimary = Ok(0.205, 0, 0),
        SidebarPrimaryForeground = Ok(0.985, 0, 0),
        SidebarAccent = Ok(0.97, 0, 0),
        SidebarAccentForeground = Ok(0.205, 0, 0),
        SidebarBorder = Ok(0.922, 0, 0),
        SidebarRing = Ok(0.708, 0, 0),
        Chart1 = Ok(0.646, 0.222, 41.116),
        Chart2 = Ok(0.6, 0.118, 184.704),
        Chart3 = Ok(0.398, 0.07, 227.392),
        Chart4 = Ok(0.828, 0.189, 84.429),
        Chart5 = Ok(0.769, 0.188, 70.08)
    };

    private static SharpColorTokens CreateNeutralDark() => new()
    {
        Background = Ok(0.145, 0, 0),
        Foreground = Ok(0.985, 0, 0),
        Card = Ok(0.205, 0, 0),
        CardForeground = Ok(0.985, 0, 0),
        Popover = Ok(0.205, 0, 0),
        PopoverForeground = Ok(0.985, 0, 0),
        Primary = Ok(0.922, 0, 0),
        PrimaryForeground = Ok(0.205, 0, 0),
        Secondary = Ok(0.269, 0, 0),
        SecondaryForeground = Ok(0.985, 0, 0),
        Muted = Ok(0.269, 0, 0),
        MutedForeground = Ok(0.708, 0, 0),
        Accent = Ok(0.269, 0, 0),
        AccentForeground = Ok(0.985, 0, 0),
        Destructive = Ok(0.704, 0.191, 22.216),
        DestructiveForeground = Ok(0.985, 0, 0),
        Border = Ok(1.0, 0, 0, 0.10),
        Input = Ok(1.0, 0, 0, 0.15),
        Ring = Ok(0.556, 0, 0),
        Sidebar = Ok(0.205, 0, 0),
        SidebarForeground = Ok(0.985, 0, 0),
        SidebarPrimary = Ok(0.488, 0.243, 264.376),
        SidebarPrimaryForeground = Ok(0.985, 0, 0),
        SidebarAccent = Ok(0.269, 0, 0),
        SidebarAccentForeground = Ok(0.985, 0, 0),
        SidebarBorder = Ok(1.0, 0, 0, 0.10),
        SidebarRing = Ok(0.556, 0, 0),
        Chart1 = Ok(0.488, 0.243, 264.376),
        Chart2 = Ok(0.696, 0.17, 162.48),
        Chart3 = Ok(0.769, 0.188, 70.08),
        Chart4 = Ok(0.627, 0.265, 303.9),
        Chart5 = Ok(0.645, 0.246, 16.439)
    };

    private static SharpColorTokens CreateZincLight() => CreateNeutralLight() with
    {
        Foreground = Ok(0.141, 0.005, 285.823),
        CardForeground = Ok(0.141, 0.005, 285.823),
        PopoverForeground = Ok(0.141, 0.005, 285.823),
        Primary = Ok(0.21, 0.006, 285.885),
        PrimaryForeground = Ok(0.985, 0, 0),
        Secondary = Ok(0.967, 0.001, 286.375),
        SecondaryForeground = Ok(0.21, 0.006, 285.885),
        Muted = Ok(0.967, 0.001, 286.375),
        MutedForeground = Ok(0.552, 0.016, 285.938),
        Accent = Ok(0.967, 0.001, 286.375),
        AccentForeground = Ok(0.21, 0.006, 285.885),
        Border = Ok(0.92, 0.004, 286.32),
        Input = Ok(0.92, 0.004, 286.32),
        Ring = Ok(0.705, 0.015, 286.067),
        Sidebar = Ok(0.985, 0, 0),
        SidebarForeground = Ok(0.141, 0.005, 285.823),
        SidebarPrimary = Ok(0.21, 0.006, 285.885),
        SidebarAccent = Ok(0.967, 0.001, 286.375),
        SidebarAccentForeground = Ok(0.21, 0.006, 285.885),
        SidebarBorder = Ok(0.92, 0.004, 286.32),
        SidebarRing = Ok(0.705, 0.015, 286.067)
    };

    private static SharpColorTokens CreateZincDark() => CreateNeutralDark() with
    {
        Background = Ok(0.141, 0.005, 285.823),
        Card = Ok(0.21, 0.006, 285.885),
        Popover = Ok(0.21, 0.006, 285.885),
        Primary = Ok(0.92, 0.004, 286.32),
        PrimaryForeground = Ok(0.21, 0.006, 285.885),
        Secondary = Ok(0.274, 0.006, 286.033),
        Muted = Ok(0.274, 0.006, 286.033),
        MutedForeground = Ok(0.705, 0.015, 286.067),
        Accent = Ok(0.274, 0.006, 286.033),
        Ring = Ok(0.552, 0.016, 285.938),
        Sidebar = Ok(0.21, 0.006, 285.885),
        SidebarAccent = Ok(0.274, 0.006, 286.033),
        SidebarRing = Ok(0.552, 0.016, 285.938)
    };

    private static SharpColorTokens CreateSlateLight() => CreateNeutralLight() with
    {
        Foreground = Ok(0.129, 0.042, 264.695),
        CardForeground = Ok(0.129, 0.042, 264.695),
        PopoverForeground = Ok(0.129, 0.042, 264.695),
        Primary = Ok(0.208, 0.042, 265.755),
        PrimaryForeground = Ok(0.984, 0.003, 247.858),
        Secondary = Ok(0.968, 0.007, 247.896),
        SecondaryForeground = Ok(0.208, 0.042, 265.755),
        Muted = Ok(0.968, 0.007, 247.896),
        MutedForeground = Ok(0.554, 0.046, 257.417),
        Accent = Ok(0.968, 0.007, 247.896),
        AccentForeground = Ok(0.208, 0.042, 265.755),
        Border = Ok(0.929, 0.013, 255.508),
        Input = Ok(0.929, 0.013, 255.508),
        Ring = Ok(0.704, 0.04, 256.788),
        Sidebar = Ok(0.984, 0.003, 247.858),
        SidebarForeground = Ok(0.129, 0.042, 264.695),
        SidebarPrimary = Ok(0.208, 0.042, 265.755),
        SidebarPrimaryForeground = Ok(0.984, 0.003, 247.858),
        SidebarAccent = Ok(0.968, 0.007, 247.896),
        SidebarAccentForeground = Ok(0.208, 0.042, 265.755),
        SidebarBorder = Ok(0.929, 0.013, 255.508),
        SidebarRing = Ok(0.704, 0.04, 256.788)
    };

    private static SharpColorTokens CreateSlateDark() => CreateNeutralDark() with
    {
        Background = Ok(0.129, 0.042, 264.695),
        Foreground = Ok(0.984, 0.003, 247.858),
        Card = Ok(0.208, 0.042, 265.755),
        CardForeground = Ok(0.984, 0.003, 247.858),
        Popover = Ok(0.208, 0.042, 265.755),
        PopoverForeground = Ok(0.984, 0.003, 247.858),
        Primary = Ok(0.929, 0.013, 255.508),
        PrimaryForeground = Ok(0.208, 0.042, 265.755),
        Secondary = Ok(0.279, 0.041, 260.031),
        SecondaryForeground = Ok(0.984, 0.003, 247.858),
        Muted = Ok(0.279, 0.041, 260.031),
        MutedForeground = Ok(0.704, 0.04, 256.788),
        Accent = Ok(0.279, 0.041, 260.031),
        AccentForeground = Ok(0.984, 0.003, 247.858),
        Ring = Ok(0.551, 0.027, 264.364),
        Sidebar = Ok(0.208, 0.042, 265.755),
        SidebarForeground = Ok(0.984, 0.003, 247.858),
        SidebarAccent = Ok(0.279, 0.041, 260.031),
        SidebarAccentForeground = Ok(0.984, 0.003, 247.858),
        SidebarRing = Ok(0.551, 0.027, 264.364)
    };

    private static SharpColorTokens CreateStoneLight() => CreateNeutralLight() with
    {
        Foreground = Ok(0.147, 0.004, 49.25),
        CardForeground = Ok(0.147, 0.004, 49.25),
        PopoverForeground = Ok(0.147, 0.004, 49.25),
        Primary = Ok(0.216, 0.006, 56.043),
        PrimaryForeground = Ok(0.985, 0.001, 106.423),
        Secondary = Ok(0.97, 0.001, 106.424),
        SecondaryForeground = Ok(0.216, 0.006, 56.043),
        Muted = Ok(0.97, 0.001, 106.424),
        MutedForeground = Ok(0.553, 0.013, 58.071),
        Accent = Ok(0.97, 0.001, 106.424),
        AccentForeground = Ok(0.216, 0.006, 56.043),
        Border = Ok(0.923, 0.003, 48.717),
        Input = Ok(0.923, 0.003, 48.717),
        Ring = Ok(0.709, 0.01, 56.259),
        Sidebar = Ok(0.985, 0.001, 106.423),
        SidebarForeground = Ok(0.147, 0.004, 49.25),
        SidebarPrimary = Ok(0.216, 0.006, 56.043),
        SidebarAccent = Ok(0.97, 0.001, 106.424),
        SidebarAccentForeground = Ok(0.216, 0.006, 56.043),
        SidebarBorder = Ok(0.923, 0.003, 48.717),
        SidebarRing = Ok(0.709, 0.01, 56.259)
    };

    private static SharpColorTokens CreateStoneDark() => CreateNeutralDark() with
    {
        Background = Ok(0.147, 0.004, 49.25),
        Foreground = Ok(0.985, 0.001, 106.423),
        Card = Ok(0.216, 0.006, 56.043),
        CardForeground = Ok(0.985, 0.001, 106.423),
        Popover = Ok(0.216, 0.006, 56.043),
        PopoverForeground = Ok(0.985, 0.001, 106.423),
        Primary = Ok(0.923, 0.003, 48.717),
        PrimaryForeground = Ok(0.216, 0.006, 56.043),
        Secondary = Ok(0.268, 0.007, 34.298),
        Muted = Ok(0.268, 0.007, 34.298),
        MutedForeground = Ok(0.709, 0.01, 56.259),
        Accent = Ok(0.268, 0.007, 34.298),
        Ring = Ok(0.553, 0.013, 58.071),
        Sidebar = Ok(0.216, 0.006, 56.043),
        SidebarAccent = Ok(0.268, 0.007, 34.298),
        SidebarRing = Ok(0.553, 0.013, 58.071)
    };

    private static SharpColorTokens CreateGrayLight() => CreateNeutralLight() with
    {
        Foreground = Ok(0.13, 0.028, 261.692),
        CardForeground = Ok(0.13, 0.028, 261.692),
        PopoverForeground = Ok(0.13, 0.028, 261.692),
        Primary = Ok(0.21, 0.034, 264.665),
        PrimaryForeground = Ok(0.985, 0.002, 247.839),
        Secondary = Ok(0.967, 0.003, 264.542),
        SecondaryForeground = Ok(0.21, 0.034, 264.665),
        Muted = Ok(0.967, 0.003, 264.542),
        MutedForeground = Ok(0.551, 0.027, 264.364),
        Accent = Ok(0.967, 0.003, 264.542),
        AccentForeground = Ok(0.21, 0.034, 264.665),
        Border = Ok(0.928, 0.006, 264.531),
        Input = Ok(0.928, 0.006, 264.531),
        Ring = Ok(0.707, 0.022, 261.325),
        Sidebar = Ok(0.985, 0.002, 247.839),
        SidebarForeground = Ok(0.13, 0.028, 261.692),
        SidebarPrimary = Ok(0.21, 0.034, 264.665),
        SidebarAccent = Ok(0.967, 0.003, 264.542),
        SidebarAccentForeground = Ok(0.21, 0.034, 264.665),
        SidebarBorder = Ok(0.928, 0.006, 264.531),
        SidebarRing = Ok(0.707, 0.022, 261.325)
    };

    private static SharpColorTokens CreateGrayDark() => CreateNeutralDark() with
    {
        Background = Ok(0.13, 0.028, 261.692),
        Foreground = Ok(0.985, 0.002, 247.839),
        Card = Ok(0.21, 0.034, 264.665),
        CardForeground = Ok(0.985, 0.002, 247.839),
        Popover = Ok(0.21, 0.034, 264.665),
        PopoverForeground = Ok(0.985, 0.002, 247.839),
        Primary = Ok(0.928, 0.006, 264.531),
        PrimaryForeground = Ok(0.21, 0.034, 264.665),
        Secondary = Ok(0.278, 0.033, 256.848),
        Muted = Ok(0.278, 0.033, 256.848),
        MutedForeground = Ok(0.707, 0.022, 261.325),
        Accent = Ok(0.278, 0.033, 256.848),
        Ring = Ok(0.551, 0.027, 264.364),
        Sidebar = Ok(0.21, 0.034, 264.665),
        SidebarAccent = Ok(0.278, 0.033, 256.848),
        SidebarRing = Ok(0.551, 0.027, 264.364)
    };

    private static (SharpColorTokens Light, SharpColorTokens Dark) ApplyAccent(
        SharpColorTokens light,
        SharpColorTokens dark,
        AccentColorPreset accent) =>
        accent switch
        {
            AccentColorPreset.Red => (
                light with
                {
                    Primary = Ok(0.577, 0.245, 27.325),
                    PrimaryForeground = Ok(0.971, 0.013, 17.38),
                    Ring = Ok(0.577, 0.245, 27.325),
                    SidebarPrimary = Ok(0.577, 0.245, 27.325),
                    SidebarPrimaryForeground = Ok(0.971, 0.013, 17.38)
                },
                dark with
                {
                    Primary = Ok(0.637, 0.237, 25.331),
                    PrimaryForeground = Ok(0.971, 0.013, 17.38),
                    Ring = Ok(0.637, 0.237, 25.331),
                    SidebarPrimary = Ok(0.637, 0.237, 25.331),
                    SidebarPrimaryForeground = Ok(0.971, 0.013, 17.38)
                }),
            AccentColorPreset.Rose => (
                light with
                {
                    Primary = Ok(0.586, 0.253, 17.585),
                    PrimaryForeground = Ok(0.969, 0.015, 12.422),
                    Ring = Ok(0.586, 0.253, 17.585),
                    SidebarPrimary = Ok(0.586, 0.253, 17.585),
                    SidebarPrimaryForeground = Ok(0.969, 0.015, 12.422)
                },
                dark with
                {
                    Primary = Ok(0.645, 0.246, 16.439),
                    PrimaryForeground = Ok(0.969, 0.015, 12.422),
                    Ring = Ok(0.645, 0.246, 16.439),
                    SidebarPrimary = Ok(0.645, 0.246, 16.439),
                    SidebarPrimaryForeground = Ok(0.969, 0.015, 12.422)
                }),
            AccentColorPreset.Orange => (
                light with
                {
                    Primary = Ok(0.646, 0.222, 41.116),
                    PrimaryForeground = Ok(0.98, 0.016, 73.684),
                    Ring = Ok(0.646, 0.222, 41.116),
                    SidebarPrimary = Ok(0.646, 0.222, 41.116),
                    SidebarPrimaryForeground = Ok(0.98, 0.016, 73.684)
                },
                dark with
                {
                    Primary = Ok(0.705, 0.213, 47.604),
                    PrimaryForeground = Ok(0.98, 0.016, 73.684),
                    Ring = Ok(0.705, 0.213, 47.604),
                    SidebarPrimary = Ok(0.705, 0.213, 47.604),
                    SidebarPrimaryForeground = Ok(0.98, 0.016, 73.684)
                }),
            AccentColorPreset.Green => (
                light with
                {
                    Primary = Ok(0.627, 0.194, 149.214),
                    PrimaryForeground = Ok(0.982, 0.018, 155.826),
                    Ring = Ok(0.627, 0.194, 149.214),
                    SidebarPrimary = Ok(0.627, 0.194, 149.214),
                    SidebarPrimaryForeground = Ok(0.982, 0.018, 155.826)
                },
                dark with
                {
                    Primary = Ok(0.696, 0.17, 162.48),
                    PrimaryForeground = Ok(0.145, 0.04, 155.826),
                    Ring = Ok(0.696, 0.17, 162.48),
                    SidebarPrimary = Ok(0.696, 0.17, 162.48),
                    SidebarPrimaryForeground = Ok(0.145, 0.04, 155.826)
                }),
            AccentColorPreset.Blue => (
                light with
                {
                    Primary = Ok(0.546, 0.245, 262.881),
                    PrimaryForeground = Ok(0.97, 0.014, 254.604),
                    Ring = Ok(0.546, 0.245, 262.881),
                    SidebarPrimary = Ok(0.546, 0.245, 262.881),
                    SidebarPrimaryForeground = Ok(0.97, 0.014, 254.604)
                },
                dark with
                {
                    Primary = Ok(0.623, 0.214, 259.815),
                    PrimaryForeground = Ok(0.97, 0.014, 254.604),
                    Ring = Ok(0.623, 0.214, 259.815),
                    SidebarPrimary = Ok(0.623, 0.214, 259.815),
                    SidebarPrimaryForeground = Ok(0.97, 0.014, 254.604)
                }),
            AccentColorPreset.Yellow => (
                light with
                {
                    Primary = Ok(0.795, 0.184, 86.047),
                    PrimaryForeground = Ok(0.286, 0.066, 53.813),
                    Ring = Ok(0.795, 0.184, 86.047),
                    SidebarPrimary = Ok(0.795, 0.184, 86.047),
                    SidebarPrimaryForeground = Ok(0.286, 0.066, 53.813)
                },
                dark with
                {
                    Primary = Ok(0.795, 0.184, 86.047),
                    PrimaryForeground = Ok(0.286, 0.066, 53.813),
                    Ring = Ok(0.795, 0.184, 86.047),
                    SidebarPrimary = Ok(0.795, 0.184, 86.047),
                    SidebarPrimaryForeground = Ok(0.286, 0.066, 53.813)
                }),
            AccentColorPreset.Violet => (
                light with
                {
                    Primary = Ok(0.541, 0.281, 293.009),
                    PrimaryForeground = Ok(0.969, 0.016, 293.756),
                    Ring = Ok(0.541, 0.281, 293.009),
                    SidebarPrimary = Ok(0.541, 0.281, 293.009),
                    SidebarPrimaryForeground = Ok(0.969, 0.016, 293.756)
                },
                dark with
                {
                    Primary = Ok(0.606, 0.25, 292.717),
                    PrimaryForeground = Ok(0.969, 0.016, 293.756),
                    Ring = Ok(0.606, 0.25, 292.717),
                    SidebarPrimary = Ok(0.606, 0.25, 292.717),
                    SidebarPrimaryForeground = Ok(0.969, 0.016, 293.756)
                }),
            _ => (light, dark)
        };
}
