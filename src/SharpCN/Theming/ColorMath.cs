using System.Globalization;
using System.Windows.Media;

namespace SharpCN.Theming;

/// <summary>
/// Provides zero-dependency color space conversion and CSS color parsing utilities
/// supporting OKLCH, HSL, raw HSL triplets, RGB, and hexadecimal color formats.
/// </summary>
public static class ColorMath
{
    /// <summary>
    /// Converts an OKLCH color to an sRGB WPF <see cref="Color"/>.
    /// </summary>
    /// <param name="l">Perceptual lightness in the range [0, 1].</param>
    /// <param name="c">Chroma (non-negative, typically [0, 0.4]).</param>
    /// <param name="h">Hue angle in degrees [0, 360).</param>
    /// <param name="alpha">Opacity in the range [0, 1].</param>
    /// <returns>The converted sRGB <see cref="Color"/>.</returns>
    public static Color FromOklch(double l, double c, double h, double alpha = 1.0)
    {
        l = Math.Clamp(l, 0.0, 1.0);
        c = Math.Max(0.0, c);
        alpha = Math.Clamp(alpha, 0.0, 1.0);

        double hRad = NormalizeDegrees(h) * (Math.PI / 180.0);
        double cosH = Math.Cos(hRad);
        double sinH = Math.Sin(hRad);

        var (lr, lg, lb) = OklabToLinearSrgb(l, c * cosH, c * sinH);

        // If out of sRGB gamut, binary-search chroma down to keep perceptual lightness and hue intact.
        if (!IsInLinearSrgbGamut(lr, lg, lb) && c > 0.0)
        {
            double lo = 0.0;
            double hi = c;
            for (int i = 0; i < 16; i++)
            {
                double mid = (lo + hi) * 0.5;
                var candidate = OklabToLinearSrgb(l, mid * cosH, mid * sinH);
                if (IsInLinearSrgbGamut(candidate.R, candidate.G, candidate.B))
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            (lr, lg, lb) = OklabToLinearSrgb(l, lo * cosH, lo * sinH);
        }

        byte a = ToByte(alpha);
        byte r = ToByte(LinearToSrgb(Math.Clamp(lr, 0.0, 1.0)));
        byte g = ToByte(LinearToSrgb(Math.Clamp(lg, 0.0, 1.0)));
        byte b = ToByte(LinearToSrgb(Math.Clamp(lb, 0.0, 1.0)));

        return Color.FromArgb(a, r, g, b);
    }

    /// <summary>
    /// Converts an HSL color to an sRGB WPF <see cref="Color"/>.
    /// </summary>
    /// <param name="h">Hue angle in degrees [0, 360).</param>
    /// <param name="s">Saturation in the range [0, 1].</param>
    /// <param name="l">Lightness in the range [0, 1].</param>
    /// <param name="alpha">Opacity in the range [0, 1].</param>
    /// <returns>The converted sRGB <see cref="Color"/>.</returns>
    public static Color FromHsl(double h, double s, double l, double alpha = 1.0)
    {
        h = NormalizeDegrees(h);
        s = Math.Clamp(s, 0.0, 1.0);
        l = Math.Clamp(l, 0.0, 1.0);
        alpha = Math.Clamp(alpha, 0.0, 1.0);

        double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = l - c * 0.5;

        double r1, g1, b1;
        if (h < 60.0)
        {
            (r1, g1, b1) = (c, x, 0.0);
        }
        else if (h < 120.0)
        {
            (r1, g1, b1) = (x, c, 0.0);
        }
        else if (h < 180.0)
        {
            (r1, g1, b1) = (0.0, c, x);
        }
        else if (h < 240.0)
        {
            (r1, g1, b1) = (0.0, x, c);
        }
        else if (h < 300.0)
        {
            (r1, g1, b1) = (x, 0.0, c);
        }
        else
        {
            (r1, g1, b1) = (c, 0.0, x);
        }

        return Color.FromArgb(
            ToByte(alpha),
            ToByte(r1 + m),
            ToByte(g1 + m),
            ToByte(b1 + m));
    }

    /// <summary>
    /// Returns a copy of <paramref name="color"/> with its alpha channel scaled to <paramref name="opacity"/>.
    /// </summary>
    /// <param name="color">The base color.</param>
    /// <param name="opacity">The target opacity in [0, 1].</param>
    /// <returns>The color with updated alpha.</returns>
    public static Color WithOpacity(Color color, double opacity)
    {
        return Color.FromArgb(ToByte(Math.Clamp(opacity, 0.0, 1.0)), color.R, color.G, color.B);
    }

    /// <summary>
    /// Linearly blends two colors in sRGB space.
    /// </summary>
    /// <param name="from">The starting color.</param>
    /// <param name="to">The target color.</param>
    /// <param name="amount">Interpolation factor in [0, 1].</param>
    /// <returns>The blended color.</returns>
    public static Color Mix(Color from, Color to, double amount)
    {
        double t = Math.Clamp(amount, 0.0, 1.0);
        byte a = (byte)Math.Round(from.A + (to.A - from.A) * t);
        byte r = (byte)Math.Round(from.R + (to.R - from.R) * t);
        byte g = (byte)Math.Round(from.G + (to.G - from.G) * t);
        byte b = (byte)Math.Round(from.B + (to.B - from.B) * t);
        return Color.FromArgb(a, r, g, b);
    }

    /// <summary>
    /// Formats a WPF <see cref="Color"/> as a CSS hex string.
    /// </summary>
    /// <param name="color">The color to format.</param>
    /// <param name="includeAlpha">Whether to include the alpha channel when opaque or always.</param>
    /// <returns>A hexadecimal string such as <c>#0A0A0A</c> or <c>#0A0A0A80</c>.</returns>
    public static string ToHex(Color color, bool includeAlpha = false)
    {
        if (includeAlpha || color.A < 255)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}";
        }

        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    /// <summary>
    /// Attempts to parse a CSS color string into a WPF <see cref="Color"/>.
    /// Supports <c>oklch(...)</c>, <c>hsl(...)</c>, <c>hsla(...)</c>, raw shadcn v3 HSL triplets
    /// (<c>240 5.9% 10%</c>), <c>rgb(...)</c>, <c>rgba(...)</c>, hex strings, and <c>transparent</c>.
    /// </summary>
    /// <param name="input">The raw CSS color string.</param>
    /// <param name="color">The parsed color when successful.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise <see langword="false"/>.</returns>
    public static bool TryParseCssColor(string? input, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        string trimmed = input.Trim();

        if (trimmed.Equals("transparent", StringComparison.OrdinalIgnoreCase))
        {
            color = Colors.Transparent;
            return true;
        }

        if (trimmed.StartsWith('#'))
        {
            return TryParseHex(trimmed, out color);
        }

        if (TryExtractFunction(trimmed, "oklch", out string oklchArgs))
        {
            return TryParseOklchArgs(oklchArgs, out color);
        }

        if (TryExtractFunction(trimmed, "hsl", out string hslArgs) ||
            TryExtractFunction(trimmed, "hsla", out hslArgs))
        {
            return TryParseHslArgs(hslArgs, out color);
        }

        if (TryExtractFunction(trimmed, "rgb", out string rgbArgs) ||
            TryExtractFunction(trimmed, "rgba", out rgbArgs))
        {
            return TryParseRgbArgs(rgbArgs, out color);
        }

        // Raw shadcn v3 HSL triplet: e.g. "240 5.9% 10%" or "240 5.9% 10% / 50%"
        return TryParseHslArgs(trimmed, out color);
    }

