using System.Windows;
using System.Windows.Controls;
using SharpCN.Theming;

namespace SharpCN.Gallery.Controls;

public partial class ThemeCustomizerPanel : UserControl
{
    private const string SampleShadcnCss = """
        :root {
          --radius: 0.75rem;
          --background: oklch(0.99 0.005 260);
          --foreground: oklch(0.15 0.02 260);
          --primary: oklch(0.55 0.24 262);
          --primary-foreground: oklch(0.98 0.01 260);
          --border: oklch(0.90 0.015 260);
          --ring: oklch(0.55 0.24 262);
        }

        .dark {
          --background: oklch(0.14 0.02 260);
          --foreground: oklch(0.98 0.005 260);
          --card: oklch(0.19 0.022 260);
          --primary: oklch(0.66 0.21 262);
          --primary-foreground: oklch(0.14 0.02 260);
          --border: oklch(1 0 0 / 12%);
          --ring: oklch(0.66 0.21 262);
        }
        """;

    public event EventHandler? CloseRequested;

    public ThemeCustomizerPanel()
    {
        InitializeComponent();
        BuildPresetButtons();
        UpdateRadiusText();
        UpdateDensityText();
    }

    private void BuildPresetButtons()
    {
        foreach (BaseColorPreset preset in Enum.GetValues<BaseColorPreset>())
        {
            var btn = new SharpCN.Controls.Button
            {
                Content = preset.ToString(),
                Variant = SharpCN.Controls.ButtonVariant.Outline,
                Size = SharpCN.Controls.ButtonSize.Xs,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 12
            };
            btn.Click += (_, _) =>
            {
                ThemeManager.SetBaseColor(preset);
                CssStatusText.Text = $"Applied base palette: {preset}";
            };
            BaseColorPanel.Children.Add(btn);
        }

        foreach (AccentColorPreset accent in Enum.GetValues<AccentColorPreset>())
        {
            var btn = new SharpCN.Controls.Button
            {
                Content = accent.ToString(),
                Variant = SharpCN.Controls.ButtonVariant.Outline,
                Size = SharpCN.Controls.ButtonSize.Xs,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 12
            };
            btn.Click += (_, _) =>
            {
                ThemeManager.SetAccentColor(accent);
                CssStatusText.Text = $"Applied accent: {accent}";
            };
            AccentColorPanel.Children.Add(btn);
        }

        double[] radii = [0, 4, 6, 8, 10, 12, 16];
        foreach (double r in radii)
        {
            var btn = new SharpCN.Controls.Button
            {
                Content = $"{r:0}px",
                Variant = SharpCN.Controls.ButtonVariant.Outline,
                Size = SharpCN.Controls.ButtonSize.Xs,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(9, 4, 9, 4),
                FontSize = 12
            };
            btn.Click += (_, _) =>
            {
                ThemeManager.SetRadius(r);
                UpdateRadiusText();
            };
            RadiusPanel.Children.Add(btn);
        }
    }

    private void UpdateRadiusText()
    {
        RadiusValueText.Text = $"{ThemeManager.Radius:0.#}px";
    }

    private void UpdateDensityText()
    {
        DensityValueText.Text = ThemeManager.Density.ToString();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
    private void OnModeLightClick(object sender, RoutedEventArgs e) => ThemeManager.SetMode(SharpThemeMode.Light);
    private void OnModeDarkClick(object sender, RoutedEventArgs e) => ThemeManager.SetMode(SharpThemeMode.Dark);
    private void OnModeSystemClick(object sender, RoutedEventArgs e) => ThemeManager.SetMode(SharpThemeMode.System);

    private void OnDensityDefaultClick(object sender, RoutedEventArgs e)
    {
        ThemeManager.SetDensity(SharpDensity.Default);
        UpdateDensityText();
        CssStatusText.Text = "Applied density preset: Default (36px).";
    }

    private void OnDensityCompactClick(object sender, RoutedEventArgs e)
    {
        ThemeManager.SetDensity(SharpDensity.Compact);
        UpdateDensityText();
        CssStatusText.Text = "Applied density preset: Compact (28px).";
    }

    private void OnLoadSampleCssClick(object sender, RoutedEventArgs e)
    {
        CssInputBox.Text = SampleShadcnCss;
    }

    private void OnApplyCssClick(object sender, RoutedEventArgs e)
    {
        var result = ThemeManager.ApplyCssTheme(CssInputBox.Text, "Imported CSS");
        UpdateRadiusText();
        CssStatusText.Text = result.HasAppliedChanges
            ? $"Applied {result.AppliedLightTokens} light tokens, {result.AppliedDarkTokens} dark tokens ({result.Warnings.Count} warnings)."
            : $"No tokens applied. {string.Join(" ", result.Warnings)}";
    }

    private void OnResetBuiltInClick(object sender, RoutedEventArgs e)
    {
        ThemeManager.SetDensity(SharpDensity.Default);
        ThemeManager.ResetToBuiltIn();
        UpdateRadiusText();
        UpdateDensityText();
        CssStatusText.Text = "Reset to built-in preset.";
    }
}
