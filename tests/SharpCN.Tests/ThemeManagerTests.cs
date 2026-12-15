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
