using System.Globalization;

namespace DotAndGame.Converters;

/// <summary>
/// Преобразует цвет в формате #RRGGBB в Color для привязки в XAML.
/// </summary>
public class HexColorConverter : IValueConverter
{
    public object Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        return value is string hex && Color.TryParse(hex, out Color? color) && color is not null
            ? color
            : Colors.Gray;
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
