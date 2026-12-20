using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace SharpCN.Theming;

/// <summary>
/// Computed corner radius scale derived from a single base radius value.
/// </summary>
/// <param name="Xs">Extra-small radius (<c>max(0, base - 4)</c>).</param>
/// <param name="Sm">Small radius (<c>max(0, base - 2)</c>).</param>
/// <param name="Md">Medium/base radius (<c>base</c>).</param>
/// <param name="Lg">Large radius (<c>base + 2</c>).</param>
/// <param name="Xl">Extra-large radius (<c>base + 4</c>).</param>
/// <param name="Full">Full pill/circle radius (<c>9999</c>).</param>
public readonly record struct RadiusScale(
    CornerRadius Xs,
    CornerRadius Sm,
    CornerRadius Md,
    CornerRadius Lg,
    CornerRadius Xl,
    CornerRadius Full);

/// <summary>
/// Computed spacing and sizing metrics for a <see cref="SharpDensity"/> preset.
/// </summary>
/// <param name="ControlHeight">Standard control minimum height in DIPs.</param>
/// <param name="ControlHeightSm">Small control minimum height in DIPs.</param>
/// <param name="ControlHeightLg">Large control minimum height in DIPs.</param>
/// <param name="ControlPadding">Standard input/field horizontal padding.</param>
/// <param name="ButtonPadding">Standard button padding.</param>
/// <param name="ItemPadding">Tree, list, and menu item padding.</param>
/// <param name="CardPadding">Card container padding.</param>
/// <param name="RowHeight">Table/grid row height in DIPs.</param>
public readonly record struct DensityMetrics(
    double ControlHeight,
    double ControlHeightSm,
    double ControlHeightLg,
    Thickness ControlPadding,
    Thickness ButtonPadding,
    Thickness ItemPadding,
    Thickness CardPadding,
    double RowHeight);

/// <summary>
/// Event arguments emitted when the active SharpCN theme, light/dark mode, radius, or density changes.
/// </summary>
public sealed class ThemeChangedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeChangedEventArgs"/> class.
    /// </summary>
    public ThemeChangedEventArgs(
        SharpTheme theme,
        SharpColorTokens activeTokens,
        bool isDark,
        double baseRadius,
        SharpDensity density = SharpDensity.Default)
    {
        Theme = theme;
        ActiveTokens = activeTokens;
        IsDark = isDark;
        BaseRadius = baseRadius;
        Density = density;
    }

    /// <summary>Gets the active <see cref="SharpTheme"/>.</summary>
    public SharpTheme Theme { get; }

    /// <summary>Gets the resolved color tokens for the current Light/Dark mode.</summary>
    public SharpColorTokens ActiveTokens { get; }

    /// <summary>Gets whether Dark mode is currently active.</summary>
    public bool IsDark { get; }

    /// <summary>Gets the current base corner radius in DIPs.</summary>
    public double BaseRadius { get; }

    /// <summary>Gets the current UI density preset.</summary>
    public SharpDensity Density { get; }
}

/// <summary>
/// Manages runtime theming, light/dark mode switching, dynamic radius scaling,
/// and CSS theme application across all registered <see cref="SharpThemeDictionary"/> instances.
/// </summary>
public static class ThemeManager
{
    private static readonly List<WeakReference<SharpThemeDictionary>> RegisteredDictionaries = [];
    private static readonly object SyncLock = new();

    private static SharpThemeMode _mode = SharpThemeMode.Light;
    private static BaseColorPreset _baseColor = BaseColorPreset.Neutral;
    private static AccentColorPreset _accentColor = AccentColorPreset.Default;
    private static double _radius = 10.0;
    private static SharpDensity _density = SharpDensity.Default;
    private static SharpTheme _currentTheme = BuiltInThemes.GetTheme();
    private static bool _isCustomTheme;

    static ThemeManager()
    {
        SystemThemeWatcher.SystemThemeChanged += (_, _) =>
        {
            if (_mode == SharpThemeMode.System)
            {
                DispatchApply();
            }
        };
    }

