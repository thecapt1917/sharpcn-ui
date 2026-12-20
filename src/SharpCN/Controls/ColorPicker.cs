using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// A shadcn/ui styled color picker using <see cref="Primitives.SharpPopup"/> with an interactive
/// 2D Saturation/Value canvas, Hue &amp; Alpha sliders, CSS/Hex input powered by <see cref="ColorMath"/>,
/// and curated preset swatches.
/// </summary>
[TemplatePart(Name = PartSvCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartSvThumb, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartHexInput, Type = typeof(TextBox))]
public class ColorPicker : Control
{
    private const string PartSvCanvas = "PART_SvCanvas";
    private const string PartSvThumb = "PART_SvThumb";
    private const string PartHexInput = "PART_HexInput";

    private Canvas? _svCanvas;
    private FrameworkElement? _svThumb;
    private TextBox? _hexInput;
    private bool _isUpdatingInternal;
    private bool _isDraggingSv;

    /// <summary>Identifies the <see cref="SelectedColor"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(
            nameof(SelectedColor),
            typeof(Color),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(
                Color.FromRgb(24, 24, 27),
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedColorChanged,
                CoerceSelectedColor));

    /// <summary>Identifies the <see cref="Hue"/> dependency property.</summary>
    public static readonly DependencyProperty HueProperty =
        DependencyProperty.Register(
            nameof(Hue),
            typeof(double),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(0.0, OnHsvPropertyChanged));

    /// <summary>Identifies the <see cref="Saturation"/> dependency property.</summary>
    public static readonly DependencyProperty SaturationProperty =
        DependencyProperty.Register(
            nameof(Saturation),
            typeof(double),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(0.0, OnHsvPropertyChanged));

    /// <summary>Identifies the <see cref="Brightness"/> dependency property.</summary>
    public static readonly DependencyProperty BrightnessProperty =
        DependencyProperty.Register(
            nameof(Brightness),
            typeof(double),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(0.106, OnHsvPropertyChanged));

    /// <summary>Identifies the <see cref="Alpha"/> dependency property.</summary>
    public static readonly DependencyProperty AlphaProperty =
        DependencyProperty.Register(
            nameof(Alpha),
            typeof(double),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(1.0, OnHsvPropertyChanged));

    /// <summary>Identifies the <see cref="ShowAlpha"/> dependency property.</summary>
    public static readonly DependencyProperty ShowAlphaProperty =
        DependencyProperty.Register(
            nameof(ShowAlpha),
            typeof(bool),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(true, OnShowAlphaChanged));

    /// <summary>Identifies the <see cref="ShowPresets"/> dependency property.</summary>
    public static readonly DependencyProperty ShowPresetsProperty =
        DependencyProperty.Register(
            nameof(ShowPresets),
            typeof(bool),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="PresetColors"/> dependency property.</summary>
    public static readonly DependencyProperty PresetColorsProperty =
        DependencyProperty.Register(
            nameof(PresetColors),
            typeof(IReadOnlyList<Color>),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(CreateDefaultPresets()));

    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen),
            typeof(bool),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    private static readonly DependencyPropertyKey SelectedBrushPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(SelectedBrush),
            typeof(SolidColorBrush),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(CreateFrozenBrush(Color.FromRgb(24, 24, 27))));

    /// <summary>Identifies the <see cref="SelectedBrush"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedBrushProperty = SelectedBrushPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey PureHueBrushPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(PureHueBrush),
            typeof(SolidColorBrush),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(CreateFrozenBrush(Color.FromRgb(255, 0, 0))));

    /// <summary>Identifies the <see cref="PureHueBrush"/> dependency property.</summary>
    public static readonly DependencyProperty PureHueBrushProperty = PureHueBrushPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HexTextPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HexText),
            typeof(string),
            typeof(ColorPicker),
            new FrameworkPropertyMetadata("#18181B"));

    /// <summary>Identifies the <see cref="HexText"/> dependency property.</summary>
    public static readonly DependencyProperty HexTextProperty = HexTextPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="SelectedColorChanged"/> routed event.</summary>
    public static readonly RoutedEvent SelectedColorChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedColorChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<Color>),
            typeof(ColorPicker));

    /// <summary>Command invoked when a preset swatch button is clicked.</summary>
    public static readonly RoutedCommand SelectPresetCommand = new(nameof(SelectPresetCommand), typeof(ColorPicker));

    static ColorPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ColorPicker),
            new FrameworkPropertyMetadata(typeof(ColorPicker)));
        CommandManager.RegisterClassCommandBinding(
            typeof(ColorPicker),
            new CommandBinding(SelectPresetCommand, OnSelectPresetExecuted));
    }

    /// <summary>Gets or sets the currently selected WPF <see cref="Color"/>.</summary>
    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>Gets or sets the HSV Hue channel in degrees [0, 360].</summary>
    public double Hue
    {
        get => (double)GetValue(HueProperty);
        set => SetValue(HueProperty, value);
    }

    /// <summary>Gets or sets the HSV Saturation channel in [0, 1].</summary>
    public double Saturation
    {
        get => (double)GetValue(SaturationProperty);
        set => SetValue(SaturationProperty, value);
    }

    /// <summary>Gets or sets the HSV Value/Brightness channel in [0, 1].</summary>
    public double Brightness
    {
        get => (double)GetValue(BrightnessProperty);
        set => SetValue(BrightnessProperty, value);
    }

    /// <summary>Gets or sets the opacity channel in [0, 1].</summary>
    public double Alpha
    {
        get => (double)GetValue(AlphaProperty);
        set => SetValue(AlphaProperty, value);
    }

    /// <summary>Gets or sets whether the alpha opacity slider is displayed.</summary>
    public bool ShowAlpha
    {
        get => (bool)GetValue(ShowAlphaProperty);
        set => SetValue(ShowAlphaProperty, value);
    }

    /// <summary>Gets or sets whether preset color swatches are displayed.</summary>
    public bool ShowPresets
    {
        get => (bool)GetValue(ShowPresetsProperty);
        set => SetValue(ShowPresetsProperty, value);
    }

    /// <summary>Gets or sets the preset swatch palette.</summary>
    public IReadOnlyList<Color> PresetColors
    {
        get => (IReadOnlyList<Color>)GetValue(PresetColorsProperty);
        set => SetValue(PresetColorsProperty, value);
    }

    /// <summary>Gets or sets whether the color picker popup is open.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the trigger button.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets a frozen <see cref="SolidColorBrush"/> matching <see cref="SelectedColor"/>.</summary>
    public SolidColorBrush SelectedBrush
    {
        get => (SolidColorBrush)GetValue(SelectedBrushProperty);
        private set => SetValue(SelectedBrushPropertyKey, value);
    }

    /// <summary>Gets a frozen <see cref="SolidColorBrush"/> representing the current pure hue at S=1, V=1.</summary>
    public SolidColorBrush PureHueBrush
    {
        get => (SolidColorBrush)GetValue(PureHueBrushProperty);
        private set => SetValue(PureHueBrushPropertyKey, value);
    }

    /// <summary>Gets the formatted hexadecimal representation of <see cref="SelectedColor"/>.</summary>
    public string HexText
    {
        get => (string)GetValue(HexTextProperty);
        private set => SetValue(HexTextPropertyKey, value);
    }

    /// <summary>Occurs when <see cref="SelectedColor"/> changes.</summary>
    public event RoutedPropertyChangedEventHandler<Color> SelectedColorChanged
    {
        add => AddHandler(SelectedColorChangedEvent, value);
        remove => RemoveHandler(SelectedColorChangedEvent, value);
    }

    /// <summary>Converts an sRGB <see cref="Color"/> into HSV coordinates (Hue [0,360), Saturation [0,1], Value [0,1]).</summary>
    public static (double Hue, double Saturation, double Value) ColorToHsv(Color color)
    {
        double r = color.R / 255.0;
        double g = color.G / 255.0;
        double b = color.B / 255.0;

        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        double h = 0.0;
        if (delta > 1e-6)
        {
            if (Math.Abs(max - r) < 1e-6)
            {
                h = 60.0 * (((g - b) / delta) % 6.0);
            }
            else if (Math.Abs(max - g) < 1e-6)
            {
                h = 60.0 * (((b - r) / delta) + 2.0);
            }
            else
            {
                h = 60.0 * (((r - g) / delta) + 4.0);
            }

            if (h < 0.0)
            {
                h += 360.0;
            }
        }

        double s = max <= 1e-6 ? 0.0 : delta / max;
        return (h, s, max);
    }

    /// <summary>Converts HSV coordinates and alpha [0,1] into an sRGB <see cref="Color"/>.</summary>
    public static Color HsvToColor(double hue, double saturation, double value, double alpha = 1.0)
    {
        double h = ((hue % 360.0) + 360.0) % 360.0;
        double s = Math.Clamp(saturation, 0.0, 1.0);
        double v = Math.Clamp(value, 0.0, 1.0);
        byte a = (byte)Math.Round(Math.Clamp(alpha, 0.0, 1.0) * 255.0, MidpointRounding.AwayFromZero);

        double c = v * s;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = v - c;

        (double r1, double g1, double b1) = h switch
        {
            < 60.0 => (c, x, 0.0),
            < 120.0 => (x, c, 0.0),
            < 180.0 => (0.0, c, x),
            < 240.0 => (0.0, x, c),
            < 300.0 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };

        return Color.FromArgb(
            a,
            (byte)Math.Round(Math.Clamp(r1 + m, 0.0, 1.0) * 255.0, MidpointRounding.AwayFromZero),
            (byte)Math.Round(Math.Clamp(g1 + m, 0.0, 1.0) * 255.0, MidpointRounding.AwayFromZero),
            (byte)Math.Round(Math.Clamp(b1 + m, 0.0, 1.0) * 255.0, MidpointRounding.AwayFromZero));
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_svCanvas is not null)
        {
            _svCanvas.MouseLeftButtonDown -= OnSvMouseDown;
            _svCanvas.MouseMove -= OnSvMouseMove;
            _svCanvas.MouseLeftButtonUp -= OnSvMouseUp;
            _svCanvas.SizeChanged -= OnSvSizeChanged;
        }

        if (_hexInput is not null)
        {
            _hexInput.LostKeyboardFocus -= OnHexInputLostFocus;
            _hexInput.PreviewKeyDown -= OnHexInputPreviewKeyDown;
        }

        base.OnApplyTemplate();

        _svCanvas = GetTemplateChild(PartSvCanvas) as Canvas;
        _svThumb = GetTemplateChild(PartSvThumb) as FrameworkElement;
        _hexInput = GetTemplateChild(PartHexInput) as TextBox;

        if (_svCanvas is not null)
        {
            _svCanvas.MouseLeftButtonDown += OnSvMouseDown;
            _svCanvas.MouseMove += OnSvMouseMove;
            _svCanvas.MouseLeftButtonUp += OnSvMouseUp;
            _svCanvas.SizeChanged += OnSvSizeChanged;
        }

        if (_hexInput is not null)
        {
            _hexInput.LostKeyboardFocus += OnHexInputLostFocus;
            _hexInput.PreviewKeyDown += OnHexInputPreviewKeyDown;
        }

        SyncFromSelectedColor(SelectedColor);
        UpdateSvThumbPosition();
    }

    private void OnSvMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_svCanvas is null)
        {
            return;
        }

        _isDraggingSv = true;
        _svCanvas.CaptureMouse();
        UpdateSvFromPoint(e.GetPosition(_svCanvas));
        e.Handled = true;
    }

    private void OnSvMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDraggingSv && _svCanvas is not null)
        {
            UpdateSvFromPoint(e.GetPosition(_svCanvas));
        }
    }

    private void OnSvMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDraggingSv && _svCanvas is not null)
        {
            _isDraggingSv = false;
            _svCanvas.ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    private void OnSvSizeChanged(object sender, SizeChangedEventArgs e) => UpdateSvThumbPosition();

    private void UpdateSvFromPoint(Point pt)
    {
        if (_svCanvas is null || _svCanvas.ActualWidth <= 0 || _svCanvas.ActualHeight <= 0)
        {
            return;
        }

        double s = Math.Clamp(pt.X / _svCanvas.ActualWidth, 0.0, 1.0);
        double v = Math.Clamp(1.0 - (pt.Y / _svCanvas.ActualHeight), 0.0, 1.0);
        Saturation = s;
        Brightness = v;
        UpdateSvThumbPosition();
    }

    private void UpdateSvThumbPosition()
    {
        if (_svCanvas is null || _svThumb is null || _svCanvas.ActualWidth <= 0 || _svCanvas.ActualHeight <= 0)
        {
            return;
        }

        double x = (Saturation * _svCanvas.ActualWidth) - (_svThumb.Width * 0.5);
        double y = ((1.0 - Brightness) * _svCanvas.ActualHeight) - (_svThumb.Height * 0.5);
        Canvas.SetLeft(_svThumb, x);
        Canvas.SetTop(_svThumb, y);
    }

    private void OnHexInputLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitHexInput();

    private void OnHexInputPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitHexInput();
            e.Handled = true;
        }
    }

    private void CommitHexInput()
    {
        if (_hexInput is null)
        {
            return;
        }

        if (ColorMath.TryParseCssColor(_hexInput.Text, out Color parsed))
        {
            SelectedColor = ShowAlpha ? parsed : Color.FromRgb(parsed.R, parsed.G, parsed.B);
        }
        else
        {
            _hexInput.Text = HexText;
        }
    }

    private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPicker picker)
        {
            var newColor = (Color)e.NewValue;
            picker.SyncFromSelectedColor(newColor);
            picker.RaiseEvent(new RoutedPropertyChangedEventArgs<Color>((Color)e.OldValue, newColor, SelectedColorChangedEvent));
        }
    }

    private static void OnShowAlphaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPicker picker)
        {
            picker.CoerceValue(SelectedColorProperty);
        }
    }

    private static object CoerceSelectedColor(DependencyObject d, object baseValue)
    {
        if (d is ColorPicker picker && !picker.ShowAlpha && baseValue is Color c && c.A != 255)
        {
            return Color.FromRgb(c.R, c.G, c.B);
        }

        return baseValue;
    }

    private static void OnHsvPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ColorPicker picker || picker._isUpdatingInternal)
        {
            return;
        }

        picker._isUpdatingInternal = true;
        try
        {
            Color pure = HsvToColor(picker.Hue, 1.0, 1.0, 1.0);
            picker.PureHueBrush = CreateFrozenBrush(pure);
            Color next = HsvToColor(picker.Hue, picker.Saturation, picker.Brightness, picker.ShowAlpha ? picker.Alpha : 1.0);
            picker.SelectedColor = next;
            picker.SelectedBrush = CreateFrozenBrush(next);
            picker.HexText = ColorMath.ToHex(next, picker.ShowAlpha && next.A < 255);
            if (picker._hexInput is not null && !picker._hexInput.IsKeyboardFocusWithin)
            {
                picker._hexInput.Text = picker.HexText;
            }

            picker.UpdateSvThumbPosition();
        }
        finally
        {
            picker._isUpdatingInternal = false;
        }
    }

    private void SyncFromSelectedColor(Color color)
    {
        if (_isUpdatingInternal)
        {
            return;
        }

        _isUpdatingInternal = true;
        try
        {
            var (h, s, v) = ColorToHsv(color);
            if (s > 1e-4)
            {
                Hue = h;
            }

            Saturation = s;
            Brightness = v;
            Alpha = color.A / 255.0;
            PureHueBrush = CreateFrozenBrush(HsvToColor(Hue, 1.0, 1.0, 1.0));
            SelectedBrush = CreateFrozenBrush(color);
            HexText = ColorMath.ToHex(color, ShowAlpha && color.A < 255);
            if (_hexInput is not null && !_hexInput.IsKeyboardFocusWithin)
            {
                _hexInput.Text = HexText;
            }

            UpdateSvThumbPosition();
        }
        finally
        {
            _isUpdatingInternal = false;
        }
    }

    private static void OnSelectPresetExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is ColorPicker picker && e.Parameter is Color color)
        {
            picker.SelectedColor = color;
        }
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static IReadOnlyList<Color> CreateDefaultPresets() =>
    [
        Color.FromRgb(24, 24, 27),    // Zinc 900
        Color.FromRgb(113, 113, 122), // Zinc 500
        Color.FromRgb(239, 68, 68),   // Red 500
        Color.FromRgb(249, 115, 22),  // Orange 500
        Color.FromRgb(234, 179, 8),   // Yellow 500
        Color.FromRgb(34, 197, 94),   // Green 500
        Color.FromRgb(20, 184, 166),  // Teal 500
        Color.FromRgb(59, 130, 246),  // Blue 500
        Color.FromRgb(99, 102, 241),  // Indigo 500
        Color.FromRgb(168, 85, 247),  // Purple 500
        Color.FromRgb(236, 72, 153),  // Pink 500
        Color.FromRgb(255, 255, 255)  // White
    ];
}
