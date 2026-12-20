using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using SharpCN.Interop;
using SharpCN.Theming;

namespace SharpCN.Controls;

/// <summary>
/// Modern desktop window styled for SharpCN with automatic Windows 10/11 DWM dark mode,
/// synced 1px border color, and customizable titlebar slots.
/// </summary>
[TemplatePart(Name = PartMinimizeButton, Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = PartMaximizeRestoreButton, Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = PartCloseButton, Type = typeof(System.Windows.Controls.Button))]
public class SharpWindow : Window
{
    private const string PartMinimizeButton = "PART_MinimizeButton";
    private const string PartMaximizeRestoreButton = "PART_MaximizeRestoreButton";
    private const string PartCloseButton = "PART_CloseButton";

    private System.Windows.Controls.Button? _minimizeButton;
    private System.Windows.Controls.Button? _maximizeRestoreButton;
    private System.Windows.Controls.Button? _closeButton;

    /// <summary>Identifies the <see cref="ShowTitleBar"/> dependency property.</summary>
    public static readonly DependencyProperty ShowTitleBarProperty =
        DependencyProperty.Register(
            nameof(ShowTitleBar),
            typeof(bool),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(true, OnTitleBarPropertyChanged));

    /// <summary>Identifies the <see cref="TitleBarHeight"/> dependency property.</summary>
    public static readonly DependencyProperty TitleBarHeightProperty =
        DependencyProperty.Register(
            nameof(TitleBarHeight),
            typeof(double),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(38.0, OnTitleBarPropertyChanged));

    /// <summary>Identifies the <see cref="TitleBarContent"/> dependency property.</summary>
    public static readonly DependencyProperty TitleBarContentProperty =
        DependencyProperty.Register(
            nameof(TitleBarContent),
            typeof(object),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="TitleBarRightContent"/> dependency property.</summary>
    public static readonly DependencyProperty TitleBarRightContentProperty =
        DependencyProperty.Register(
            nameof(TitleBarRightContent),
            typeof(object),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="UseSystemCornerPreference"/> dependency property.</summary>
    public static readonly DependencyProperty UseSystemCornerPreferenceProperty =
        DependencyProperty.Register(
            nameof(UseSystemCornerPreference),
            typeof(bool),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(true, OnDwmPropertyChanged));

    /// <summary>Identifies the <see cref="SyncDwmBorder"/> dependency property.</summary>
    public static readonly DependencyProperty SyncDwmBorderProperty =
        DependencyProperty.Register(
            nameof(SyncDwmBorder),
            typeof(bool),
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(true, OnDwmPropertyChanged));

    static SharpWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SharpWindow),
            new FrameworkPropertyMetadata(typeof(SharpWindow)));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SharpWindow"/> class.
    /// </summary>
    public SharpWindow()
    {
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

        SourceInitialized += OnSourceInitialized;
        Closed += OnWindowClosed;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SyncWindowChrome();
    }

    /// <summary>Gets or sets whether the built-in SharpCN titlebar is shown.</summary>
    public bool ShowTitleBar
    {
        get => (bool)GetValue(ShowTitleBarProperty);
        set => SetValue(ShowTitleBarProperty, value);
    }

    /// <summary>Gets or sets the height of the titlebar in DIPs (default 38).</summary>
    public double TitleBarHeight
    {
        get => (double)GetValue(TitleBarHeightProperty);
        set => SetValue(TitleBarHeightProperty, value);
    }

    /// <summary>Gets or sets optional custom content rendered in the left/center area of the titlebar.</summary>
    public object? TitleBarContent
    {
        get => GetValue(TitleBarContentProperty);
        set => SetValue(TitleBarContentProperty, value);
    }

    /// <summary>Gets or sets optional custom content rendered on the right side of the titlebar before window buttons.</summary>
    public object? TitleBarRightContent
    {
        get => GetValue(TitleBarRightContentProperty);
        set => SetValue(TitleBarRightContentProperty, value);
    }

    /// <summary>Gets or sets whether Windows 11 native rounded window corners are requested.</summary>
    public bool UseSystemCornerPreference
    {
        get => (bool)GetValue(UseSystemCornerPreferenceProperty);
        set => SetValue(UseSystemCornerPreferenceProperty, value);
    }