    /// <summary>
    /// Raised whenever the active theme, mode, palette, or base radius changes.
    /// </summary>
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    /// <summary>Gets the configured theme mode (Light, Dark, or System).</summary>
    public static SharpThemeMode Mode => _mode;

    /// <summary>Gets whether Dark mode is currently resolved and active.</summary>
    public static bool IsDark => _mode == SharpThemeMode.Dark || (_mode == SharpThemeMode.System && SystemThemeWatcher.IsSystemDark);

    /// <summary>Gets the active base color preset.</summary>
    public static BaseColorPreset BaseColor => _baseColor;

    /// <summary>Gets the active accent color preset.</summary>
    public static AccentColorPreset AccentColor => _accentColor;

    /// <summary>Gets the current base corner radius in DIPs.</summary>
    public static double Radius => _radius;

    /// <summary>Gets the active UI density preset.</summary>
    public static SharpDensity Density => _density;

    /// <summary>Gets whether the active <see cref="SharpTheme"/> was applied as a custom theme (via <see cref="ApplyTheme"/> or <see cref="ApplyCssTheme"/>) rather than a built-in preset.</summary>
    public static bool IsCustomTheme => _isCustomTheme;

    /// <summary>Gets the currently applied <see cref="SharpTheme"/>.</summary>
    public static SharpTheme CurrentTheme => _currentTheme;

    /// <summary>Gets the currently resolved <see cref="SharpColorTokens"/> for the active mode.</summary>
    public static SharpColorTokens ActiveTokens => IsDark ? _currentTheme.Dark : _currentTheme.Light;

    /// <summary>
    /// Computes the derived <see cref="RadiusScale"/> from a single base radius in DIPs.
    /// </summary>
    /// <param name="baseRadius">The base radius (clamped to >= 0).</param>
    /// <returns>The computed <see cref="RadiusScale"/>.</returns>
    public static RadiusScale ComputeRadii(double baseRadius)
    {
        double clamped = Math.Max(0.0, baseRadius);
        return new RadiusScale(
            Xs: new CornerRadius(Math.Max(0.0, clamped - 4.0)),
            Sm: new CornerRadius(Math.Max(0.0, clamped - 2.0)),
            Md: new CornerRadius(clamped),
            Lg: new CornerRadius(clamped + 2.0),
            Xl: new CornerRadius(clamped + 4.0),
            Full: new CornerRadius(9999.0));
    }

    /// <summary>
    /// Computes the <see cref="DensityMetrics"/> for the given <see cref="SharpDensity"/> preset.
    /// </summary>
    /// <param name="density">The density preset to compute metrics for.</param>
    /// <returns>The computed <see cref="DensityMetrics"/>.</returns>
    public static DensityMetrics ComputeDensity(SharpDensity density) => density switch
    {
        SharpDensity.Compact => new DensityMetrics(
            ControlHeight: 28.0,
            ControlHeightSm: 24.0,
            ControlHeightLg: 32.0,
            ControlPadding: new Thickness(8, 0, 8, 0),
            ButtonPadding: new Thickness(12, 4, 12, 4),
            ItemPadding: new Thickness(6, 3, 6, 3),
            CardPadding: new Thickness(16),
            RowHeight: 30.0),
        _ => new DensityMetrics(
            ControlHeight: 36.0,
            ControlHeightSm: 32.0,
            ControlHeightLg: 40.0,
            ControlPadding: new Thickness(12, 0, 12, 0),
            ButtonPadding: new Thickness(16, 8, 16, 8),
            ItemPadding: new Thickness(6, 5, 6, 5),
            CardPadding: new Thickness(24),
            RowHeight: 40.0)
    };

