namespace SharpCN.Theming;

/// <summary>
/// Controls the light/dark appearance mode of SharpCN.
/// </summary>
public enum SharpThemeMode
{
    /// <summary>Uses the light color palette.</summary>
    Light,
    /// <summary>Uses the dark color palette.</summary>
    Dark,
    /// <summary>Follows the current Windows system theme preference.</summary>
    System
}

/// <summary>
/// Built-in neutral base color palettes matching shadcn/ui.
/// </summary>
public enum BaseColorPreset
{
    /// <summary>Neutral gray base palette (shadcn/ui default).</summary>
    Neutral,
    /// <summary>Cool zinc base palette.</summary>
    Zinc,
    /// <summary>Blue-tinted slate base palette.</summary>
    Slate,
    /// <summary>Warm stone base palette.</summary>
    Stone,
    /// <summary>Balanced gray base palette.</summary>
    Gray
}

/// <summary>
/// Built-in accent color presets matching shadcn/ui themes.
/// </summary>
public enum AccentColorPreset
{
    /// <summary>Uses the base palette's monochrome primary accent.</summary>
    Default,
    /// <summary>Red primary accent.</summary>
    Red,
    /// <summary>Rose primary accent.</summary>
    Rose,
    /// <summary>Orange primary accent.</summary>
    Orange,
    /// <summary>Green primary accent.</summary>
    Green,
    /// <summary>Blue primary accent.</summary>
    Blue,
    /// <summary>Yellow primary accent.</summary>
    Yellow,
    /// <summary>Violet primary accent.</summary>
    Violet
}

/// <summary>
/// Controls the global UI spacing and control-height density preset.
/// </summary>
public enum SharpDensity
{
    /// <summary>Standard comfortable sizing matching shadcn/ui defaults (36px control height).</summary>
    Default,
    /// <summary>Dense desktop-optimized sizing for data-heavy workspaces (28px control height).</summary>
    Compact
}
