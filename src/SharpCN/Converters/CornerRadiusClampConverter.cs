using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SharpCN.Converters;

/// <summary>
/// Subtracts a fixed delta from each corner of a <see cref="CornerRadius"/>, clamping each corner to >= 0.
/// Useful for computing nested border radii inside padded containers.
/// </summary>
public sealed class CornerRadiusClampConverter : IValueConverter
{
    /// <summary>Gets or sets the amount subtracted from each corner radius (default 2.0).</summary>
    public double Delta { get; set; } = 2.0;

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CornerRadius r)
        {
            return new CornerRadius(0);
        }

        double delta = Delta;
        if (parameter is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
        {
            delta = parsed;
        }
        else if (parameter is double d)
        {
            delta = d;
        }

        return new CornerRadius(
            AdjustCorner(r.TopLeft, delta),
            AdjustCorner(r.TopRight, delta),
            AdjustCorner(r.BottomRight, delta),
            AdjustCorner(r.BottomLeft, delta));
    }

    private static double AdjustCorner(double value, double delta) =>
        delta < 0 && value <= 0 ? 0 : Math.Max(0, value - delta);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
