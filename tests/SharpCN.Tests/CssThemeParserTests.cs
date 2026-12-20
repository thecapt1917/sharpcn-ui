using System.Windows.Media;
using SharpCN.Theming;

namespace SharpCN.Tests;

public sealed class CssThemeParserTests
{
    [Fact]
    public void Parse_RootAndDarkBlocks_AppliesTokensAndRadius()
    {
        const string css = """
            /* Custom shadcn theme */
            :root {
              --radius: 0.5rem;
              --background: #ffffff;
              --primary: oklch(0.546 0.245 262.881);
              --custom-unknown: 123px;
            }

            .dark {
              --background: #09090b;
              --border: oklch(1 0 0 / 10%);
            }
            """;

        CssThemeParseResult result = CssThemeParser.Parse(css, themeName: "TestTheme");

        Assert.True(result.HasAppliedChanges);
        Assert.Equal("TestTheme", result.Theme.Name);
        Assert.Equal(8.0, result.Theme.BaseRadius);
        Assert.Equal(3, result.AppliedLightTokens);
        Assert.Equal(2, result.AppliedDarkTokens);
        Assert.Empty(result.Warnings);
        Assert.Contains("custom-unknown", result.IgnoredVariables);
        Assert.Equal(Color.FromRgb(255, 255, 255), result.Theme.Light.Background);
        Assert.Equal(Color.FromRgb(9, 9, 11), result.Theme.Dark.Background);
        Assert.InRange(result.Theme.Dark.Border.A, (byte)25, (byte)26);
    }

    [Fact]
    public void Parse_MixedHslTripletAndPxRadius_Succeeds()
    {
        const string css = """
            :root {
              --radius: 12px;
              --foreground: 240 10% 3.9%;
            }
            """;

        CssThemeParseResult result = CssThemeParser.Parse(css);

        Assert.Equal(12.0, result.Theme.BaseRadius);
        Assert.Equal(2, result.AppliedLightTokens);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Parse_CombinedRootAndDarkSelector_AppliesToBothModesOnce()
    {
        const string css = """
            :root, .dark {
              --radius: 8px;
              --background: #000000;
            }
            """;

        CssThemeParseResult result = CssThemeParser.Parse(css);

        Assert.Equal(8.0, result.Theme.BaseRadius);
        Assert.Equal(Color.FromRgb(0, 0, 0), result.Theme.Light.Background);
        Assert.Equal(Color.FromRgb(0, 0, 0), result.Theme.Dark.Background);
        Assert.Equal(2, result.AppliedLightTokens);
        Assert.Equal(1, result.AppliedDarkTokens);
    }

    [Fact]
    public void Parse_MalformedValues_ProducesWarningsGracefully()
    {
        const string css = """
            :root {
              --radius: invalid;
              --primary: definitely-not-a-color;
            }
            """;

        CssThemeParseResult result = CssThemeParser.Parse(css);

        Assert.False(result.HasAppliedChanges);
        Assert.Equal(2, result.Warnings.Count);
    }
}
