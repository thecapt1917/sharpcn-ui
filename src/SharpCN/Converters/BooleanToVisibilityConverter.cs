using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SharpCN.Converters;

/// <summary>
/// Converts a <see cref="bool"/> value to <see cref="Visibility"/>, optionally inverting the result.
/// </summary>
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    /// <summary>Gets or sets whether the boolean value is inverted before conversion.</summary>
    public bool Invert { get; set; }

    /// <summary>Gets or sets the visibility returned when false (defaults to <see cref="Visibility.Collapsed"/>).</summary>
    public Visibility FalseVisibility { get; set; } = Visibility.Collapsed;

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool flag = value is bool b && b;
        if (Invert)
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : FalseVisibility;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isVisible = value is Visibility v && v == Visibility.Visible;
        return Invert ? !isVisible : isVisible;
    }
}