    private static (double R, double G, double B) OklabToLinearSrgb(double l, double a, double b)
    {
        double l_ = l + 0.3963377774 * a + 0.2158037573 * b;
        double m_ = l - 0.1055613458 * a - 0.0638541728 * b;
        double s_ = l - 0.0894841775 * a - 1.2914855480 * b;

        double l3 = l_ * l_ * l_;
        double m3 = m_ * m_ * m_;
        double s3 = s_ * s_ * s_;

        double r = +4.0767416621 * l3 - 3.3077115913 * m3 + 0.2309699292 * s3;
        double g = -1.2684380046 * l3 + 2.6097574011 * m3 - 0.3413193965 * s3;
        double bl = -0.0041960863 * l3 - 0.7034186147 * m3 + 1.7076147010 * s3;

        return (r, g, bl);
    }

    private static bool IsInLinearSrgbGamut(double r, double g, double b)
    {
        const double eps = 1e-6;
        return r >= -eps && r <= 1.0 + eps
            && g >= -eps && g <= 1.0 + eps
            && b >= -eps && b <= 1.0 + eps;
    }

    private static double LinearToSrgb(double c)
    {
        if (c <= 0.0031308)
        {
            return 12.92 * c;
        }

        return 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
    }

    private static double NormalizeDegrees(double degrees)
    {
        double normalized = degrees % 360.0;
        return normalized < 0.0 ? normalized + 360.0 : normalized;
    }

