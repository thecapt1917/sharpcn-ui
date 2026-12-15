using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SharpCN.Converters;

/// <summary>
/// Converts a non-empty string to <see cref="Visibility.Visible"/> and null/empty/whitespace to <see cref="Visibility.Collapsed"/>.
/// </summary>
public sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    /// <summary>Gets or sets whether empty strings map to <see cref="Visibility.Visible"/> instead.</summary>
    public bool Invert { get; set; }

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool hasText = value is string s && !string.IsNullOrWhiteSpace(s);
        if (Invert)
        {
            hasText = !hasText;
        }

        return hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