    /// <summary>
    /// Applies one or more theme settings in a single batched update, refreshing all registered
    /// <see cref="SharpThemeDictionary"/> instances and raising <see cref="ThemeChanged"/> only once.
    /// Any parameter left <see langword="null"/> retains its current value.
    /// Setting <paramref name="baseColor"/> or <paramref name="accentColor"/> replaces any custom theme
    /// applied via <see cref="ApplyTheme"/> with the corresponding built-in preset.
    /// </summary>
    public static void Apply(
        SharpThemeMode? mode = null,
        BaseColorPreset? baseColor = null,
        AccentColorPreset? accentColor = null,
        double? radius = null,
        SharpDensity? density = null)
    {
        if (mode is SharpThemeMode newMode)
        {
            _mode = newMode;
            if (newMode == SharpThemeMode.System)
            {
                SystemThemeWatcher.EnsureListening();
            }
        }

        bool presetChanged = false;
        if (baseColor is BaseColorPreset newBase)
        {
            _baseColor = newBase;
            _isCustomTheme = false;
            presetChanged = true;
        }

        if (accentColor is AccentColorPreset newAccent)
        {
            _accentColor = newAccent;
            _isCustomTheme = false;
            presetChanged = true;
        }

        if (radius is double newRadius)
        {
            _radius = Math.Max(0.0, newRadius);
            if (_isCustomTheme)
            {
                _currentTheme = new SharpTheme(_currentTheme.Name, _currentTheme.Light, _currentTheme.Dark, _radius);
            }
            else
            {
                presetChanged = true;
            }
        }

        if (density is SharpDensity newDensity)
        {
            _density = newDensity;
        }

        if (presetChanged)
        {
            _currentTheme = BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);
        }

