namespace SharpCN.Theming;

/// <summary>
/// Represents a complete SharpCN theme definition containing Light and Dark color tokens
/// as well as the base corner radius.
/// </summary>
public sealed class SharpTheme
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SharpTheme"/> class.
    /// </summary>
    /// <param name="name">Display name of the theme.</param>
    /// <param name="light">Color tokens used in Light mode.</param>
    /// <param name="dark">Color tokens used in Dark mode.</param>
    /// <param name="baseRadius">Base corner radius in device-independent pixels (default 10.0, matching 0.625rem).</param>
    public SharpTheme(string name, SharpColorTokens light, SharpColorTokens dark, double baseRadius = 10.0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(light);
        ArgumentNullException.ThrowIfNull(dark);

        Name = name;
        Light = light;
        Dark = dark;
        BaseRadius = Math.Max(0.0, baseRadius);
    }

    /// <summary>Gets the theme display name.</summary>
    public string Name { get; }

    /// <summary>Gets the Light mode color tokens.</summary>
    public SharpColorTokens Light { get; }

    /// <summary>Gets the Dark mode color tokens.</summary>
    public SharpColorTokens Dark { get; }

    /// <summary>Gets the base corner radius in DIPs.</summary>
    public double BaseRadius { get; }
}
