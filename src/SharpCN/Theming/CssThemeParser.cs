using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace SharpCN.Theming;

/// <summary>
/// Result of parsing a shadcn/ui CSS theme snippet.
/// </summary>
public sealed class CssThemeParseResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CssThemeParseResult"/> class.
    /// </summary>
    public CssThemeParseResult(
        SharpTheme theme,
        int appliedLightTokens,
        int appliedDarkTokens,
        IReadOnlyList<string> warnings,
        IReadOnlyList<string> ignoredVariables)
    {
        Theme = theme;
        AppliedLightTokens = appliedLightTokens;
        AppliedDarkTokens = appliedDarkTokens;
        Warnings = warnings;
        IgnoredVariables = ignoredVariables;
    }

    /// <summary>Gets the resulting <see cref="SharpTheme"/>.</summary>
    public SharpTheme Theme { get; }

    /// <summary>Gets the number of tokens applied to the Light palette.</summary>
    public int AppliedLightTokens { get; }

    /// <summary>Gets the number of tokens applied to the Dark palette.</summary>
    public int AppliedDarkTokens { get; }

    /// <summary>Gets any non-fatal warnings encountered while parsing.</summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Gets CSS variable names that were recognized as custom properties but not mapped to SharpCN tokens.</summary>
    public IReadOnlyList<string> IgnoredVariables { get; }

    /// <summary>Gets whether at least one token or radius was parsed.</summary>
    public bool HasAppliedChanges => AppliedLightTokens > 0 || AppliedDarkTokens > 0;
}

/// <summary>
/// Parses CSS variable blocks (<c>:root { ... }</c> and <c>.dark { ... }</c>) copied from
/// shadcn/ui themes or tweakcn into a <see cref="SharpTheme"/>.
/// </summary>
public static partial class CssThemeParser
{
    [GeneratedRegex(@"/\*[\s\S]*?\*/", RegexOptions.Compiled)]
    private static partial Regex CssCommentRegex();

    [GeneratedRegex(@"([^{}]+)\{([^{}]*)\}", RegexOptions.Compiled)]
    private static partial Regex CssBlockRegex();

    [GeneratedRegex(@"--([a-zA-Z0-9_-]+)\s*:\s*([^;]+);?", RegexOptions.Compiled)]
    private static partial Regex CssDeclarationRegex();

    /// <summary>
    /// Parses a CSS theme snippet into a <see cref="SharpTheme"/>, falling back to <paramref name="fallbackTheme"/>
    /// for any unspecified tokens.
    /// </summary>
    /// <param name="css">CSS text containing <c>:root</c> and/or <c>.dark</c> variable blocks.</param>
    /// <param name="fallbackTheme">Base theme for omitted tokens. Defaults to Neutral.</param>
    /// <param name="themeName">Display name for the resulting theme.</param>
    /// <returns>A <see cref="CssThemeParseResult"/> containing the theme and diagnostic counts.</returns>
    public static CssThemeParseResult Parse(string css, SharpTheme? fallbackTheme = null, string themeName = "Custom CSS")
    {
        SharpTheme baseTheme = fallbackTheme ?? BuiltInThemes.GetTheme();
        var warnings = new List<string>();
        var ignored = new List<string>();

        if (string.IsNullOrWhiteSpace(css))
        {
            warnings.Add("CSS input is empty.");
            return new CssThemeParseResult(baseTheme, 0, 0, warnings, ignored);
        }

        string cleaned = CssCommentRegex().Replace(css, string.Empty);

        var light = baseTheme.Light;
        var dark = baseTheme.Dark;
        double baseRadius = baseTheme.BaseRadius;
        int appliedLight = 0;
        int appliedDark = 0;

        MatchCollection blocks = CssBlockRegex().Matches(cleaned);
        if (blocks.Count == 0)
        {
            // Support bare variable lists without :root { ... }
            ApplyDeclarations(cleaned, ref light, ref baseRadius, ref appliedLight, warnings, ignored);
        }
        else
        {
            foreach (Match block in blocks)
            {
                string selector = block.Groups[1].Value.Trim();
                string body = block.Groups[2].Value;

                // A selector list like ":root, .dark" applies the same declarations to both modes.
                bool hasDark = false;
                bool hasLight = false;
                foreach (string part in selector.Split(','))
                {
                    string trimmed = part.Trim();
                    bool partDark = trimmed.Contains(".dark", StringComparison.OrdinalIgnoreCase) ||
                                    trimmed.Contains("[data-theme=\"dark\"]", StringComparison.OrdinalIgnoreCase);
                    bool partLight = !partDark &&
                                     (trimmed.Contains(":root", StringComparison.OrdinalIgnoreCase) ||
                                      trimmed.Contains(".light", StringComparison.OrdinalIgnoreCase) ||
                                      trimmed.Contains("html", StringComparison.OrdinalIgnoreCase));

                    if (partDark)
                    {
                        hasDark = true;
                    }
                    else if (partLight)
                    {
                        hasLight = true;
                    }
                }

                if (hasLight)
                {
                    ApplyDeclarations(body, ref light, ref baseRadius, ref appliedLight, warnings, ignored, processRadius: true);
                }

                if (hasDark)
                {
                    ApplyDeclarations(body, ref dark, ref baseRadius, ref appliedDark, warnings, ignored, processRadius: !hasLight);
                }
            }
        }

        var resultTheme = new SharpTheme(themeName, light, dark, baseRadius);
        return new CssThemeParseResult(resultTheme, appliedLight, appliedDark, warnings, ignored);
    }