        ApplyAll();
    }

    /// <summary>
    /// Sets the active UI density preset (<see cref="SharpDensity.Default"/> or <see cref="SharpDensity.Compact"/>)
    /// and refreshes all registered dictionaries immediately.
    /// </summary>
    public static void SetDensity(SharpDensity density)
    {
        _density = density;
        ApplyAll();
    }

    /// <summary>
    /// Sets the active theme mode (Light, Dark, or System) and refreshes all dictionaries.
    /// </summary>
    public static void SetMode(SharpThemeMode mode)
    {
        _mode = mode;
        if (mode == SharpThemeMode.System)
        {
            SystemThemeWatcher.EnsureListening();
        }

        ApplyAll();
    }

    /// <summary>
    /// Toggles between Light and Dark mode.
    /// </summary>
    public static void ToggleMode()
    {
        SetMode(IsDark ? SharpThemeMode.Light : SharpThemeMode.Dark);
    }

    /// <summary>
    /// Sets the built-in base color preset and refreshes the active theme.
    /// This replaces any custom theme applied via <see cref="ApplyTheme"/>.
    /// </summary>
    public static void SetBaseColor(BaseColorPreset baseColor)
    {
        _baseColor = baseColor;
        _isCustomTheme = false;
        _currentTheme = BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);
        ApplyAll();
    }

    /// <summary>
    /// Sets the built-in accent color preset and refreshes the active theme.
    /// This replaces any custom theme applied via <see cref="ApplyTheme"/>.
    /// </summary>
    public static void SetAccentColor(AccentColorPreset accentColor)
    {
        _accentColor = accentColor;
        _isCustomTheme = false;
        _currentTheme = BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);
        ApplyAll();
    }

    /// <summary>
    /// Sets the base corner radius in DIPs and refreshes all derived radius tokens.
    /// </summary>
    public static void SetRadius(double baseRadius)
    {
        _radius = Math.Max(0.0, baseRadius);
        _currentTheme = _isCustomTheme
            ? new SharpTheme(_currentTheme.Name, _currentTheme.Light, _currentTheme.Dark, _radius)
            : BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);

        ApplyAll();
    }

    /// <summary>
    /// Applies a custom <see cref="SharpTheme"/> (for example, parsed from CSS).
    /// </summary>
    public static void ApplyTheme(SharpTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _currentTheme = theme;
        _radius = theme.BaseRadius;
        _isCustomTheme = true;
        ApplyAll();
    }

    /// <summary>
    /// Parses a shadcn/ui CSS theme snippet and applies it immediately.
    /// </summary>
    /// <param name="css">CSS text containing <c>:root</c> and/or <c>.dark</c> variable blocks.</param>
    /// <param name="themeName">Optional display name for the custom theme.</param>
    /// <returns>The parse result including applied token counts and warnings.</returns>
    public static CssThemeParseResult ApplyCssTheme(string css, string themeName = "Custom CSS")
    {
        var result = CssThemeParser.Parse(css, _currentTheme, themeName);
        if (result.HasAppliedChanges)
        {
            ApplyTheme(result.Theme);
        }

        return result;
    }

    /// <summary>
    /// Resets the theme back to the built-in presets (<see cref="BaseColor"/> and <see cref="AccentColor"/>).
    /// This replaces any custom theme applied via <see cref="ApplyTheme"/>.
    /// </summary>
    public static void ResetToBuiltIn()
    {
        _isCustomTheme = false;
        _currentTheme = BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);
        ApplyAll();
    }

    internal static void RegisterDictionary(SharpThemeDictionary dictionary)
    {
        lock (SyncLock)
        {
            PruneDeadDictionaries();
            foreach (var wr in RegisteredDictionaries)
            {
                if (wr.TryGetTarget(out var existing) && ReferenceEquals(existing, dictionary))
                {
                    return;
                }
            }

            RegisteredDictionaries.Add(new WeakReference<SharpThemeDictionary>(dictionary));
        }

        PopulateDictionary(dictionary, ActiveTokens, IsDark, _radius, _density);
    }

    private static bool _isConfigured;

    internal static void ApplyInitialConfiguration(
        SharpThemeMode mode,
        BaseColorPreset baseColor,
        AccentColorPreset accentColor,
        double radius,
        SharpDensity density = SharpDensity.Default)
    {
        if (_isConfigured)
        {
            // Later SharpThemeDictionary instances must not reset the live theme chosen by the app.
            // RegisterDictionary already populated this dictionary from the current ThemeManager state.
            return;
        }

        _mode = mode;
        _baseColor = baseColor;
        _accentColor = accentColor;
        _radius = Math.Max(0.0, radius);
        _density = density;
        _isCustomTheme = false;
        _currentTheme = BuiltInThemes.GetTheme(_baseColor, _accentColor, _radius);
        _isConfigured = true;

        if (mode == SharpThemeMode.System)
        {
            SystemThemeWatcher.EnsureListening();
        }

        ApplyAll();
    }

    internal static void PopulateDictionary(
        ResourceDictionary target,
        SharpColorTokens tokens,
        bool isDark,
        double baseRadius,
        SharpDensity density = SharpDensity.Default)
    {
        Color primaryHover = ColorMath.WithOpacity(tokens.Primary, 0.90);
        Color secondaryHover = ColorMath.WithOpacity(tokens.Secondary, 0.80);
        Color destructiveHover = ColorMath.WithOpacity(tokens.Destructive, 0.90);
        Color ringFocus = ColorMath.WithOpacity(tokens.Ring, 0.50);
        Color backdrop = isDark
            ? Color.FromArgb(166, 0, 0, 0)
            : Color.FromArgb(128, 0, 0, 0);

        SetColorAndBrush(target, ThemeResourceKeys.ColorBackground, ThemeResourceKeys.BrushBackground, tokens.Background);
        SetColorAndBrush(target, ThemeResourceKeys.ColorForeground, ThemeResourceKeys.BrushForeground, tokens.Foreground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorCard, ThemeResourceKeys.BrushCard, tokens.Card);
        SetColorAndBrush(target, ThemeResourceKeys.ColorCardForeground, ThemeResourceKeys.BrushCardForeground, tokens.CardForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorPopover, ThemeResourceKeys.BrushPopover, tokens.Popover);
        SetColorAndBrush(target, ThemeResourceKeys.ColorPopoverForeground, ThemeResourceKeys.BrushPopoverForeground, tokens.PopoverForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorPrimary, ThemeResourceKeys.BrushPrimary, tokens.Primary);
        SetColorAndBrush(target, ThemeResourceKeys.ColorPrimaryForeground, ThemeResourceKeys.BrushPrimaryForeground, tokens.PrimaryForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorPrimaryHover, ThemeResourceKeys.BrushPrimaryHover, primaryHover);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSecondary, ThemeResourceKeys.BrushSecondary, tokens.Secondary);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSecondaryForeground, ThemeResourceKeys.BrushSecondaryForeground, tokens.SecondaryForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSecondaryHover, ThemeResourceKeys.BrushSecondaryHover, secondaryHover);
        SetColorAndBrush(target, ThemeResourceKeys.ColorMuted, ThemeResourceKeys.BrushMuted, tokens.Muted);
        SetColorAndBrush(target, ThemeResourceKeys.ColorMutedForeground, ThemeResourceKeys.BrushMutedForeground, tokens.MutedForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorAccent, ThemeResourceKeys.BrushAccent, tokens.Accent);
        SetColorAndBrush(target, ThemeResourceKeys.ColorAccentForeground, ThemeResourceKeys.BrushAccentForeground, tokens.AccentForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorDestructive, ThemeResourceKeys.BrushDestructive, tokens.Destructive);
        SetColorAndBrush(target, ThemeResourceKeys.ColorDestructiveForeground, ThemeResourceKeys.BrushDestructiveForeground, tokens.DestructiveForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorDestructiveHover, ThemeResourceKeys.BrushDestructiveHover, destructiveHover);
        SetColorAndBrush(target, ThemeResourceKeys.ColorBorder, ThemeResourceKeys.BrushBorder, tokens.Border);
        SetColorAndBrush(target, ThemeResourceKeys.ColorInput, ThemeResourceKeys.BrushInput, tokens.Input);
        SetColorAndBrush(target, ThemeResourceKeys.ColorRing, ThemeResourceKeys.BrushRing, tokens.Ring);
        SetColorAndBrush(target, ThemeResourceKeys.ColorRingFocus, ThemeResourceKeys.BrushRingFocus, ringFocus);
        SetColorAndBrush(target, ThemeResourceKeys.ColorBackdrop, ThemeResourceKeys.BrushBackdrop, backdrop);

        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebar, ThemeResourceKeys.BrushSidebar, tokens.Sidebar);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarForeground, ThemeResourceKeys.BrushSidebarForeground, tokens.SidebarForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarPrimary, ThemeResourceKeys.BrushSidebarPrimary, tokens.SidebarPrimary);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarPrimaryForeground, ThemeResourceKeys.BrushSidebarPrimaryForeground, tokens.SidebarPrimaryForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarAccent, ThemeResourceKeys.BrushSidebarAccent, tokens.SidebarAccent);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarAccentForeground, ThemeResourceKeys.BrushSidebarAccentForeground, tokens.SidebarAccentForeground);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarBorder, ThemeResourceKeys.BrushSidebarBorder, tokens.SidebarBorder);
        SetColorAndBrush(target, ThemeResourceKeys.ColorSidebarRing, ThemeResourceKeys.BrushSidebarRing, tokens.SidebarRing);

        SetColorAndBrush(target, ThemeResourceKeys.ColorChart1, ThemeResourceKeys.BrushChart1, tokens.Chart1);
        SetColorAndBrush(target, ThemeResourceKeys.ColorChart2, ThemeResourceKeys.BrushChart2, tokens.Chart2);
        SetColorAndBrush(target, ThemeResourceKeys.ColorChart3, ThemeResourceKeys.BrushChart3, tokens.Chart3);
        SetColorAndBrush(target, ThemeResourceKeys.ColorChart4, ThemeResourceKeys.BrushChart4, tokens.Chart4);
        SetColorAndBrush(target, ThemeResourceKeys.ColorChart5, ThemeResourceKeys.BrushChart5, tokens.Chart5);

        RadiusScale radii = ComputeRadii(baseRadius);
        target[ThemeResourceKeys.RadiusXs] = radii.Xs;
        target[ThemeResourceKeys.RadiusSm] = radii.Sm;
        target[ThemeResourceKeys.RadiusMd] = radii.Md;
        target[ThemeResourceKeys.RadiusLg] = radii.Lg;
        target[ThemeResourceKeys.RadiusXl] = radii.Xl;
        target[ThemeResourceKeys.RadiusFull] = radii.Full;

        // Adapt shadow opacity between Light and Dark modes.
        double shadowBoost = isDark ? 2.2 : 1.0;
        target[ThemeResourceKeys.ShadowXs] = CreateShadow(2, 1, Math.Min(0.45, 0.05 * shadowBoost));
        target[ThemeResourceKeys.ShadowSm] = CreateShadow(4, 1, Math.Min(0.50, 0.08 * shadowBoost));
        target[ThemeResourceKeys.ShadowMd] = CreateShadow(10, 3, Math.Min(0.55, 0.10 * shadowBoost));
        target[ThemeResourceKeys.ShadowLg] = CreateShadow(20, 6, Math.Min(0.65, 0.14 * shadowBoost));

        DensityMetrics densityMetrics = ComputeDensity(density);
        target[ThemeResourceKeys.DensityControlHeight] = densityMetrics.ControlHeight;
        target[ThemeResourceKeys.DensityControlHeightSm] = densityMetrics.ControlHeightSm;
        target[ThemeResourceKeys.DensityControlHeightLg] = densityMetrics.ControlHeightLg;
        target[ThemeResourceKeys.DensityControlPadding] = densityMetrics.ControlPadding;
        target[ThemeResourceKeys.DensityButtonPadding] = densityMetrics.ButtonPadding;
        target[ThemeResourceKeys.DensityItemPadding] = densityMetrics.ItemPadding;
        target[ThemeResourceKeys.DensityCardPadding] = densityMetrics.CardPadding;
        target[ThemeResourceKeys.DensityRowHeight] = densityMetrics.RowHeight;
    }

    private static void SetColorAndBrush(ResourceDictionary target, string colorKey, string brushKey, Color color)
    {
        target[colorKey] = color;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        target[brushKey] = brush;
    }

    private static DropShadowEffect CreateShadow(double blurRadius, double shadowDepth, double opacity)
    {
        var shadow = new DropShadowEffect
        {
            Color = Colors.Black,
            Direction = 270,
            BlurRadius = blurRadius,
            ShadowDepth = shadowDepth,
            Opacity = opacity,
            RenderingBias = RenderingBias.Performance
        };
        shadow.Freeze();
        return shadow;
    }

    private static void DispatchApply()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(ApplyAll);
        }
        else
        {
            ApplyAll();
        }
    }

    private static void ApplyAll()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null &&
            !dispatcher.CheckAccess() &&
            !dispatcher.HasShutdownStarted &&
            System.Threading.Thread.CurrentThread.GetApartmentState() != System.Threading.ApartmentState.STA)
        {
            // Background worker thread (e.g. ThreadPool / Task): marshal to the WPF UI thread.
            dispatcher.BeginInvoke(ApplyAll);
            return;
        }

        _isConfigured = true;

        bool isDark = IsDark;
        SharpColorTokens tokens = isDark ? _currentTheme.Dark : _currentTheme.Light;

        List<SharpThemeDictionary> activeDictionaries;
        lock (SyncLock)
        {
            PruneDeadDictionaries();
            activeDictionaries = new List<SharpThemeDictionary>(RegisteredDictionaries.Count);
            foreach (var wr in RegisteredDictionaries)
            {
                if (wr.TryGetTarget(out var dict))
                {
                    activeDictionaries.Add(dict);
                }
            }
        }

        foreach (var dict in activeDictionaries)
        {
            PopulateDictionary(dict, tokens, isDark, _radius, _density);
        }

        ThemeChanged?.Invoke(null, new ThemeChangedEventArgs(_currentTheme, tokens, isDark, _radius, _density));
    }

    private static void PruneDeadDictionaries()
    {
        RegisteredDictionaries.RemoveAll(wr => !wr.TryGetTarget(out _));
    }
}