    /// <summary>Gets or sets whether the Windows 11 DWM border color stays synchronized with <c>Sh.Color.Border</c>.</summary>
    public bool SyncDwmBorder
    {
        get => (bool)GetValue(SyncDwmBorderProperty);
        set => SetValue(SyncDwmBorderProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_minimizeButton is not null)
        {
            _minimizeButton.Click -= OnMinimizeClick;
        }

        if (_maximizeRestoreButton is not null)
        {
            _maximizeRestoreButton.Click -= OnMaximizeRestoreClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        _minimizeButton = GetTemplateChild(PartMinimizeButton) as System.Windows.Controls.Button;
        _maximizeRestoreButton = GetTemplateChild(PartMaximizeRestoreButton) as System.Windows.Controls.Button;
        _closeButton = GetTemplateChild(PartCloseButton) as System.Windows.Controls.Button;

        if (_minimizeButton is not null)
        {
            _minimizeButton.Click += OnMinimizeClick;
        }

        if (_maximizeRestoreButton is not null)
        {
            _maximizeRestoreButton.Click += OnMaximizeRestoreClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseClick;
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;
        ApplyDwmAttributes();
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        if (Dispatcher.CheckAccess())
        {
            ApplyDwmAttributes();
        }
        else
        {
            Dispatcher.BeginInvoke(ApplyDwmAttributes);
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        SourceInitialized -= OnSourceInitialized;
        Closed -= OnWindowClosed;
        Loaded -= OnLoaded;
    }

    private static void OnTitleBarPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SharpWindow window)
        {
            window.SyncWindowChrome();
        }
    }

    private void SyncWindowChrome()
    {
        System.Windows.Shell.WindowChrome? current = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
        if (current is null)
        {
            return;
        }

        double captionHeight;
        if (ShowTitleBar)
        {
            captionHeight = double.IsNaN(TitleBarHeight) || TitleBarHeight < 0 ? 0.0 : TitleBarHeight;
        }
        else
        {
            captionHeight = 0.0;
        }

        if (Math.Abs(current.CaptionHeight - captionHeight) < 0.01)
        {
            return;
        }

        var chrome = new System.Windows.Shell.WindowChrome
        {
            CaptionHeight = captionHeight,
            CornerRadius = current.CornerRadius,
            GlassFrameThickness = current.GlassFrameThickness,
            ResizeBorderThickness = current.ResizeBorderThickness,
            UseAeroCaptionButtons = current.UseAeroCaptionButtons
        };

        // Set the attached WindowChrome property to a value with unchanged key fields; WPF compares
        // the resolved operation and applies the new caption height on the live chrome.
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, chrome);
    }

    private static void OnDwmPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SharpWindow window)
        {
            window.ApplyDwmAttributes();
        }
    }

    private void ApplyDwmAttributes()
    {
        nint hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == nint.Zero)
        {
            return;
        }

        int useDark = ThemeManager.IsDark ? 1 : 0;
        NativeMethods.TrySetDwmAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, useDark);

        int cornerPref = UseSystemCornerPreference
            ? NativeMethods.DWMWCP_ROUND
            : NativeMethods.DWMWCP_DONOTROUND;
        NativeMethods.TrySetDwmAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, cornerPref);

        if (SyncDwmBorder)
        {
            var tokens = ThemeManager.ActiveTokens;
            // For semi-transparent dark borders (e.g. white/10), composite over Background for DWM COLORREF.
            Color effectiveBorder = tokens.Border.A < 255
                ? ColorMath.Mix(tokens.Background, Color.FromRgb(tokens.Border.R, tokens.Border.G, tokens.Border.B), tokens.Border.A / 255.0)
                : tokens.Border;

            NativeMethods.TrySetDwmAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, NativeMethods.ToColorRef(effectiveBorder));
            NativeMethods.TrySetDwmAttribute(hwnd, NativeMethods.DWMWA_CAPTION_COLOR, NativeMethods.ToColorRef(tokens.Background));
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) =>
        SystemCommands.MinimizeWindow(this);

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) =>
        SystemCommands.CloseWindow(this);
}
