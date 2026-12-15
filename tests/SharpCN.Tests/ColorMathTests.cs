using System.Windows.Media;
using SharpCN.Theming;

namespace SharpCN.Tests;

public sealed class ColorMathTests
{
    [Fact]
    public void FromOklch_WhiteAndBlack_AreExact()
    {
        Color white = ColorMath.FromOklch(1.0, 0, 0);
        Color black = ColorMath.FromOklch(0.0, 0, 0);

        Assert.Equal(Color.FromRgb(255, 255, 255), white);
        Assert.Equal(Color.FromRgb(0, 0, 0), black);
    }

    [Fact]
    public void FromOklch_ShadcnNeutralForeground_MatchesReferenceWithinTolerance()
    {
        // oklch(0.145 0 0) is approximately #0A0A0A (R=10, G=10, B=10)
        Color c = ColorMath.FromOklch(0.145, 0, 0);
        Assert.InRange(c.R, (byte)9, (byte)11);
        Assert.Equal(c.R, c.G);
        Assert.Equal(c.G, c.B);
        Assert.Equal(255, c.A);
    }

    [Fact]
    public void FromOklch_WithAlpha_PreservesOpacity()
    {
        Color border = ColorMath.FromOklch(1.0, 0, 0, 0.10);
        Assert.Equal(255, border.R);
        Assert.Equal(255, border.G);
        Assert.Equal(255, border.B);
        Assert.InRange(border.A, (byte)25, (byte)26);
    }

    [Theory]
    [InlineData("#fff", 255, 255, 255, 255)]
    [InlineData("#000000", 0, 0, 0, 255)]
    [InlineData("#171717", 23, 23, 23, 255)]
    [InlineData("#FF000080", 255, 0, 0, 128)]
    public void TryParseCssColor_HexFormats_Succeed(string input, byte r, byte g, byte b, byte a)
    {
        Assert.True(ColorMath.TryParseCssColor(input, out Color color));
        Assert.Equal(Color.FromArgb(a, r, g, b), color);
    }

    [Fact]
    public void TryParseCssColor_OklchWithPercentAlpha_Succeeds()
    {
        Assert.True(ColorMath.TryParseCssColor("oklch(1 0 0 / 15%)", out Color color));
        Assert.Equal(255, color.R);
        Assert.Equal(255, color.G);
        Assert.Equal(255, color.B);
        Assert.InRange(color.A, (byte)38, (byte)39);
    }

    [Fact]
    public void TryParseCssColor_RawShadcnV3HslTriplet_Succeeds()
    {
        // shadcn v3 zinc-900: 240 5.9% 10% -> ~ #18181B
        Assert.True(ColorMath.TryParseCssColor("240 5.9% 10%", out Color color));
        Assert.InRange(color.R, (byte)23, (byte)25);
        Assert.InRange(color.G, (byte)23, (byte)25);
        Assert.InRange(color.B, (byte)26, (byte)28);
    }

    [Fact]
    public void TryParseCssColor_HslFunctionAndRgbFunction_Succeed()
    {
        Assert.True(ColorMath.TryParseCssColor("hsl(0 100% 50%)", out Color red));
        Assert.Equal(Color.FromRgb(255, 0, 0), red);

        Assert.True(ColorMath.TryParseCssColor("rgba(10, 20, 30, 0.5)", out Color rgb));
        Assert.Equal(10, rgb.R);
        Assert.Equal(20, rgb.G);
        Assert.Equal(30, rgb.B);
        Assert.InRange(rgb.A, (byte)127, (byte)128);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-color")]
    [InlineData("#12345")]
    [InlineData("oklch(abc 0 0)")]
    public void TryParseCssColor_InvalidInputs_ReturnFalse(string input)
    {
        Assert.False(ColorMath.TryParseCssColor(input, out _));
    }
}
