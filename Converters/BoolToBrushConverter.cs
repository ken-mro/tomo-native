using System.Globalization;

namespace Tomo.Converters;

/// <summary>
/// Maps a bool to one of two theme brushes by resource key — used for the progress
/// dots (filled = Accent, empty = Track).
/// </summary>
public sealed class BoolToBrushConverter : IValueConverter
{
    public string TrueKey { get; set; } = "Accent";
    public string FalseKey { get; set; } = "Track";

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value is true ? TrueKey : FalseKey;
        var color = Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c
            ? c
            : Colors.Gray;
        return new SolidColorBrush(color);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