    private static byte ToByte(double unitValue)
    {
        return (byte)Math.Round(Math.Clamp(unitValue, 0.0, 1.0) * 255.0, MidpointRounding.AwayFromZero);
    }

    private static bool TryExtractFunction(string input, string functionName, out string innerArgs)
    {
        innerArgs = string.Empty;
        if (!input.StartsWith(functionName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int openIdx = input.IndexOf('(');
        if (openIdx != functionName.Length || !input.EndsWith(')'))
        {
            return false;
        }

        innerArgs = input.Substring(openIdx + 1, input.Length - openIdx - 2).Trim();
        return true;
    }

    private static bool TryParseHex(string hex, out Color color)
    {
        color = default;
        ReadOnlySpan<char> span = hex.AsSpan(1);

        if (span.Length == 3 || span.Length == 4)
        {
            if (!TryParseHexNibble(span[0], out byte r) ||
                !TryParseHexNibble(span[1], out byte g) ||
                !TryParseHexNibble(span[2], out byte b))
            {
                return false;
            }

            byte a = 255;
            if (span.Length == 4)
            {
                if (!TryParseHexNibble(span[3], out byte aNib))
                {
                    return false;
                }

                a = (byte)(aNib * 17);
            }

            color = Color.FromArgb(a, (byte)(r * 17), (byte)(g * 17), (byte)(b * 17));
            return true;
        }

        if (span.Length == 6 || span.Length == 8)
        {
            if (!byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) ||
                !byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) ||
                !byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                return false;
            }

            byte a = 255;
            if (span.Length == 8 &&
                !byte.TryParse(span[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a))
            {
                return false;
            }

            color = Color.FromArgb(a, r, g, b);
            return true;
        }

        return false;
    }

    private static bool TryParseHexNibble(char c, out byte value)
    {
        if (c >= '0' && c <= '9')
        {
            value = (byte)(c - '0');
            return true;
        }

        if (c >= 'a' && c <= 'f')
        {
            value = (byte)(c - 'a' + 10);
            return true;
        }

        if (c >= 'A' && c <= 'F')
        {
            value = (byte)(c - 'A' + 10);
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryParseOklchArgs(string args, out Color color)
    {
        color = default;
        if (!SplitColorChannels(args, out string[] channels, out string? alphaToken) || channels.Length != 3)
        {
            return false;
        }

        if (!TryParseUnitOrPercent(channels[0], out double l) ||
            !TryParseNumber(channels[1], out double c) ||
            !TryParseAngle(channels[2], out double h))
        {
            return false;
        }

        double alpha = 1.0;
        if (alphaToken is not null && !TryParseUnitOrPercent(alphaToken, out alpha))
        {
            return false;
        }

        color = FromOklch(l, c, h, alpha);
        return true;
    }

    private static bool TryParseHslArgs(string args, out Color color)
    {
        color = default;
        if (!SplitColorChannels(args, out string[] channels, out string? alphaToken) || channels.Length != 3)
        {
            return false;
        }

        // For raw triplets without hsl(...), require at least S or L to have '%' so arbitrary strings don't match.
        bool hasPercent = channels[1].EndsWith('%') || channels[2].EndsWith('%');
        if (!hasPercent)
        {
            return false;
        }

        if (!TryParseAngle(channels[0], out double h) ||
            !TryParsePercentAsUnit(channels[1], out double s) ||
            !TryParsePercentAsUnit(channels[2], out double l))
        {
            return false;
        }

        double alpha = 1.0;
        if (alphaToken is not null && !TryParseUnitOrPercent(alphaToken, out alpha))
        {
            return false;
        }

        color = FromHsl(h, s, l, alpha);
        return true;
    }

    private static bool TryParseRgbArgs(string args, out Color color)
    {
        color = default;
        if (!SplitColorChannels(args, out string[] channels, out string? alphaToken) || channels.Length != 3)
        {
            return false;
        }

        if (!TryParseRgbChannel(channels[0], out byte r) ||
            !TryParseRgbChannel(channels[1], out byte g) ||
            !TryParseRgbChannel(channels[2], out byte b))
        {
            return false;
        }

        double alpha = 1.0;
        if (alphaToken is not null && !TryParseUnitOrPercent(alphaToken, out alpha))
        {
            return false;
        }

        color = Color.FromArgb(ToByte(alpha), r, g, b);
        return true;
    }

    private static bool SplitColorChannels(string args, out string[] channels, out string? alphaToken)
    {
        channels = Array.Empty<string>();
        alphaToken = null;

        int slashIdx = args.IndexOf('/');
        string mainPart = args;
        if (slashIdx >= 0)
        {
            mainPart = args[..slashIdx].Trim();
            alphaToken = args[(slashIdx + 1)..].Trim();
            if (string.IsNullOrEmpty(alphaToken))
            {
                return false;
            }
        }

        string[] tokens = mainPart.Split([' ', '\t', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (slashIdx < 0 && tokens.Length == 4)
        {
            channels = tokens[..3];
            alphaToken = tokens[3];
            return true;
        }

        channels = tokens;
        return tokens.Length == 3;
    }

    private static bool TryParseUnitOrPercent(string token, out double value)
    {
        if (token.EndsWith('%'))
        {
            if (TryParseNumber(token[..^1], out double pct))
            {
                value = pct / 100.0;
                return true;
            }

            value = 0;
            return false;
        }

        return TryParseNumber(token, out value);
    }

    private static bool TryParsePercentAsUnit(string token, out double value)
    {
        if (token.EndsWith('%'))
        {
            if (TryParseNumber(token[..^1], out double pct))
            {
                value = pct / 100.0;
                return true;
            }

            value = 0;
            return false;
        }

        if (TryParseNumber(token, out double raw))
        {
            value = raw > 1.0 ? raw / 100.0 : raw;
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryParseAngle(string token, out double degrees)
    {
        if (token.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            degrees = 0;
            return true;
        }

        if (token.EndsWith("deg", StringComparison.OrdinalIgnoreCase))
        {
            return TryParseNumber(token[..^3], out degrees);
        }

        if (token.EndsWith("rad", StringComparison.OrdinalIgnoreCase))
        {
            if (TryParseNumber(token[..^3], out double rad))
            {
                degrees = rad * (180.0 / Math.PI);
                return true;
            }

            degrees = 0;
            return false;
        }

        if (token.EndsWith("turn", StringComparison.OrdinalIgnoreCase))
        {
            if (TryParseNumber(token[..^4], out double turn))
            {
                degrees = turn * 360.0;
                return true;
            }

            degrees = 0;
            return false;
        }

        return TryParseNumber(token, out degrees);
    }

    private static bool TryParseRgbChannel(string token, out byte channel)
    {
        if (token.EndsWith('%'))
        {
            if (TryParseNumber(token[..^1], out double pct))
            {
                channel = ToByte(pct / 100.0);
                return true;
            }

            channel = 0;
            return false;
        }

        if (TryParseNumber(token, out double num))
        {
            channel = (byte)Math.Clamp(Math.Round(num, MidpointRounding.AwayFromZero), 0, 255);
            return true;
        }

        channel = 0;
        return false;
    }

    private static bool TryParseNumber(string token, out double value)
    {
        return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