    private static void ApplyDeclarations(
        string body,
        ref SharpColorTokens tokens,
        ref double baseRadius,
        ref int appliedCount,
        List<string> warnings,
        List<string> ignored,
        bool processRadius = true)
    {
        foreach (Match match in CssDeclarationRegex().Matches(body))
        {
            string name = match.Groups[1].Value.Trim().ToLowerInvariant();
            string rawValue = match.Groups[2].Value.Trim();

            if (name == "radius")
            {
                if (!processRadius)
                {
                    continue;
                }

                if (TryParseRadius(rawValue, out double parsedRadius))
                {
                    baseRadius = parsedRadius;
                    appliedCount++;
                }
                else
                {
                    warnings.Add($"Could not parse --radius value '{rawValue}'.");
                }

                continue;
            }

            if (!IsKnownColorToken(name))
            {
                if (!ignored.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    ignored.Add(name);
                }

                continue;
            }

            if (!ColorMath.TryParseCssColor(rawValue, out Color parsedColor))
            {
                warnings.Add($"Could not parse color for '--{name}: {rawValue}'.");
                continue;
            }

            tokens = ApplyToken(tokens, name, parsedColor);
            appliedCount++;
        }
    }

    private static bool TryParseRadius(string value, out double radiusPx)
    {
        radiusPx = 0;
        string trimmed = value.Trim().ToLowerInvariant();

        if (trimmed == "0")
        {
            radiusPx = 0;
            return true;
        }

        if (trimmed.EndsWith("rem", StringComparison.Ordinal))
        {
            if (double.TryParse(trimmed[..^3], NumberStyles.Float, CultureInfo.InvariantCulture, out double rem))
            {
                radiusPx = Math.Max(0, rem * 16.0);
                return true;
            }

            return false;
        }

        if (trimmed.EndsWith("px", StringComparison.Ordinal))
        {
            if (double.TryParse(trimmed[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out double px))
            {
                radiusPx = Math.Max(0, px);
                return true;
            }

            return false;
        }

        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double raw))
        {
            radiusPx = Math.Max(0, raw);
            return true;
        }

        return false;
    }

    private static bool IsKnownColorToken(string name) =>
        name is
            "background" or "foreground" or
            "card" or "card-foreground" or
            "popover" or "popover-foreground" or
            "primary" or "primary-foreground" or
            "secondary" or "secondary-foreground" or
            "muted" or "muted-foreground" or
            "accent" or "accent-foreground" or
            "destructive" or "destructive-foreground" or
            "border" or "input" or "ring" or
            "sidebar" or "sidebar-background" or "sidebar-foreground" or
            "sidebar-primary" or "sidebar-primary-foreground" or
            "sidebar-accent" or "sidebar-accent-foreground" or
            "sidebar-border" or "sidebar-ring" or
            "chart-1" or "chart-2" or "chart-3" or "chart-4" or "chart-5";

    private static SharpColorTokens ApplyToken(SharpColorTokens tokens, string name, Color color) =>
        name switch
        {
            "background" => tokens with { Background = color },
            "foreground" => tokens with { Foreground = color },
            "card" => tokens with { Card = color },
            "card-foreground" => tokens with { CardForeground = color },
            "popover" => tokens with { Popover = color },
            "popover-foreground" => tokens with { PopoverForeground = color },
            "primary" => tokens with { Primary = color },
            "primary-foreground" => tokens with { PrimaryForeground = color },
            "secondary" => tokens with { Secondary = color },
            "secondary-foreground" => tokens with { SecondaryForeground = color },
            "muted" => tokens with { Muted = color },
            "muted-foreground" => tokens with { MutedForeground = color },
            "accent" => tokens with { Accent = color },
            "accent-foreground" => tokens with { AccentForeground = color },
            "destructive" => tokens with { Destructive = color },
            "destructive-foreground" => tokens with { DestructiveForeground = color },
            "border" => tokens with { Border = color },
            "input" => tokens with { Input = color },
            "ring" => tokens with { Ring = color },
            "sidebar" or "sidebar-background" => tokens with { Sidebar = color },
            "sidebar-foreground" => tokens with { SidebarForeground = color },
            "sidebar-primary" => tokens with { SidebarPrimary = color },
            "sidebar-primary-foreground" => tokens with { SidebarPrimaryForeground = color },
            "sidebar-accent" => tokens with { SidebarAccent = color },
            "sidebar-accent-foreground" => tokens with { SidebarAccentForeground = color },
            "sidebar-border" => tokens with { SidebarBorder = color },
            "sidebar-ring" => tokens with { SidebarRing = color },
            "chart-1" => tokens with { Chart1 = color },
            "chart-2" => tokens with { Chart2 = color },
            "chart-3" => tokens with { Chart3 = color },
            "chart-4" => tokens with { Chart4 = color },
            "chart-5" => tokens with { Chart5 = color },
            _ => tokens
        };
}
