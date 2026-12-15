using System.ComponentModel;
using System.Windows;

namespace SharpCN.Theming;

/// <summary>
/// Application-level <see cref="ResourceDictionary"/> that initializes SharpCN design tokens,
/// typography, elevation, focus ring styles, and optional implicit native WPF styles.
/// </summary>
public sealed class SharpThemeDictionary : ResourceDictionary, ISupportInitialize
{
    private static readonly Uri TypographyUri = new("pack://application:,,,/SharpCN;component/Themes/Tokens/Typography.xaml");
    private static readonly Uri ElevationUri = new("pack://application:,,,/SharpCN;component/Themes/Tokens/Elevation.xaml");
    private static readonly Uri FocusVisualUri = new("pack://application:,,,/SharpCN;component/Themes/Tokens/FocusVisual.xaml");
    private static readonly Uri ImplicitStylesUri = new("pack://application:,,,/SharpCN;component/Themes/Tokens/ImplicitStyles.xaml");

    private SharpThemeMode _mode = SharpThemeMode.Light;
    private BaseColorPreset _baseColor = BaseColorPreset.Neutral;
    private AccentColorPreset _accentColor = AccentColorPreset.Default;
    private double _radius = 10.0;
    private SharpDensity _density = SharpDensity.Default;
    private bool _applyImplicitStyles = true;
    private ResourceDictionary? _implicitDictionary;
    private bool _isInitializing;

    /// <summary>
    /// Initializes a new instance of the <see cref="SharpThemeDictionary"/> class.
    /// </summary>
    public SharpThemeDictionary()
    {
        MergedDictionaries.Add(new ResourceDictionary { Source = TypographyUri });
        MergedDictionaries.Add(new ResourceDictionary { Source = ElevationUri });
        MergedDictionaries.Add(new ResourceDictionary { Source = FocusVisualUri });

        UpdateImplicitStylesDictionary();
        ThemeManager.RegisterDictionary(this);
    }

    /// <summary>
    /// Gets or sets the initial theme mode (Light, Dark, or System).
    /// </summary>
    public SharpThemeMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            if (!_isInitializing)
            {
                ThemeManager.SetMode(value);
            }
        }
    }

    /// <summary>
    /// Gets or sets the initial neutral base color palette.
    /// </summary>
    public BaseColorPreset BaseColor
    {
        get => _baseColor;
        set
        {
            _baseColor = value;
            if (!_isInitializing)
            {
                ThemeManager.SetBaseColor(value);
            }
        }
    }

    /// <summary>
    /// Gets or sets the initial accent color preset.
    /// </summary>
    public AccentColorPreset AccentColor
    {
        get => _accentColor;
        set
        {
            _accentColor = value;
            if (!_isInitializing)
            {
                ThemeManager.SetAccentColor(value);
            }
        }
    }

    /// <summary>
    /// Gets or sets the initial base corner radius in DIPs (default 10.0).
    /// </summary>
    public double Radius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0.0, value);
            if (!_isInitializing)
            {
                ThemeManager.SetRadius(_radius);
            }
        }
    }

    /// <summary>
    /// Gets or sets the initial UI density preset (<see cref="SharpDensity.Default"/> or <see cref="SharpDensity.Compact"/>).
    /// </summary>
    public SharpDensity Density
    {
        get => _density;
        set
        {
            _density = value;
            if (!_isInitializing)
            {
                ThemeManager.SetDensity(value);
            }
        }
    }

    /// <summary>
    /// Gets or sets whether opt-in implicit styles for common native WPF elements
    /// (such as <see cref="System.Windows.Controls.TextBlock"/>) are merged automatically.
    /// </summary>
    public bool ApplyImplicitStyles
    {
        get => _applyImplicitStyles;
        set
        {
            if (_applyImplicitStyles != value)
            {
                _applyImplicitStyles = value;
                UpdateImplicitStylesDictionary();
            }
        }
    }

    void ISupportInitialize.BeginInit()
    {
        _isInitializing = true;
        base.BeginInit();
    }

    void ISupportInitialize.EndInit()
    {
        base.EndInit();
        _isInitializing = false;
        ThemeManager.ApplyInitialConfiguration(_mode, _baseColor, _accentColor, _radius, _density);
    }

    private void UpdateImplicitStylesDictionary()
    {
        if (_applyImplicitStyles)
        {
            if (_implicitDictionary is null)
            {
                _implicitDictionary = new ResourceDictionary { Source = ImplicitStylesUri };
                MergedDictionaries.Add(_implicitDictionary);
            }
        }
        else if (_implicitDictionary is not null)
        {
            MergedDictionaries.Remove(_implicitDictionary);
            _implicitDictionary = null;
        }
    }
}
