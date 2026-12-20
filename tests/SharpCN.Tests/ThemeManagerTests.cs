using System.Windows.Media;
using SharpCN.Icons;
using SharpCN.Theming;

namespace SharpCN.Tests;

public sealed class ThemeManagerTests
{
    [Fact]
    public void ComputeRadii_Default10px_ComputesExpectedScale()
    {
        RadiusScale scale = ThemeManager.ComputeRadii(10.0);

        Assert.Equal(6.0, scale.Xs.TopLeft);
        Assert.Equal(8.0, scale.Sm.TopLeft);
        Assert.Equal(10.0, scale.Md.TopLeft);
        Assert.Equal(12.0, scale.Lg.TopLeft);
        Assert.Equal(14.0, scale.Xl.TopLeft);
        Assert.Equal(9999.0, scale.Full.TopLeft);
    }

    [Fact]
    public void ComputeRadii_ZeroAndNegative_ClampsToZero()
    {
        RadiusScale zero = ThemeManager.ComputeRadii(0.0);
        Assert.Equal(0.0, zero.Xs.TopLeft);
        Assert.Equal(0.0, zero.Sm.TopLeft);
        Assert.Equal(0.0, zero.Md.TopLeft);
        Assert.Equal(2.0, zero.Lg.TopLeft);

        RadiusScale negative = ThemeManager.ComputeRadii(-5.0);
        Assert.Equal(0.0, negative.Xs.TopLeft);
        Assert.Equal(0.0, negative.Md.TopLeft);
    }

    [Fact]
    public void BuiltInThemes_AllBaseAndAccentCombinations_ProduceValidOpaqueSurfaces()
    {
        foreach (BaseColorPreset basePreset in Enum.GetValues<BaseColorPreset>())
        {
            foreach (AccentColorPreset accentPreset in Enum.GetValues<AccentColorPreset>())
            {
                SharpTheme theme = BuiltInThemes.GetTheme(basePreset, accentPreset);

                Assert.Equal(255, theme.Light.Background.A);
                Assert.Equal(255, theme.Light.Foreground.A);
                Assert.Equal(255, theme.Light.Primary.A);
                Assert.Equal(255, theme.Dark.Background.A);
                Assert.Equal(255, theme.Dark.Foreground.A);
                Assert.Equal(255, theme.Dark.Primary.A);
            }
        }
    }

    [Fact]
    public void CustomTheme_IsReplacedByBaseColorPreset_ButSurvivesModeChanges()
    {
        RunOnSta(() =>
        {
            try
            {
                SharpTheme builtIn = BuiltInThemes.GetTheme();
                SharpColorTokens customLight = builtIn.Light with { Primary = ColorMath.FromHsl(0, 1, 0.5) };
                ThemeManager.ApplyTheme(new SharpTheme("Custom", customLight, builtIn.Dark, 4));

                Assert.True(ThemeManager.IsCustomTheme);
                Assert.Equal("Custom", ThemeManager.CurrentTheme.Name);

                ThemeManager.SetMode(SharpThemeMode.Dark);
                Assert.True(ThemeManager.IsCustomTheme);

                ThemeManager.SetBaseColor(BaseColorPreset.Slate);
                Assert.False(ThemeManager.IsCustomTheme);
                Assert.Equal("Slate", ThemeManager.CurrentTheme.Name);
            }
            finally
            {
                ThemeManager.Apply(
                    mode: SharpThemeMode.Light,
                    baseColor: BaseColorPreset.Neutral,
                    accentColor: AccentColorPreset.Default,
                    radius: 10.0,
                    density: SharpDensity.Default);
            }
        });
    }

    [Fact]
    public void SetRadius_OnCustomTheme_UpdatesCurrentThemeBaseRadius()
    {
        RunOnSta(() =>
        {
            try
            {
                SharpTheme builtIn = BuiltInThemes.GetTheme();
                ThemeManager.ApplyTheme(new SharpTheme("Custom", builtIn.Light, builtIn.Dark, 4));

                ThemeManager.SetRadius(9);

                Assert.Equal(9.0, ThemeManager.Radius);
                Assert.Equal(9.0, ThemeManager.CurrentTheme.BaseRadius);
                Assert.True(ThemeManager.IsCustomTheme);
            }
            finally
            {
                ThemeManager.Apply(
                    mode: SharpThemeMode.Light,
                    baseColor: BaseColorPreset.Neutral,
                    accentColor: AccentColorPreset.Default,
                    radius: 10.0,
                    density: SharpDensity.Default);
            }
        });
    }

    [Fact]
    public void ApplyCssTheme_Partial_PreservesUnmentionedCustomTokens()
    {
        RunOnSta(() =>
        {
            try
            {
                SharpTheme builtIn = BuiltInThemes.GetTheme();
                Color customAccent = ColorMath.FromHsl(120, 1, 0.4);
                SharpTheme custom = new(
                    "Custom",
                    builtIn.Light with { Accent = customAccent },
                    builtIn.Dark with { Accent = customAccent },
                    10);
                ThemeManager.ApplyTheme(custom);

                var result = ThemeManager.ApplyCssTheme(":root { --primary: #ff0000; }", "Patched");

                Assert.True(result.HasAppliedChanges);
                Assert.Equal(customAccent, ThemeManager.CurrentTheme.Light.Accent);
                Assert.Equal(Color.FromRgb(255, 0, 0), ThemeManager.CurrentTheme.Light.Primary);
                Assert.Equal("Patched", ThemeManager.CurrentTheme.Name);
            }
            finally
            {
                ThemeManager.Apply(
                    mode: SharpThemeMode.Light,
                    baseColor: BaseColorPreset.Neutral,
                    accentColor: AccentColorPreset.Default,
                    radius: 10.0,
                    density: SharpDensity.Default);
            }
        });
    }

    [Fact]
    public void ApplyTheme_UpdatesRegisteredDictionaryBrushes()
    {
        RunOnSta(() =>
        {
            try
            {
                var dict = new SharpThemeDictionary();
                SharpTheme builtIn = BuiltInThemes.GetTheme();
                Color customPrimary = ColorMath.FromHsl(210, 1, 0.3);

                ThemeManager.ApplyTheme(new SharpTheme(
                    "Custom",
                    builtIn.Light with { Primary = customPrimary },
                    builtIn.Dark,
                    10));

                var brush = Assert.IsType<SolidColorBrush>(dict[ThemeResourceKeys.BrushPrimary]);
                Assert.Equal(customPrimary, brush.Color);
            }
            finally
            {
                ThemeManager.Apply(
                    mode: SharpThemeMode.Light,
                    baseColor: BaseColorPreset.Neutral,
                    accentColor: AccentColorPreset.Default,
                    radius: 10.0,
                    density: SharpDensity.Default);
            }
        });
    }

    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new AggregateException(captured);
        }
    }

    [Fact]
    public void CoreIcons_AllNonNoneKinds_HaveFrozenGeometries()
    {
        Assert.NotEmpty(SharpIconData.AllKinds);
        Assert.Null(SharpIconData.GetGeometry(SharpIconKind.None));

        foreach (SharpIconKind kind in SharpIconData.AllKinds)
        {
            var geom = SharpIconData.GetGeometry(kind);
            Assert.NotNull(geom);
            Assert.False(geom!.IsEmpty(), $"Icon {kind} should not be empty.");
            Assert.True(geom.IsFrozen, $"Icon {kind} geometry should be frozen.");
        }
    }
}
