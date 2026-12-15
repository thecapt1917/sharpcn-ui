using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SharpCN.Converters;

/// <summary>
/// Converts a null/non-null object reference to <see cref="Visibility"/>.
/// </summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    /// <summary>Gets or sets whether null maps to <see cref="Visibility.Visible"/> instead of collapsed.</summary>
    public bool Invert { get; set; }

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isNotNull = value is not null;
        if (Invert)
        {
            isNotNull = !isNotNull;
        }

        return isNotNull ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
